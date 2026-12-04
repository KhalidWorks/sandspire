# Built-in 0.2 observation proof (PR-008ABA)

## ObservedOracle_ReplaysFromPinnedSource

Built-in source is `9bc343cb2188ec8f12c741071185ba9054ded79b`.
Historical oracle is `ae89b07a10788d59454ecded8a4070501287006d`.
Slot base is `32e1dbb6686fe66af63ad5f69880f637e3e437da`.
Set `ABA_CANDIDATE` to the full clean candidate SHA for exact Git-blob evidence.
Omit it to run against writer worktree bytes. Save stdout and stderr outside the tree.

```sh
python -u - <<'PY'
import os
from pathlib import Path

doc = Path("docs/tasks/PR-008AAB-oracle-replay.md").read_bytes()
recipe = doc.split(b"python -u - <<'PY'\n", 1)[1].split(b"\nPY\n", 1)[0]
extension = r"""
    candidate = os.environ.get("ABA_CANDIDATE")
    hero, hit_stop = paths
    observations = "Assets/Editor/BuiltInOracleObservations.cs"
    tests = "Assets/Tests/EditMode/BuiltInOracleObservationTests.cs"
    validator_path = "Assets/Editor/BuiltInOracleInputs.cs"
    historical = [hero, hit_stop, hero + ".meta", hit_stop + ".meta", validator_path, validator_path + ".meta"]
    scope = [hero, observations, observations + ".meta"]

    def git(*args):
        return sp.check_output(["git", *args])

    def compare(path, expected):
        reference = root / "expected"
        reference.write_bytes(expected)
        result = sp.run(["git", "diff", "--no-index", "--exit-code", path, reference.name],
                        cwd=root, capture_output=True)
        actual = (root / path).read_bytes()
        print(f"{path} sha256={sha256(actual).hexdigest()} exit={result.returncode} "
              f"stdout={result.stdout!r} stderr={result.stderr!r}")
        assert actual == expected and sha256(actual).digest() == sha256(expected).digest()
        assert result.returncode == 0 and not result.stdout and not result.stderr

    print("Historical companions and validator")
    for path in historical[2:]:
        historical_bytes = blob(merged, path)
        (root / path).write_bytes(historical_bytes)
        compare(path, blob("HEAD", path))

    diff = ["diff", "--no-ext-diff", "--no-textconv", "--no-renames", "--full-index"]
    if candidate:
        assert git("rev-parse", f"{candidate}^{{commit}}").decode().strip() == candidate
        args = [*diff, merged, candidate, "--", *scope]
        print("git", *args)
        patch = git(*args)
    else:
        args = [*diff, merged, "--", hero]
        print("git", *args)
        patch = git(*args)
        for path in scope[1:]:
            args = [*diff, "--no-index", "--", "/dev/null", path]
            print("git", *args)
            result = sp.run(["git", *args], capture_output=True)
            assert result.returncode == 1 and result.stdout and not result.stderr
            patch += result.stdout
    filename = root / "observations.patch"
    filename.write_bytes(patch)
    print(f"tested={candidate or 'WORKTREE'} patch_sha256={sha256(patch).hexdigest()}")
    for args in (["--check", filename.name], [filename.name]):
        result = sp.run(["git", "apply", *args], cwd=root, capture_output=True)
        print(f"git apply {' '.join(args)}: exit={result.returncode} "
              f"stdout={result.stdout!r} stderr={result.stderr!r}")
        assert result.returncode == 0 and not result.stdout and not result.stderr

    def tested(path):
        return blob(candidate, path) if candidate else Path(path).read_bytes()

    for path in historical + scope[1:]:
        compare(path, tested(path))
    for path, original in inputs.items():
        assert tested(path) == original, path
        print(f"{path} sha256={sha256(tested(path)).hexdigest()} locked input matched")
    for path in (tests, tests + ".meta"):
        print(f"{path} sha256={sha256(tested(path)).hexdigest()}")
"""
assert recipe.count(b"assert not root.exists()") == 1
exec(recipe.decode().replace("assert not root.exists()", extension + "\nassert not root.exists()"))
print("ObservedOracle_ReplaysFromPinnedSource:", "PASS" if os.environ.get("ABA_CANDIDATE") else "PASS (worktree)")
PY
```

## Wiring audit

`RunAscent` still validates the 16 inputs before opening either scene. `Update` publishes one-based per-frame step snapshots after model tick, movement, target processing, pose updates, accumulator debit and first-step bookkeeping. The existing cap, interpolation and reset stay in their original positions.

`MoveSegment` uses the original sphere cast and copies its entity ID, point and raw normal. It publishes a single pair per swept hit from the landing and slide branches. Landing velocity is copied immediately after `Land` and published after the legacy event. Slide uses the original projected remainder and velocity. Ground support and penetration queries retain their existing roles. An
unsubscribed event skips payload construction.

