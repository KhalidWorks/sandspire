"""Validate content schemas and their routed documents without network access."""
import argparse
import json
from importlib.metadata import version
import sys
from pathlib import Path

if version("jsonschema") != "4.26.0":
    sys.exit("content schemas: expected jsonschema 4.26.0 from the Python lock")

from jsonschema import Draft202012Validator
from jsonschema.exceptions import SchemaError
from referencing.exceptions import Unresolvable
from dependency_gate import unique_object

CONTENT = Path('Assets/_Sandspire/Content')
SCHEMAS = {'Balance': 'balance', 'Enemies': 'enemy', 'Skills': 'skill', 'Rooms': 'room',
           'Towers': 'tower', 'Bosses': 'boss', 'Economy': 'economy'}
DIALECT = 'https://json-schema.org/draft/2020-12/schema'


def load(path):
    with path.open(encoding='utf-8') as stream:
        return json.load(stream, object_pairs_hook=unique_object,
                         parse_constant=lambda value: (_ for _ in ()).throw(ValueError(f'invalid constant {value}')))


def reference_policy(value, root=True):
    if isinstance(value, list):
        for item in value:
            reference_policy(item, False)
    if isinstance(value, dict):
        for key, item in value.items():
            if key in ('$ref', '$dynamicRef') and (not isinstance(item, str) or not item.startswith('#')):
                raise ValueError(f'nonlocal reference: {item!r}')
            if key == '$id' and not root:
                raise ValueError(f'nonlocal schema identifier: {item!r}')
            reference_policy(item, False)


def schema_at(root, name):
    path = CONTENT / 'Schemas' / f'{name}.schema.json'
    try:
        schema = load(root / path)
        if not isinstance(schema, dict) or schema.get('$schema') != DIALECT:
            raise ValueError('expected Draft 2020-12 dialect')
        reference_policy(schema)
        Draft202012Validator.check_schema(schema)
        return Draft202012Validator(schema), None
    except (OSError, UnicodeError, ValueError, SchemaError) as exc:
        return None, f'{path}: {exc}'


def document_errors(root, path, validator):
    relative = path.relative_to(root).as_posix()
    try:
        document = load(path)
        errors = list(validator.iter_errors(document))
        return sorted(f'{relative}: /{ "/".join(str(p) for p in error.absolute_path) }: '
                      f'{error.validator}: {error.message}' for error in errors)
    except (OSError, UnicodeError, ValueError, Unresolvable) as exc:
        return [f'{relative}: {exc}']
    except Exception as exc:
        # jsonschema wraps referencing failures in its own exception type.
        if isinstance(exc.__cause__, Unresolvable):
            return [f'{relative}: {exc}']
        raise


def check(root):
    validators, errors = {}, []
    for directory, name in SCHEMAS.items():
        validator, error = schema_at(root, name)
        if error:
            errors.append(error)
        else:
            validators[directory] = validator
    data = root / CONTENT / 'Data'
    documents = sorted(data.rglob('*.json'))
    for path in documents:
        parts = path.relative_to(data).parts
        if len(parts) < 2 or parts[0] not in SCHEMAS:
            errors.append(f'{path.relative_to(root).as_posix()}: unmapped data directory')
        elif parts[0] in validators:
            errors.extend(document_errors(root, path, validators[parts[0]]))
    for error in sorted(errors):
        print(error)
    print(f'content schemas: {"FAIL" if errors else "PASS"} '
          f'({len(validators)} schemas, {len(documents)} documents)')
    return int(bool(errors))


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('root', nargs='?', type=Path, default=Path(__file__).resolve().parents[2])
    return check(parser.parse_args().root.resolve())


if __name__ == '__main__':
    raise SystemExit(main())
