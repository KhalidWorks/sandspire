import copy
import json
import os
from pathlib import Path
import subprocess
import tempfile
import unittest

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
        check.validate_report(report, 'PR-005B', self.head, self.paths, self.actual)

    def test_valid_and_size(self):
        self.validate(self.report)
        self.assertEqual(self.actual, 3)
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
        for result in ('FAIL', 'NOT RUN'):
            report = copy.deepcopy(self.report)
            report['checks'][0]['result'] = result
            with self.assertRaises(ValueError):
                self.validate(report)
        report = copy.deepcopy(self.report)
        report['checks'][0]['required'] = False
        with self.assertRaisesRegex(ValueError, 'required check'):
            self.validate(report)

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
        script = Path(self.cwd) / 'tools/ci/check_pr.py'
        cmd = ['python', str(script), '--base', self.base, '--spec', 'docs/tasks/PR-005B.md',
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

    def test_spec_category_is_derived_and_fails_closed(self):
        spec = Path('task.md')
        spec.write_text('# PR-002 — Foundation\n\n## Allowed paths\n- `src/`\n', encoding='utf-8')
        self.assertEqual(check.spec_data(spec)[2], 'foundation')
        spec.write_text('# PR-002 — Unknown\n\n## Allowed paths\n- `src/`\n', encoding='utf-8')
        with self.assertRaisesRegex(ValueError, 'category'):
            check.spec_data(spec)

    def test_limit_boundary(self):
        check.check_limit(800, 'tools')
        with self.assertRaisesRegex(ValueError, 'exceeds'):
            check.check_limit(801, 'tools')


if __name__ == '__main__':
    unittest.main()
