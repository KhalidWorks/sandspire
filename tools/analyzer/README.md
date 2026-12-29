# Local C# analyzer

Run `dotnet restore tools/analyzer/Analyzer.csproj --locked-mode` followed by
`dotnet run --project tools/analyzer/Analyzer.csproj --no-restore -- .`.
All C# beneath Assets is project-owned; there are currently no third-party source
paths to exclude. Syntax errors fail analysis. Roslyn parses the default set of
preprocessor symbols: inactive branches are not measured. Methods, constructors,
and local functions are measured independently. Primary constructors use the
five-parameter constructor limit. Operators, accessors, lambdas,
and anonymous methods are excluded, including their decisions from their enclosing
function. A function's body span includes its braces or expression, inclusive.

Cyclomatic starts at 1; each if, loop, catch, ternary, switch label or switch
expression arm and each `&&`, `||`, `??`, `??=`, pattern `and` or `or` adds 1. Cognitive starts at 0;
each if, loop, catch, ternary or switch adds 1 plus its enclosing branch depth;
each `&&`, `||`, `??`, `??=`, pattern `and` or `or` adds 1. A switch's labels add no cognitive cost.
For example `if (a && b)` is cyclomatic 3, cognitive 2; an if inside
another if is cyclomatic 3, cognitive 3. A switch with two labels is
cyclomatic 3, cognitive 1. Local function bodies do not contribute to the parent.
For example `for (;;) { while (a) {} }` is cyclomatic 3, cognitive 3;
`foreach (var x in xs) {}` and `do {} while (a)` each add 1 to both scores.

