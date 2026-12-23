"""Check all card strings against CardFace.ttf. Requires fonttools."""
from pathlib import Path
import json
from collections import defaultdict
from fontTools.ttLib import TTFont

root = Path(__file__).resolve().parents[2]
resources = root / 'Assets/Resources/BSC'
with TTFont(resources / 'CardFace.ttf') as face:
    supported = {chr(cp) for cp in face.getBestCmap()}

def points(chars):
    return ' '.join(f'U+{ord(c):04X}' for c in sorted(chars)) or 'none'

def strings(value):
    if isinstance(value, str):
        yield value
    elif isinstance(value, list):
        for item in value:
            yield from strings(item)
    elif isinstance(value, dict):
        for item in value.values():
            yield from strings(item)

locales = sorted((root / 'Data/locales').glob('*/cards.json'))
if not locales:
    raise SystemExit('No localized card sets')
expected = None
missing = defaultdict(list)
for path in [root / 'Data/pack/Catalog.json', resources / 'Catalog.json',
             resources / 'CardPresentation.json', *locales]:
    name = path.relative_to(root)
    rows = json.loads(path.read_text(encoding='utf-8-sig'))['cards']
    ids = {row['code'] for row in rows}
    if expected is None:
        expected = ids
    if len(rows) != 61 or len(ids) != 61 or ids != expected:
        raise SystemExit(f'{name} has mismatched card IDs')
    visible, rules = set(), set()
    for row in rows:
        for field, value in row.items():
            chars = {c for s in strings(value) for c in s if ord(c) > 127}
            # Internal Japanese rule tokens are never printed. Display uses CardPresentation.family.
            if path.name == 'Catalog.json' and field == 'families':
                rules.update(chars)
                continue
            visible.update(chars)
            for char in chars - supported:
                missing[char].append(f"{name} {row['code']} {field}")
    print(f'{name} (61) non-ASCII {points(visible)}')
    if rules:
        print('  Rule-only missing', points(rules - supported))

probes = set('×—–•→≤≥★±“”‘’')
print('Missing in UI probes', points(probes - supported))
layer = (root / 'Assets/Scripts/BattleSpiritsCrossover/UI/CardLayers.cs').read_text(encoding='utf-8')
for hook in ('Replace("★",string.Empty)', 'EnsureStar()', 'BindImage(star,starBadge,Gold)'):
    if hook not in layer:
        raise SystemExit('KEY star path missing ' + hook)
if "Replace('★','*')" in layer:
    raise SystemExit('Obsolete ASCII star substitution')
# The procedural badge covers the UI probe only. Never strip actual translated text.
for char, locations in sorted(missing.items()):
    print(points(char), *locations)
unhandled = (probes - {'★'} - supported) | set(missing)
if unhandled:
    raise SystemExit('Missing display glyphs without fallback ' + points(unhandled))
print('All visible card strings covered. KEY star uses a procedural badge.')
