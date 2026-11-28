"""Validate a local delivery report against a task and committed Git diff."""
import argparse
import json
import re
import subprocess
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / 'plan'))
from plan import P, cap_for

GENERATED = ('/Generated/', '/generated/')
PLAN = Path(__file__).resolve().parents[2] / 'docs/PR_PLAN.md'



def git(*args):
    result = subprocess.run(['git', *args], stdout=subprocess.PIPE, stderr=subprocess.PIPE)
    if result.returncode:
        raise ValueError('Git ' + ' '.join(args) + ': ' + result.stderr.decode('utf-8', 'replace').strip())
    return result.stdout


def path(value, directory=False):
    if not isinstance(value, str) or not value:
        raise ValueError('path must be a nonempty string')
    value = value.replace('\\', '/')
    parts = value.rstrip('/').split('/')
    if (value.startswith('/') or re.match(r'^[A-Za-z]:', value) or
            any(part in ('', '.', '..') for part in parts) or re.search(r'[*?\[\]]', value)):
        raise ValueError('invalid repository path: ' + value)
    if value.endswith('/') and not directory:
        raise ValueError('expected a file path: ' + value)
    return value


def spec_data(spec):
    text = spec.read_text(encoding='utf-8')
    match = re.search(r'^#\s+(PR-\d+[A-Z]?)\b', text, re.M)
    section = re.search(r'^## Allowed paths\s*\n(.*?)(?=^## |\Z)', text, re.M | re.S)
    if not match or not section:
        raise ValueError('task spec needs an ID and Allowed paths section')
    entries = re.findall(r'^\s*-\s+`([^`]+)`\s*$', section.group(1), re.M)
    lines = [line for line in section.group(1).splitlines() if line.strip()]
    if not entries or len(entries) != len(lines):
        raise ValueError('task spec has invalid or missing Allowed paths')
    heading = re.match(r'^#\s+PR-\d+[A-Z]?\s+—\s+([\w.]+)', text)
    if not heading:
        raise ValueError('task heading must specify a plan module')
    limit = task_limit(match.group(1), heading.group(1))
    return match.group(1), [path(item, True) for item in entries], limit


def task_limit(task, module):
    rows = re.findall(r'^\| (PR-\d+[A-Z]?) \| ([^|]+) \| ([^|]+) \|',
                      PLAN.read_text(encoding='utf-8'), re.M)
    matches = [(name.strip(), title.strip()) for ident, name, title in rows if ident == task]
    if len(matches) != 1 or matches[0][0] != module:
        raise ValueError('task module must match PR Plan')
    candidates = [row for row in P if (row['module'], row['title']) == matches[0]]
    if len(candidates) != 1:
        raise ValueError('task row must uniquely match plan generator')
    return cap_for(candidates[0])



def diff(base):
    head = git('rev-parse', '--verify', 'HEAD^{commit}').decode().strip()
    resolved = git('rev-parse', '--verify', '--end-of-options', base + '^{commit}').decode().strip()
    ancestor = git('merge-base', resolved, head).decode().strip()
    raw = git('diff', '--name-status', '-z', '-M', ancestor, head).split(b'\0')
    paths = set()
    i = 0
    while i < len(raw) - 1:
        status = raw[i].decode('ascii')
        count = 2 if status.startswith(('R', 'C')) else 1
        for item in raw[i + 1:i + 1 + count]:
            paths.add(item.decode('utf-8', 'surrogateescape'))
        i += count + 1
    return head, resolved, ancestor, paths


def lfs_blob(revision, name):
    result = subprocess.run(['git', 'show', revision + ':' + name], stdout=subprocess.PIPE,
                            stderr=subprocess.DEVNULL)
    return result.returncode == 0 and bool(re.fullmatch(
        rb'version https://git-lfs.github.com/spec/v1\noid sha256:[0-9a-f]{64}\nsize [0-9]+\n',
        result.stdout))


def generated_paths():
    baseline = PLAN.parent.parent / 'tools/ci/generated_baseline.json'
    return set(json.loads(baseline.read_text(encoding='utf-8'))['files']) | {'docs/PR_PLAN.md'}


def size(ancestor, head):
    fields = git('diff', '--numstat', '-z', '-M', ancestor, head).split(b'\0')
    total = 0
    generated_files = generated_paths()
    i = 0
    while i < len(fields) - 1:
        added, deleted, name = fields[i].split(b'\t', 2)
        i += 1
        if not name:
            old, name = fields[i:i + 2]
            i += 2
        else:
            old = name
        old = old.decode('utf-8', 'surrogateescape')
        name = name.decode('utf-8', 'surrogateescape')
        generated = name in generated_files or name.endswith('.g.cs') or any(
            token in '/' + name for token in GENERATED)
        if added == b'-' or generated:
            continue
        total += 0 if lfs_blob(head, name) else int(added)
        total += 0 if lfs_blob(ancestor, old) else int(deleted)
    return total