The new payloads contain only readonly values. Both files compile in `Assembly-CSharp-Editor`. The legacy EditMode fixture binds through reflection. The assembly definition diff is empty. GDD §§4.1–4.5, 4.7–4.8 and 14.1–14.2 describe the behavior domain covered by the oracle. The copies preserve the pinned 0.2 rules.

## Writer results

Writer checkout HEAD was `34093ba758c3cdc88d0cfa72f638a199165a3224`. Its Git blobs and the revised worktree were replayed separately. The patch in both supplemental runs has SHA-256 `4a2d39a4f0c79a56391d523c5c852516dca2fae6f64302c6f4b0e914a9808028`. The revised fixture is fingerprinted from worktree bytes pending a controller candidate SHA.

The boundary case pins both public payloads, their only public members in metadata order, exact field types and readonly instance semantics, and both event delegates. The collision case runs twice against an isolated box, once for the projected slide and once for landing. Both compare the response to the controlled sphere cast and verify delivery before the completed step.

| Command or audit | Actual result |
| --- | --- |
| Historical recipe from PR-008AAD | Exit 0 in 0.13 s. All 16 input hashes matched. Both reconstructed sources had byte equality and empty Git diff output. Historical patch SHA-256 `5bde108120ffb540910ddb0cc526c871d68e6170a4d9f2fad5c68a62cf14997a`. |
| Supplemental recipe, exact checkout HEAD and revised worktree | Exit 0 in 0.30 s and 0.18 s respectively. Both apply commands and all eight reconstruction comparisons per run exited 0 with empty output. All 16 locked inputs matched in both runs. |
| `python tools/ci/run_all.py` | Exit 0 in 11.16 s, `ALL: PASS`. Twelve listed checks plus analyzer self-tests, locked restore and scan. 87 tests passed across seven suites. Analyzer reported 0 violations. NU1900 reported unavailable NuGet advisory data. |
| Offline Roslyn C# 9 compile and managed invocation | Exit 0 in 3.15 s. The selected Core, Editor and EditMode sources compiled with staged references. Direct invocation of `ObservationBoundary_IsEditorOnly` passed once on .NET. |
| `git diff --check` and `git diff --exit-code 32e1dbb -- '*.asmdef' '*.asmref' 'Packages/**'` | Exit 0 and empty output. The same assembly and package audit against incoming implementation `663ce6f` also exited 0 with empty output. |
| `wc -l Assets/Editor/BuiltInHeroOracle.cs` and scoped `git diff --numstat 32e1dbb` | Hero 327 lines, +7/−0. Observation source and companion +58/+2, test source and companion +150/+2. Proof and pinned spec are added against the slot base. All scoped deletions are zero. |

The worktree fixture SHA-256 is `2b96e53499c42c703da257a56166ae98fcb23f74dab99fe885d8da698148b33e`.
The new test companion SHA-256 is `2dd9673431b58b3f1b4f5c77d0fb360bfe41b55594d934a40b36670de3cc928c`.
The replay transcripts include all remaining per-path SHA-256 values, the patch derivation commands and raw Git comparisons.

Transcripts are under `/tmp/PR-008ABA-review/`.

| Transcript | SHA-256 |
| --- | --- |
| `historical.log` | `429eb8531f6bb0bc1e2b00a4ea1a6e158f6a8c453a7d7f0cbc23076792604897` |
| `clean-head.log` | `fecfb7550432a7f23b559b2e04ea06700d1f6c6c86d8bbe9703f677fa0979f40` |
| `supplemental.log` | `36705c63dc006fe48387a82c843dc2b2615cf5580f35be0c9adef4bb46301adb` |
| `fast.log` | `f9f1e21b28952fe3ecbe1af7775967c044e077b440281d1691a0ce2d22b7d91a` |
| `compile.log` | `5fc7a520e3dff995371f898afc53f8f022031dc7c5c2495a3bbb27e5fcbd3f43` |
| `audit.log` | `36d8926ad9bb450f6ed017556d45d68e48c593043c3a964d5872cb74596894df` |

## Controller evidence pending

Run the supplemental recipe with `ABA_CANDIDATE` set to the exact clean candidate. Record the candidate and merged SHAs, raw Git-blob fingerprints, transcript and slot-base numstat.

Unity and PowerShell are absent here. The required Windows x64 run is `pwsh -File tools/build/build.ps1 -Mode Tests` with Unity 6000.6.10f1 (40e81493c67d) and UTF 1.8.0. Compilation evidence and fresh EditMode XML with actual counts and durations remain pending for the five observation cases and existing tests. Human appearance and feel acceptance remains pending in PR-007A and PR-008B.
