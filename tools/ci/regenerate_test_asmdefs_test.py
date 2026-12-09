import hashlib
import json
import shutil
import subprocess
import sys
from pathlib import Path
import tempfile
import unittest

import regenerate_test_asmdefs as renderer


def literal_asmdefs():
    core = (b'{\n    "name": "Sandspire.Tests.Core",\n    "references": [\n        "Sandspire.Foundation"\n'
            b'    ],\n    "includePlatforms": [\n        "Editor"\n    ],\n    "autoReferenced": false,\n'
            b'    "overrideReferences": true,\n    "precompiledReferences": [],\n'
            b'    "noEngineReferences": false\n}\n')
    editor = (b'{\n    "name": "Sandspire.Tests.Editor",\n    "references": [\n        "Sandspire.Editor",\n'
              b'        "Sandspire.Foundation"\n    ],\n    "includePlatforms": [\n        "Editor"\n    ],\n'
              b'    "autoReferenced": false,\n    "overrideReferences": true,\n'
              b'    "precompiledReferences": [],\n    "noEngineReferences": false\n}\n')
    play = (b'{\n    "name": "Sandspire.Tests.PlayMode",\n    "references": [\n        "Sandspire.Foundation",\n'
            b'        "Sandspire.Gameplay.Unity"\n    ],\n    "includePlatforms": [],\n'
            b'    "autoReferenced": false,\n    "overrideReferences": true,\n    "precompiledReferences": [],\n'
            b'    "noEngineReferences": false,\n    "defineConstraints": [\n'
            b'        "UNITY_INCLUDE_TESTS"\n    ]\n}\n')
    return core, editor, play


