"""R2/R3/R9: assembly dependencies follow docs/ARCHITECTURE.md section 3."""
import json, pathlib, sys
ALLOWED = {
    "Mirage.Contracts": set(),
    "Mirage.Core": {"Mirage.Contracts"},
    "Mirage.Content": {"Mirage.Contracts"},
    "Mirage.Gameplay": {"Mirage.Core", "Mirage.Contracts", "Mirage.Content"},
    "Mirage.Presentation": {"Mirage.Contracts"},
    "Mirage.UI": {"Mirage.Contracts"},
    "Mirage.Infrastructure": {"Mirage.Core", "Mirage.Contracts"},
}
PURE = {"Mirage.Contracts", "Mirage.Core"}  # must set noEngineReferences
errors, graph = [], {}
for f in pathlib.Path("Assets").rglob("*.asmdef"):
    d = json.loads(f.read_text(encoding="utf-8-sig"))
    name = d["name"]
    refs = {r for r in d.get("references", []) if r.startswith("Mirage.")}
    graph[name] = refs
    if name in ALLOWED and not refs <= ALLOWED[name]:
        errors.append(f"{name} has forbidden refs: {sorted(refs - ALLOWED[name])}")
    if name in PURE and not d.get("noEngineReferences", False):
        errors.append(f"{name} must set noEngineReferences=true")
def cyc(n, seen):
    if n in seen: return True
    return any(cyc(m, seen | {n}) for m in graph.get(n, ()))
for n in graph:
    if cyc(n, set()) and n not in [e.split()[0] for e in errors]:
        errors.append(f"cycle involving {n}")
for e in errors: print("FAIL", e)
if not graph: print("note: no Mirage asmdefs yet (expected before TASK-0001)")
print("asmdef_deps:", "FAIL" if errors else "PASS")
sys.exit(1 if errors else 0)
