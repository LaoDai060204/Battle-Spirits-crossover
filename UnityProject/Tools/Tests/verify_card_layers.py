"""Check all live card layers against the shipped prints. No Unity or PIL needed."""
from pathlib import Path
from collections import Counter
import json
import struct

project = Path(__file__).resolve().parents[2]
assets = project / "Assets"
resources = assets / "Resources/BSC"


def rows(path):
    data = json.loads(path.read_text(encoding="utf-8"))["cards"]
    result = {entry["code"]: entry for entry in data}
    assert len(result) == len(data) == 61, path
    return result


catalog = rows(resources / "Catalog.json")
styles = rows(resources / "CardPresentation.json")
english = rows(project / "Data/locales/en-US/cards.json")
assert catalog.keys() == styles.keys() == english.keys()
counts = Counter()
for code, card in catalog.items():
    style = styles[code]
    grade = style["rarity"]
    assert grade in {"X", "M", "R", "C"} and (grade == "X") == ("-X" in code), code
    counts[grade] += 1
    assert english[code]["effect"].strip() and style["family"].isascii(), code
    path = assets / "Texture/Resources/BSC/Cards" / (code + ".png")
    with path.open("rb") as stream:
        header = stream.read(24)
    assert header[:8] == b"\x89PNG\r\n\x1a\n", code
    w, h = struct.unpack(">II", header[16:])
    assert 0 <= style["left"] < style["focus"] < style["right"] <= 1, code
    for aspect in [94/140, 390/249, 1.55, 512/266, 406/214]:
        top = style["portraitTop" if aspect < 1 else "top"]
        assert 0 < top < style["bottom"] < .5, code
        width = min((style["right"]-style["left"])*w, (style["bottom"]-top)*h*aspect)
        assert width > 200 and width / aspect > 200, code

for name, parts in {
    "DeckCardTile": ["CostBadge", "CountBadge", "RarityTag", "KeyStar", "HoverHighlight", "DimOverlay"],
    "InspectorCardView": ["Header", "Name", "Type", "Reduce", "Family", "Levels", "Effects"]
}.items():
    prefab = (assets / "Prefabs/Resources/BSC" / (name + ".prefab")).read_text()
    for part in parts + ["ArtMask", "Cost", "Rarity", "FrameBorder", "Prism"]:
        assert prefab.count("  m_Name: " + part + "\n") == 1, (name, part)
    assert prefab.count("CanvasRenderer:") == prefab.count("\nGameObject:") - 1, name
print("Layer checks passed for 61 prints and 2 templates", dict(counts))
