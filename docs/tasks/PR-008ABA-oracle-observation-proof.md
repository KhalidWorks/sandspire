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

| Command or audit | Actual result |
| --- | --- |
| Historical recipe from PR-008AAD | Exit 0 in 0.11 s. 16 inputs matched. Both source comparisons exited 0 with empty stdout and stderr and passed byte equality. Historical patch SHA-256 `5bde108120ffb540910ddb0cc526c871d68e6170a4d9f2fad5c68a62cf14997a`. |
| Supplemental recipe, writer worktree | Exit 0 in 0.18 s. Historical companions matched slot-base blobs. Both apply commands and all eight worktree comparisons exited 0 with empty output. All 16 locked inputs matched. Worktree patch SHA-256 `9b4f9d57c11eb4efc20d2b20b75d348575a85ed2663f771097bb31de4ede9cd2`. |
| `python tools/ci/run_all.py` | Exit 0, `ALL: PASS` in 10.79 s. 12 listed checks plus analyzer self-tests, locked restore and analyzer scan. 81 tests passed across seven suites. Analyzer reported 0 violations. NU1900 reported unavailable NuGet advisory data. |
| Offline Roslyn C# 9 compile with staged Unity managed references and NUnit | Exit 0 in 3.48 s for the selected Core, Editor and EditMode sources. The transcript records the three assembly names. |
| `git diff --check` and asmdef, asmref and package diff audit | Exit 0 with empty output. Added C# and proof lines also passed length and trailing-whitespace checks. |
| `wc -l Assets/Editor/BuiltInHeroOracle.cs` and `git diff --numstat HEAD` | Hero 327 lines, +7/−0 from 320. Counts for new paths include full file lengths. |

| Worktree source or companion | SHA-256 |
| --- | --- |
| `Assets/Editor/BuiltInHeroOracle.cs` | `547ed0d060f9a38d0c6d7346e5681e010f1909a16ae25deeabc1860df91d3ba0` |
| `Assets/Editor/BuiltInOracleObservations.cs` | `8f4e90121518c265cffa6d96b2eddede57cba08816357fe533f368d4f9baa86c` |
| `Assets/Editor/BuiltInOracleObservations.cs.meta` | `7e96bf9780ebc0d890e22759afd0d95d0e500ba10678be5da3673fc2dd29d64e` |
| `Assets/Tests/EditMode/BuiltInOracleObservationTests.cs` | `4d0388c3f3ca3d9702874a39e255bff515343f65a0d963906bd10aba3a037893` |
| `Assets/Tests/EditMode/BuiltInOracleObservationTests.cs.meta` | `2dd9673431b58b3f1b4f5c77d0fb360bfe41b55594d934a40b36670de3cc928c` |

Raw transcripts and the offline compile script are under `/tmp/PR-008ABA-evidence/`.

| Transcript | SHA-256 |
| --- | --- |
| `historical.log` | `43ec25bc76534c400c7b1e95a644a8c0feb167d721ac5e885deddae1ad141169` |
| `supplemental.log` | `29c929d763368efa11cce1837f514c75be5b3eb169852ba62a41489aa1239def` |
| `fast.log` | `2a9e97b16f388bfce519b43cde5bcd80c71667f54c075e0992732872c0ec0b08` |
| `compile.log` | `01cafa1c0e4125a726542fc6f33845851358297838c981bcbf9e94ec55d9a9ff` |

Writer changes comprise Hero +7, observation source and companion +58/+2, test source and companion +150/+2, and this proof (+133). All deletions are zero. The supplied pinned task spec is 76 lines.

## Controller evidence pending

The writer worktree has no candidate commit. On the clean candidate, record `git diff --numstat 32e1dbb6686fe66af63ad5f69880f637e3e437da <candidate>` and rerun the supplemental recipe with `ABA_CANDIDATE` set. Pin the exact candidate and merged SHA and attach the tested Git-blob fingerprints and raw transcript.

Unity and PowerShell are absent in the writer environment. On Windows x64, run `pwsh -File tools/build/build.ps1 -Mode Tests` with Unity 6000.6.10f1 (40e81493c67d) and UTF 1.8.0. Record compile status, fresh EditMode XML, counts, durations and artifact references tied to the candidate. Four observation cases are added. Actual Unity counts and durations are pending.
Human appearance and feel acceptance remains pending in PR-007A and PR-008B.
