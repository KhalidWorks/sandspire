import json, unittest
from pathlib import Path
from tempfile import TemporaryDirectory
import content_manifest as manifest
from check_content_schemas import DIALECT
from check_generated import BASELINE, check_baseline, digest
VERSIONS = dict(schema_version=1, content_version=1, balance_version=7, generator_version=1, save_schema_version=2)
BALANCE = b'{"balance_version": 7, "movement": 1,\n "walk": 2, "feel": 3}\n'
class ContentManifestTests(unittest.TestCase):
    def setUp(self):
        self.root = Path(self.enterContext(TemporaryDirectory()))
        self.source, self.output = (self.root / p for p in (manifest.MOVEMENT, manifest.MANIFEST))
        schemas = self.root / manifest.CONTENT / 'Schemas'
        for directory in (schemas, self.source.parent, self.output.parent, (self.root / BASELINE).parent):
            directory.mkdir(parents=True)
        contract = manifest.CONTENT / 'Schemas/content-manifest.schema.json'
        (self.root / contract).write_bytes((manifest.ROOT / contract).read_bytes())
        schema = {'$schema': DIALECT, 'required': list(json.loads(BALANCE)), 'type': 'object',
                  'properties': {'balance_version': {'type': 'integer', 'const': 7}}}
        (schemas / 'balance.schema.json').write_text(json.dumps(schema), encoding='utf-8')
        self.source.write_bytes(BALANCE)
    def cli(self, flag, status=0):
        self.assertEqual(manifest.main([flag, '--root', str(self.root)]), status)
    def test_manifest_schema_requires_five_versions(self):
        validator = manifest.validator_at(self.root, 'content-manifest')
        valid = dict(zip(VERSIONS, range(1, 6)), files={'a/b.json': 'a' * 64})
        self.assertTrue(validator.is_valid(valid))
        for key in valid:
            self.assertFalse(validator.is_valid({k: v for k, v in valid.items() if k != key}))
        for value in (False, 0, -1, '1', 1.5):
            self.assertFalse(validator.is_valid(dict(valid, schema_version=value)))
        self.assertFalse(validator.is_valid(dict(valid, extra=1)))
        for path in ('', '/x', 'C:/x', 'a\\b', 'a//b', './x', 'a/../b', 'a/'):
            self.assertFalse(validator.is_valid(dict(valid, files={path: 'a' * 64})))
        self.assertFalse(any(validator.is_valid(dict(valid, files={'a': v})) for v in ('A' * 64, 'f' * 63)))
    def test_manifest_emits_stable_source_fingerprints(self):
        earlier = self.source.with_name('extra.json')
        earlier.write_bytes(BALANCE.rstrip(b'\n').replace(b'\n', b'\r\n') + b'\r')
        self.cli('--write')
        first = self.output.read_bytes()
        self.cli('--write')
        self.assertEqual(first, self.output.read_bytes())
        files = {p.relative_to(self.root).as_posix(): digest(BALANCE) for p in (earlier, self.source)}
        self.assertEqual(first, (json.dumps(dict(VERSIONS, files=files), indent=2) + '\n').encode())
    def test_check_detects_source_drift(self):
        extra = self.source.with_name('extra.json')
        self.cli('--write')
        for token in (b'"movement": 1', b'"walk": 2', b'"feel": 3'):
            self.source.write_bytes(BALANCE.replace(token, token[:-1] + b'9'))
            self.cli('--check', 1)
        self.source.write_bytes(BALANCE)
        extra.write_bytes(BALANCE)
        self.cli('--check', 1)
        self.cli('--write')
        renamed = extra.rename(extra.with_name('renamed.json'))
        self.cli('--check', 1)
        renamed.rename(extra).unlink()
        self.cli('--check', 1)
    def test_check_rejects_missing_or_changed_manifest(self):
        self.cli('--check', 1)
        self.assertFalse(self.output.exists())
        self.output.write_bytes(b'{}')
        self.cli('--check', 1)
        self.assertEqual(self.output.read_bytes(), b'{}')
        self.cli('--write')
        lf = self.output.read_bytes()
        self.assertNotIn(b'\r', lf)
        crlf = lf.replace(b'\n', b'\r\n')
        self.output.write_bytes(crlf)
        self.cli('--check')
        self.assertEqual(self.output.read_bytes(), crlf)
        changed = crlf.replace(b'"schema_version": 1', b'"schema_version": 2')
        self.output.write_bytes(changed)
        self.cli('--check', 1)
        self.assertEqual(self.output.read_bytes(), changed)
    def test_write_rejects_invalid_source(self):
        self.output.write_bytes(b'existing manifest')
        self.source.unlink()
        self.cli('--write', 1)
        for raw in (b'{', b'{}', BALANCE.replace(b': 7', b': 8')):
            self.source.write_bytes(raw)
            self.cli('--write', 1)
        self.assertEqual(self.output.read_bytes(), b'existing manifest')
    def test_baseline_detects_manifest_and_movement_drift(self):
        meta = self.output.with_suffix('.json.meta')
        self.cli('--write')
        meta.write_bytes(b'fixture companion')
        originals = {p: p.read_bytes() for p in (self.output, meta)}
        files = {path.relative_to(self.root).as_posix(): digest(raw) for path, raw in originals.items()}
        (self.root / BASELINE).write_text(json.dumps({'files': files}), encoding='utf-8')
        for path, original in originals.items():
            path.write_bytes(b'drift')
            self.assertEqual(check_baseline(self.root), [f'{path.relative_to(self.root)}: generated content differs'])
            path.write_bytes(original)
        self.source.write_bytes(BALANCE.replace(b'"movement": 1', b'"movement": 9'))
        self.cli('--check', 1)
if __name__ == '__main__':
    unittest.main()
