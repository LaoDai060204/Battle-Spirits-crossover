"""Inspect default illustration routes and optional local PNGs without Unity."""
import json
import struct
from pathlib import Path
from collections import Counter

root = Path(__file__).resolve().parents[2]
catalog = json.loads((root/'Data/pack/Catalog.json').read_text(encoding='utf-8'))['cards']
overrides = json.loads((root/'Data/cards_Alt.json').read_text(encoding='utf-8'))['cards']
aliases = {row['code']:row['art'] for row in overrides}
report = (root/'Docs/ArtworkSources.md').read_text(encoding='utf-8')
totals = Counter()
assert len(catalog) == len({c['code'] for c in catalog}) == 61


def verify(path, alpha=False):
    with path.open('rb') as stream:
        header = stream.read(26)
    assert header[:8] == b'\x89PNG\r\n\x1a\n' and header[12:16] == b'IHDR', path
    w,h = struct.unpack('>II',header[16:24])
    assert min(w,h)>0 and max(w,h)<=8192, path
    if alpha:
        assert header[25] == 6 and min(w,h)>=512, path
    return w,h


for card in catalog:
    code = card['code']
    assert report.count('['+code+'](') == 1, code
    verify(root/'Assets/Texture/Resources/BSC/Cards'/(code+'.png'))
    if card['model']:
        verify(root/'Assets/Texture/Resources/BSC/Models'/(code+'.png'), True)
    else:
        path = root/'Assets/Texture/Resources/BSC/Artwork'/(code+'.png')
        w,h = verify(path,True)
        assert w>=840 and h>=650, code
        meta = path.with_suffix('.png.meta').read_text()
        for field in ('textureCompression: 0','enableMipMap: 1','filterMode: 2','nPOTScale: 0','alphaIsTransparency: 1'):
            assert field in meta, (code,field)
    for folder in ('','Preview'):
        for name in dict.fromkeys((aliases.get(code,code),code)):
            path = root/'Picture/Artwork'/folder/(name+'.png')
            if not path.exists():
                continue
            assert path.stat().st_size<=33554432, path
            verify(path)
            totals[folder or 'Full'] += 1
            break
        else:
            if not folder:
                totals['Spirit' if card['model'] else 'Artwork'] += 1
assert totals['Full']+totals['Spirit']+totals['Artwork'] == 61
print('61 fallback routes verified', dict(totals))

# Test AI assets separately so the original fallback route remains covered.
import runpy
runpy.run_path(str(root/'Tools/Tests/verify_restored.py'))
