# Sandspire — writer lessons (read before every task)

Every line is a real mistake with a clear fix (owner rule: repeated escalations with a clear fix are written here). The supervisor appends new lessons; writers must follow all of them.

1. Tests run always: never gate a test on an environment variable, never Ignore/skip/Explicit a test to make CI pass.
2. Time in tests: never assert after a fixed wall-clock wait; inject the clock (FixedStepClock / IUtcClock per docs/CONTRACTS.md) or wait on an observable event with a bounded deadline.
3. Determinism: follow the full banned list in docs/CONTRACTS.md (UnityEngine.Random, UnityEngine.Time, System.Random, threads, Task, Guid.NewGuid, DateTime/DateTimeOffset now, Stopwatch, TickCount, GetHashCode outside overrides, and more). Never enumerate Dictionary/HashSet in simulation code (no foreach, no LINQ); only Ordered.CopyKeys may, once PR-011 builds it.
4. PR size: stay within the cap in docs/PR_PLAN.md; if the work is bigger, stop and report "needs slicing" instead of exceeding it.
5. Libraries: use only the libraries listed for the task in docs/PR_PLAN.md and permitted by docs/DEPENDENCIES.md (including its per-asmdef limits and forbidden list); .NET BCL subject to lesson 3. If you need anything else, stop and report NEEDS_LIBRARY.
6. Unity assets: every new asset or folder under Assets/ needs its .meta file committed; never change an existing GUID.
7. PlayerSettings changed in Editor code must also be committed in ProjectSettings/ProjectSettings.asset exactly as Unity writes it; the trusted build fails if a build changes any tracked file.
8. Android: ARM64 only (Unity 6.6 removed x86_64); keep Vulkan with the OpenGL ES 3 fallback; minimum SDK 26 (Unity 6.6 floor, ADR-0002).
9. Editor-only code lives in an Editor assembly; Android-only code (#if UNITY_ANDROID && !UNITY_EDITOR) must still compile in the Editor (guard the body, not the whole type).
10. Generated files are never edited by hand: change the generator and regenerate (for docs/PR_PLAN.md: edit tools/plan/plan.py, then run tools/plan/render.py).
11. Finished work must reach the PR: if a check or hook fails, say exactly why in your final output instead of stopping silently.
12. No GitHub Actions or other cloud CI files (.github/workflows) - owner rule until the go/no-go decision. This overrides the GitHub Actions part of PR-005 in docs/PR_PLAN.md: drop it, keep the local checks.