Only explicitly declared fields count, including static and each variable in a
declaration. Partial types are grouped by namespace, containing types and nearest
asmdef or asmref assembly name (or Unity's default Editor/runtime assembly). Nested types are separate.
A type gets the 20-field exception only if named with suffix `Dto` or `DTO`, or
is a record, and all its parts contain only fields, auto-properties, nested types or delegates. Other classes have a 12-field limit.

`baseline.txt` records existing violations as path, declaration, metric and actual
value separated by `|`. New violations and increases fail. Remove an entry when
its violation is fixed. Diagnostics are sorted by path, line, declaration, metric.

## Known limits

Supervisor waiver, 2026-11-27: inactive preprocessor branches and complexity in
lambdas, accessors and operators are not analyzed. Field-like
events are excluded.

## Assembly boundaries (Architecture §§2–3, 8)

The analyzer checks top-level types under `Assets/_Sandspire` against their nearest
asmdef or asmref owner and feature directory. Namespaces may extend the assembly
or feature root. Generated C# is checked too; legacy sources outside that tree
are excluded. Pure assemblies, including Content, reject syntactic UnityEngine and UnityEditor
names and imports, including aliases. The asmdef checker validates references,
GUIDs, cycles, limits and noEngineReferences independently of Unity.

Only default preprocessor branches are parsed. Reviewers must inspect inactive
branches, indirect or unresolved engine aliases and source ownership when adding
assemblies or asmrefs. These checks do not compile the project or prove API use
through external wrappers; review those dependencies separately.

## Simulation determinism (PR-005A, Contracts §1 and owner decision 6)

The existing `python tools/ci/run_all.py` entry point runs the analyzer and
propagates its failure. Determinism findings are ordered by repository-relative
path, physical line, rule and message. The metrics baseline applies to metrics.
`DET001` flags forbidden APIs, `DET002` flags hashing outside a genuine override
of the object GetHashCode slot, and `DET003` flags unordered enumeration.
`DET901` reports active compiler errors and fails the check. `DET900` identifies
inactive text or dynamic dispatch for manual review and leaves the exit code
to the automated checks. A syntax or assembly ownership failure can terminate
analysis earlier with a nonzero exit.

**Ownership.** The nearest asmdef or asmref determines coverage for source under
Assets and embedded Packages. The same twelve pure owners as the boundary check
are included, plus Gameplay.Unity files except the path and source fingerprints pinned by PR-008B. This includes
feature Unity folders redirected by asmref, command input, collision candidates
and spawning. To add an adapter, place it under that asmdef or an asmref to it,
and show its entry points, data flow and ownership in review. If a simulation
entry point lives under another owner, review it explicitly and update the
coverage boundary when introducing it. Keep elapsed time sampling at the
composition boundary and pass elapsed time as an input.

**Binding.** Roslyn builds one analysis compilation from active covered source
and binds names and operations against the pinned .NET runtime metadata. By
default it also loads Unity modules staged in
`/opt/sandspire-libs/unity-builtin/Managed/UnityEngine` when present. Set
`SANDSPIRE_ANALYZER_REFERENCES` to replace that Unity metadata list with absolute,
OS path separator-delimited DLL paths from the pinned Unity installation and
other approved dependencies. The Unity symbol fixtures use metadata emitted
in memory by Roslyn and run on any machine with the pinned SDK. The analysis compilation combines covered owners for source resolution.
Check assembly visibility, package metadata, Unity compiler options and
platform-specific binding in the actual Unity build. Active unresolved symbols
fail. Provide the correct references and run again.

Existing generated C# under covered owners is scanned as ordinary source. Run
the approved generators before analysis and review their inputs and freshly
generated output. Roslyn does not run Unity importers or source generators here.
Only the default preprocessor configuration is scanned. For each DET900
inactive region, list the relevant editor/player and platform defines, inspect
the source in each branch, and verify its symbols and operations in that Unity
configuration. For dynamic calls, reflection and unresolved or external
symbols, resolve the receiver and target in the actual build and trace delegated
work to its API calls. Record the path, configuration and result in the PR review.

**Enumeration.** Roslyn follows typed receivers, conversions, dictionary views,
conditional and switch expressions, and local and field initializers and writes
in covered source. Origins include direct pattern bindings, coalescing assignment,
and deconstruction of tuple expressions. LINQ checks sequence inputs and explicit
lambda returns from SelectMany collection selectors, including translated queries.
Each traced write is a possible origin regardless of its
position in control flow. A finding can therefore include an origin that cannot
reach a particular use. Only the body of the sole static CopyKeys method on the
top-level Sandspire.Foundation.Ordered static type owned by Foundation receives
the enumeration exception. This checkout has no such implementation. Nested
functions, callers, and other rules remain subject to analysis.

For interface-typed inputs or views whose sources the analyzer cannot follow,
trace aliases through parameters, properties, return values, wrappers, ref/out,
delegates, tuple variables, custom Deconstruct methods and external libraries.
Check deferred queries and where enumeration
actually runs, including custom extension methods, constructors, and iterator
wrappers. Verify each sort comparator orders every pair of distinct candidates
with stable tie-breakers, such as time of impact followed by stable entity ID.
Exercise permutations and equal primary keys where the ordering could fail
silently. Review command arrival order, collision candidate order and spawn
order across the adapter boundary. Trace animation and presentation callbacks
through their subscribers and verify that hit, death, reward and room-clear
decisions are made by simulation code. Record the paths and findings, including
any gaps that still need a Unity build or generated output.

## Package namespace ownership (ADR-0005)

Package diagnostics fail independently of the metrics baseline. The rule scans
`Assets` and policy-listed embedded packages whose package manifest matches.
The nearest asmdef or asmref determines the owner, with the existing Unity
default runtime and Editor owners as fallback. Explicit namespace chains are
checked by segment even when their target cannot resolve.

Roslyn binds names in one analysis compilation per owner, including ordinary,
global and static imports, aliases, and members on inferred receivers. The
default metadata comes from the pinned .NET runtime and staged Unity engine
modules when present. Use `SANDSPIRE_ANALYZER_REFERENCES` to replace the staged
module list with OS path separator-delimited absolute DLL paths from the pinned
Unity build, including the approved packages and their dependencies. The local
compilation includes sibling source from the same owner. Supply compiled Unity
assemblies for cross-owner dependencies.

Binding runs with no preprocessor symbols and with each otherwise inactive
branch forced alongside its enclosing branches. Each variant changes one
file and keeps unrelated conditional groups at their default settings. Review
combinations spanning independent conditional groups or files in Unity.
Unresolved and ambiguous symbols receive the explicit-name check. Review their
actual targets in the compiled Editor and relevant player configurations,
including assembly visibility, defines, dynamic calls and external wrappers.
Use matching Unity DLLs and re-run the analyzer after resolving metadata gaps.

PR-008B removed both 0.2 package waivers. Gameplay.Unity owns Input System use.

The startup-only adapter at `Assets/_Sandspire/Runtime/Gameplay.Unity/Build/BuildShaReader.cs`
must be owned by `Sandspire.Gameplay.Unity`. The top-level static
`Sandspire.Gameplay.Unity.Build.BuildShaReader` may name BCL `Task<TResult>`,
including its namespace qualifiers, and use an ordinary `using System.Threading.Tasks;`
in its declaration context. Alias, static and global imports, nongeneric Task,
Task members (including inherited members) and other threading APIs remain banned.
Type arguments, other declarations, compiler errors, inactive and dynamic source, and all other determinism checks still apply.

### Fast checks without Unity references

On GitHub Actions, Gameplay.Unity can report DET902 when the effective compilation
resolves neither a Unity engine assembly nor `Unity.InputSystem`. With
`SANDSPIRE_ANALYZER_REFERENCES` unset, determinism analysis uses the staged
engine modules and the mounted `unity-packages/1.20.1/Unity.InputSystem.dll`
under `/opt/sandspire-libs`, when present. An empty override selects only BCL
references. A nonempty override replaces the staged list with OS-separated
absolute DLL paths. Empty entries and invalid DLLs are fatal. Local runs and
runs with any engine or Input System metadata use strict compiler diagnostics.
Pure owners stay strict.

Roslyn binds the source again against a small surface of pinned built-in APIs
and the EnhancedTouch adapter signatures from Input System 1.20.1. The touch
surface covers Enable/Disable, active touch count, indexing and enumeration,
typed finger event subscription and removal, and reads of finger index,
current touch, touch ID, package phase and built-in Vector2 positions.
An eligible compiler error becomes DET902 when the second binding removes it
and identifies a Unity origin at the affected use. DET902 means "not verified here".
Each entry includes a relative path, line, compiler ID and reason. The analyzer
counts these entries separately from violations.

Both bindings are checked for determinism, including Time and Random and Unity
types reached through another owner. Metrics, ownership and package namespace
checks still run. Downstream compiler errors and unsupported uses remain fatal.

The reduced binding pass can accept source that real Unity metadata rejects.
Overload resolution, pattern reachability, constraints and ambiguity are known
and accepted limits of the reduced pass. The reference-backed local gate and
hosted Unity compile are both required before merge and decide these cases.

For the reference-backed run, set `SANDSPIRE_ANALYZER_REFERENCES` to the absolute
paths of the pinned Unity DLLs, joined by the OS path separator, and run
`python3 tools/ci/run_all.py`.
