"""Render candidate test assembly definitions without modifying the checkout."""
import hashlib
import json
import os
import sys
import math
import re
from pathlib import Path

POLICY = 'Assets/_Sandspire/Editor/Generators/TestAssemblyReferenceAllowlist.cs'
EXTERNAL = 'Assets/_Sandspire/Editor/Generators/FoundationLayout.cs'
NAMES = ('Core', 'Editor', 'PlayMode')
BASE = {'Core': ('Foundation',), 'Editor': ('Foundation', 'Editor'),
        'PlayMode': ('Foundation', 'Gameplay.Unity')}
ENTRY = r'\(\s*"([^"\\\n]+)"\s*,\s*"([^"\\\n]+)"\s*,\s*"([^"\\\n]+)"\s*,\s*(\d+)\s*,\s*"([^"\\\n]+)"\s*\)\s*,'
EX_ENTRY = r'\(\s*"([^"\\\n]+)"\s*,\s*"([^"\\\n]+)"\s*,\s*"([^"\\\n]+)"\s*\)\s*,'
HEADER = (r'namespace\s+Sandspire\.Editor\.Generators\s*\{\s*public\s+static\s+class\s+'
          r'TestAssemblyReferenceAllowlist\s*\{\s*public\s+static\s+readonly\s*'
          r'\(string\s+SourceAssembly,\s*string\s+TargetAssembly,\s*string\s+ConsumingRow,\s*'
          r'int\s+Quota,\s*string\s+BaselineRow\)\[\]\s+Entries\s*=\s*\{')
EX_HEADER = (r'public\s+static\s+readonly\s*\(string\s+Consumer,\s*string\s+Field,\s*'
             r'string\s+Target\)\[\]\s+ExternalReferences\s*=\s*\{')


def read_text(root, name):
    try:
        return (Path(root) / name).read_text(encoding='utf-8')
    except (OSError, UnicodeError) as exc:
        raise ValueError(f'unreadable policy {name}') from exc


def rows(body, pattern):
    result = [match.groups() for match in re.finditer(pattern, body)]
    if re.sub(pattern, '', body).strip() or len(result) != len(set(result)):
        raise ValueError('malformed or duplicate policy entries')
    return result


def validate_internal_grants(entries):
    quotas = {}
    for source, target, row, quota, baseline in entries:
        if source not in {f'Sandspire.Tests.{name}' for name in NAMES} or not target.startswith('Sandspire.'):
            raise ValueError('invalid internal grant')
        if not re.fullmatch(r'PR-\d+[A-Z]*', row) or not re.fullmatch(r'PR-\d+[A-Z]*', baseline):
            raise ValueError('invalid provenance')
        if int(quota) < 1 or quotas.setdefault(row, quota) != quota:
            raise ValueError('invalid shared quota')
    for row, quota in quotas.items():
        if sum(entry[2] == row for entry in entries) > int(quota):
            raise ValueError('exceeded quota')


def internal_policy(root):
    content = read_text(root, POLICY)
    match = re.fullmatch(HEADER + r'(.*?)\}\s*;\s*\}\s*\}\s*', content, re.S)
    if not match:
        raise ValueError('malformed internal policy')
    entries = rows(match.group(1), ENTRY)
    pairs = [(source, target) for source, target, _, _, _ in entries]
    if len(pairs) != len(set(pairs)):
        raise ValueError('ambiguous internal policy')
    validate_internal_grants(entries)
    required = {(f'Sandspire.Tests.{name}', f'Sandspire.{target}', 'PR-006EAAA', '35', 'PR-006EAA')
                for name, targets in BASE.items() for target in targets}
    if not required <= set(entries):
        raise ValueError('missing baseline grant')
    return pairs


def external_policy(root):
    content = read_text(root, EXTERNAL)
    headers = list(re.finditer(EX_HEADER, content))
    if len(headers) != 1 or len(re.findall(r'\bExternalReferences\s*=', content)) != 1:
        raise ValueError('ambiguous external policy')
    body = re.match(r'(.*?)\}\s*;', content[headers[0].end():], re.S)
    if not body:
        raise ValueError('malformed external policy')
    entries = rows(body.group(1), EX_ENTRY)
    if any(field not in ('references', 'precompiledReferences') for _, field, _ in entries):
        raise ValueError('invalid external field')
    fields = {'UnityEngine.TestRunner': 'references', 'UnityEditor.TestRunner': 'references',
              'Unity.PerformanceTesting': 'references', 'nunit.framework.dll': 'precompiledReferences'}
    if any(target in fields and field != fields[target] for _, field, target in entries):
        raise ValueError('invalid external grant field')
    return set(entries)


