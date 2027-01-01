"""Generate or verify the offline content manifest from the authored JSON sources."""
import argparse
import json
import os
from pathlib import Path
import sys
import tempfile

from check_content_schemas import CONTENT, SCHEMAS, schema_at
from check_generated import digest
from read_plan import reject_constant, unique_object
from referencing.exceptions import Unresolvable

ROOT = Path(__file__).resolve().parents[2]
DATA = CONTENT / 'Data'
MOVEMENT = DATA / 'Balance/movement.json'
MANIFEST = Path('Assets/_Sandspire/Generated/content-manifest.json')
SCHEMA_VERSION = 1
CONTENT_VERSION = 1
GENERATOR_VERSION = 1
SAVE_SCHEMA_VERSION = 2


def contained(root, relative):
    path = root / relative
    try:
        path.resolve().relative_to(root)
    except (ValueError, RuntimeError) as exc:
        raise ValueError(f'{relative.as_posix()}: path escapes checkout or contains a symlink loop') from exc
    except OSError as exc:
        raise ValueError(f'{relative.as_posix()}: {exc.strerror}') from exc
    return path


def validator_at(root, name):
    contained(root, CONTENT / 'Schemas' / f'{name}.schema.json')
    validator, error = schema_at(root, name)
    if error:
        raise ValueError(error.replace(str(root) + os.sep, ''))
    return validator


def validate(relative, document, validator):
    try:
        error = next(validator.iter_errors(document), None)
    except Exception as exc:
        if isinstance(exc, Unresolvable) or isinstance(exc.__cause__, Unresolvable):
            raise ValueError(f'{relative.as_posix()}: {exc}') from exc
        raise
    if error:
        raise ValueError(f'{relative.as_posix()}: {error.json_path}: {error.message}')


def read_bytes(root, relative):
    try:
        return contained(root, relative).read_bytes()
    except OSError as exc:
        raise ValueError(f'{relative.as_posix()}: {exc.strerror}') from exc


def sources(root):
    paths = set()
    for directory in SCHEMAS:
        routed = DATA / directory
        try:
            paths.update(path.relative_to(root) for path in contained(root, routed).rglob('*.json'))
        except OSError as exc:
            raise ValueError(f'{routed.as_posix()}: {exc.strerror}') from exc
    if MOVEMENT not in paths:
        raise ValueError(f'{MOVEMENT.as_posix()}: required Balance source is missing')
    return sorted(paths, key=Path.as_posix)


def read_source(root, relative, validator):
    raw = read_bytes(root, relative)
    try:
        document = json.loads(raw.decode('utf-8'), object_pairs_hook=unique_object, parse_constant=reject_constant)
    except ValueError as exc:
        raise ValueError(f'{relative.as_posix()}: {exc}') from exc
    validate(relative, document, validator)
    return raw, document


def manifest_bytes(root):
    files, validators = {}, {}
    balance_version = None
    for relative in sources(root):
        route = relative.relative_to(DATA).parts[0]
        if route not in validators:
            validators[route] = validator_at(root, SCHEMAS[route])
        raw, document = read_source(root, relative, validators[route])
        files[relative.as_posix()] = digest(raw.replace(b'\r\n', b'\n').replace(b'\r', b'\n'))
        if relative == MOVEMENT:
            balance_version = document['balance_version']
            if type(balance_version) is not int:
                raise ValueError(f'{MOVEMENT.as_posix()}: balance_version must be an integer')
    document = {
        'schema_version': SCHEMA_VERSION,
        'content_version': CONTENT_VERSION,
        'balance_version': balance_version,
        'generator_version': GENERATOR_VERSION,
        'save_schema_version': SAVE_SCHEMA_VERSION,
        'files': files,
    }
    validate(MANIFEST, document, validator_at(root, 'content-manifest'))
    return (json.dumps(document, indent=2, ensure_ascii=False) + '\n').encode('utf-8')


def publish(root, expected):
    path = contained(root, MANIFEST)
    temporary = None
    try:
        with tempfile.NamedTemporaryFile(dir=path.parent, delete=False) as stream:
            temporary = Path(stream.name)
            stream.write(expected)
        os.replace(temporary, path)
    except OSError as exc:
        raise ValueError(f'{MANIFEST.as_posix()}: {exc.strerror}') from exc
    finally:
        if temporary is not None:
            temporary.unlink(missing_ok=True)


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__)
    mode = parser.add_mutually_exclusive_group(required=True)
    mode.add_argument('--write', action='store_true')
    mode.add_argument('--check', action='store_true')
    parser.add_argument('--root', type=Path, default=ROOT)
    args = parser.parse_args(argv)
    try:
        root = args.root.resolve()
        expected = manifest_bytes(root)
        if args.write:
            publish(root, expected)
        elif read_bytes(root, MANIFEST).replace(b'\r\n', b'\n') != expected:
            raise ValueError(f'{MANIFEST.as_posix()}: stale manifest, run content_manifest.py --write')
    except ValueError as exc:
        print(f'content manifest: FAIL: {exc}', file=sys.stderr)
        return 1
    print(f'content manifest: {"WROTE" if args.write else "PASS"} {MANIFEST.as_posix()}')
    return 0


if __name__ == '__main__':
    raise SystemExit(main())
