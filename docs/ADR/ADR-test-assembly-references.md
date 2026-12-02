# Test assembly direct references

Status: Accepted
Decision reference: Khalid, 2026-12-02, supervision session, verbatim «اقبلها وكمل» (recorded in the supervisor STATE and the controller journal).

GDD §§14.4, 14.9; Architecture §3 and §10.1. Acceptance requires Khalid's recorded approval;
record its decision reference here when changing status to Accepted. This proposal changes no active gate.

Each test assembly has an explicit allowlist of direct internal edges. The current generator
`Assets/_Sandspire/Editor/Generators/FoundationLayout.cs` supplies the baseline:

| Source | Direct internal targets |
| --- | --- |
| Sandspire.Tests.Core | Sandspire.Foundation |
| Sandspire.Tests.PlayMode | Sandspire.Foundation, Sandspire.Gameplay.Unity |
| Sandspire.Tests.Editor | Sandspire.Foundation, Sandspire.Editor |

PR-006E creates `Assets/_Sandspire/Editor/Generators/TestAssemblyReferenceAllowlist.cs` for these
internal references and their line quotas. Each consuming row adds every new internal edge there,
including edges discovered during implementation, budgets its share in that file, and regenerates
outputs and fingerprints with the generator. External references remain in `FoundationLayout.cs`.
PR-005's checker and PR-006E's `FoundationChecks.CheckGraph` check every actual direct internal test
edge against its assembly's explicit list; membership is the test limit, not a numeric ceiling.
Production dependency checks and numeric ceilings, cycle and unknown-reference checks, and the ban on
production edges to tests remain in force. Test selection follows Architecture §10.1.
