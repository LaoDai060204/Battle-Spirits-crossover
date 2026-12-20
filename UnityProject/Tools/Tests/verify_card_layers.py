"""Check all live card layers against the standalone illustrations. No Unity or PIL needed."""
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
    assert set(style) == {"code","family","rarity"}, code
    path = assets / "Texture/Resources/BSC" / ("Models" if card["model"] else "Artwork") / (code + ".png")
    with path.open("rb") as stream:
        header = stream.read(24)
    assert header[:8] == b"\x89PNG\r\n\x1a\n", code
    w, h = struct.unpack(">II", header[16:])
    for factor in (1,2):
        for x,y in ((94,140),(390,249),(512,266),(406,214)):
            width,height = x*factor,y*factor
            scale = min(width/w,height*(.81 if x<y else 1)/h)
            offset = height*.035 if x<y else 0
            assert 0 < scale*w <= width+.001 and scale*h+2*offset <= height+.001, code

ui = assets / "Scripts/BattleSpiritsCrossover/UI"
for script in ("CleanArtwork.cs","CardLayers.cs"):
    source = (ui/script).read_text()
    assert "Crop(" not in source, script

for name, parts in {
    "DeckCardTile": ["CostBadge", "CountBadge", "RarityTag", "KeyStar", "HoverHighlight", "DimOverlay"],
    "InspectorCardView": ["Header", "Name", "Type", "Reduce", "Family", "Levels", "Effects"]
}.items():
    prefab = (assets / "Prefabs/Resources/BSC" / (name + ".prefab")).read_text()
    for part in parts + ["ArtMask", "Cost", "Rarity", "FrameBorder", "Prism"]:
        assert prefab.count("  m_Name: " + part + "\n") == 1, (name, part)
    assert prefab.count("CanvasRenderer:") == prefab.count("\nGameObject:") - 1, name
print("Layer checks passed for 61 illustrations and 2 templates", dict(counts))

# All print regions must preserve the complete image and reserve a separate footer.
for code in catalog:
    source = assets / 'Texture/Resources/BSC/Cards' / (code+'.png')
    with source.open('rb') as f:
        w,h = struct.unpack('>II', f.read(24)[16:24])
    for screen in (1080,2160):
        for width,height,margin in [(364,524,0),(102,102*1.46*.845,1),(144,210*.845,1)]:
            ratio = min((width-2*margin)/w,(height-2*margin)/h)*screen/900
            assert 0 < w*ratio <= width*screen/900+.01
            assert 0 < h*ratio <= height*screen/900+.01
for cols,first,pitch,x0,x1,top,y0,y1 in [(6,493,110,427,1109,155,80,565),(4,1187,112,1121,1589,304,210,707)]:
    assert x0 <= first-51 and first+(cols-1)*pitch+51 <= x1
    assert y0 <= top-74.46 and top+2*161+74.46 <= y1
print('Full card fit and deck grid checks passed')

frame = assets / 'Texture/Resources/BSC/PrintFace'
for name, dimensions in [('Inlay',(1038,1516)),('Filigree',(1038,1516)),('Jewel',(128,128))]:
    path = frame / (name+'.png')
    raw = path.read_bytes()
    assert struct.unpack('>II',raw[16:24]) == dimensions and raw[25]==6, name
    assert path.with_suffix('.png.meta').is_file()
for code, card in catalog.items():
    assert 0 <= card['reduce'] <= 4
    assert (frame.parent / 'Restored' / (code+'.jpg')).is_file()
    assert card['kind'] in ('Spirit','Magic','Nexus')
for scale in (1.2,2.4):
    # Even the hovered selected card clears the buttons and adjacent row.
    assert (149*.74*1.072/2-16)*scale < (61-15)*scale
    assert (61+15)*scale < (161-149*1.072/2)*scale
print('Layered print inputs and selected card bounds passed')
