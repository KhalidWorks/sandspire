"""Compare independent membership fixtures with the C# matrix verdicts."""
import json
import pathlib
import subprocess
import sys
import tempfile
import time

CHECK = pathlib.Path(__file__).with_name('check_asmdef_deps.py').resolve()
PREFIX = 'Sandspire.'
BASE = [('Tests.Core', 'Foundation'), ('Tests.PlayMode', 'Foundation'),
        ('Tests.PlayMode', 'Gameplay.Unity'), ('Tests.Editor', 'Foundation'), ('Tests.Editor', 'Editor')]
SEVEN = [('Tests.Core', 'Foundation'), ('Tests.Core', 'Contracts'), ('Tests.Core', 'Movement'),
         ('Tests.PlayMode', 'Foundation'), ('Tests.PlayMode', 'Combat'),
         ('Tests.Editor', 'Foundation'), ('Tests.Editor', 'Editor')]
PAIR = [('Tests.Core', 'Foundation'), ('Tests.Core', 'Contracts')]


def run_variant(case, variant, edges, policy, missing):
    start = time.monotonic()
    with tempfile.TemporaryDirectory() as directory:
        root = pathlib.Path(directory)
        assets = root / 'Assets'
        generator = assets / '_Sandspire/Editor/Generators'
        generator.mkdir(parents=True)
        names = {name for edge in edges for name in edge} | {'Content'}
        for name in names:
            refs = [PREFIX + target for source, target in edges if source == name]
            (assets / (name + '.asmdef')).write_text(json.dumps({
                'name': PREFIX + name, 'references': refs, 'precompiledReferences': [], 'noEngineReferences': True}))
        rows = ''.join(f'("{PREFIX}{a}", "{PREFIX}{b}", "fixture", 1, "fixture"),\n' for a, b in policy)
        (generator / 'TestAssemblyReferenceAllowlist.cs').write_text(
            'namespace Sandspire.Editor.Generators { public static class TestAssemblyReferenceAllowlist { '
            'public static readonly '
            '(string SourceAssembly, string TargetAssembly, string ConsumingRow, int Quota, string BaselineRow)[] '
            'Entries = {' + rows + '}; } }')
        (generator / 'FoundationLayout.cs').write_text(
            'namespace Fixture { class Layout { public static readonly '
            '(string Consumer, string Field, string Target)[] ExternalReferences = {}; } }')
        command = [sys.executable, str(CHECK), str(root)]
        result = subprocess.run(command, capture_output=True, text=True)
        expected = result.returncode == 0 and 'PASS' in result.stdout
        if missing:
            expected = result.returncode != 0 and all(part in result.stdout for part in (
                'FAIL', PREFIX + missing[0], PREFIX + missing[1], 'missing policy membership'))
        print(f'{case} / {variant}: command={command!r} exit={result.returncode} '
              f'agreement={expected} duration={time.monotonic() - start:.3f}s\n{result.stdout}', flush=True)
        return expected


def main():
    cases = [('BaselineEdges_MatchPythonMembership', BASE), ('FoundationAndContracts_RequireMembership', PAIR)]
    results = []
    for case, edges in cases:
        results.append(run_variant(case, 'full', edges, edges, None))
        for edge in edges:
            results.append(run_variant(case, 'omit ' + ' -> '.join(edge), edges,
                                       [item for item in edges if item != edge], edge))
    case = 'SameCountDag_RequiresListedEdges'
    results.append(run_variant(case, 'listed', SEVEN, SEVEN, None))
    replacement = [edge if edge != ('Tests.Core', 'Movement') else ('Tests.Core', 'Content') for edge in SEVEN]
    results.append(run_variant(case, 'replacement', replacement, SEVEN, ('Tests.Core', 'Content')))
    print(f'comparisons: {sum(results)}/{len(results)} agree')
    return 0 if all(results) else 1


if __name__ == '__main__':
    sys.exit(main())
