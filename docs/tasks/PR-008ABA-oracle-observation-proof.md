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

`RunAscent` still validates the 16 inputs before opening either preview scene. The replay room uses `EditorSceneManager.NewPreviewScene` in EditMode, requires local 3D physics and receives copied colliders explicitly. Both scenes close in finally blocks.

`Update` publishes one-based per-frame step snapshots after model tick, movement, target processing, pose updates, accumulator debit and first-step bookkeeping. The existing cap, interpolation and reset stay in their original positions.

`MoveSegment` uses the original sphere cast and copies its entity ID, point and raw normal. It publishes a single pair per swept hit from the landing and slide branches. Landing velocity is copied immediately after `Land` and published after the legacy event. Slide uses the original projected remainder and velocity. Ground support and penetration queries retain their existing roles. An
unsubscribed event skips payload construction.

The new payloads contain only readonly values. Both files compile in `Assembly-CSharp-Editor`. The legacy EditMode fixture binds through reflection. The assembly definition diff is empty. GDD §§4.1–4.5, 4.7–4.8 and 14.1–14.2 describe the behavior domain covered by the oracle. The copies preserve the pinned 0.2 rules.

## Writer results

The incoming clean SHA was `4cadeca923c0c54e1e717c358243abbab8c35edd`. Its Unity gate compiled and ran 33 cases (29 passed, 4 failed, 0 skipped) at `unity-evidence/4cadeca923c0c54e1e717c358243abbab8c35edd/attempt-7b0pdyp5`. All four failures occurred at the runtime-only scene creation call. The revised fixture places its controlled collider in the preview room and retains the original assertions.

| Command or audit | Actual result |
| --- | --- |
| Historical recipe from PR-008AAD | Exit 0 in 0.10 s. All 16 inputs matched. Both reconstructed sources matched the historical Git blobs with empty diff output. Historical patch SHA-256 `5bde108120ffb540910ddb0cc526c871d68e6170a4d9f2fad5c68a62cf14997a`. |
| Supplemental recipe, incoming SHA | Exit 0 in 0.27 s, exact Git blob matches. Patch SHA-256 `4a2d39a4f0c79a56391d523c5c852516dca2fae6f64302c6f4b0e914a9808028`. |
| Supplemental recipe, revised worktree | Exit 0 in 0.17 s. Patch SHA-256 `632de8f26933839867e607dbd0c33d77d5876075d4b9be71a411532f03444b38`. Both apply commands and all eight file comparisons exited 0 with empty output. All 16 locked inputs matched. The controller must repeat this against the new clean candidate SHA. |
| `python tools/ci/run_all.py` | Exit 0 in 10.63 s, `ALL: PASS`. Twelve listed checks and three analyzer stages (self-tests, locked restore, scan). 87 tests passed across seven suites. Analyzer reported 0 violations. NU1900 reported unavailable NuGet advisory data. |
| Offline Roslyn C# 9 compile | Exit 0 in 3.55 s for Core, target, Editor oracle and the EditMode fixture using staged references. |
| `git diff --check` and `git diff --exit-code 32e1dbb -- '*.asmdef' '*.asmref' 'Packages/**'` | Both exited 0 with empty output. |
| `wc -l Assets/Editor/BuiltInHeroOracle.cs` and scoped `git diff --numstat 32e1dbb` | Hero 326 lines, +17/−11 (28 changed, +6 net). Observation source and companion +58/+2. Test source and companion +150/+2. Proof and pinned spec are additions against the slot base. |

The revised test source SHA-256 is `5b8264978e16d35d86ecf505a81cf032802ce5ed8a5620fbb11c02d1978570df`.
Its companion SHA-256 is `2dd9673431b58b3f1b4f5c77d0fb360bfe41b55594d934a40b36670de3cc928c`.
The transcripts record per-path SHA-256 values, patch commands and raw comparisons.

Transcripts are under `/tmp/PR-008ABA-editmode/`.

| Transcript | SHA-256 |
| --- | --- |
| `historical.log` | `bfa3781a4e4d90ef843ce065a89871f213786407ccf94d20ca3a3acfff17a7b8` |
| `incoming.log` | `e85bbeeaa0622b5c672e505103ada6918081018a66a88f214a0296f4d4da1393` |
| `supplemental.log` | `bd0f8cc45b6b10e5e56243c33a628b84ece4b24d8a763eae85be37c75dfb2a18` |
| `fast.log` | `4ad1690f7c248906675b48b7b76217c6c98aa9b20bc0113b57ae19b8daa37ce9` |
| `compile.log` | `093cc6c3fb9832ccf8197b5f939bbb668507fe31d4144de19adeff28229f7032` |

## Controller evidence pending

Run the supplemental recipe with `ABA_CANDIDATE` set to the exact clean candidate. Record the candidate and merged SHAs, raw Git-blob fingerprints, transcript and slot-base numstat.

Unity and PowerShell are absent here. The required Windows x64 run is `pwsh -File tools/build/build.ps1 -Mode Tests` with Unity 6000.6.10f1 (40e81493c67d) and UTF 1.8.0. Compilation evidence and fresh EditMode XML with actual counts and durations remain pending for the five observation cases and existing tests. Human appearance and feel acceptance remains pending in PR-007A and PR-008B.
