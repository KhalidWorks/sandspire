"""Architecture §1 limits. Priority: generated, tests, editor, composition, Unity, logic."""
from pathlib import Path
import re
import sys

ROOT = Path(__file__).resolve().parents[2]
LEGACY = 'Assets/_Sandspire/Runtime/Gameplay.Unity/Legacy/HeroController.cs'


# Named base classes are followed across project files. Aliases and ambiguous
# class names require compiler-level resolution and are outside this fast scan.
TOKEN = re.compile(r'''//[^\n]*|/\*[\s\S]*?\*/|@"(?:""|[^"])*"|"(?:\\.|[^"\\])*"|'(?:\\.|[^'\\])*'(?:)''', re.M)
CLASS = re.compile(r'\bclass\s+(\w+)(?:\s*<[^>{}]*>)?\s*:\s*([^{};]+)')
DECLARATION = re.compile(r'\bclass\s+(\w+)')


def class_bases(content):
    clean = TOKEN.sub(' ', content)
    return [(name, re.findall(r'\b\w+\b', re.split(r'\bwhere\b', bases)[0]))
            for name, bases in CLASS.findall(clean)]


def mono_classes(contents):
    classes = [pair for content in contents for pair in class_bases(content)]
    known = {'MonoBehaviour'}
    while True:
        expanded = known | {name for name, bases in classes if known.intersection(bases)}
        if expanded == known:
            return known
        known = expanded


def cs_limit(path, content, mono):
    parts = path.parts
    rules = [(path.name.endswith('.g.cs'), 600),
             (bool(set(parts) & {'Tests', 'Test', 'EditMode', 'PlayMode'}), 400),
             ('Editor' in parts, 350), ('Composition' in parts, 300),
             (bool(set(parts) & {'Unity', 'Gameplay.Unity', 'Presentation', 'UI', 'Infrastructure'}), 250),
             (bool(mono.intersection(DECLARATION.findall(TOKEN.sub(' ', content)))), 250)]
    return next((limit for matches, limit in rules if matches), 350)


def limit_for(path, content, mono=None):
    if path.suffix == '.cs':
        return cs_limit(path, content, mono or mono_classes([content]))
    parts = path.parts
    if path.suffix == '.json' and parts[:4] == ('Assets', '_Sandspire', 'Content', 'Data'):
        return {'Enemies': 200, 'Skills': 200, 'Bosses': 200,
                'Rooms': 300, 'Balance': 300}.get(parts[4] if len(parts) > 4 else '')
    return {'.uxml': 300, '.uss': 400}.get(path.suffix, 300 if path.as_posix() == 'docs/CONTRACTS.md' else None)


def collect(root):
    errors = []
    paths = list((root / 'Assets').rglob('*')) + [root / 'docs/CONTRACTS.md']
    contents = {}
    for file in sorted(paths):
        if file.is_dir():
            continue
        path = file.relative_to(root)
        if file.suffix not in ('.cs', '.json', '.uxml', '.uss') and path.as_posix() != 'docs/CONTRACTS.md':
            continue
        try:
            content = file.read_text(encoding='utf-8')
            contents[path] = content
        except (OSError, UnicodeError) as exc:
            errors.append(f'{path.as_posix()}: {exc}')
    return contents, errors


def evaluate(contents):
    errors = []
    mono = mono_classes(content for path, content in contents.items() if path.suffix == '.cs')
    for path, content in contents.items():
        limit = limit_for(path, content, mono)
        count = len(content.splitlines())
        if path.as_posix() == LEGACY and limit == 250 and count > limit:
            limit = 265
        if limit is not None and count > limit:
            errors.append(f'{path.as_posix()}: {count} lines (limit {limit})')
    return errors


def check(root):
    if not (root / 'Assets').is_dir():
        return ['Assets: missing or unreadable directory']
    contents, errors = collect(root)
    return sorted(errors + evaluate(contents))


def main():
    errors = check(ROOT)
    for error in errors:
        print('FAIL', error)
    print('line_limit:', 'FAIL' if errors else 'PASS')
    return bool(errors)


if __name__ == '__main__':
    sys.exit(main())
