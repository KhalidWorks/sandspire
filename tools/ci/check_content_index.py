"""Index content definitions and validate their declared references."""
import argparse
import json
from pathlib import Path
import re

from check_content_ids import PATTERNS
from dependency_gate import unique_object

DATA = Path('Assets/_Sandspire/Content/Data')
KINDS = {
    'tower': ('Towers', re.compile(r'T(?:0[1-9]|10)')),
    'room': ('Rooms', re.compile(r'T(?:0[1-9]|10)-(?:0[1-9]|1[0-2])')),
    'enemy': ('Enemies', re.compile(r'E(?:0[1-9]|1[0-9]|2[0-8])')),
    'mini': ('Bosses', re.compile(r'M(?:0[1-9]|10)')),
    'boss': ('Bosses', re.compile(r'B(?:0[1-9]|10)')),
}


def load_documents(root):
    documents, errors = [], []
    for path in sorted((root / DATA).rglob('*.json')):
        name = path.relative_to(root).as_posix()
        try:
            with path.open(encoding='utf-8-sig') as stream:
                document = json.load(stream, object_pairs_hook=unique_object,
                                     parse_constant=lambda value: invalid_constant(value))
            if not isinstance(document, dict):
                raise ValueError('expected JSON object')
            documents.append((path.relative_to(root / DATA), name, document))
        except (OSError, UnicodeError, ValueError) as exc:
            errors.append(f'{name}: {exc}')
    return documents, errors


def invalid_constant(value):
    raise ValueError(f'invalid JSON constant {value}')


def index_definitions(documents, errors):
    index = {}
    for path, name, document in documents:
        if 'id' not in document:
            continue
        ident = document['id']
        if not isinstance(ident, str) or not PATTERNS.fullmatch(ident):
            errors.append(f'{name}: bad id {ident!r}')
            continue
        if ident in index:
            errors.append(f'{name}: duplicate id {ident} (also {index[ident][1]})')
        else:
            index[ident] = (path, name)
    return index


def field(document, key, location, kind):
    if isinstance(document, dict) and key in document:
        yield (f'{location}/{key}', document[key], kind)


def array(document, key):
    value = document.get(key, []) if isinstance(document, dict) else []
    return enumerate(value) if isinstance(value, list) else ()


def room_references(document):
    yield from field(document, 'tower_id', '', 'tower')
    for i, value in array(document, 'enemy_pool'):
        yield (f'/enemy_pool/{i}', value, 'enemy')
    for i, layout in array(document, 'enemy_layouts'):
        if isinstance(layout, list):
            for j, value in enumerate(layout):
                yield (f'/enemy_layouts/{i}/{j}', value, 'enemy')


def tower_references(document):
    yield from field(document, 'mini_boss_id', '', 'mini')
    yield from field(document, 'final_boss_id', '', 'boss')
    for i, value in array(document, 'rooms'):
        yield (f'/rooms/{i}', value, 'room')
    for i, branch in array(document, 'branches'):
        for key in ('safe_room_id', 'risky_room_id'):
            yield from field(branch, key, f'/branches/{i}', 'room')


def references(directory, document):
    if directory in ('Enemies', 'Skills'):
        yield from field(document, 'first_tower_id', '', 'tower')
    if directory in ('Bosses', 'Economy'):
        yield from field(document, 'tower_id', '', 'tower')
    if directory == 'Rooms':
        yield from room_references(document)
    if directory == 'Towers':
        yield from tower_references(document)
    if directory == 'Enemies':
        for i, module in array(document, 'behavior_modules'):
            if isinstance(module, dict):
                yield from field(module.get('parameters'), 'enemy_id', f'/behavior_modules/{i}/parameters', 'enemy')


def check_references(documents, index, errors):
    for path, name, document in documents:
        for location, ident, kind in references(path.parts[0], document):
            directory, pattern = KINDS[kind]
            target = index.get(ident) if isinstance(ident, str) else None
            if not target or target[0].parts[0] != directory or not pattern.fullmatch(ident):
                errors.append(f'{name}: {location}: unresolved {kind} reference {ident!r}')


def check(root):
    documents, errors = load_documents(root)
    index = index_definitions(documents, errors)
    check_references(documents, index, errors)
    for error in sorted(errors):
        print(f'FAIL {error}')
    print(f'content index: {"FAIL" if errors else "PASS"} ({len(index)} ids)')
    return int(bool(errors))


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('root', nargs='?', type=Path, default=Path(__file__).resolve().parents[2])
    return check(parser.parse_args().root.resolve())


if __name__ == '__main__':
    raise SystemExit(main())
