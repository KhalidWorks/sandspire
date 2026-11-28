import ast
import contextlib
import io
import json
from pathlib import Path
import subprocess
import sys
import tempfile
import unittest
from unittest import mock

import check_generated as generated
import check_line_limit as lines
import check_readmes as readmes


class FastChecks(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)
        self.root = Path(self.temp.name)
        (self.root / 'Assets').mkdir()
        self.write('docs/CONTRACTS.md', 'contract\n')

    def write(self, name, text):
        path = self.root / name
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_text(text, encoding='utf-8')
        return path

    def test_limits_and_precedence(self):
        cases = {
            'Assets/A.cs': (350, ''),
            'Assets/A.g.cs': (600, ''),
            'Assets/Tests/Editor/A.cs': (400, ''),
            'Assets/Editor/Composition/A.cs': (350, ''),
            'Assets/Composition/A.cs': (300, 'class A : MonoBehaviour {}\n'),
            **{f'Assets/{folder}/A.cs': (250, '') for folder in
               ('Unity', 'Gameplay.Unity', 'Presentation', 'UI', 'Infrastructure')},
            'Assets/AUnity.cs': (250, 'class A : MonoBehaviour {}\n'),
            'Assets/_Sandspire/Content/Data/Enemies/E.json': (200, ''),
            'Assets/_Sandspire/Content/Data/Skills/S.json': (200, ''),
            'Assets/_Sandspire/Content/Data/Bosses/B.json': (200, ''),
            'Assets/_Sandspire/Content/Data/Rooms/R.json': (300, ''),
            'Assets/_Sandspire/Content/Data/Balance/B.json': (300, ''),
            'Assets/UI/a.uxml': (300, ''),
            'Assets/UI/a.uss': (400, ''),
            'docs/CONTRACTS.md': (300, ''),
        }
        for name, (limit, prefix) in cases.items():
            with self.subTest(name=name):
                path = self.write(name, prefix + 'x\n' * (limit - bool(prefix)))
                self.assertFalse(lines.check(self.root))
                path.write_text(path.read_text() + 'x', encoding='utf-8')
                self.assertTrue(any(name in e and str(limit + 1) in e for e in lines.check(self.root)))
                path.unlink()
                if name == 'docs/CONTRACTS.md':
                    self.write(name, 'contract\n')

    def test_mono_inheritance_and_comments(self):
        self.write('Assets/Base.cs', 'class Base : UnityEngine.MonoBehaviour {}')
        self.write('Assets/Child.cs', 'class Child : Base {}\n' + 'x\n' * 250)
        self.write('Assets/Logic.cs', '// no MonoBehaviour\n' + 'x\n' * 300)
        self.write('Assets/String.cs', 'string s = "class Fake : MonoBehaviour";\n' + 'x\n' * 300)
        errors = lines.check(self.root)
        self.assertEqual(len(errors), 1)
        self.assertIn('Assets/Child.cs: 251 lines (limit 250)', errors[0])

    def test_partial_and_inherited_name_containing_where(self):
        self.write('Assets/Base.cs', 'class ElsewhereBehaviour : MonoBehaviour {}')
        self.write('Assets/Part1.cs', 'partial class Hero : ElsewhereBehaviour {}')
        self.write('Assets/Part2.cs', 'partial class Hero {}\n' + 'x\n' * 250)
        self.assertIn('Assets/Part2.cs: 251 lines (limit 250)', lines.check(self.root))

    def test_plan_matches_drift_and_generator_failure(self):
        render = "from pathlib import Path\nPath('docs/PR_PLAN.md').write_text('خطة ≥', encoding='utf-8')\n"
        self.write('tools/plan/render.py', render)
        plan = self.write('docs/PR_PLAN.md', 'خطة ≥')
        self.assertFalse(generated.check_plan(self.root))
        plan.write_text('changed', encoding='utf-8')
        self.assertIn('generated content differs', generated.check_plan(self.root)[0])
        self.write('tools/plan/render.py', 'raise RuntimeError("broken")')
        self.assertIn('generator failed', generated.check_plan(self.root)[0])

    def test_legacy_exception_cannot_grow(self):
        path = self.write(lines.LEGACY, 'class A : MonoBehaviour {}\n' + 'x\n' * 264)
        self.assertFalse(lines.check(self.root))
        path.write_text(path.read_text() + 'x', encoding='utf-8')
        self.assertTrue(any('266 lines (limit 265)' in e for e in lines.check(self.root)))

    def test_json_and_contract_scope(self):
        self.write('Assets/other/Enemies/E.json', 'x\n' * 301)
        self.write('Assets/_Sandspire/Content/Schemas/E.json', 'x\n' * 301)
        self.write('docs/OTHER.md', 'x\n' * 301)
        self.assertFalse(lines.check(self.root))

    def test_missing_required_roots(self):
        (self.root / 'Assets').rmdir()
        self.assertIn('Assets', lines.check(self.root)[0])
        self.assertIn('Features', readmes.check(self.root)[0])

    def test_missing_and_empty_root_readme(self):
        (self.root / 'Assets/_Sandspire/Runtime/Features').mkdir(parents=True)
        self.assertIn('README.md', readmes.check(self.root)[0])
        self.write('README.md', '')
        self.assertIn('empty README', readmes.check(self.root)[0])

    def test_readmes(self):
        self.write('README.md', 'root')
        feature = 'Assets/_Sandspire/Runtime/Features/Combat/README.md'
        path = self.write(feature, 'feature')
        self.assertFalse(readmes.check(self.root))
        path.write_text('  \n', encoding='utf-8')
        self.assertIn(feature, readmes.check(self.root)[0])
        path.write_text('\ufeff  \n', encoding='utf-8')
        self.assertIn(feature, readmes.check(self.root)[0])
        path.unlink()
        self.assertIn(feature, readmes.check(self.root)[0])

    def test_generated_drift_deletion_and_new_file(self):
        name = 'Assets/_Sandspire/Runtime/Foundation/AssemblyInfo.cs'
        path = self.write(name, 'generated\n')
        self.write(generated.BASELINE, json.dumps({'files': {name: generated.digest(path.read_bytes())}}))
        self.assertFalse(generated.check_baseline(self.root))
        path.write_bytes(b'generated\r\n')
        self.assertFalse(generated.check_baseline(self.root))
        path.write_text('changed', encoding='utf-8')
        self.assertIn(name, generated.check_baseline(self.root)[0])
        path.unlink()
        self.assertIn(name, generated.check_baseline(self.root)[0])
        self.write(name, 'generated\n')
        new = 'Assets/_Sandspire/Runtime/Foundation/New.asmdef'
        self.write(new, '{}')
        self.assertIn(new, generated.check_baseline(self.root)[0])
        (self.root / new).unlink()
        new = 'Assets/_Sandspire/Generated/Catalog.g.cs'
        self.write(new, 'generated')
        self.assertIn(new, generated.check_baseline(self.root)[0])

    def test_aggregate_fails_when_check_fails(self):
        script = Path(lines.__file__).with_name('run_all.py')
        tree = ast.parse(script.read_text(encoding='utf-8'))
        checks = next(node.value for node in tree.body if isinstance(node, ast.Assign)
                      and any(isinstance(target, ast.Name) and target.id == 'checks' for target in node.targets))
        call_count = len(ast.literal_eval(checks)) + 3  # Analyzer runner, restore, and run.
        results = [0] * call_count
        self.assertIn('test_pr_checks.py', ast.literal_eval(checks))
        results[ast.literal_eval(checks).index('test_pr_checks.py')] = 1
        with mock.patch('subprocess.call', side_effect=results) as calls:
            with mock.patch.object(sys, 'argv', [str(script)]), contextlib.redirect_stdout(io.StringIO()):
                with self.assertRaises(SystemExit) as result:
                    import runpy
                    runpy.run_path(str(script), run_name='__main__')
        self.assertNotEqual(result.exception.code, 0)
        self.assertEqual(calls.call_count, call_count)
        self.assertEqual(calls.call_args_list[-2].args[0][:2], ['dotnet', 'restore'])
        self.assertEqual(calls.call_args_list[-1].args[0][:2], ['dotnet', 'run'])


if __name__ == '__main__':
    unittest.main()
