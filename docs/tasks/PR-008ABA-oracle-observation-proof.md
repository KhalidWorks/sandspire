# Built-in 0.2 observation proof (PR-008ABA)

## ObservedOracle_ReplaysFromPinnedSource

Built-in source is `9bc343cb2188ec8f12c741071185ba9054ded79b`. Historical oracle is `ae89b07a10788d59454ecded8a4070501287006d`.
Slot base is `32e1dbb6686fe66af63ad5f69880f637e3e437da`.
Set `ABA_CANDIDATE` to the clean candidate SHA or omit it for worktree bytes. Set `ABA_ARTIFACTS` to an existing directory outside the checkout.
Save stdout and stderr there. Run PR-008AAD's block independently first.

```sh
python -u - <<'PY'
import os
from pathlib import Path
doc = Path("docs/tasks/PR-008AAB-oracle-replay.md").read_bytes()
recipe = doc.split(b"python -u - <<'PY'\n", 1)[1].split(b"\nPY\n", 1)[0]
extension = r"""
    candidate = os.environ.get("ABA_CANDIDATE")
    slot_base = "32e1dbb6686fe66af63ad5f69880f637e3e437da"
    hero, hit_stop = paths
    observations = "Assets/Editor/BuiltInOracleObservations.cs"
    tests = "Assets/Tests/EditMode/BuiltInOracleObservationTests.cs"
    validator_path = "Assets/Editor/BuiltInOracleInputs.cs"
    artifacts = Path(os.environ["ABA_ARTIFACTS"]).resolve(strict=True)
    assert not artifacts.is_relative_to(Path.cwd())
    historical = [hero, hit_stop, hero + ".meta", hit_stop + ".meta", validator_path, validator_path + ".meta"]
    scope = [hero, observations, observations + ".meta"]
    def git(*args, **kwargs):
        print("git", *args, flush=True)
        return sp.run(["git", *args], capture_output=True, **kwargs)
    for path in historical[2:]:
        raw = blob(merged, path)
        (root / path).write_bytes(raw)
        print(f"{merged}:{path} sha256={sha256(raw).hexdigest()}")
    diff = ["diff", "--no-ext-diff", "--no-textconv", "--no-renames", "--full-index"]
    if candidate:
        assert git("rev-parse", f"{candidate}^{{commit}}", check=True).stdout.decode().strip() == candidate
        patch = git(*diff, merged, candidate, "--", *scope, check=True).stdout
    else:
        patch = git(*diff, merged, "--", hero, check=True).stdout
        for path in scope[1:]:
            result = git(*diff, "--no-index", "--", "/dev/null", path)
            assert result.returncode == 1 and result.stdout and not result.stderr
            patch += result.stdout
    filename = root / "observations.patch"
    filename.write_bytes(patch)
    (artifacts / f"{candidate or 'worktree'}.patch").write_bytes(patch)
    print(f"tested={candidate or 'WORKTREE'} patch_sha256={sha256(patch).hexdigest()}")
    for args in (["--check", filename.name], [filename.name]):
        result = git("apply", *args, cwd=root)
        print(f"exit={result.returncode} stdout={result.stdout!r} stderr={result.stderr!r}")
        assert result.returncode == 0 and not result.stdout and not result.stderr
    def tested(path):
        return blob(candidate, path) if candidate else Path(path).read_bytes()
    for path in historical + scope[1:]:
        actual, expected = (root / path).read_bytes(), tested(path)
        (root / "expected").write_bytes(expected)
        result = git("diff", "--no-index", "--exit-code", path, "expected", cwd=root)
        print(f"sha256={sha256(actual).hexdigest()} exit={result.returncode} "
              f"stdout={result.stdout!r} stderr={result.stderr!r}")
        assert actual == expected and sha256(actual).digest() == sha256(expected).digest()
        assert result.returncode == 0 and not result.stdout and not result.stderr
    pins = ("docs/tasks/PR-008AAA-input-lock.md", "docs/tasks/PR-008AAB-oracle-replay.md",
            "Packages/manifest.json", "Packages/packages-lock.json")
    for path, original in [*inputs.items(), *((p, blob(slot_base, p)) for p in pins)]:
        assert tested(path) == original, path
        print(f"{path} sha256={sha256(original).hexdigest()} preserved")
    for path in (tests, tests + ".meta"):
        print(f"{path} sha256={sha256(tested(path)).hexdigest()}")
"""
assert recipe.count(b"assert not root.exists()") == 1
exec(recipe.decode().replace("assert not root.exists()", extension + "\nassert not root.exists()"))
print("ObservedOracle_ReplaysFromPinnedSource:", "PASS" if os.environ.get("ABA_CANDIDATE") else "PASS (worktree)")
PY
```

## Exact isolation diff

Relative to `4cadeca923c0c54e1e717c358243abbab8c35edd`. Its Unity run compiled and ran 33 cases (29 passed, 4 failed) at
`unity-evidence/4cadeca923c0c54e1e717c358243abbab8c35edd/attempt-7b0pdyp5`. The runtime-only scene creation originated in `RunAscent`.

