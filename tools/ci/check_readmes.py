"""Require nonempty repository and feature documentation."""
from pathlib import Path
import sys

ROOT = Path(__file__).resolve().parents[2]


def check(root):
    features = root / 'Assets/_Sandspire/Runtime/Features'
    try:
        paths = [root / 'README.md'] + [p / 'README.md' for p in features.iterdir() if p.is_dir()]
    except OSError as exc:
        return [f'{features.relative_to(root).as_posix()}: {exc}']
    errors = []
    for path in sorted(paths):
        try:
            if not path.read_text(encoding='utf-8-sig').strip():
                errors.append(f'{path.relative_to(root).as_posix()}: empty README')
        except (OSError, UnicodeError) as exc:
            errors.append(f'{path.relative_to(root).as_posix()}: {exc}')
    return errors


def main():
    errors = check(ROOT)
    for error in errors:
        print('FAIL', error)
    print('readmes:', 'FAIL' if errors else 'PASS')
    return bool(errors)


if __name__ == '__main__':
    sys.exit(main())
