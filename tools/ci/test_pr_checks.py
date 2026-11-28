import copy
import json
import os
from pathlib import Path
import subprocess
import sys
import tempfile
import unittest
from unittest import mock

import check_pr as check


class DeliveryChecks(unittest.TestCase):
    def setUp(self):
        self.tmp = tempfile.TemporaryDirectory()
        self.addCleanup(self.tmp.cleanup)
        self.cwd = os.getcwd()
        self.addCleanup(os.chdir, self.cwd)
        os.chdir(self.tmp.name)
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
        cases = {'PR-002': 'Foundation', 'PR-006': 'CI', 'PR-028': 'Combat',
                 'PR-054': 'Rooms', 'PR-063': 'Economy', 'PR-074': 'Content',
                 'PR-093': 'Content'}
        rows = check.PLAN.read_text(encoding='utf-8').splitlines()
        visited = set()
        for line in rows:
            parts = [part.strip() for part in line.split('|')]
            if len(parts) < 5 or parts[1] not in cases:
                continue
            task, module, title = parts[1:4]
            row = next(item for item in check.P if item['module'] == module and item['title'] == title)
            with self.subTest(task=task):
                self.assertEqual(module, cases[task])
                self.assertEqual(check.task_limit(task, module), check.cap_for(row))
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
        script = Path(check.__file__).resolve()
        cmd = [sys.executable, str(script), '--base', self.base, '--spec', 'docs/tasks/PR-005B.md',
               '--report', 'report.json']
        self.assertEqual(subprocess.run(cmd, capture_output=True).returncode, 0)
        self.write('docs/tasks/PR-005B.md', spec.replace('src/', 'sr/'))
        result = subprocess.run(cmd, capture_output=True)
        self.assertIn(b'outside Allowed paths', result.stderr)
        entries = '\n'.join(f'- `{name}`' for name in sorted(self.paths - {'src/old name.txt'}))
        self.write('docs/tasks/PR-005B.md', spec.replace('- `src/`', entries))
        result = subprocess.run(cmd, capture_output=True)
        self.assertIn(b'src/old name.txt', result.stderr)
        self.write('docs/tasks/PR-005B.md', spec.replace('- `src/`', '- `src/`\n- malformed'))
        result = subprocess.run(cmd, capture_output=True)
        self.assertIn(b'invalid or missing Allowed paths', result.stderr)
        self.write('docs/tasks/PR-005B.md', spec)
        Path('report.json').unlink()
        self.assertNotEqual(subprocess.run(cmd, capture_output=True).returncode, 0)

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
        script = str(Path(check.__file__).resolve())
        cmd = [sys.executable, script, '--base', self.base, '--spec', 'docs/tasks/PR-005B.md',
               '--report', 'report.json']
        for allowed in ('src/', 'src'):
            self.write('docs/tasks/PR-005B.md',
                       f'# PR-005B — CI\n\n## Allowed paths\n- `{allowed}`\n')
            result = subprocess.run(cmd, capture_output=True)
            self.assertIn(b'outside Allowed paths', result.stderr)
            self.assertIn(b'src-other/x' if allowed.endswith('/') else b'src/added.txt', result.stderr)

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


if __name__ == '__main__':
    unittest.main()
