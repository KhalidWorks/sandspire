"""Architecture §1 limits. Priority: generated, tests, editor, composition, Unity, logic."""
from pathlib import Path
import re
import sys

ROOT = Path(__file__).resolve().parents[2]
LEGACY = 'Assets/Scripts/HeroController.cs'


def limit_for(path, content):
    parts = path.parts
    name = path.name
    if name.endswith('.cs'):
        if name.endswith('.g.cs'):
            return 600
        if any(p in ('Tests', 'Test', 'EditMode', 'PlayMode') for p in parts):
            return 400
        if 'Editor' in parts:
            return 350
        if 'Composition' in parts:
            return 300
        if any(p in ('Unity', 'Gameplay.Unity', 'Presentation', 'UI', 'Infrastructure') for p in parts):
            return 250
        if re.search(r'\b(?:MonoBehaviour|UnityEngine\.MonoBehaviour)\b', content):
            return 250
        return 350
    if name.endswith('.json') and parts[:3] == ('Assets', '_Sandspire', 'Content'):
        if len(parts) >= 5 and parts[3] == 'Data':
            return {'Enemies': 200, 'Skills': 200, 'Bosses': 200,
                    'Rooms': 300, 'Balance': 300}.get(parts[4])
    if name.endswith('.uxml'):
        return 300
    if name.endswith('.uss'):
        return 400
    if path.as_posix() == 'docs/CONTRACTS.md':
        return 300
    return None


def check(root):
    errors = []
    if not (root / 'Assets').is_dir():
        return ['Assets: missing or unreadable directory']
    paths = list((root / 'Assets').rglob('*')) + [root / 'docs/CONTRACTS.md']
    for file in sorted(paths):
        if file.is_dir():
            continue
        path = file.relative_to(root)
        if file.suffix not in ('.cs', '.json', '.uxml', '.uss') and path.as_posix() != 'docs/CONTRACTS.md':
            continue
        try:
            content = file.read_text(encoding='utf-8')
            limit = limit_for(path, content)
            count = len(content.splitlines())
            if path.as_posix() == LEGACY and limit == 250 and count > limit:
                limit = 265
            if limit is not None and count > limit:
                errors.append(f'{path}: {count} lines (limit {limit})')
        except (OSError, UnicodeError) as exc:
            errors.append(f'{path}: {exc}')
    return errors


def main():
    errors = check(ROOT)
    for error in errors:
        print('FAIL', error)
    print('line_limit:', 'FAIL' if errors else 'PASS')
    return bool(errors)


if __name__ == '__main__':
    sys.exit(main())
