"""R2/R3/R9: assembly dependencies follow docs/ARCHITECTURE.md section 3."""
import json, pathlib, sys, re
F = {"Sandspire.Movement","Sandspire.Combat","Sandspire.Skills","Sandspire.Enemies","Sandspire.Bosses","Sandspire.Rooms","Sandspire.Economy","Sandspire.Progression","Sandspire.Runs"}
ALLOWED = {  # docs/ARCHITECTURE.md section 3
    "Sandspire.Foundation": set(),
    "Sandspire.Contracts": {"Sandspire.Foundation"},
    "Sandspire.Movement": {"Sandspire.Foundation", "Sandspire.Contracts"},
    "Sandspire.Combat": {"Sandspire.Foundation", "Sandspire.Contracts", "Sandspire.Movement"},
    "Sandspire.Skills": {"Sandspire.Foundation", "Sandspire.Contracts", "Sandspire.Combat"},
    "Sandspire.Enemies": {"Sandspire.Foundation", "Sandspire.Contracts", "Sandspire.Combat"},
    "Sandspire.Bosses": {"Sandspire.Foundation", "Sandspire.Contracts", "Sandspire.Combat"},
    "Sandspire.Rooms": {"Sandspire.Foundation", "Sandspire.Contracts"},
    "Sandspire.Economy": {"Sandspire.Foundation", "Sandspire.Contracts"},
    "Sandspire.Progression": {"Sandspire.Foundation", "Sandspire.Contracts", "Sandspire.Economy"},
    "Sandspire.Runs": {"Sandspire.Foundation", "Sandspire.Contracts"} | F - {"Sandspire.Runs"},  # orchestrator, max 6 (checked below)
    "Sandspire.Content": {"Sandspire.Foundation", "Sandspire.Contracts"},
    "Sandspire.Gameplay.Unity": {"Sandspire.Foundation", "Sandspire.Contracts", "Sandspire.Content"} | F,
    "Sandspire.Presentation": {"Sandspire.Foundation", "Sandspire.Contracts"},
    "Sandspire.UI": {"Sandspire.Foundation", "Sandspire.Contracts"},
    "Sandspire.Infrastructure": {"Sandspire.Foundation", "Sandspire.Contracts", "Sandspire.Economy"},
}
MAX_REFS = {"Sandspire.Runs": 6, "Sandspire.Gameplay.Unity": 10, "Sandspire.Presentation": 6, "Sandspire.UI": 6, "Sandspire.Infrastructure": 6}
PURE = {"Sandspire.Foundation", "Sandspire.Contracts", "Sandspire.Content"} | F  # must set noEngineReferences
root = pathlib.Path(sys.argv[1]).resolve() if len(sys.argv) > 1 else pathlib.Path(__file__).resolve().parents[2]
errors, graph = [], {}
TESTS = {"Sandspire.Tests.Core", "Sandspire.Tests.PlayMode", "Sandspire.Tests.Editor"}
policy_path = root / "Assets/_Sandspire/Editor/Generators/TestAssemblyReferenceAllowlist.cs"
entry = r'"(Sandspire\.Tests\.(?:Core|PlayMode|Editor))\|(Sandspire\.[A-Za-z0-9.]+)\|(PR-[A-Za-z0-9]+)\|([1-9][0-9]*)",'
try:
    policy = policy_path.read_text(encoding="utf-8")
    header = (r'namespace Sandspire\.Editor\.Generators\s*\{\s*//[^\n]*\ninternal static class '
              r'TestAssemblyReferenceAllowlist\s*\{\s*internal static readonly string\[\] Entries =\s*\{')
    body = re.fullmatch(header + r'(.*?)\s*\};\s*\}\s*\}\s*', policy, re.S)
    if not body or not re.fullmatch(r'(?:\s*' + entry + r')*\s*', body.group(1)):
        raise ValueError("malformed policy")
    rows = re.findall(entry, body.group(1))
    edges = [(source, target) for source, target, _, _ in rows]
    if len(edges) != len(set(edges)):
        raise ValueError("duplicate policy edge")
    allowed_test_edges = set(edges)
