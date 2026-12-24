"""Check project assembly boundaries without relying on a hand-picked list of scripts."""
import argparse
import json
from pathlib import Path

root = Path(__file__).resolve().parents[2]
assets = root / "Assets"
sources = [assets / "Scripts/BattleSpiritsCrossover", assets / "Scripts/BattleSpirits"]
runtime, editor = "BSC.Runtime", "BSC.Editor"
parser = argparse.ArgumentParser(description=__doc__)
mode = parser.add_mutually_exclusive_group()
mode.add_argument("--runtime", action="store_true")
mode.add_argument("--editor", action="store_true")
args = parser.parse_args()


def check(ok, message):
    if not ok:
        raise SystemExit(message)


def read(path):
    return json.loads(path.read_text(encoding="utf-8-sig"))


def guid(path):
    meta = Path(str(path) + ".meta")
    check(meta.is_file(), f"Missing {meta}")
    value = next((line.partition(":")[2].strip() for line in meta.read_text().splitlines()
                  if line.startswith("guid:")), "")
    check(len(value) == 32 and all(c in "0123456789abcdef" for c in value), f"Invalid GUID in {meta}")
    return "GUID:" + value


definitions, by_guid, owners = {}, {}, {}
for path in assets.rglob("*.asmdef"):
    data = read(path)
    name = data["name"]
    key = guid(path)
    check(name not in definitions and key not in by_guid and path.parent not in owners,
          f"Conflicting definition: {path}")
    by_guid[key] = name
    definitions[name] = data
    owners[path.parent] = name
for path in assets.rglob("*.asmref"):
    guid(path)
    ref = read(path)["reference"]
    name = by_guid.get(ref, ref)
    check(name in definitions and path.parent not in owners, f"Invalid or conflicting reference: {path}")
    owners[path.parent] = name

packages = read(root / "Packages/manifest.json")["dependencies"]
for dependency in ("com.unity.addressables", "com.esotericsoftware.spine.spine-csharp", "com.esotericsoftware.spine.spine-unity", "com.unity.inputsystem", "com.unity.ugui", "com.unity.modules.video",
                   "com.unity.modules.unitywebrequestaudio", "com.unity.modules.imageconversion",
                   "com.unity.modules.audio", "com.unity.modules.animation", "com.unity.modules.particlesystem"):
    check(dependency in packages, f"Missing {dependency}")
for name, required in [(runtime, {"UnityEngine.UI", "Unity.InputSystem"}), (editor, {runtime, "UnityEngine.UI"})]:
    required = required | {"Unity.Addressables", "Unity.ResourceManager", "spine-csharp"}
    if name == editor: required.add("Unity.Addressables.Editor")
    check(name in definitions, f"Missing {name}")
    data = definitions[name]
    refs = {by_guid.get(x, x) for x in data["references"]}
    check(required <= refs, f"{name} missing {required - refs}")
    check(data.get("includePlatforms", []) == (["Editor"] if name == editor else []),
          f"Incorrect platforms in {name}")
    if name == runtime:
        check(editor not in refs, "Editor assembly referenced from runtime")

groups = {runtime: [], editor: []}
for path in sorted(assets.rglob("*.cs")):
    owner = next((owners[d] for d in path.parents if d in owners), "Assembly-CSharp")
    if owner not in groups and not any(source in path.parents for source in sources):
        continue
    expected = editor if "Editor" in path.relative_to(assets).parts else runtime
    check(owner == expected, f"{path.name}: expected {expected}, found {owner}")
    guid(path)
    groups[owner].append(path)
for name, paths in groups.items():
    check(paths, f"No scripts found for {name}")
    if args.runtime or args.editor:
        if name == (runtime if args.runtime else editor):
            print(*paths, sep="\n")
    else:
        print(name, len(paths), "scripts")
