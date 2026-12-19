"""Verify ownership of project scripts across the two source roots before compiling."""
import json
from pathlib import Path
import sys

root = Path(__file__).resolve().parents[2]
assets = root / "Assets"
sources = [assets / "BattleSpiritsCrossover/Scripts", assets / "Scripts/BattleSpirits"]
definitions = {}
by_guid = {}
owners = {}
for path in assets.rglob("*.asmdef"):
    data = json.loads(path.read_text(encoding="utf-8-sig"))
    name = data["name"]
    guid = next(line.split()[1] for line in Path(str(path)+".meta").read_text().splitlines() if line.startswith("guid:"))
    by_guid["GUID:"+guid] = name
    definitions[name] = data
    owners[path.parent] = name
for path in assets.rglob("*.asmref"):
    ref = json.loads(path.read_text(encoding="utf-8-sig"))["reference"]
    name = by_guid.get(ref, ref)
    if name not in definitions or path.parent in owners:
        sys.exit(f"Invalid or conflicting reference: {path}")
    owners[path.parent] = name
editor = definitions["BSC.Editor"]
if editor["includePlatforms"] != ["Editor"] or "BSC.Runtime" not in editor["references"]:
    sys.exit("BSC.Editor must target Editor only and reference BSC.Runtime")
groups = {"BSC.Runtime": [], "BSC.Editor": []}
for source in sources:
    for path in sorted(source.rglob("*.cs")):
        owner = next((owners[d] for d in path.parents if d in owners), "Assembly-CSharp")
        expected = "BSC.Editor" if "Editor" in path.relative_to(source).parts else "BSC.Runtime"
        if owner != expected:
            sys.exit(f"{path.name}: expected {expected}, found {owner}")
        groups[owner].append(path)
if "--runtime" in sys.argv:
    print(*groups["BSC.Runtime"], sep="\n")
else:
    for name, paths in groups.items():
        print(name, len(paths), "scripts")
