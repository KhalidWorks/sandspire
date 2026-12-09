import json
from pathlib import Path
import tempfile
import unittest

import regenerate_test_asmdefs as renderer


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
            for number in ('1e999', '-1e999'):
                path.write_text(original[:-1] + ', "unused": ' + number + '}')
                with self.assertRaisesRegex(ValueError, name):
                    renderer.package_availability(self.root)
            path.write_bytes(b'\xff')
            with self.assertRaisesRegex(ValueError, name):
                renderer.package_availability(self.root)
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

    def test_rejects_inconsistent_package_inputs(self):
        self.check_package_availability()
        self.check_package_json()
        self.check_package_fields()
        self.check_package_graph()

    def test_rejects_invalid_base_manifest(self):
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
        invalids.extend(valid[:-1] + ', "unused": ' + number + '}' for number in ('1e999', '-1e999'))
        for value in (None, {}, 'z' * 64, 'a' * 63):
            altered = dict(files)
            altered[paths[0]] = value
            invalids.append(json.dumps({'files': altered}))
        invalids.append(json.dumps({'files': {paths[0]: 'a' * 64}}))
        for invalid in invalids:
            path.write_text(invalid)
            with self.assertRaisesRegex(ValueError, name):
                renderer.baseline_spans(self.root)
        path.write_bytes(b'\xff')
        with self.assertRaisesRegex(ValueError, name):
            renderer.baseline_spans(self.root)

    def test_rejects_invalid_policy(self):
        for name in (renderer.POLICY, renderer.EXTERNAL):
            path = self.root / name
            original = path.read_text()
            for content in ('', original + original, original.replace('"Sandspire.', 'value + "Sandspire.', 1)):
                path.write_text(content)
                with self.assertRaises(ValueError):
                    self.render()
            path.unlink()
            with self.assertRaises(ValueError):
                self.render()
            path.write_bytes(b'\xff')
            with self.assertRaises(ValueError):
                self.render()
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
        core = json.loads(next(iter(self.render(available).values())))
        self.assertNotIn('UnityEngine.TestRunner', core['references'])
        self.assertNotIn('UnityEngine.TestRunner', core['precompiledReferences'])
        self.assertNotIn(b'Unity.PerformanceTesting', next(iter(self.render().values())))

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
