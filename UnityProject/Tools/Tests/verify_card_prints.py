"""Offline comparison against the reviewed Japanese Standard print records."""
import json
from pathlib import Path
from collections import Counter
from zipfile import ZipFile

root = Path(__file__).resolve().parents[2]

def read(path):
    return json.loads((root / path).read_text(encoding='utf-8-sig'))

def require(test, message):
    if not test:
        raise SystemExit(message)

prints = read('Docs/CardAudit.json')
cards = read('Assets/Resources/BSC/Catalog.json')['cards']
require(cards == read('Data/pack/Catalog.json')['cards'], 'Different packed and fallback catalogs')
require(len(cards) == len(prints) == len({c['code'] for c in cards}) == 61, 'Unexpected ID count')
require(Counter(r['kind'] for r in prints) == dict(Spirit=42, Nexus=3, Magic=16), 'Unexpected types')
locale = {r['code']:r['effect'] for r in read('Data/locales/en-US/cards.json')['cards']}
lite = read('Data/cards_Lite.json')['cards']
require(len(lite) == len(cards), 'Incomplete lite index')
for c, row in zip(cards, lite):
    require(locale.get(c['code']) == c['effect'], c['code'] + ' stale translation')
    require(all(c[k] == row[k] for k in ('code','cost','reduce','bp','level','high','exSymbol','soulMagic')), c['code']+' lite stats')
with ZipFile(root / 'Data/script.zip') as archive:
    for actual, record in zip(cards, prints):
        code = actual['code']
        require(record['source'].startswith('https://'), code + ' missing reference')
        for key in ('code','cost','kind','families','skill','effect','releaseLv2','inherit','exSymbol','soulMagic'):
            require(actual.get(key, False) == record[key], code + ' mismatch in ' + key)
        require(actual['reduce'] == record['reduction'], code + ' reduction')
        require(json.loads(archive.read(code+'.json'))['effect'] == record['effect'], code + ' stale effect')
        packed = json.loads(archive.read(code+'.json'))
        for key in ('exSymbol','soulMagic','inherit','freeRevival','changeCost','releaseLv2'):
            require(packed.get(key) == actual.get(key), code + ' stale ' + key)
        levels = record['levels']
        if not levels:
            require(actual['kind'] == 'Magic' and actual['level'] == actual['bp'] == actual['high'] == 0, code + ' Magic stats')
        else:
            require(levels[:2] == [[int(actual['kind']=='Spirit'),actual['bp']], [actual['level'],actual['high']]], code + ' Lv1/Lv2')
        require([actual.get('lv3Cores',0), actual.get('lv3BP',0)] == (levels[2] if len(levels)==3 else [0,0]), code+' Lv3')
print('61 prints matched both catalogs and effect archive. Lv3 count:',sum(len(r['levels'])==3 for r in prints))
