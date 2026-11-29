"""Read delivery rows from the controller plan or the legacy generated Markdown."""
import hashlib
import json
import re


MARKDOWN = 'docs/PR_PLAN.md'
JSON_PLAN = 'docs/plan/plan.json'
ROW_ID = r'PR-[0-9]{3}[A-Z]*'
LEGACY_ROW_ID = r'PR-[0-9]+[A-Z]?'


def digest(data):
    return hashlib.sha256(data.replace(b'\r\n', b'\n')).hexdigest()


def unique_object(pairs):
    result = {}
    for key, value in pairs:
        if key in result:
            raise ValueError(f'duplicate JSON key: {key}')
        result[key] = value
    return result


def reject_constant(value):
    raise ValueError(f'invalid JSON constant: {value}')


def read_json(path):
    return json.loads(path.read_text(encoding='utf-8'), object_pairs_hook=unique_object,
                      parse_constant=reject_constant)


def validate_row(row):
    if not isinstance(row, dict):
        raise ValueError('plan row must be an object')
    ident = row.get('id')
    module = row.get('module')
    cap = row.get('cap')
    if not isinstance(ident, str) or not re.fullmatch(ROW_ID, ident):
        raise ValueError('invalid plan row ID')
    if not isinstance(module, str) or not module or module.strip() != module:
        raise ValueError(f'{ident}: invalid module')
    if type(cap) is not int or cap <= 0:
        raise ValueError(f'{ident}: invalid delivery cap')


def read_markdown_bytes(root):
    try:
        markdown = (root / MARKDOWN).read_bytes()
        markdown.decode('utf-8')
    except (OSError, UnicodeError) as exc:
        raise ValueError(f'{MARKDOWN}: {exc}') from exc
    return markdown


def read_controller_plan(root):
    data = read_json(root / JSON_PLAN)
    if not isinstance(data, dict):
        raise ValueError('plan must be an object')
    version = data.get('schema_version')
    if type(version) is not int or version != 6:
        raise ValueError('unsupported plan schema_version')
    rows = data.get('rows')
    if not isinstance(rows, list) or not rows:
        raise ValueError('plan rows must be a nonempty array')
    expected = data.get('markdown_sha256')
    if not isinstance(expected, str) or not re.fullmatch(r'[0-9a-f]{64}', expected):
        raise ValueError('invalid markdown_sha256')
    if digest(read_markdown_bytes(root)) != expected:
        raise ValueError(f'{MARKDOWN}: Markdown digest differs')
    indexed = {}
    for row in rows:
        validate_row(row)
        ident = row['id']
        if ident in indexed:
            raise ValueError(f'duplicate plan row ID: {ident}')
        indexed[ident] = row
    return indexed


def has_controller_plan(root):
    try:
        (root / JSON_PLAN).lstat()
    except FileNotFoundError:
        return False
    return True


def legacy_task_limit(root, task, module):
    from plan import P, cap_for

    markdown = (root / MARKDOWN).read_text(encoding='utf-8')
    rows = re.findall(rf'^\| ({LEGACY_ROW_ID}) \| ([^|]+) \| ([^|]+) \|', markdown, re.M)
    matches = [(name.strip(), title.strip()) for ident, name, title in rows if ident == task]
    if len(matches) != 1 or matches[0][0] != module:
        raise ValueError('task module must match PR Plan')
    candidates = [row for row in P if (row['module'], row['title']) == matches[0]]
    if len(candidates) != 1:
        raise ValueError('task row must uniquely match plan generator')
    return cap_for(candidates[0])


def task_limit(root, task, module, *, allow_phase=False):
    if not has_controller_plan(root):
        return legacy_task_limit(root, task, module)
    row = read_controller_plan(root).get(task)
    if row is not None:
        exact = row['module']
        if module == exact or (allow_phase and re.fullmatch(rf'{re.escape(exact)}\s+\([^()]+\)', module)):
            return row['cap']
    raise ValueError('task ID and module must match PR Plan')
