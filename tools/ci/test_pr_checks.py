import copy
from contextlib import redirect_stderr, redirect_stdout
import io
import json
import os
from pathlib import Path
import subprocess
import sys
import tempfile
import unittest
from unittest import mock

import check_pr as check
from plan import P, cap_for
from read_plan import JSON_PLAN, digest


class DeliveryChecks(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        temp = tempfile.TemporaryDirectory()
        cls.addClassCleanup(temp.cleanup)
        root = Path(temp.name)
        (root / 'docs').mkdir()
        render = check.PLAN.parent.parent / 'tools/plan/render.py'
        subprocess.run([sys.executable, '-X', 'utf8', str(render)], cwd=root, capture_output=True, check=True)
        cls.legacy_plan = root / 'docs/PR_PLAN.md'
        baseline = root / 'tools/ci/generated_baseline.json'
        baseline.parent.mkdir(parents=True)
        baseline.write_text('{"files": {}}', encoding='utf-8')

    def setUp(self):
        self.tmp = tempfile.TemporaryDirectory()
        self.addCleanup(self.tmp.cleanup)
        self.cwd = os.getcwd()
        self.addCleanup(os.chdir, self.cwd)
        os.chdir(self.tmp.name)
        patch = mock.patch.object(check, 'PLAN', self.legacy_plan)
        patch.start()
        self.addCleanup(patch.stop)
        self.git('init', '-q')
        self.git('config', 'user.email', 'test@example.invalid')
        self.git('config', 'user.name', 'Test')
        self.write('src/old name.txt', 'old\n')
        self.write('src/deleted.txt', 'deleted\n')
        self.git('add', '.')
        self.git('commit', '-qm', 'base')
        self.base = self.git('rev-parse', 'HEAD').strip()
        self.git('mv', 'src/old name.txt', 'src/new name.txt')
        Path('src/deleted.txt').unlink()
        self.write('src/added.txt', 'one\ntwo\n')
        self.write('src/Generated/output.txt', 'ignored\n')
        self.write('src/image.bin', b'\0binary')
        self.git('add', '-A')
        self.git('commit', '-qm', 'change')
        self.head, _, self.ancestor, self.paths = check.diff(self.base)
        self.actual = check.size(self.ancestor, self.head)
        self.report = self.make_report()

    def git(self, *args):
        return subprocess.check_output(['git', *args], stderr=subprocess.PIPE).decode()

    def write(self, name, data):
        p = Path(name)
        p.parent.mkdir(parents=True, exist_ok=True)
        p.write_bytes(data if isinstance(data, bytes) else data.encode())

    def make_report(self):
        evidence = {key: {'applicable': False, 'reason': 'local tool'}
                    for key in ('android_build', 'android_run', 'visual')}
        return {'task': 'PR-005B', 'scope': 'CI', 'author': 'writer', 'delivery_sha': self.head,
                'category': 'tools', 'status': 'PASS', 'build': 'NOT APPLICABLE', 'remaining': 'none',
                'actual_size': self.actual, 'estimate': 450, 'estimate_delta': self.actual - 450,
                'files': sorted(self.paths), 'checks': [{'command': 'test', 'result': 'PASS', 'required': True}],
                'review': {'reviewer': 'reviewer', 'sha': self.head, 'result': 'PASS',
                           'p0': 'CLOSED', 'p1': 'CLOSED'}, 'evidence': evidence}

    def validate(self, report):
        check.validate_report(report, ('PR-005B', self.head, self.paths, self.actual))

    def run_gate(self, option='--spec', source='docs/tasks/PR-005B.md'):
        argv = ['check_pr.py', '--base', self.base, option, source, '--report', 'report.json']
        with (
            mock.patch.object(sys, 'argv', argv),
            redirect_stdout(io.StringIO()),
            redirect_stderr(io.StringIO()) as err,
        ):
            result = check.main()
        return result, err.getvalue()

    def test_valid_and_size(self):
        self.validate(self.report)
        self.assertEqual(self.actual, 4)
        self.assertIn('src/old name.txt', self.paths)
        self.assertIn('src/new name.txt', self.paths)
        self.assertIn('src/deleted.txt', self.paths)

    def test_reject_invalid_report(self):
        changes = [('scope', ''), ('delivery_sha', '0' * 40), ('task', 'PR-999'),
                   ('actual_size', -1), ('files', [])]
        for key, value in changes:
            with self.subTest(key=key):
                report = copy.deepcopy(self.report)
                report[key] = value
                with self.assertRaises(ValueError):
                    self.validate(report)
        for key, value in [('reviewer', 'writer'), ('sha', '0' * 40), ('result', 'FAIL'),
                           ('p0', 'OPEN'), ('p1', 'UNKNOWN')]:
            with self.subTest(key=key):
                report = copy.deepcopy(self.report)
                report['review'][key] = value
                with self.assertRaises(ValueError):
                    self.validate(report)

    def test_evidence_and_checks(self):
        for key in ('android_build', 'android_run', 'visual'):
            report = copy.deepcopy(self.report)
            report['evidence'][key] = {'applicable': True}
            with self.assertRaises(ValueError):
                self.validate(report)
        report = copy.deepcopy(self.report)
        report['evidence']['android_build'] = {'applicable': True, 'reference': 'build log'}
        with self.assertRaisesRegex(ValueError, 'Android build'):
            self.validate(report)
        for result in ('FAIL', 'NOT RUN'):
            report = copy.deepcopy(self.report)
            report['checks'][0]['result'] = result
            with self.assertRaises(ValueError):
                self.validate(report)
        report = copy.deepcopy(self.report)
        report['checks'][0]['required'] = False
        with self.assertRaisesRegex(ValueError, 'required check'):
            self.validate(report)

    def test_non_pass_delivery_and_build_are_rejected(self):
        for status in ('BLOCKED', 'INCOMPLETE'):
            for result in ('FAIL', 'NOT RUN'):
                report = copy.deepcopy(self.report)
                report['status'] = status
                report['checks'][0]['result'] = result
                report['build'] = result
                with self.subTest(status=status, result=result), self.assertRaises(ValueError):
                    self.validate(report)
        for result in ('FAIL', 'NOT RUN'):
            report = copy.deepcopy(self.report)
            report['build'] = result
            with self.assertRaises(ValueError):
                self.validate(report)

    def test_plan_caps(self):
        cases = {'PR-002': 'Foundation', 'PR-005B': 'CI', 'PR-006': 'CI', 'PR-028': 'Combat',
                 'PR-054': 'Rooms', 'PR-063': 'Economy', 'PR-074': 'Content',
                 'PR-093': 'Content'}
        rows = check.PLAN.read_text(encoding='utf-8').splitlines()
        visited = set()
        for line in rows:
            parts = [part.strip() for part in line.split('|')]
            if len(parts) < 5 or parts[1] not in cases:
                continue
            task, module, title = parts[1:4]
            row = next(item for item in P if item['module'] == module and item['title'] == title)
            with self.subTest(task=task):
                self.assertEqual(module, cases[task])
                self.assertEqual(check.task_limit(task, module), cap_for(row))
            visited.add(task)
        self.assertEqual(visited, set(cases))
        with self.assertRaises(ValueError):
            check.task_limit('PR-999', 'Foundation')

    def test_literal_git_names_and_generated_suffix(self):
        self.write('src/[literal].txt', 'text\n')
        self.write('src/x.g.cs.py', 'text\n')
        self.write('src/x.g.cs/child.txt', 'text\n')
        self.git('add', '-A')
        self.git('commit', '-qm', 'names')
        head, _, ancestor, paths = check.diff(self.base)
        self.assertIn('src/[literal].txt', paths)
        check.validate_files(sorted(paths), paths)
        self.assertEqual(check.size(ancestor, head), self.actual + 3)

    def test_literal_backslash_from_git(self):
        outputs = [b'head\n', b'base\n', b'ancestor\n', b'M\0src/back\\slash.txt\0']
        with mock.patch.object(check, 'git', side_effect=outputs):
            paths = check.diff('base')[3]
            check.validate_files(['src/back\\slash.txt'], paths)

    def test_diverged_base_uses_merge_base(self):
        self.git('checkout', '-qb', 'other', self.base)
        self.write('base-only.txt', 'other branch\n')
        self.git('add', '-A')
        self.git('commit', '-qm', 'other')
        other = self.git('rev-parse', 'HEAD').strip()
        self.git('checkout', '-q', '-')
        head, resolved, ancestor, paths = check.diff(other)
        self.assertEqual((head, resolved, ancestor), (self.head, other, self.base))
        self.assertEqual(paths, self.paths)
        self.assertNotIn('base-only.txt', paths)

    def test_pointer_replaced_by_text_and_generated_baseline(self):
        pointer = 'version https://git-lfs.github.com/spec/v1\noid sha256:' + 'a' * 64 + '\nsize 10\n'
        self.write('src/pointer', pointer)
        self.git('add', '-A')
        self.git('commit', '-qm', 'pointer')
        base = self.git('rev-parse', 'HEAD').strip()
        self.write('src/pointer', 'one\ntwo\n')
        self.write('docs/PR_PLAN.md', 'generated\n')
        self.git('add', '-A')
        self.git('commit', '-qm', 'text')
        head, _, ancestor, _ = check.diff(base)
        self.assertEqual(check.size(ancestor, head), 2)

    def test_rename_across_generated_boundary_counts_each_side(self):
        self.write('src/handwritten.txt', 'one\ntwo\nthree\nfour\n')
        self.git('add', '-A')
        self.git('commit', '-qm', 'handwritten')
        base = self.git('rev-parse', 'HEAD').strip()
        self.git('mv', 'src/handwritten.txt', 'src/generated.g.cs')
        self.write('src/generated.g.cs', 'one\ntwo\nthree\nchanged\n')
        self.git('add', '-A')
        self.git('commit', '-qm', 'generated')
        head, _, ancestor, _ = check.diff(base)
        self.assertEqual(check.size(ancestor, head), 1)
        self.git('mv', 'src/generated.g.cs', 'src/restored.txt')
        self.write('src/restored.txt', 'one\ntwo\nthree\nagain\n')
        self.git('add', '-A')
        self.git('commit', '-qm', 'restored')
        new_head, _, ancestor, _ = check.diff(head)
        self.assertEqual(check.size(ancestor, new_head), 1)

    def test_lfs_pointer_requires_complete_format(self):
        prefix = 'version https://git-lfs.github.com/spec/v1\n'
        self.write('src/pointer', prefix + 'oid sha256:' + 'a' * 64 + '\nsize 10\n')
        self.write('src/text', prefix + 'ordinary text\n')
        self.git('add', '-A')
        self.git('commit', '-qm', 'lfs')
        head, _, ancestor, _ = check.diff(self.base)
        self.assertTrue(check.lfs_blob(head, 'src/pointer'))
        self.assertFalse(check.lfs_blob(head, 'src/text'))
        self.assertEqual(check.size(ancestor, head), self.actual + 2)

    def test_paths_and_git_failure(self):
        self.assertEqual(check.path('src\\file.txt'), 'src/file.txt')
        for bad in ('../x', '/x', 'C:\\x', '//server/x', 'src/*.txt'):
            with self.assertRaises(ValueError):
                check.path(bad, True)
        with self.assertRaisesRegex(ValueError, 'Git'):
            check.diff('not-a-reference')

    def test_cli_scope_size_and_missing_report(self):
        spec = '# PR-005B — CI\n\n## Allowed paths\n- `src/`\n\n## End\n'
        self.write('docs/tasks/PR-005B.md', spec)
        self.write('report.json', json.dumps(self.report))
        self.assertEqual(self.run_gate(), (0, ''))
        self.write('docs/tasks/PR-005B.md', spec.replace('src/', 'sr/'))
        _, err = self.run_gate()
        self.assertIn('outside Allowed paths', err)
        entries = '\n'.join(f'- `{name}`' for name in sorted(self.paths - {'src/old name.txt'}))
        self.write('docs/tasks/PR-005B.md', spec.replace('- `src/`', entries))
        _, err = self.run_gate()
        self.assertIn('src/old name.txt', err)
        self.write('docs/tasks/PR-005B.md', spec.replace('- `src/`', '- `src/`\n- malformed'))
        _, err = self.run_gate()
        self.assertIn('invalid or missing Allowed paths', err)
        self.write('docs/tasks/PR-005B.md', spec)
        Path('report.json').unlink()
        self.assertNotEqual(self.run_gate()[0], 0)

    def test_scope_component_boundaries(self):
        self.write('src-other/x', 'sibling\n')
        self.git('add', '-A')
        self.git('commit', '-qm', 'sibling')
        head, _, ancestor, paths = check.diff(self.base)
        actual = check.size(ancestor, head)
        report = self.make_report()
        report.update(delivery_sha=head, files=sorted(paths), actual_size=actual,
                      estimate_delta=actual - report['estimate'])
        report['review']['sha'] = head
        self.write('report.json', json.dumps(report))
        for allowed in ('src/', 'src'):
            self.write('docs/tasks/PR-005B.md',
                       f'# PR-005B — CI\n\n## Allowed paths\n- `{allowed}`\n')
            _, err = self.run_gate()
            self.assertIn('outside Allowed paths', err)
            self.assertIn('src-other/x' if allowed.endswith('/') else 'src/added.txt', err)

    def test_spec_category_is_derived_and_fails_closed(self):
        spec = Path('task.md')
        spec.write_text('# PR-002 — Foundation\n\n## Allowed paths\n- `src/`\n', encoding='utf-8')
        self.assertEqual(check.spec_data(spec)[2], check.task_limit('PR-002', 'Foundation'))
        spec.write_text('# PR-002 — Unknown\n\n## Allowed paths\n- `src/`\n', encoding='utf-8')
        with self.assertRaisesRegex(ValueError, 'module'):
            check.spec_data(spec)

    def test_limit_boundary(self):
        check.check_limit(800, 800)
        with self.assertRaisesRegex(ValueError, 'exceeds'):
            check.check_limit(801, 800)

    def test_controller_delivery_enforces_explicit_cap(self):
        source = 'docs/tasks/PR-982AA.md'
        self.write(source, '# PR-982AA — CI + Tools (Phase)\n\n## Allowed paths\n- `src/`\n')
        self.report['task'] = 'PR-982AA'
        self.write('report.json', json.dumps(self.report))
        markdown = Path.cwd() / 'docs/PR_PLAN.md'
        self.write('docs/PR_PLAN.md', 'Controller plan\r\n')
        self.write('tools/ci/generated_baseline.json', '{"files": {}}')
        row = {'id': 'PR-982AA', 'module': 'CI + Tools', 'cap': self.actual}
        plan = {'schema_version': 6, 'markdown_sha256': digest(b'Controller plan\n'), 'rows': [row]}
        with mock.patch.object(check, 'PLAN', markdown):
            self.write(JSON_PLAN, json.dumps(plan))
            self.assertEqual(self.run_gate(source=source), (0, ''))
            row['cap'] -= 1
            self.write(JSON_PLAN, json.dumps(plan))
            result, err = self.run_gate(source=source)
            self.assertEqual(result, 1)
            self.assertIn('size exceeds', err)

    def test_synthetic_contract_delivery(self):
        contract = {'id': 'PLAN-FIXTURE', 'module': 'CI + Tools', 'cap': self.actual, 'paths': ['src/']}
        synthetic_plan = Path.cwd() / 'docs/PR_PLAN.md'
        self.write(JSON_PLAN, b'{"invalid": true}')
        self.write('tools/ci/generated_baseline.json', '{"files": {}}')
        patch = mock.patch.object(check, 'PLAN', synthetic_plan)
        patch.start()
        self.addCleanup(patch.stop)
        self.report['task'] = contract['id']
        self.write('report.json', json.dumps(self.report))
        self.write('contract.json', json.dumps(contract))
        self.assertEqual(self.run_gate('--contract', 'contract.json'), (0, ''))
        for changes, message in (
            ({'cap': self.actual - 1}, 'size exceeds'),
            ({'paths': ['src/added.txt']}, 'outside Allowed paths'),
            ({'id': 'OTHER-FIXTURE'}, 'task ID does not match'),
        ):
            with self.subTest(changes=changes):
                self.write('contract.json', json.dumps(contract | changes))
                result, err = self.run_gate('--contract', 'contract.json')
                self.assertEqual(result, 1)
                self.assertIn(message, err)


class ControllerDeliveryChecks(unittest.TestCase):
    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        root = Path(temp.name)
        self.markdown = root / 'docs/PR_PLAN.md'
        self.markdown.parent.mkdir()
        self.markdown.write_bytes('خطة\r\n'.encode('utf-8'))
        self.plan_json = root / JSON_PLAN
        self.plan_json.parent.mkdir(parents=True)
        self.spec = root / 'spec.md'
        patch = mock.patch.object(check, 'PLAN', self.markdown)
        self.repo = check.PLAN.parent.parent
        patch.start()
        self.addCleanup(patch.stop)
        self.rows = [('PR-002', 'Foundation', 41), ('PR-005B', 'CI', 52),
                     ('PR-982', 'CI', 63), ('PR-982AA', 'CI + Tools', 74),
                     ('PR-983', 'Tools (Local)', 85)]
        self.data = {'schema_version': 6, 'markdown_sha256': digest('خطة\n'.encode('utf-8')),
                     'rows': [{'id': ident, 'module': module, 'cap': cap} for ident, module, cap in self.rows]}
        self.plan_json.write_text(json.dumps(self.data), encoding='utf-8')

    def spec_data(self, task, module, phase=' (Phase)'):
        paths = '## Allowed paths\r\n- `src/`\r\n'
        self.spec.write_bytes(f'# {task} — {module}{phase}\r\n\r\n{paths}'.encode())
        return check.spec_data(self.spec)

    def test_exact_lookup_and_explicit_cap(self):
        for task, module, cap in self.rows:
            for phase in ('', ' (Phase)'):
                with self.subTest(task=task, phase=phase):
                    self.assertEqual(self.spec_data(task, module, phase), (task, ['src/'], cap))
        mismatches = [('PR-005', 'CI'), ('PR-982A', 'CI + Tools'), ('PR-982AA', 'CI'),
                      ('PR-002', 'Foundation / CI'), ('PR-982AA', 'CI+Tools'), ('PR-982AA', 'ci + Tools'),
                      ('PR-983', 'Tools')]
        for task, module in mismatches:
            with self.subTest(task=task, module=module), self.assertRaisesRegex(ValueError, 'ID and module'):
                self.spec_data(task, module)

    def test_existing_task_headings(self):
        for task, _, cap in self.rows[:2]:
            with self.subTest(task=task):
                spec = self.repo / 'docs/tasks' / f'{task}.md'
                ident, paths, limit = check.spec_data(spec)
                self.assertEqual((ident, limit), (task, cap))
                self.assertTrue(paths)

    def test_invalid_present_plan_does_not_fall_back(self):
        invalid = [
            (b'{"rows": [], "rows": []}', 'duplicate JSON key'),
            (b'\xff', 'utf-8'),
            (json.dumps(self.data | {'schema_version': True}).encode(), 'schema_version'),
            (json.dumps(self.data | {'rows': [{}]}).encode(), 'row ID'),
            (json.dumps(self.data | {'rows': [self.data['rows'][0]] * 2}).encode(), 'duplicate plan row ID'),
            (json.dumps(self.data | {'markdown_sha256': '0' * 64}).encode(), 'Markdown digest differs'),
        ]
        for raw, message in invalid:
            with self.subTest(message=message), self.assertRaisesRegex(ValueError, message):
                self.plan_json.write_bytes(raw)
                self.spec_data('PR-002', 'Foundation')
        self.plan_json.write_text(json.dumps(self.data), encoding='utf-8')
        self.markdown.unlink()
        with self.assertRaisesRegex(ValueError, 'PR_PLAN.md'):
            self.spec_data('PR-002', 'Foundation')

    def test_strict_contract_fields(self):
        contract = {'id': 'PLAN-FIXTURE', 'module': 'CI', 'cap': 12, 'paths': ['src/']}
        invalid = [
            b'{"id": "X", "id": "Y"}',
            json.dumps(contract | {'cap': float('nan')}).encode(),
            b'\xff',
            json.dumps({key: value for key, value in contract.items() if key != 'module'}).encode(),
            *(json.dumps(contract | changes).encode() for changes in (
                {'cap': True}, {'cap': -1}, {'cap': 0}, {'module': ''},
                {'paths': []}, {'paths': ['../src']}, {'paths': ['src//']},
                {'paths': ['src/\0']}, {'paths': ['src\\file.txt']}, {'extra': 1},
            )),
        ]
        for raw in invalid:
            with self.subTest(raw=raw), self.assertRaises(ValueError):
                self.spec.write_bytes(raw)
                check.contract_data(self.spec)


if __name__ == '__main__':
    unittest.main()