def render_with_availability(root, available):
    internal = internal_policy(root)
    external = external_policy(root)
    result = {}
    for name in NAMES:
        consumer = f'Sandspire.Tests.{name}'
        refs = sorted(target for source, target in internal if source == consumer)
        allowed = [('references', 'UnityEngine.TestRunner'), ('precompiledReferences', 'nunit.framework.dll'),
                   ('references', 'Unity.PerformanceTesting')]
        if name != 'PlayMode':
            allowed.append(('references', 'UnityEditor.TestRunner'))
        selected = [(field, target) for field, target in allowed
                    if target in available and (consumer, field, target) in external]
        refs.extend(sorted(target for field, target in selected if field == 'references'))
        precompiled = sorted(target for field, target in selected if field == 'precompiledReferences')
        data = {'name': consumer, 'references': refs, 'includePlatforms': ['Editor'] if name != 'PlayMode' else [],
                'autoReferenced': False, 'overrideReferences': True, 'precompiledReferences': precompiled,
                'noEngineReferences': False}
        if name == 'PlayMode':
            data['defineConstraints'] = ['UNITY_INCLUDE_TESTS']
        path = f'Assets/_Sandspire/Tests/{name}/{consumer}.asmdef'
        result[path] = (json.dumps(data, indent=4, ensure_ascii=False) + '\n').encode('utf-8')
    return result


def strict_json(root, name):
    def unique(pairs):
        result = {}
        for key, value in pairs:
            if key in result:
                raise ValueError('duplicate key')
            result[key] = value
        return result

    def constant(value):
        raise ValueError(f'invalid constant {value}')

    def finite_float(value):
        number = float(value)
        if not math.isfinite(number):
            raise ValueError('non-finite number')
        return number

    try:
        text = (Path(root) / name).read_bytes().decode('utf-8')
        data = json.loads(text, object_pairs_hook=unique, parse_constant=constant, parse_float=finite_float)
        return text, data
    except (OSError, UnicodeError, ValueError, RecursionError) as exc:
        raise ValueError(f'invalid JSON input {name}') from exc


def string_map(value):
    return isinstance(value, dict) and all(isinstance(k, str) and isinstance(v, str) for k, v in value.items())


def validate_package(name, entry):
    if not isinstance(entry, dict):
        raise ValueError(f'invalid package {name}')
    depth = entry.get('depth')
    if (not isinstance(entry.get('version'), str) or entry.get('source') not in
            ('builtin', 'registry', 'git', 'local', 'embedded', 'local-tarball') or
            type(depth) is not int or depth < 0 or not string_map(entry.get('dependencies'))):
        raise ValueError(f'invalid package {name}')


def validate_direct_packages(direct, packages):
    for name, version in direct.items():
        if name not in packages:
            raise ValueError(f'missing direct package {name}')
        entry = packages[name]
        if entry['source'] == 'registry' and entry['version'] != version:
            raise ValueError(f'version mismatch {name}')


def package_entries(root):
    _, manifest = strict_json(root, 'Packages/manifest.json')
    _, lock = strict_json(root, 'Packages/packages-lock.json')
    if not isinstance(manifest, dict) or not string_map(manifest.get('dependencies')):
        raise ValueError('invalid manifest dependencies')
    if not isinstance(lock, dict) or not isinstance(lock.get('dependencies'), dict):
        raise ValueError('invalid lock dependencies')
    direct, packages = manifest['dependencies'], lock['dependencies']
    for name, entry in packages.items():
        validate_package(name, entry)
    validate_direct_packages(direct, packages)
    return direct, packages


def reachable_packages(direct, packages):
    depths = {name: 0 for name in direct}
    queue = list(direct)
    for name in queue:
        for dependency in packages[name]['dependencies']:
            if dependency not in packages:
                raise ValueError(f'missing reachable package {dependency}')
            if dependency not in depths:
                depths[dependency] = depths[name] + 1
                queue.append(dependency)
    if set(depths) != set(packages):
        raise ValueError('orphan packages')
    if any(packages[name]['depth'] != depth for name, depth in depths.items()):
        raise ValueError('inconsistent package depth')
    return depths


