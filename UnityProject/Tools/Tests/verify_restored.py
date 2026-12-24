"""Validate the artwork pairs using only the Python standard library."""
from pathlib import Path
from hashlib import sha256
import json
import struct

root = Path(__file__).resolve().parents[2]
assets = root / 'Assets'
cards = json.loads((assets / 'Resources/BSC/Catalog.json').read_text(encoding='utf8'))['cards']
codes = {c['code'] for c in cards}
assert len(codes) == len(cards) == 61
guids = set()
digests = set()


def dimensions(data):
    assert data.startswith(b'\xff\xd8') and data.endswith(b'\xff\xd9')
    cursor = 2
    while cursor < len(data):
        assert data[cursor] == 255
        marker = data[cursor+1]
        size = int.from_bytes(data[cursor+2:cursor+4], 'big')
        assert size >= 2
        if marker in (192, 194):
            height, width = struct.unpack_from('>HH', data, cursor+5)
            return width, height
        cursor += size + 2
    raise ValueError('Missing JPEG frame')


for folder, expected in [('Texture/Resources/BSC/Restored', (960,682)),
                         ('StreamingAssets/BSC/Restored4K', (3840,2730))]:
    directory = assets / folder
    images = list(directory.glob('*.jpg'))
    assert {p.stem for p in images} == codes, directory
    size = 0
    for p in images:
        content = p.read_bytes()
        assert dimensions(content) == expected, p
        digest = sha256(content).digest()
        assert digest not in digests, p
        digests.add(digest)
        size += len(content)
        meta = Path(str(p)+'.meta').read_text()
        guid = next(s[6:] for s in meta.splitlines() if s.startswith('guid: '))
        assert len(guid) == 32 and guid not in guids, p
        guids.add(guid)
        if expected[0] == 960:
            assert 'enableMipMap: 1' in meta and 'nPOTScale: 0' in meta, p
    print(directory.name, expected, len(images), size, 'bytes')
