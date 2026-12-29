"""R7: content ids in Content/Data are unique and well-formed."""
import json, pathlib, re, sys
PATTERNS = re.compile(r"^(T(0[1-9]|10)|E(0[1-9]|1\d|2[0-8])|[MB](0[1-9]|10)|[LFIDS]0[1-8]|SYN(0[1-9]|1[0-2])|W0[1-6]|ARM0[0-3]|C0[1-6]|A(0[1-9]|[12]\d|3[0-6])|T(0[1-9]|10)-(0[1-9]|1[0-2]))$")
def main():
    root = pathlib.Path("Assets/_Sandspire/Content/Data")
    seen, errors = {}, []
    for f in root.rglob("*.json") if root.exists() else []:
        d = json.loads(f.read_text(encoding="utf-8-sig"))
        i = d.get("id")
        if i is None: continue
        if not PATTERNS.match(i): errors.append(f"{f}: bad id {i}")
        if i in seen: errors.append(f"{f}: duplicate id {i} (also {seen[i]})")
        seen[i] = f
    for e in errors: print("FAIL", e)
    print("content_ids:", "FAIL" if errors else "PASS", f"({len(seen)} ids)")
    sys.exit(1 if errors else 0)


if __name__ == "__main__":
    main()
