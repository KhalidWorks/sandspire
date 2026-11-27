"""Check FoundationGenerator outputs against reviewed hashes and render the PR plan."""
import hashlib
import json
from pathlib import Path
import shutil
import subprocess
import sys
import tempfile

ROOT = Path(__file__).resolve().parents[2]
BASELINE = 'tools/ci/generated_baseline.json'
PREFIX = 'Assets/_Sandspire/'


def digest(data):
    return hashlib.sha256(data.replace(b'\r\n', b'\n')).hexdigest()


def candidates(root):
    base = root / PREFIX
    result = set()
    for path in base.rglob('*'):
        if not path.is_file():
            continue
        rel = path.relative_to(root).as_posix()
        name = path.name
        if (rel.startswith(PREFIX + 'Generated/')
                or name.endswith(('.asmdef', '.asmref', '.asmdef.meta', '.asmref.meta'))
                or name in ('AssemblyInfo.cs', 'AssemblyInfo.cs.meta', '.gitkeep')
                or (len(path.relative_to(base).parts) == 4
                    and path.relative_to(base).parts[:2] == ('Runtime', 'Features')
                    and name in ('README.md', 'README.md.meta'))):
            result.add(rel)
    return result


def check_baseline(root):
    errors = []
    try:
        baseline = json.loads((root / BASELINE).read_text(encoding='utf-8'))['files']
        for name, expected in sorted(baseline.items()):
            path = root / name
            try:
                if digest(path.read_bytes()) != expected:
                    errors.append(f'{name}: generated content differs')
            except OSError as exc:
                errors.append(f'{name}: {exc}')
        for name in sorted(candidates(root) - baseline.keys()):
            errors.append(f'{name}: unregistered generated output')
    except (OSError, ValueError, KeyError, TypeError) as exc:
        errors.append(f'{BASELINE}: {exc}')
    return errors


def check_plan(root):
    try:
        with tempfile.TemporaryDirectory() as tmp:
            temp = Path(tmp)
            shutil.copytree(root / 'tools/plan', temp / 'tools/plan', ignore=shutil.ignore_patterns('__pycache__'))
            (temp / 'docs').mkdir()
            result = subprocess.run(
                [sys.executable, '-X', 'utf8', str(temp / 'tools/plan/render.py')],
                cwd=temp, capture_output=True, text=True, encoding='utf-8')
            if result.returncode:
                return [f'docs/PR_PLAN.md: generator failed: {result.stderr.strip()}']
            if digest((temp / 'docs/PR_PLAN.md').read_bytes()) != digest((root / 'docs/PR_PLAN.md').read_bytes()):
                return ['docs/PR_PLAN.md: generated content differs']
    except (OSError, UnicodeError) as exc:
        return [f'docs/PR_PLAN.md: {exc}']
    return []


def main():
    errors = sorted(check_baseline(ROOT) + check_plan(ROOT))
    for error in errors:
        print('FAIL', error)
    print('generated:', 'FAIL' if errors else 'PASS')
    return bool(errors)


if __name__ == '__main__':
    sys.exit(main())