class RendererTest(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)
        self.root = Path(self.temp.name)
        self.internal = [(f'Sandspire.Tests.{name}', f'Sandspire.{target}', 'PR-006EAAA', 35, 'PR-006EAA')
                         for name, targets in renderer.BASE.items() for target in targets]
        self.external = [(f'Sandspire.Tests.{name}', field, target) for name in renderer.NAMES
                         for field, target in [('references', 'UnityEngine.TestRunner'),
                                               ('precompiledReferences', 'nunit.framework.dll'),
                                               ('references', 'Unity.PerformanceTesting')]]
        self.external += [(f'Sandspire.Tests.{name}', 'references', 'UnityEditor.TestRunner')
                          for name in ('Core', 'Editor')]
        self.write_policy()

    def write_policy(self):
        internal = ('namespace Sandspire.Editor.Generators { public static class TestAssemblyReferenceAllowlist { '
                    'public static readonly (string SourceAssembly, string TargetAssembly, string ConsumingRow, '
                    'int Quota, string BaselineRow)[] Entries = {' +
                    ''.join(f'("{a}", "{b}", "{c}", {d}, "{e}"),' for a, b, c, d, e in self.internal) + '}; } }')
        external = ('public static readonly (string Consumer, string Field, string Target)[] ExternalReferences = {' +
                    ''.join(f'("{a}", "{b}", "{c}"),' for a, b, c in self.external) + '};')
        for name, content in [(renderer.POLICY, internal), (renderer.EXTERNAL, external)]:
            path = self.root / name
            path.parent.mkdir(parents=True, exist_ok=True)
            path.write_text(content, encoding='utf-8')

    def render(self, available=()):
        return renderer.render_with_availability(self.root, set(available))

    def write_json(self, name, data):
        path = self.root / name
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_text(json.dumps(data), encoding='utf-8')
        return path

    def package_fixture(self):
        direct = {'utf': '1', 'built': 'requested'}
        entries = {'utf': {'version': '1', 'source': 'registry', 'depth': 0, 'dependencies': {'dep': 'old'}},
                   'built': {'version': 'actual', 'source': 'builtin', 'depth': 0, 'dependencies': {}},
                   'dep': {'version': 'new', 'source': 'registry', 'depth': 1, 'dependencies': {}}}
        self.write_json('Packages/manifest.json', {'dependencies': direct})
        self.write_json('Packages/packages-lock.json', {'dependencies': entries})
        return direct, entries

    def check_package_availability(self):
        direct, entries = self.package_fixture()
        self.assertEqual(renderer.package_availability(self.root), set())
        utf = 'com.unity.test-framework'
        nunit = 'com.unity.ext.nunit'
        performance = 'com.unity.test-framework.performance'
        direct[utf] = '1'
        entries[utf] = {'version': '1', 'source': 'registry', 'depth': 0,
                        'dependencies': {nunit: 'older', performance: '1'}}
        entries[nunit] = {'version': '2', 'source': 'registry', 'depth': 1, 'dependencies': {}}
        entries[performance] = {'version': '1', 'source': 'registry', 'depth': 1, 'dependencies': {}}
        self.write_json('Packages/manifest.json', {'dependencies': direct})
        self.write_json('Packages/packages-lock.json', {'dependencies': entries})
        self.assertEqual(renderer.package_availability(self.root),
                         {'UnityEngine.TestRunner', 'UnityEditor.TestRunner', 'nunit.framework.dll',
                          'Unity.PerformanceTesting'})
    def check_package_json(self):
        self.package_fixture()
        for name in ('Packages/manifest.json', 'Packages/packages-lock.json'):
            path = self.root / name
            original = path.read_text()
            for invalid in ('{', '{"a":1,"a":2}', '{"a":NaN}', '{"a":Infinity}',
                            '{"a":-Infinity}', '[' * 10000 + '0' + ']' * 10000):
                path.write_text(invalid)
                with self.assertRaisesRegex(ValueError, name):
                    renderer.package_availability(self.root)
                self.assert_cli_rejected(name)
            for value in ('{"k":1,"k":2}', 'NaN', 'Infinity', '-Infinity', '1e999', '-1e999'):
                path.write_text(original[:-1] + ', "unused": ' + value + '}')
                with self.assertRaisesRegex(ValueError, name):
                    renderer.package_availability(self.root)
                self.assert_cli_rejected(name)
            path.write_bytes(b'\xff')
            with self.assertRaisesRegex(ValueError, name):
                renderer.package_availability(self.root)
            self.assert_cli_rejected(name)
            path.write_text(original)
    def check_package_fields(self):
        _, entries = self.package_fixture()
        cases = [('utf', 'version', '2'), ('utf', 'depth', True), ('utf', 'source', 'unknown'),
                 ('utf', 'dependencies', {'dep': 1}), ('dep', 'depth', 2), ('dep', 'depth', -1)]
        for package, field, value in cases:
            original = entries[package][field]
            entries[package][field] = value
            self.write_json('Packages/packages-lock.json', {'dependencies': entries})
            with self.assertRaises(ValueError):
                renderer.package_availability(self.root)
            self.assert_cli_rejected('Packages/packages-lock.json')
            entries[package][field] = original
    def check_package_graph(self):
        for mutation in ('missing', 'orphan', 'shape', 'direct'):
            direct, entries = self.package_fixture()
            changes = {'missing': lambda: entries.pop('dep'),
                       'orphan': lambda: entries['utf'].update(dependencies={}),
                       'shape': lambda: entries.update(utf=[]),
                       'direct': lambda: direct.update(absent='1')}
            changes[mutation]()
            self.write_json('Packages/manifest.json', {'dependencies': direct})
            self.write_json('Packages/packages-lock.json', {'dependencies': entries})
            with self.assertRaises(ValueError):
                renderer.package_availability(self.root)
            self.assert_cli_rejected('Packages/packages-lock.json')
        direct, entries = self.package_fixture()
        direct['dep'] = 'new'
        entries['dep']['depth'] = 0
        self.write_json('Packages/manifest.json', {'dependencies': direct})
        self.write_json('Packages/packages-lock.json', {'dependencies': entries})
        self.assertEqual(self.run_cli().returncode, 0)
        shutil.rmtree('/tmp/test-results')
        Path('/tmp/test-results').mkdir()

    def test_rejects_inconsistent_package_inputs(self):
        self.detached_fixture()
        self.check_package_availability()
        self.check_package_json()
        self.check_package_fields()
        self.check_package_graph()

    def test_rejects_invalid_base_manifest(self):
        pinned, _ = self.detached_fixture()
        name = 'tools/ci/generated_baseline.json'
        paths = [f'Assets/_Sandspire/Tests/{kind}/Sandspire.Tests.{kind}.asmdef' for kind in renderer.NAMES]
        files = {path: token * 64 for path, token in zip(paths, 'abc')}
        path = self.write_json(name, {'note': 'ع', 'files': files})
        path.write_text(json.dumps({'note': 'ع', 'files': files}, ensure_ascii=False), encoding='utf-8')
        spans = renderer.baseline_spans(self.root)
        raw = path.read_bytes()
        self.assertEqual(set(spans), set(paths))
        for key, (start, end) in spans.items():
            self.assertEqual(raw[start:end], b'"' + files[key].encode() + b'"')
        valid = path.read_text()
        invalids = ['{', '{"files":{},"files":{}}', '{"files":NaN}',
                    '[' * 10000 + '0' + ']' * 10000, valid.replace('"files"', '"fil\\u0065s"'),
                    valid.replace(paths[0], paths[0].replace('Assets', 'Ass\\u0065ts'))]
        invalids.extend(valid[:-1] + ', "unused": ' + value + '}' for value in
                        ('{"k":1,"k":2}', 'NaN', 'Infinity', '-Infinity', '1e999', '-1e999'))
        for value in (None, {}, 'z' * 64, 'a' * 63):
            altered = dict(files)
            altered[paths[0]] = value
            invalids.append(json.dumps({'files': altered}))
        invalids.append(json.dumps({'files': {paths[0]: 'a' * 64}}))
        for invalid in invalids:
            path.write_text(invalid)
            with self.assertRaisesRegex(ValueError, name):
                renderer.baseline_spans(self.root)
            pinned.write_bytes(path.read_bytes())
            self.assert_cli_rejected(str(pinned))
        path.write_bytes(b'\xff')
        with self.assertRaisesRegex(ValueError, name):
            renderer.baseline_spans(self.root)
        pinned.write_bytes(path.read_bytes())
        self.assert_cli_rejected(str(pinned))

    def test_rejects_invalid_policy(self):
        self.detached_fixture()
        for name in (renderer.POLICY, renderer.EXTERNAL):
            path = self.root / name
            original = path.read_text()
            for content in ('', original + original, original.replace('"Sandspire.', 'value + "Sandspire.', 1)):
                path.write_text(content)
                with self.assertRaises(ValueError):
                    self.render()
                self.assert_cli_rejected(name)
            path.unlink()
            with self.assertRaises(ValueError):
                self.render()
            self.assert_cli_rejected(name)
            path.write_bytes(b'\xff')
            with self.assertRaises(ValueError):
                self.render()
            self.assert_cli_rejected(name)
            self.write_policy()
        self.internal.append(self.internal[0])
        self.write_policy()
        with self.assertRaises(ValueError):
            self.render()
        self.internal.pop()
        self.external.append(self.external[0])
        self.write_policy()
        with self.assertRaises(ValueError):
            self.render()

    def test_internal_edges_require_authorization_and_quota(self):
        self.assertEqual(len(self.internal), 5)
        extra = ('Sandspire.Tests.Core', 'Sandspire.Combat', 'PR-123', 7, 'PR-122')
        self.internal.append(extra)
        self.write_policy()
        self.assertIn(b'Sandspire.Combat', next(iter(self.render().values())))
        self.internal.pop()
        for index, value in [(0, 'Sandspire.Tests.Editor'), (1, 'Sandspire.Combat'),
                             (2, 'PR-123'), (3, 34), (4, 'PR-123')]:
            original = self.internal[0]
            altered = list(original)
            altered[index] = value
            self.internal[0] = tuple(altered)
            self.write_policy()
            with self.assertRaises(ValueError):
                self.render()
            self.internal[0] = original

    def test_utf_references_are_consumer_and_field_specific(self):
        self.detached_fixture()
        available = {'UnityEngine.TestRunner', 'UnityEditor.TestRunner', 'nunit.framework.dll',
                     'Unity.PerformanceTesting'}
        output = {json.loads(data)['name']: json.loads(data) for data in self.render(available).values()}
        for name in renderer.NAMES:
            data = output[f'Sandspire.Tests.{name}']
            self.assertIn('UnityEngine.TestRunner', data['references'])
            self.assertEqual('UnityEditor.TestRunner' in data['references'], name != 'PlayMode')
            self.assertEqual(data['precompiledReferences'], ['nunit.framework.dll'])
            self.assertIn('Unity.PerformanceTesting', data['references'])
        self.external.remove(('Sandspire.Tests.Core', 'references', 'UnityEngine.TestRunner'))
        self.external.append(('Sandspire.Tests.Core', 'precompiledReferences', 'UnityEngine.TestRunner'))
        self.write_policy()
        with self.assertRaises(ValueError):
            self.render(available)
        self.assert_cli_rejected(renderer.EXTERNAL)
        self.external.pop()
        self.write_policy()
        self.assertNotIn(b'Unity.PerformanceTesting', next(iter(self.render().values())))

    def detached_fixture(self):
        self.package_fixture()
        paths = [f'Assets/_Sandspire/Tests/{kind}/Sandspire.Tests.{kind}.asmdef' for kind in renderer.NAMES]
        baseline = Path('/tmp/pinned-generated-baseline.json')
        results = Path('/tmp/test-results')
        self.assertFalse(baseline.exists())
        self.assertFalse(results.exists())
        self.addCleanup(lambda: baseline.unlink(missing_ok=True))
        self.addCleanup(lambda: shutil.rmtree(results, ignore_errors=True))
        baseline.write_text(json.dumps({'note': 'ع', 'files': {path: 'a' * 64 for path in paths}},
                                       ensure_ascii=False), encoding='utf-8')
        results.mkdir()
        return baseline, results

    def run_cli(self, args=None):
        script = Path(renderer.__file__).resolve()
        command = [sys.executable, '-I', '-B', str(script)]
        command += args if args is not None else ['/tmp/test-results', '--base-manifest',
                                                   '/tmp/pinned-generated-baseline.json']
        return subprocess.run(command, cwd=self.root, capture_output=True)

    def assert_cli_rejected(self, name):
        result = self.run_cli()
        self.assertNotEqual(result.returncode, 0)
        self.assertIn(name.encode(), result.stderr)
        self.assertNotIn(b'Traceback', result.stderr)
        self.assertEqual(self.inventory(Path('/tmp/test-results')), {})

    def inventory(self, results):
        return {str(path.relative_to(results)): path.read_bytes() for path in results.rglob('*') if path.is_file()}

    def test_replaces_only_pinned_manifest_digests(self):
        baseline, results = self.detached_fixture()
        before = (b'{ "note" : "\xd8\xb9", "decoy": "' + b'd' * 64 + b'",\n "files" : {\n'
                  b' "Assets/_Sandspire/Tests/Core/Sandspire.Tests.Core.asmdef" : "' + b'a' * 64 + b'",\n'
                  b' "\xd8\xb3\xd8\xb7\xd8\xb1": "' + b'f' * 64 + b'",\n'
                  b' "Assets/_Sandspire/Tests/Editor/Sandspire.Tests.Editor.asmdef" : "' + b'b' * 64 + b'",\n'
                  b' "Assets/_Sandspire/Tests/PlayMode/Sandspire.Tests.PlayMode.asmdef" : "' + b'c' * 64 +
                  b'" }, "text": "\xd8\xb3", "near": "' + b'e' * 63 + b'z" } \n')
        baseline.write_bytes(before)
        core, editor, play = literal_asmdefs()
        digests = [hashlib.sha256(data).hexdigest().encode() for data in (core, editor, play)]
        expected = (b'{ "note" : "\xd8\xb9", "decoy": "' + b'd' * 64 + b'",\n "files" : {\n'
                    b' "Assets/_Sandspire/Tests/Core/Sandspire.Tests.Core.asmdef" : "' + digests[0] + b'",\n'
                    b' "\xd8\xb3\xd8\xb7\xd8\xb1": "' + b'f' * 64 + b'",\n'
                  b' "Assets/_Sandspire/Tests/Editor/Sandspire.Tests.Editor.asmdef" : "' + digests[1] + b'",\n'
                    b' "Assets/_Sandspire/Tests/PlayMode/Sandspire.Tests.PlayMode.asmdef" : "' + digests[2] +
                    b'" }, "text": "\xd8\xb3", "near": "' + b'e' * 63 + b'z" } \n')
        result = self.run_cli()
        self.assertEqual(result.returncode, 0, result.stderr)
        actual = self.inventory(results)['tools/ci/generated_baseline.json']
        self.assertEqual(actual, expected)
        for old, new in zip((b'a' * 64, b'b' * 64, b'c' * 64), digests):
            start = before.index(b'"' + old + b'"')
            self.assertEqual(actual[start:start + 66], b'"' + new + b'"')
            actual = actual[:start] + before[start:start + 66] + actual[start + 66:]
        self.assertEqual(actual, before)
        rendered = dict(zip(self.render(), (core, editor, play)))
        crlf = {path: data.replace(b'\n', b'\r\n') for path, data in rendered.items()}
        for data in crlf.values():
            self.assertNotEqual(hashlib.sha256(data).digest(), hashlib.sha256(data.replace(b'\r\n', b'\n')).digest())
        self.assertEqual(renderer.manifest_bytes(self.root, str(baseline), crlf), expected)
        self.assertEqual(baseline.read_bytes(), before)

    def test_repeated_render_has_exact_scratch_inventory(self):
        _, results = self.detached_fixture()
        first = self.run_cli()
        self.assertEqual(first.returncode, 0, first.stderr)
        output = self.inventory(results)
        self.assertEqual(set(output), set(self.render()) | {'tools/ci/generated_baseline.json'})
        second = self.run_cli()
        self.assertNotEqual(second.returncode, 0)
        self.assertEqual(self.inventory(results), output)
        shutil.rmtree(results)
        results.mkdir()
        self.assertEqual(self.run_cli().returncode, 0)
        self.assertEqual(self.inventory(results), output)
        for args in ([], ['/tmp/other', '--base-manifest', '/tmp/pinned-generated-baseline.json'],
                     ['/tmp/test-results'], ['/tmp/test-results', '--base-manifest', '/tmp/other']):
            self.assertNotEqual(self.run_cli(args).returncode, 0)
        shutil.rmtree(results)
        self.assertNotEqual(self.run_cli().returncode, 0)
        self.assertFalse(results.exists())

    def test_ignores_jointly_tampered_candidate_outputs_and_baseline(self):
        _, results = self.detached_fixture()
        self.assertEqual(self.run_cli().returncode, 0)
        output = self.inventory(results)
        for name in output:
            path = self.root / name
            path.parent.mkdir(parents=True, exist_ok=True)
            path.write_bytes(b'tampered')
        shutil.rmtree(results)
        results.mkdir()
        self.assertEqual(self.run_cli().returncode, 0)
        self.assertEqual(self.inventory(results), output)

    def test_renders_exact_bytes(self):
        expected = {
            'Core': ('"Sandspire.Foundation"', '"Editor"', ''),
            'Editor': ('"Sandspire.Editor",\n        "Sandspire.Foundation"', '"Editor"', ''),
            'PlayMode': ('"Sandspire.Foundation",\n        "Sandspire.Gameplay.Unity"', '',
                         ',\n    "defineConstraints": [\n        "UNITY_INCLUDE_TESTS"\n    ]')}
        output = self.render()
        self.assertEqual(output, self.render())
        self.assertEqual(len(output), 3)
        for name, (refs, platform, constraints) in expected.items():
            platforms = f'\n        {platform}\n    ' if platform else ''
            literal = (f'{{\n    "name": "Sandspire.Tests.{name}",\n    "references": [\n        {refs}\n    ],\n'
                       f'    "includePlatforms": [{platforms}],\n    "autoReferenced": false,\n'
                       '    "overrideReferences": true,\n    "precompiledReferences": [],\n'
                       f'    "noEngineReferences": false{constraints}\n}}\n').encode()
            self.assertEqual(output[f'Assets/_Sandspire/Tests/{name}/Sandspire.Tests.{name}.asmdef'], literal)


if __name__ == '__main__':
    unittest.main()
