# Local C# metrics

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
