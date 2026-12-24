"""Read-only visual contracts, runnable from a standalone UnityProject checkout."""
from pathlib import Path
import re

ROOT = Path(__file__).resolve().parents[2]
UI = ROOT / 'Assets/Scripts/BattleSpiritsCrossover/UI'
PREFABS = ROOT / 'Assets/Prefabs/Resources/BSC'


def check(ok, context):
    if not ok:
        raise ValueError(context)


def part(asset, name):
    chunks = (PREFABS / (asset + '.prefab')).read_text(encoding='utf-8').split('--- !u!1 &')
    matches = [c for c in chunks if '  m_Name: ' + name + '\n' in c]
    check(len(matches) == 1, (asset, name))
    return matches[0]


def bounds(asset, name):
    chunk = part('UI/' + asset, name)
    def pair(field):
        match = re.search(r'm_' + field + r': \{x: ([-.\d]+), y: ([-.\d]+)\}', chunk)
        return map(float, match.groups())
    x, y = pair('AnchoredPosition')
    w, h = pair('SizeDelta')
    check('m_Pivot: {x: 0.5, y: 0.5}' in chunk and 'm_AnchorMin: {x: 0, y: 1}' in chunk,
          (asset, name, 'anchor'))
    return x-w/2, -y-h/2, x+w/2, -y+h/2


def main():
    guid = re.search(r'guid: (\w+)', (UI / 'Prism.cs.meta').read_text())[1]
    for asset in ('CardView', 'DeckCardTile', 'InspectorCardView'):
        layer = part(asset, 'Prism')
        check(guid in layer and 'm_RaycastTarget: 0' in layer, asset)
    check('m_RaycastTarget: 0' in part('UI/SignatureGallery', 'Img_glow'), 'Gallery input')
    title = bounds('SignatureGallery', 'Txt_CARD_EFFECTS')
    light = bounds('SignatureGallery', 'Img_glow')
    cue = bounds('EffectGallery', 'Btn')
    counter = bounds('Benchmark', 'Txt')
    track = bounds('Benchmark', 'Box')
    check(track == bounds('Benchmark', 'Box__2'), 'Benchmark track and fill')
    check(bounds('TrialRoom', 'Txt_100_tactical_matches')[3] < 224, 'Trial first row')
    for scale in (1, 1.2, 1.6, 2.4):
        def gap(a, b):
            return round(b*scale) - round(a*scale) >= 1
        check(gap(271+355/2, title[0]) and gap(title[2], 1311-434/2), 'Gallery header')
        check(gap(232, light[1]) and gap(light[3], 665), 'Gallery light')
        check(gap(95+cue[2], 470) and gap(1130, 1156+cue[0]) and gap(cue[3]+5*91, 760), 'Effect preview')
        check(gap(track[2], counter[0]) and gap(counter[2], 1508), 'Counter')
    smoke = (UI / 'WindowsSmoke.cs').read_text()
    for probe in ('CheckSummonPulse', 'CheckFinishLayers', 'CheckGalleryLayout'):
        check(probe+'();' in smoke, probe)
    runtime = "\n".join(p.read_text(encoding="utf-8") for p in (ROOT / "Assets/Scripts").rglob("*.cs")
                        if "Editor" not in p.parts)
    for old in ("VideoPlayer", "SummonScene(", "PlayFilm(", "CLICK TO SKIP", "SUMMON VIDEO"):
        check(old not in runtime, old)
    for token in ("Get(PresentationKey,0)==1", "ArtMask/PrintedFace/Illustration", "fieldArt[u]=flat.Find",
                  "PulseArrival(u);", "Signature(u.id,at,!mine)", "?.35f:.41f", "Emit(DuelCue.Summon"):
        check(token in runtime, token)
    for prefab in (PREFABS / "UI").glob("*.prefab"):
        check("--- !u!328 " not in prefab.read_text(encoding="utf-8"), prefab)
    labels = re.findall(r'(?:return |\?)"(\w+)"', smoke.split('string ReviewLabel(){')[1].split('default:')[0])
    docs = (ROOT / 'Docs/VisualParity.md').read_text(encoding='utf-8')
    frames = re.findall(r'^\| (\w+)\.png \| [^|]+\.png \|', docs, re.M)
    check(len(set(labels)) == len(labels) == 14 and sorted(labels) == sorted(frames), 'VisualReview pairs')
    print('Round 11 prefab layers, utility bounds at four scales and 14 capture labels passed')


if __name__ == '__main__':
    main()
