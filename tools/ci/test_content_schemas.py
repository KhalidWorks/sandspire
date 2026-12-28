import contextlib
import io
import json
from pathlib import Path
import tempfile
import unittest

import check_content_schemas as checker


class SchemaTests(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)
        self.root = Path(self.temp.name)
        self.schemas = self.root / checker.CONTENT / 'Schemas'
        self.schemas.mkdir(parents=True)
        self.data = self.root / checker.CONTENT / 'Data'
        self.schema = {'$schema': checker.DIALECT, 'type': 'object', 'required': ['id'],
                       'properties': {'id': {'type': 'string', 'pattern': '^E[0-9]+$'},
                                      'count': {'type': 'integer', 'minimum': 1}},
                       'additionalProperties': False}
        for directory, name in checker.SCHEMAS.items():
            schema = self.schema | {"properties": self.schema["properties"] | {"kind": {"const": directory}}}
            self.write(self.schemas / f'{name}.schema.json', schema)

    def write(self, path, value):
        path.parent.mkdir(parents=True, exist_ok=True)
        with path.open('w', encoding='utf-8') as stream:
            json.dump(value, stream)

    def run_check(self):
        with contextlib.redirect_stdout(io.StringIO()) as output:
            result = checker.check(self.root)
        return result, output.getvalue()

    def test_schema_inventory(self):
        self.assertEqual(self.run_check()[0], 0)
        path = self.schemas / 'enemy.schema.json'
        for value in [None, {'$schema': 'wrong'}, {'$schema': checker.DIALECT, 'type': 4},
                      {'$schema': checker.DIALECT, '$ref': 'https://example.invalid/a'}]:
            self.write(path, value)
            result, output = self.run_check()
            self.assertEqual(result, 1)
            self.assertIn('enemy.schema.json', output)
        path.write_text('{', encoding='utf-8')
        self.assertEqual(self.run_check()[0], 1)
        path.unlink()
        self.assertEqual(self.run_check()[0], 1)

    def test_document_routing(self):
        for directory in checker.SCHEMAS:
            self.write(self.data / directory / 'valid.json', {'id': 'E01'})
        self.assertEqual(self.run_check()[0], 0)
        path = self.data / 'Enemies' / 'wrong.json'
        self.write(path, {'id': 'E01', 'kind': 'Skills'})
        self.assertIn('Enemies/wrong.json', self.run_check()[1])
        path.unlink()
        path = self.data / 'Other' / 'bad.json'
        self.write(path, {})
        self.assertIn('Other/bad.json', self.run_check()[1])
        path.unlink()
        path = self.data / 'Enemies' / 'bad.json'
        path.write_text('{', encoding='utf-8')
        self.assertIn('Enemies/bad.json', self.run_check()[1])

    def test_rejects_invalid_documents(self):
        cases = [({}, 'required'), ({'id': 'E01', 'extra': 1}, 'additionalProperties'),
                 ({'id': 2}, 'type'), ({'id': 'E01', 'count': 0}, 'minimum'),
                 ({'id': 'T01'}, 'pattern')]
        for directory in checker.SCHEMAS:
            path = self.data / directory / 'bad.json'
            for document, keyword in cases:
                self.write(path, document)
                result, output = self.run_check()
                self.assertEqual(result, 1)
                self.assertIn(f'{directory}/bad.json: /', output)
                self.assertIn(keyword, output)
            path.unlink()


if __name__ == '__main__':
    unittest.main()