except (OSError, UnicodeError, ValueError) as exc:
    errors.append(f"test reference policy {policy_path}: {exc}")
    allowed_test_edges = set()
definitions, guids = {}, {}
for f in sorted(p for directory in ("Assets", "Packages") for p in (root / directory).rglob("*.asmdef")):
    try:
        data = json.loads(f.read_text(encoding="utf-8-sig"))
        definitions.setdefault(data["name"], []).append((f, data))
        meta = pathlib.Path(str(f) + ".meta")
        if meta.exists():
            match = re.search(r"^guid:\s*(\S+)", meta.read_text(encoding="utf-8-sig"), re.M)
            if match:
                guids.setdefault(match.group(1).lower(), []).append(data["name"])
    except (OSError, ValueError, KeyError) as exc:
        errors.append(f"{f}: invalid asmdef: {exc}")
for name, entries in sorted(definitions.items()):
    if len(entries) != 1:
        errors.append(f"{name}: ambiguous assembly definition")
for guid, names in sorted(guids.items()):
    if len(names) != 1:
        errors.append(f"GUID:{guid}: ambiguous assembly GUID")
for name, entries in sorted(definitions.items()):
    for f, d in entries:
        refs = set()
        for ref in d.get("references", []):
            if ref.upper().startswith("GUID:"):
                targets = guids.get(ref[5:].lower(), [])
                if len(targets) != 1:
                    errors.append(f"{f}: unresolved or ambiguous reference {ref}")
                    continue
                ref = targets[0]
            if ref.startswith("Sandspire."):
                refs.add(ref)
                if len(definitions.get(ref, [])) != 1:
                    errors.append(f"{f}: missing or ambiguous internal reference {ref}")
        graph.setdefault(name, set()).update(refs)
        if "_Sandspire" in f.parts and name.startswith("Sandspire.") and name not in ALLOWED and name not in {
            "Sandspire.Composition", "Sandspire.Editor", "Sandspire.Tests.Core",
            "Sandspire.Tests.PlayMode", "Sandspire.Tests.Editor"
        }:
            errors.append(f"{f}: unknown Sandspire assembly")
        test_refs = {ref for ref in refs if ref.startswith("Sandspire.Tests.")}
        if name.startswith("Sandspire.") and not name.startswith("Sandspire.Tests.") and test_refs:
            errors.append(f"{f}: production assembly references tests: {sorted(test_refs)}")
        if name in TESTS:
            for ref in sorted(refs):
                if (name, ref) not in allowed_test_edges:
                    errors.append(f"{f}: {name} -> {ref}: missing test reference policy membership")
        if name in ALLOWED and not refs <= ALLOWED[name]:
            errors.append(f"{f}: forbidden refs: {sorted(refs - ALLOWED[name])}")
        internal = refs - {"Sandspire.Foundation", "Sandspire.Contracts"}
        if name in ALLOWED and len(internal) > MAX_REFS.get(name, 4):
            errors.append(f"{f}: {len(internal)} internal refs (max {MAX_REFS.get(name, 4)})")
        if name in PURE and d.get("noEngineReferences") is not True:
            errors.append(f"{f}: {name} must set noEngineReferences=true")
def cyc(n, seen):
    if n in seen:
        return True
    return any(cyc(m, seen | {n}) for m in graph.get(n, ()))
for n in sorted(graph):
    if cyc(n, set()):
        errors.append(f"{n}: dependency cycle")
for error in sorted(errors):
    print("FAIL", error)
if not graph:
    print("note: no Sandspire asmdefs yet (expected before TASK-0001)")
print("asmdef_deps:", "FAIL" if errors else "PASS")
sys.exit(1 if errors else 0)
