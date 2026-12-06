"""Render candidate test assembly definitions without modifying the checkout."""
import json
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


def internal_policy(root):
    content = read_text(root, POLICY)
    match = re.fullmatch(HEADER + r'(.*?)\}\s*;\s*\}\s*\}\s*', content, re.S)
    if not match:
        raise ValueError('malformed internal policy')
    entries = rows(match.group(1), ENTRY)
    pairs = [(source, target) for source, target, _, _, _ in entries]
    if len(pairs) != len(set(pairs)):
        raise ValueError('ambiguous internal policy')
    quotas = {}
    for source, target, row, quota, baseline in entries:
        if source not in {f'Sandspire.Tests.{name}' for name in NAMES} or not target.startswith('Sandspire.'):
            raise ValueError('invalid internal grant')
        if not re.fullmatch(r'PR-\d+[A-Z]*', row) or not re.fullmatch(r'PR-\d+[A-Z]*', baseline):
            raise ValueError('invalid provenance')
        if int(quota) < 1 or quotas.setdefault(row, quota) != quota:
            raise ValueError('invalid shared quota')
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
