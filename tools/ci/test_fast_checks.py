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
import read_plan as plan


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

    def test_catalog_baseline_rejects_source_and_meta_drift(self):
        source = 'Assets/_Sandspire/Generated/RuntimeContentCatalog.g.cs'
        contents = {source: '// fixture catalog\n', source + '.meta': 'fileFormatVersion: 2\nguid: ' + 'a' * 32 + '\n'}
        paths = {name: self.write(name, content) for name, content in contents.items()}
        fingerprints = {name: generated.digest(path.read_bytes()) for name, path in paths.items()}
        self.write(generated.BASELINE, json.dumps({'files': fingerprints}))
        self.assertEqual(generated.check_baseline(self.root), [])

        for name, path in paths.items():
            with self.subTest(path=name, drift='modified'):
                self.write(name, 'modified\n')
                self.assertEqual(generated.check_baseline(self.root), [f'{name}: generated content differs'])
            with self.subTest(path=name, drift='missing'):
                path.unlink()
                errors = generated.check_baseline(self.root)
                self.assertEqual(len(errors), 1)
                self.assertTrue(errors[0].startswith(f'{name}: '))
            self.write(name, contents[name])
            with self.subTest(path=name, drift='unregistered'):
                registered = {key: value for key, value in fingerprints.items() if key != name}
                self.write(generated.BASELINE, json.dumps({'files': registered}))
                self.assertEqual(generated.check_baseline(self.root), [f'{name}: unregistered generated output'])
            self.write(generated.BASELINE, json.dumps({'files': fingerprints}))

    def test_aggregate_fails_when_check_fails(self):
        script = Path(lines.__file__).with_name('run_all.py')
        tree = ast.parse(script.read_text(encoding='utf-8'))
        checks = next(node.value for node in tree.body if isinstance(node, ast.Assign)
                      and any(isinstance(target, ast.Name) and target.id == 'checks' for target in node.targets))
        analyzer_steps = 3  # Analyzer runner, restore, and run.
        call_count = len(ast.literal_eval(checks)) + analyzer_steps
        results = [0] * call_count
        results[0] = 8
        with (mock.patch('toolchain_locks.prepare_python'),
              mock.patch('subprocess.call', side_effect=[0] + results) as calls):
            with mock.patch.object(sys, 'argv', [str(script)]), contextlib.redirect_stdout(io.StringIO()):
                with self.assertRaises(SystemExit) as result:
                    import runpy
                    runpy.run_path(str(script), run_name='__main__')
        self.assertEqual(result.exception.code, results[0])
        self.assertEqual(calls.call_count, call_count)
        self.assertEqual(calls.call_args_list[-2].args[0][:2], ['dotnet', 'restore'])
        self.assertEqual(calls.call_args_list[-1].args[0][:2], ['dotnet', 'run'])

    def test_legacy_plan_lookup(self):
        self.write(plan.MARKDOWN, (
            '| PR-002 | Foundation | المجلدات و21 asmdef بمولد حتمي + اختبار DAG + Composition Root فارغ + README |\n'
            '| PR-005B | CI | فحص محلي لتقرير التسليم والمراجعة المستقلة وSHA الرأس ونتيجة P0/P1، '
            'ونطاق فرق Git وطرفَي إعادة التسمية، وتطبيع مسارات Windows، واحتساب السقف والأدلة والأصول الثنائية وفق §3؛ '
            'توثيق صيغة التقرير وإدراج test_pr_checks.py في run_all.py؛ بعد PR-005 |\n'
        ))
        for ident, module, cap in [('PR-002', 'Foundation', 600), ('PR-005B', 'CI', 800)]:
            with self.subTest(ident=ident):
                self.assertEqual(plan.task_limit(self.root, ident, module), cap)
                with self.assertRaisesRegex(ValueError, 'module'):
                    plan.task_limit(self.root, ident, 'Foundation + CI')
        with self.assertRaisesRegex(ValueError, 'module'):
            plan.task_limit(self.root, 'PR-005', 'CI')