def required(obj, key, kind):
    value = obj.get(key) if isinstance(obj, dict) else None
    if (not isinstance(value, kind) or isinstance(value, bool) or not value or
            isinstance(value, str) and not value.strip()):
        raise ValueError('missing or invalid ' + key)
    return value


def validate_report(report, context):
    task, head, paths, actual = context
    for key in ('task', 'scope', 'author', 'delivery_sha', 'status', 'build', 'remaining'):
        required(report, key, str)
    if report['task'] != task:
        raise ValueError('task ID does not match spec')
    if report['delivery_sha'] != head:
        raise ValueError('delivery_sha must be the full current HEAD')
    validate_size_and_files(report, paths, actual)
    validate_checks(report)
    validate_review(report, head)
    validate_evidence(report)


def validate_size_and_files(report, paths, actual):
    for key in ('actual_size', 'estimate', 'estimate_delta'):
        if type(report.get(key)) is not int:
            raise ValueError(key + ' must be an integer')
    if report['actual_size'] != actual or report['estimate_delta'] != actual - report['estimate']:
        raise ValueError('actual_size or estimate_delta does not match the diff')
    validate_files(report.get('files'), paths)


def validate_files(files, paths):
    if not isinstance(files, list) or any(not isinstance(p, str) for p in files):
        raise ValueError('files must be a list of paths')
    normalized = [p if p in paths else path(p) for p in files]
    if len(set(normalized)) != len(normalized) or set(normalized) != paths:
        raise ValueError('declared files do not match diff: ' + repr(sorted(paths ^ set(normalized))))


def validate_checks(report):
    if report['status'] not in ('PASS', 'BLOCKED', 'INCOMPLETE'):
        raise ValueError('invalid status')
    if report['build'] not in ('PASS', 'FAIL', 'NOT RUN', 'NOT APPLICABLE'):
        raise ValueError('invalid build status')
    if report['status'] != 'PASS':
        raise ValueError('delivery status must be PASS')
    if report['build'] in ('FAIL', 'NOT RUN'):
        raise ValueError('build did not pass')
    checks = required(report, 'checks', list)
    if not any(isinstance(item, dict) and item.get('required') is True for item in checks):
        raise ValueError('at least one required check must be recorded')
    for check in checks:
        validate_check(check)


def validate_check(check):
    required(check, 'command', str)
    result = required(check, 'result', str)
    if result not in ('PASS', 'FAIL', 'NOT RUN') or type(check.get('required')) is not bool:
        raise ValueError('invalid check result or required flag')
    if check['required'] and result != 'PASS':
        raise ValueError('required check did not pass: ' + check['command'])



def validate_review(report, head):
    review = required(report, 'review', dict)
    for key in ('reviewer', 'sha', 'result', 'p0', 'p1'):
        required(review, key, str)
    if review['reviewer'].strip().casefold() == report['author'].strip().casefold():
        raise ValueError('reviewer must be independent')
    if review['sha'] != head or review['result'] != 'PASS':
        raise ValueError('review must pass on the full current HEAD')
    if review['p0'] != 'CLOSED' or review['p1'] != 'CLOSED':
        raise ValueError('P0 and P1 must both be CLOSED')


def validate_evidence(report):
    evidence = required(report, 'evidence', dict)
    for key in ('android_build', 'android_run', 'visual'):
        item = required(evidence, key, dict)
        applicable = item.get('applicable')
        if type(applicable) is not bool:
            raise ValueError(key + ' applicability must be explicit')
        required(item, 'reference' if applicable else 'reason', str)
    if evidence['android_build']['applicable'] and report['build'] != 'PASS':
        raise ValueError('applicable Android build must pass')


def check_limit(actual, limit):
    print(f'changed lines: {actual}; limit: {limit}')
    if actual > limit:
        raise ValueError('size exceeds category limit')


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--report', required=True)
    parser.add_argument('--base', required=True)
    parser.add_argument('--spec', required=True)
    args = parser.parse_args()
    try:
        spec = Path(args.spec)
        task, allowed, limit = spec_data(spec)
        spec_path = path(spec.resolve().relative_to(Path.cwd().resolve()).as_posix())
        if spec_path != 'docs/tasks/' + task + '.md':
            raise ValueError('spec path must match its task ID')
        report = json.loads(Path(args.report).read_text(encoding='utf-8'))
        head, base, ancestor, paths = diff(args.base)
        print(f'base {args.base}: {base}\nmerge-base: {ancestor}\nHEAD: {head}')
        bad = sorted(p for p in paths if p != spec_path and not any(
            p.startswith(a) if a.endswith('/') else p == a for a in allowed))
        if bad:
            raise ValueError('paths outside Allowed paths: ' + repr(bad))
        actual = size(ancestor, head)
        check_limit(actual, limit)
        validate_report(report, (task, head, paths, actual))
        print('PASS: local inputs match')
    except (ValueError, OSError, UnicodeError, json.JSONDecodeError) as exc:
        print('FAIL:', exc, file=sys.stderr)
        return 1
    return 0


if __name__ == '__main__':
    sys.exit(main())