The isolation-only patch below also lives in `/tmp/PR-008ABA-evidence/isolation.patch`.
```diff
diff --git a/Assets/Editor/BuiltInHeroOracle.cs b/Assets/Editor/BuiltInHeroOracle.cs
index 5fd8327..a768969 100644
--- a/Assets/Editor/BuiltInHeroOracle.cs
+++ b/Assets/Editor/BuiltInHeroOracle.cs
@@ -53,0 +54 @@
+        internal Scene ReplayScene => _room.Scene;
@@ -69 +69,0 @@
-            Scene active = SceneManager.GetActiveScene();
@@ -73,2 +73 @@
-                Scene room = SceneManager.CreateScene("Built-in 0.2 Oracle",
-                    new CreateSceneParameters(LocalPhysicsMode.Physics3D));
+                Scene room = EditorSceneManager.NewPreviewScene();
@@ -77,2 +76,2 @@
-                    if (!SceneManager.SetActiveScene(room))
-                        throw new InvalidOperationException("Cannot activate the oracle room.");
+                    if (room.GetPhysicsScene().Equals(Physics.defaultPhysicsScene))
+                        throw new InvalidOperationException("The oracle room requires isolated 3D physics.");
@@ -81,5 +80 @@
-                finally
-                {
-                    if (SceneManager.GetActiveScene() != active) SceneManager.SetActiveScene(active);
-                    EditorSceneManager.CloseScene(room, true);
-                }
+                finally { EditorSceneManager.ClosePreviewScene(room); }
@@ -264,0 +260 @@
+            internal readonly Scene Scene;
@@ -272,0 +269 @@
+                Scene = room;
@@ -281,0 +279 @@
+                UnityEngine.Physics.SyncTransforms();
@@ -295 +293 @@
-            private static void CopyBox(BoxCollider box)
+            private void CopyBox(BoxCollider box)
@@ -297,0 +296 @@
+                SceneManager.MoveGameObjectToScene(copy, Scene);
```

The preview room owns local 3D physics. Copies move before colliders are added and synchronized. Validation precedes creation. Both finally blocks close previews on replay failure, with the caller's active scene preserved.

## Preservation audit

`Update` publishes copied post-step values after tick, movement, target processing and accumulator debit. The 12-step cap, discard, interpolation and reset retain their original order.
`MoveSegment` pairs the original hit with its resolved response and tags the pair with the one-based frame step and segment. Raw normal, planar projection and resolved velocity retain their original sources.
Landing still publishes the legacy event after `Land`. The observations add no queries, clock reads, simulation steps or assembly edges. These are the Built-in 0.2 rules under GDD §§4.1–4.3, 4.5, 4.7–4.8 and 14.1–14.2.

## Writer results

Writer HEAD `9a22a07fd0b1df16361ab6f5ab36cb92a2a7ffce`. Raw logs and patches are in `/tmp/PR-008ABA-evidence` with `SHA256SUMS` digest `93bc5df36fb111c6629a57f0c762b96faa095ba00891b3aa693701be9aba76dc`.
Historical recipe exited 0 in 0.12 s with 16 input pins and two exact oracle matches. `historical.log` SHA-256 `ee04960b34264f005d2675629001a2dfce4de31149f15f2dd9c11a83bbc556ca`.
Supplemental worktree recipe exited 0 in 0.17 s with eight byte and digest matches and empty diffs. `supplemental.log` SHA-256 `43e17931041acb0295bcde36448c96ea16e765a02dbad8b6cb610f7d4554dd2a`. `worktree.patch` SHA-256 `f8aab6be9be887000bfa57cf57f7e2865289bcb71a6b489a74006d3a150ebaa9`.
The clean-blob mode also passed on writer HEAD before the worktree changes. Injected apply exit 73 produced Python exit 1 and removed the temporary replay directory.
`python tools/ci/run_all.py` reported `ALL: PASS` in 11.53 s. Twelve checks and three analyzer stages ran. Seven suites passed 87 tests. Analyzer reported 0 violations and NuGet audit access emitted NU1900.
Offline Roslyn compiled Core, legacy Target, the Editor oracle and the fixture against staged assemblies. `git diff --check` and the assembly/package diff exited 0 with empty output.
Slot numstat is Hero +22/−15 (327 lines), observation +62 and meta +2, fixture +150 and meta +2. The pinned spec is 73 lines before controller Evidence, 53 above its 20-line reservation.

## Controller evidence pending

Run `pwsh -File tools/build/build.ps1 -Mode Tests` with Unity 6000.6.10f1 (40e81493c67d) and UTF 1.8.0 on Windows x64.
Record the tested and merged SHAs, fresh compilation log and EditMode XML with counts, durations and SHA-256 values, and exact candidate replay artifacts.
Verify merged oracle blobs against the tested blobs and reconcile the 20-line spec reservation. Human visual acceptance remains in PR-007A and PR-008B.
