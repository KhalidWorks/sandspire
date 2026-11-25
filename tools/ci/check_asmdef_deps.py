"""R2/R3/R9: assembly dependencies follow docs/ARCHITECTURE.md section 3."""
import json, pathlib, sys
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
errors, graph = [], {}
for f in pathlib.Path("Assets").rglob("*.asmdef"):
    d = json.loads(f.read_text(encoding="utf-8-sig"))
    name = d["name"]
    refs = {r for r in d.get("references", []) if r.startswith("Sandspire.")}
    graph[name] = refs
    if name in ALLOWED and not refs <= ALLOWED[name]:
        errors.append(f"{name} has forbidden refs: {sorted(refs - ALLOWED[name])}")
    internal = {r for r in refs if r not in ("Sandspire.Foundation", "Sandspire.Contracts")}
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
if not graph: print("note: no Sandspire asmdefs yet (expected before TASK-0001)")
print("asmdef_deps:", "FAIL" if errors else "PASS")
sys.exit(1 if errors else 0)
