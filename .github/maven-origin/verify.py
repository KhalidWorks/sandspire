"""Hash each file at the official Maven repositories and compare it with the seed inventory. No credentials."""
import hashlib, json, sys, time, urllib.error, urllib.request
from concurrent.futures import ThreadPoolExecutor
BASES = ("https://dl.google.com/dl/android/maven2/", "https://repo.maven.apache.org/maven2/", "https://plugins.gradle.org/m2/")

def fetch(url):
    for attempt in range(4):
        try:
            digest = hashlib.sha256()
            with urllib.request.urlopen(urllib.request.Request(url, headers={"User-Agent": "maven-origin-check"}), timeout=60) as reply:
                while chunk := reply.read(1 << 20):
                    digest.update(chunk)
            return digest.hexdigest()
        except urllib.error.HTTPError as error:
            if error.code in (403, 404):
                return None
        except (OSError, urllib.error.URLError):
            pass
        time.sleep(2 ** attempt)
    return "unreadable"

def check(item):
    path, _, expected = item.rpartition(" ")
    group, artifact, version, _, name = path.split("/")
    seen = {}
    for base in BASES:
        url = f"{base}{group.replace('.', '/')}/{artifact}/{version}/{name}"
        found = fetch(url)
        if found == expected:
            return item, {"repository": url, "sha256": expected}, None
        seen[url] = found
    return item, None, seen

items = open(sys.argv[1]).read().split("\n")[:-1]
with ThreadPoolExecutor(8) as pool:
    results = list(pool.map(check, items))
good = {item: origin for item, origin, _ in results if origin}
bad = {item: seen for item, origin, seen in results if not origin}
json.dump(good, open("maven.json", "w"), indent=1, sort_keys=True)
json.dump(bad, open("unverified.json", "w"), indent=1, sort_keys=True)
print(len(items), "files,", len(good), "verified,", len(bad), "not verified")
for item, seen in bad.items():
    print(item, seen)
