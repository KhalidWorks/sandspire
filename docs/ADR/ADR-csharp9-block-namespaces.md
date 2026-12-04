# C# 9 block-scoped namespaces

- Date: 2026-12-04
- Status: Accepted
- Decision reference: Khalid, 2026-12-04, supervision session, verbatim «نعم» (recorded in the supervisor STATE and the controller journal).
- Affected GDD section: None.

## Context

- The Unity 6 compiler used by the project runs at C# 9. A file-scoped namespace failed the gate with error CS8773
  "Feature 'file-scoped namespace' is not available in C# 9.0" (PR-006EAA, gate attempt 7febfe5c90fbb40ccd465a37, head b50502f).
- All 9 existing C# files on main use block-scoped namespaces. None use the file-scoped form.

## Decision

Until the project's C# language version is raised above 9, every C# file uses a block-scoped namespace
(`namespace Sandspire.X.Y { ... }`). This ADR suspends the "file-scoped namespaces" item of
[Architecture section 8](../ARCHITECTURE.md#8-التسمية-والأسلوب) for that period only.
All other section 8 naming and style rules remain in force. Reviewers must not raise block-scoped namespaces as a finding.

## Alternatives

None.

## Consequences

When LangVersion is raised in a later, separate task, that task decides whether to migrate to file-scoped namespaces
and supersedes this ADR. No balance, gameplay or dependency change.
