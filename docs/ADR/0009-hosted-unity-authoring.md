# ADR-0009: Bounded hosted Unity asset authoring

- Date: 2027-01-01
- Amended: 2027-01-02, corrected workflow delivery, timing and measured results
- Status: Accepted by the owner
- Scope: PR-005AU, PR-005AV, PR-025D, PR-025B, PR-025C and the existing protected Android workflows

## Decision

On 1 January 2027 the owner approved a hosted route that lets the Unity Editor write serialized assets, and one licensed authoring attempt each for PR-025D, PR-025B and PR-025C. PR-005AU delivers its workflow, `.github/workflows/unity-author.yml`. PR-005AV replaces that file with the corrected workflow; nothing is dispatched before PR-005AV is merged.
PR-025D is the first implemented contract. PR-025B and PR-025C need their own reviewed recipe, inputs and exact output contract before any dispatch.

This ADR changes an approved rule. For the routes named here, and only for them, it supersedes the deferral of other cloud CI files in lesson 12 of `docs/LESSONS.md` and in `docs/ADR/hosted-unity-editmode.md`.
Both files keep their present bytes, because the controller binds merge evidence to them; lesson 12 takes up this decision at the next reviewed release of that reader. Every other restriction of lesson 12 stays: Unity never runs on the owner PC, writer pull requests never change `.github/`, and all remaining cloud CI stays deferred.

It also records authority that exists already. `.github/workflows/unity-android.yml` was delivered by PR-008CQ and corrected by PR-008CU and PR-008CW. `.github/workflows/unity-android-worker-audit.yml` is the unlicensed audit of PR-008CT and PR-008CV. Both came through protected controller delivery with the owner's approval and keep their own qualification and controls.

## Operation

- The controller alone dispatches the pinned workflow, on protected main. Outside a staffed window the controller route is off, the provider variable is absent and the workflow is disabled.
- A window opens for 30 minutes, for one owner-keyed attempt bound to the exact source, tree, base, plan receipt, spec, claim generation, recipe, outputs and installed workflow. An ambiguous submission consumes the key. There is no second attempt without a new owner decision.
- Other licensed allocations and merges wait during the window. The attempt uses the shared hosted seat, the daily occupancy cap, the kill switch and the independent deadline guard.
- The job has 65 minutes from its start. The Editor budget of 24 minutes starts after installation, and 20 minutes stay reserved for teardown, licence return, the seat receipt and the result uploads.
- The runner is single use, with the pinned Editor, installer and licensing client. Credentials exist only in the trusted activation step, under the main-only `Unity ID` environment. The Editor runs as an unprivileged account without outbound access, on audited package inputs.
- A verified licence return precedes intake. An uncertain allocation or return holds or quarantines the seat until the existing recovery proves its release.

## Result

- The request names every output path with its operation, prior blob and budgets in bytes and changed lines.
  Missing, unchanged, extra or oversized output blocks the handoff unless the owner accepts the measured result through a keyed decision bound to the attempt, request, artifact, result commit and tree, deviations and approved successor spec, after a verified licence return and an authenticated archive intake.
  Changes to protected paths, package drift or a missing proof of licence return leave the archive as evidence only. A rewrite of an unrelated ProjectSettings asset that changes line endings alone is left out of the result.
- PR-025D's outputs are the localization, panel, text, font and string table assets under `Assets/_Sandspire/Runtime/UI/Localization/`, the Addressables settings under `Assets/AddressableAssetsData/`, their `.meta` files, `Assets/Scenes/Ascent.unity` and `ProjectSettings/EditorBuildSettings.asset`, as listed in its task spec.
  Scripts, UXML, USS, the theme, the font, its licence and their `.meta` files are reviewed writer inputs.
- PR-025D alone may change up to 2,000 lines, because the Editor serializes most of them.
- The owner reviews the actual difference between source and result and authorizes intake by an authenticated readback of attempt, request, result commit and tree. The ordinary gate, exact-head reviews, hosted EditMode and the row's device acceptance follow unchanged.
- After each window the route is turned off, the attempt is settled and the staging branch is deleted; the sealed evidence stays. The route retires when the three attempts are used or the owner ends it.

## Font for PR-025D

PR-025D may bundle the unmodified Noto Naskh Arabic Regular 2.021 as `Arabic.ttf` (291980 bytes, SHA-256 `c9a039ce48a477243c1eb7d561b13de115cfd651d8a83fa42e2f4d63c2e11b00`),
together with its complete SIL Open Font License 1.1 text as `Arabic-OFL.txt` (4382 bytes, SHA-256 `a7a5a25eb188bf1cd96982030d53e23c33485c69b1044a562254226857ee13af`), from the official release `NotoNaskhArabic-v2.021` of `notofonts/arabic`. This is a content asset. The closed package list in `docs/DEPENDENCIES.md` does not change.

## Consequences

Serialized assets come from the Editor and not from hand-written YAML. Each authoring attempt costs one Personal activation and pauses other licensed checks for its window. A failed attempt returns to the owner.
