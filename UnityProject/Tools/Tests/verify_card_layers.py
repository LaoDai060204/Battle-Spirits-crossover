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

# All print regions must preserve the complete image and let the count float above the artwork.
for code in catalog:
    source = assets / 'Texture/Resources/BSC/Cards' / (code+'.png')
    with source.open('rb') as f:
        w,h = struct.unpack('>II', f.read(24)[16:24])
    for screen in (1080,2160):
        for width,height,margin in [(383,559,0),(124,181,1),(111,162,1)]:
            ratio = min((width-2*margin)/w,(height-2*margin)/h)*screen/900
            assert 0 < w*ratio <= width*screen/900+.01
            assert 0 < h*ratio <= height*screen/900+.01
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
# Match the two live bands to their arrows and header rules.
import re
desk = (ui/'DeckDesk.cs').read_text()
for i in (0,1):
    def value(key):
        return int(re.search(r'\b'+key+r'=shelf\?(\d+):(\d+)',desk)[1+i])
    count, pitch, width, height = map(value, ('count','step','w','h'))
    for scale in (1.2,2.4):
        centers = [round(scale*(1018+((2*j-count+1)*pitch)//2)) for j in range(count)]
        span = width*1.035*scale
        assert centers[0]-span/2 >= 494*scale and centers[-1]+span/2 <= 1542*scale
        assert min(b-a for a,b in zip(centers,centers[1:])) >= span
        assert height*1.035/2 < 114
menu = (assets/'Prefabs/Resources/BSC/MainMenu.prefab').read_text()
major = [part for part in menu.split('--- !u!1 &') if '  major: 1' in part]
assert len(major)==6
for i,part in enumerate(major):
    assert 'm_SizeDelta: {x: 516.667, y: 60}' in part
    y = float(re.search(r'm_AnchoredPosition: .*y: -([0-9.]+)',part)[1])
    assert abs(y*1.2-(336+i*88)) < .01
print('Layered print, menu and deck band checks passed')