class ControllerPlanChecks(unittest.TestCase):
    @staticmethod
    def write_fixture(path, raw):
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_bytes(raw)

    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.root = Path(temp.name)
        self.markdown = self.root / plan.MARKDOWN
        self.write_fixture(self.markdown, 'خطة\r\n'.encode('utf-8'))
        self.json_path = self.root / plan.JSON_PLAN
        self.data = {
            'schema_version': 6,
            'markdown_sha256': plan.digest('خطة\n'.encode('utf-8')),
            'rows': [
                {'id': 'PR-002', 'module': 'Foundation', 'cap': 711},
                {'id': 'PR-005B', 'module': 'CI', 'cap': 812},
                {'id': 'PR-901', 'module': 'CI', 'cap': 50},
                {'id': 'PR-901AA', 'module': 'CI + Tools', 'cap': 75},
            ],
        }

    def write_plan(self):
        self.write_fixture(self.json_path, json.dumps(self.data).encode('utf-8'))

    def test_crlf_and_exact_lookup(self):
        self.write_plan()
        self.assertFalse(generated.check_plan(self.root))
        for row in self.data['rows']:
            with self.subTest(ident=row['id']):
                self.assertEqual(plan.task_limit(self.root, row['id'], row['module']), row['cap'])
        for ident, module in [('PR-901AA', 'CI'), ('PR-901B', 'CI'), ('PR-005', 'CI')]:
            with self.subTest(ident=ident), self.assertRaisesRegex(ValueError, 'ID and module'):
                plan.task_limit(self.root, ident, module)

    def test_generated_command_checks_foundation_in_json_mode(self):
        self.write_plan()
        name = 'Assets/_Sandspire/Generated/Catalog.g.cs'
        output = self.root / name
        output.parent.mkdir(parents=True)
        output.write_bytes(b'generated\n')
        baseline = self.root / generated.BASELINE
        baseline.parent.mkdir(parents=True)
        baseline.write_text(json.dumps({'files': {name: plan.digest(b'generated\n')}}), encoding='utf-8')

        with mock.patch.object(generated, 'ROOT', self.root):
            with contextlib.redirect_stdout(io.StringIO()) as report:
                self.assertFalse(generated.main())
            self.assertEqual(report.getvalue(), 'generated: PASS\n')
            output.write_bytes(b'changed\n')
            with contextlib.redirect_stdout(io.StringIO()) as report:
                self.assertTrue(generated.main())
            self.assertIn(f'{name}: generated content differs', report.getvalue())

    def test_invalid_controller_plan_schema(self):
        invalid = [('schema_version', version) for version in (1, True, 6.0, '6')]
        for field, value in invalid + [('rows', []), ('markdown_sha256', 'bad')]:
            with self.subTest(field=field), mock.patch.dict(self.data, {field: value}):
                self.write_plan()
                self.assertIn(plan.JSON_PLAN, generated.check_plan(self.root)[0])
        for field, value in [('id', 'PR-9010AA'), ('module', ''), ('cap', True), ('cap', 0)]:
            with self.subTest(field=field), mock.patch.dict(self.data['rows'][0], {field: value}):
                self.write_plan()
                self.assertIn(plan.JSON_PLAN, generated.check_plan(self.root)[0])
        self.data['rows'].append(self.data['rows'][0].copy())
        self.write_plan()
        self.assertIn('duplicate plan row ID', generated.check_plan(self.root)[0])

    def test_missing_required_data(self):
        for field in ('schema_version', 'rows', 'markdown_sha256'):
            with self.subTest(field=field):
                value = self.data.pop(field)
                self.write_plan()
                self.assertIn(field, generated.check_plan(self.root)[0])
                self.data[field] = value
        del self.data['rows'][0]['cap']
        self.write_plan()
        self.assertIn('delivery cap', generated.check_plan(self.root)[0])

    def test_strict_json(self):
        for raw, message in [(b'{"rows": [], "rows": []}', 'duplicate JSON key'),
                             (b'{"row": {"id": 1, "id": 2}}', 'duplicate JSON key'),
                             (b'{"version": NaN}', 'invalid JSON constant'),
                             (b'\xff', 'utf-8')]:
            with self.subTest(raw=raw):
                self.write_fixture(self.json_path, raw)
                self.assertIn(message, generated.check_plan(self.root)[0])

    def test_markdown_missing_invalid_or_changed(self):
        self.write_plan()
        self.markdown.unlink()
        self.assertIn(plan.MARKDOWN, generated.check_plan(self.root)[0])
        self.write_fixture(self.markdown, b'\xff')
        self.assertIn(f'{plan.MARKDOWN}:', generated.check_plan(self.root)[0])
        self.assertIn('utf-8', generated.check_plan(self.root)[0])
        self.write_fixture(self.markdown, b'changed')
        self.assertIn('Markdown digest differs', generated.check_plan(self.root)[0])


if __name__ == '__main__':
    unittest.main()
