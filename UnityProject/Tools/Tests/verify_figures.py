"""Check every playable Spirit and all four pose tracks without starting Unity."""
import base64
import gzip
import json
from pathlib import Path

assets = Path(__file__).resolve().parents[2] / "Assets"
cards = json.loads((assets / "Resources/BSC/Catalog.json").read_text(encoding="utf-8"))["cards"]
library = assets / "Animation/Resources/BSC/Figurines.txt"
rigs = json.loads(gzip.decompress(base64.b64decode(library.read_bytes())))["rigs"]
codes = {card["code"] for card in cards if card["kind"] == "Spirit"}
if (codes != {card["code"] for card in cards if card["model"]}
        or codes != {rig["code"] for rig in rigs} or len(codes) != len(rigs) or not codes):
    raise ValueError("Catalog and Figurines disagree on Spirit codes")
motions = [set() for _ in range(4)]
for rig in rigs:
    if not 1 <= rig["contact"] < 12 or abs(rig["arc"]) > 100:
        raise ValueError(rig["code"] + " invalid attack timing")
    code, bones, parts = rig["code"], rig["bones"], rig["parts"]
    if not bones or not parts or len(parts) % 12 or rig["bpm"] <= 0:
        raise ValueError(code + " invalid body")
    for index, bone in enumerate(bones):
        if (len(bone["keys"]) != 156 or len(bone["p"]) != 3 or
                not (bone["parent"] == -1 if index == 0 else 0 <= bone["parent"] < index)):
            raise ValueError(f"{code} invalid bone {index}")
    vertices = 0
    for offset in range(0, len(parts), 12):
        kind = parts[offset+11]
        vertices += {0: 86, 1000: 26, 2000: 18}[kind]
        if kind == 2000:
            a, b, c = (parts[offset+i:offset+i+3] for i in (2,5,8))
            u = [y-x for x,y in zip(a,b)]
            v = [y-x for x,y in zip(a,c)]
            if not any(u[i-1]*v[i]-u[i]*v[i-1] for i in range(3)):
                raise ValueError(f"{code} collapsed panel {offset//12}")
        if not (0 <= parts[offset] // 1000 < len(bones)
                and 0 <= parts[offset+1] // 1000 < len(rig["colors"])):
            raise ValueError(f"{code} invalid part {offset//12}")
    if vertices >= 65535:
        raise ValueError(code + " exceeds Unity 16-bit mesh index budget")
    for move, label in enumerate(("summon", "idle", "attack", "guard")):
        motion = tuple(tuple(b["keys"][move*39:(move+1)*39]) for b in bones)
        if motion in motions[move]:
            raise ValueError(f"{code} duplicate {label} track")
        motions[move].add(motion)
        frames = range(move*39, move*39+39, 3)
        if not any(len({tuple(b["keys"][i:i+3]) for i in frames}) > 1 for b in bones):
            raise ValueError(f"{code} has no motion for {label}")
print(len(rigs), "Spirit rigs,", sum(len(r["bones"]) for r in rigs), "bones,", len(rigs)*4, "motion tracks OK")
