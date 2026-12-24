"""Offline smoke preflight. Requires Python 3.9+, no packages or Unity."""
import json
from pathlib import Path
import struct

ROOT = Path(__file__).resolve().parents[2]
UI = ROOT / 'Assets/Scripts/BattleSpiritsCrossover/UI'
TEX = ROOT / 'Assets/Texture/Resources/BSC'


def require(ok, message):
    if not ok:
        raise ValueError(message)


def read(path):
    return path.read_text(encoding='utf-8-sig')


def png_size(path):
    with path.open('rb') as stream:
        header = stream.read(24)
    require(header.startswith(b'\x89PNG\r\n\x1a\n') and header[12:16] == b'IHDR', path)
    width, height = struct.unpack('>II', header[16:24])
    require(width > 0 and height > 0, path)
    return width * height * 4


def main():
    cards = json.loads(read(ROOT / 'Data/pack/Catalog.json'))['cards']
    codes = {card['code'] for card in cards}
    require(len(codes) == len(cards) == 61, 'Unexpected base catalog')
    special = '26RBS03-022'
    require(special not in codes, 'Review fallback when the illustration gets a playable record')
    png_size(TEX / 'Models' / (special + '.png'))
    sizes = [png_size(TEX / 'Cards' / (code + '.png')) for code in codes]
    print('61 source prints, RGBA32 base-level estimate in MiB',
          'total', round(sum(sizes) / 2**20, 1), 'largest', round(max(sizes) / 2**20, 1))
    print('One 3840 x 2730 RGBA32 base level in MiB', round(3840 * 2730 * 4 / 2**20, 1))
    for filename, hooks in {
        'Arena': ['LoadExpansions();', 'CloseTimeline()', 'CloseStoryLog()', 'views.Release();',
                  'RevertDisplay();', 'decodedPrints.Remove(texture)', 'visibleArt.Contains(texture)'],
        'Pages': ['StoryConversation(index)', 'MilestoneHome();', 'FaceMood.Victory'],
        'RestoredZoom': ['OnDisable()=>CancelLoad()', 'Destroy(owned)', 'pending.Dispose()'],
        'StudioChrome': ['Screen.resolutions', 'Screen.SetResolution(', 'display.enabled', 'revertAt='],
        'WindowsSmoke': ['CheckDisplayGuard();', 'CheckReplayTransport();', 'CheckBattleExtras();',
                         'CheckRoundTenData();'],
    }.items():
        code = read(UI / (filename + '.cs'))
        for hook in hooks:
            require(hook in code, filename + ' missing ' + hook)
    arena = read(UI / 'Arena.cs')
    require(arena.index('LoadExpansions();') < arena.index('files.ApplyLanguage(db)'), 'Locale order')
    print('Round 10 data and integration preflight passed')


if __name__ == '__main__':
    main()