def package_availability(root):
    direct, packages = package_entries(root)
    reachable = reachable_packages(direct, packages)
    targets = {'com.unity.test-framework': ('UnityEngine.TestRunner', 'UnityEditor.TestRunner'),
               'com.unity.ext.nunit': ('nunit.framework.dll',),
               'com.unity.test-framework.performance': ('Unity.PerformanceTesting',)}
    return {target for package, values in targets.items() if package in reachable for target in values}


def object_spans(text, start):
    decoder = json.JSONDecoder()
    pos = start + 1
    result = {}
    while True:
        pos = re.match(r'\s*', text[pos:]).end() + pos
        if text[pos] == '}':
            return result
        key_start = pos
        key, pos = decoder.raw_decode(text, pos)
        key_literal = text[key_start:pos]
        pos = re.match(r'\s*:\s*', text[pos:]).end() + pos
        value_start = pos
        _, pos = decoder.raw_decode(text, pos)
        result[key] = (key_literal, value_start, pos)
        pos = re.match(r'\s*', text[pos:]).end() + pos
        if text[pos] == '}':
            return result
        pos += 1


def baseline_spans(root, name='tools/ci/generated_baseline.json'):
    text, data = strict_json(root, name)
    if not isinstance(data, dict) or not isinstance(data.get('files'), dict):
        raise ValueError(f'invalid files map in {name}')
    files = data['files']
    if any(not isinstance(value, str) or not re.fullmatch(r'[0-9a-fA-F]{64}', value) for value in files.values()):
        raise ValueError(f'invalid fingerprint in {name}')
    top = object_spans(text, len(text) - len(text.lstrip()))
    key, start, _ = top['files']
    if key != '"files"':
        raise ValueError(f'escaped files key in {name}')
    entries = object_spans(text, start)
    result = {}
    for kind in NAMES:
        path = f'Assets/_Sandspire/Tests/{kind}/Sandspire.Tests.{kind}.asmdef'
        if path not in entries or entries[path][0] != json.dumps(path):
            raise ValueError(f'missing or escaped slot {path} in {name}')
        _, begin, end = entries[path]
        result[path] = (len(text[:begin].encode('utf-8')), len(text[:end].encode('utf-8')))
    return result


def checked(name, operation):
    try:
        return operation()
    except (ValueError, OSError, RecursionError) as exc:
        raise ValueError(f'{name}: {exc}') from exc


def manifest_bytes(root, name, output):
    spans = baseline_spans(root, name)
    data = (Path(root) / name).read_bytes()
    for path, (start, end) in sorted(spans.items(), key=lambda item: item[1][0], reverse=True):
        normalized = output[path].replace(b'\r\n', b'\n').replace(b'\r', b'\n')
        digest = hashlib.sha256(normalized).hexdigest().encode()
        data = data[:start] + b'"' + digest + b'"' + data[end:]
    return data


def emit(results, output):
    for name, data in output.items():
        path = results / name
        path.parent.mkdir(parents=True, exist_ok=True)
        flags = os.O_WRONLY | os.O_CREAT | os.O_EXCL | os.O_NOFOLLOW
        with os.fdopen(os.open(path, flags, 0o644), 'wb') as stream:
            stream.write(data)


def main():
    results = Path('/tmp/test-results')
    baseline = '/tmp/pinned-generated-baseline.json'
    if sys.argv[1:] != [str(results), '--base-manifest', baseline]:
        raise ValueError(f'expected results {results} and --base-manifest {baseline}; got {sys.argv[1:]}')
    if not results.is_dir() or any(results.iterdir()):
        raise ValueError(f'{results}: expected pre-created empty directory')
    root = Path.cwd()
    available = checked('Packages/manifest.json Packages/packages-lock.json', lambda: package_availability(root))
    checked(POLICY, lambda: internal_policy(root))
    checked(EXTERNAL, lambda: external_policy(root))
    output = render_with_availability(root, available)
    output['tools/ci/generated_baseline.json'] = checked(
        baseline, lambda: manifest_bytes(root, baseline, output))
    emit(results, output)


if __name__ == '__main__':
    try:
        main()
    except (ValueError, OSError, RecursionError) as exc:
        print(exc, file=sys.stderr)
        sys.exit(1)
