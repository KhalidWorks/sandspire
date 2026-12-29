import json
from pathlib import Path
import subprocess
import sys
import tempfile
import unittest

SCRIPT = Path(__file__).with_name('check_content_index.py').resolve()
DATA = Path('Assets/_Sandspire/Content/Data')


class ContentIndexTests(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)
        self.root = Path(self.temp.name)

    def write(self, name, value):
        path = self.root / DATA / name
        path.parent.mkdir(parents=True, exist_ok=True)
        with path.open('w', encoding='utf-8') as stream:
            json.dump(value, stream)
        return path

    def run_index(self):
        return subprocess.run([sys.executable, str(SCRIPT), str(self.root)], capture_output=True, text=True)

    def test_legacy_id_coverage(self):
        valid = ['T01', 'T10', 'E01', 'E28', 'M01', 'M10', 'B01', 'B10',
                 'L01', 'L08', 'F01', 'F08', 'I01', 'I08', 'D01', 'D08', 'S01', 'S08',
                 'SYN01', 'SYN12', 'W01', 'W06', 'ARM00', 'ARM03', 'C01', 'C06',
                 'A01', 'A36', 'T01-01', 'T10-12']
        for i, ident in enumerate(valid):
            self.write(f'Nested/{i}.json', {'id': ident})
        self.write('Nested/empty.json', {})
        path = self.write('Nested/bom.json', {'id': 'E02'})
        path.write_bytes(b'\xef\xbb\xbf' + path.read_bytes())
        self.assertEqual(self.run_index().returncode, 0)
        for i, ident in enumerate(['T00', 'T11', 'E29', 'M11', 'B00', 'L09', 'F00', 'I09',
                                   'D09', 'S09', 'SYN13', 'W07', 'ARM04', 'C07', 'A37',
                                   'T01-13', 'e01', 'E01\n']):
            self.write(f'Invalid/{i}.json', {'id': ident})
        result = self.run_index()
        self.assertEqual(result.returncode, 1)
        self.assertEqual(result.stdout.count('bad id'), 18)
        self.assertIn('Invalid/0.json', result.stdout)

    def test_duplicate_ids_report_both_sources(self):
        self.write('Enemies/a.json', {'id': 'E01'})
        self.write('Other/b.json', {'id': 'E01'})
        result = self.run_index()
        self.assertEqual(result.returncode, 1)
        self.assertIn('duplicate id E01', result.stdout)
        self.assertIn('Enemies/a.json', result.stdout)
        self.assertIn('Other/b.json', result.stdout)

    def fixture(self):
        docs = {
            'Enemies/a.json': {'id': 'E01', 'first_tower_id': 'T01', 'behavior_modules': [
                {'parameters': {'enemy_id': 'E02'}}]},
            'Enemies/z.json': {'id': 'E02'},
            'Skills/a.json': {'id': 'L01', 'first_tower_id': 'T01'},
            'Rooms/a.json': {'id': 'T01-01', 'tower_id': 'T01', 'enemy_pool': ['E01'],
                             'enemy_layouts': [['E02']]},
            'Bosses/a.json': {'id': 'M01', 'tower_id': 'T01'},
            'Bosses/b.json': {'id': 'B01', 'tower_id': 'T01'},
            'Economy/a.json': {'tower_id': 'T01'},
            'Towers/z.json': {'id': 'T01', 'rooms': ['T01-01'], 'mini_boss_id': 'M01',
                              'final_boss_id': 'B01', 'branches': [
                                  {'safe_room_id': 'T01-01', 'risky_room_id': 'T01-01'}]},
        }
        for name, document in docs.items():
            self.write(name, document)
        return docs

    def test_declared_references_resolve(self):
        self.fixture()
        result = self.run_index()
        self.assertEqual(result.returncode, 0, result.stdout)
        self.assertIn('PASS (7 ids)', result.stdout)

    def test_invalid_references_report_location(self):
        docs = self.fixture()
        cases = [
            ('Enemies/a.json', '/first_tower_id', 'T02'),
            ('Skills/a.json', '/first_tower_id', 'T02'),
            ('Rooms/a.json', '/tower_id', 'T02'),
            ('Bosses/a.json', '/tower_id', 'T02'),
            ('Economy/a.json', '/tower_id', 'T02'),
            ('Enemies/a.json', '/behavior_modules/0/parameters/enemy_id', 'E03'),
            ('Rooms/a.json', '/enemy_pool/0', 'E03'),
            ('Rooms/a.json', '/enemy_layouts/0/0', 'E03'),
            ('Towers/z.json', '/rooms/0', 'T01-02'),
            ('Towers/z.json', '/mini_boss_id', 'M02'),
            ('Towers/z.json', '/final_boss_id', 'B02'),
            ('Towers/z.json', '/branches/0/safe_room_id', 'T01-02'),
            ('Towers/z.json', '/branches/0/risky_room_id', 'T01-02'),
            ('Towers/z.json', '/mini_boss_id', 'B01'),
        ]
        for name, location, ident in cases:
            with self.subTest(name=name, location=location, ident=ident):
                document = json.loads(json.dumps(docs[name]))
                parts = location.strip('/').split('/')
                value = document
                for part in parts[:-1]:
                    value = value[int(part) if part.isdigit() else part]
                value[int(parts[-1]) if parts[-1].isdigit() else parts[-1]] = ident
                self.write(name, document)
                result = self.run_index()
                self.assertEqual(result.returncode, 1)
                for text in (name, location, ident):
                    self.assertIn(text, result.stdout)
                self.write(name, docs[name])

    def test_index_cli_results(self):
        result = self.run_index()
        self.assertEqual((result.returncode, result.stdout.strip()), (0, 'content index: PASS (0 ids)'))
        self.write('Other/a.json', {'id': 'E01'})
        self.assertIn('PASS (1 ids)', self.run_index().stdout)
        (self.root / DATA / 'Other/a.json').write_text('{', encoding='utf-8')
        self.write('Other/b.json', {'id': 'invalid'})
        first, second = self.run_index(), self.run_index()
        self.assertEqual(first.returncode, 1)
        self.assertEqual(first.stdout, second.stdout)
        self.assertIn('Other/a.json', first.stdout)
        self.assertIn('FAIL (0 ids)', first.stdout)


if __name__ == '__main__':
    unittest.main()
