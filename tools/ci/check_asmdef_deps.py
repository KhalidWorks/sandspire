"""R2/R3/R9: assembly dependencies follow docs/ARCHITECTURE.md section 3."""
import json, pathlib, sys
F = {"Mirage.Movement","Mirage.Combat","Mirage.Skills","Mirage.Enemies","Mirage.Bosses","Mirage.Rooms","Mirage.Economy","Mirage.Progression","Mirage.Runs"}
ALLOWED = {  # docs/ARCHITECTURE.md section 3
    "Mirage.Foundation": set(),
    "Mirage.Contracts": {"Mirage.Foundation"},
    "Mirage.Movement": {"Mirage.Foundation", "Mirage.Contracts"},
    "Mirage.Combat": {"Mirage.Foundation", "Mirage.Contracts", "Mirage.Movement"},
    "Mirage.Skills": {"Mirage.Foundation", "Mirage.Contracts", "Mirage.Combat"},
    "Mirage.Enemies": {"Mirage.Foundation", "Mirage.Contracts", "Mirage.Combat"},
    "Mirage.Bosses": {"Mirage.Foundation", "Mirage.Contracts", "Mirage.Combat"},
    "Mirage.Rooms": {"Mirage.Foundation", "Mirage.Contracts"},
    "Mirage.Economy": {"Mirage.Foundation", "Mirage.Contracts"},
    "Mirage.Progression": {"Mirage.Foundation", "Mirage.Contracts", "Mirage.Economy"},
    "Mirage.Runs": {"Mirage.Foundation", "Mirage.Contracts"} | F - {"Mirage.Runs"},  # orchestrator, max 6 (checked below)
    "Mirage.Content": {"Mirage.Foundation", "Mirage.Contracts"},
    "Mirage.Gameplay.Unity": {"Mirage.Foundation", "Mirage.Contracts", "Mirage.Content"} | F,
    "Mirage.Presentation": {"Mirage.Foundation", "Mirage.Contracts"},
    "Mirage.UI": {"Mirage.Foundation", "Mirage.Contracts"},
    "Mirage.Infrastructure": {"Mirage.Foundation", "Mirage.Contracts", "Mirage.Economy"},
}
MAX_REFS = {"Mirage.Runs": 6, "Mirage.Gameplay.Unity": 10, "Mirage.Presentation": 6, "Mirage.UI": 6, "Mirage.Infrastructure": 6}
PURE = {"Mirage.Foundation", "Mirage.Contracts", "Mirage.Content"} | F  # must set noEngineReferences
errors, graph = [], {}
for f in pathlib.Path("Assets").rglob("*.asmdef"):
    d = json.loads(f.read_text(encoding="utf-8-sig"))
    name = d["name"]
    refs = {r for r in d.get("references", []) if r.startswith("Mirage.")}
    graph[name] = refs
    if name in ALLOWED and not refs <= ALLOWED[name]:
        errors.append(f"{name} has forbidden refs: {sorted(refs - ALLOWED[name])}")
    internal = {r for r in refs if r not in ("Mirage.Foundation", "Mirage.Contracts")}
    if name in ALLOWED and len(internal) > MAX_REFS.get(name, 4):
        errors.append(f"{name} has {len(internal)} internal refs (max {MAX_REFS.get(name, 4)})")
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
