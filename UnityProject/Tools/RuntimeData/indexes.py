"""Generate deterministic BSC reference files. Do not overwrite user overrides."""
from pathlib import Path
import argparse,json,re,io,zipfile
parser=argparse.ArgumentParser()
parser.add_argument('--check',action='store_true')
check=parser.parse_args().check
root=Path(__file__).resolve().parents[2]
assets=root/'Assets'
def read(name):
    return json.loads((root/name).read_text(encoding='utf-8-sig'))
def output(name,value):
    path=root/name
    if not isinstance(value,bytes):
        value=(json.dumps(value,indent=2,ensure_ascii=False)+'\n').encode()
    if check:
        current=path.read_bytes() if path.exists() else None
        if current and path.suffix!='.zip':current=current.replace(b'\r\n',b'\n')
        if current!=value:
            raise SystemExit('Stale index: '+name)
    else:
        path.parent.mkdir(parents=True,exist_ok=True)
        path.write_bytes(value)
cards=read('Assets/Resources/BSC/Catalog.json')['cards']
codes={c['code'] for c in cards}
output('Data/cards_Lite.json',{'cards':[{k:c[k] for k in ('code','title','kind','side','cost','reduce','bp','level','high','model','exSymbol','soulMagic')} for c in cards]})
output('Data/SpecialCards.json',{'cards':[c for c in cards if c.get('clubSkill')]})
output('Data/Settings.json',dict(deckMin=40,deckMax=60,maxPerTitle=3,decks=['CrimsonWings','DarkPurple','GreenAbyss','ExAid'],locale='en-US'))
output('Data/items.txt',('code\tkind\tname\n'+''.join(f"{c['code']}\t{c['kind']}\t{c['title']}\n" for c in cards)).encode())
buf=io.BytesIO()
with zipfile.ZipFile(buf,'w') as z:
    for c in cards:
        row={k:v for k,v in c.items() if k in ('skill','effect','exSymbol','inherit','soulMagic','releaseLv2','changeCost','freeRevival','clubSkill','clubValue','clubText')}
        info=zipfile.ZipInfo(c['code']+'.json')
        info.create_system=3
        z.writestr(info,json.dumps(row,ensure_ascii=False).encode())
output('Data/script.zip',buf.getvalue())
groups={}
keys={}
for p in sorted(assets.rglob('*')):
    if not p.is_file() or p.suffix=='.meta' or 'Resources' not in p.parts:continue
    key=p.as_posix().split('/Resources/')[1].rsplit('.',1)[0]
    if key.lower() in keys:raise ValueError(key)
    keys[key.lower()]=key
    groups.setdefault(p.relative_to(assets).parts[0],[]).append(key)
for c in cards:
    for prefix in ['Cards']+(['Models'] if c['model'] else []):
        k='BSC/'+prefix+'/'+c['code']
        if keys.get(k.lower())!=k:raise ValueError(k)
output('Assets/Addressables/ResourceKeys.json',groups)
counts={k:len(v) for k,v in groups.items()}
output('Assets/StreamingAssets/BSC/Content.json',dict(schema=1,resources=counts,cards=len(cards),spirits=sum(c['model'] for c in cards)))
output('Data/FileGroups.json',dict(resources=counts,external=['Data','Deck','Picture','Sound','Video','specials','expansions','replay','Platforms']))
if check:
    seen=set()
    for p in assets.rglob('*'):
        if p.suffix!='.meta':
            if not Path(str(p)+'.meta').exists():raise ValueError(p)
            continue
        guid=re.search('^guid: ([0-9a-f]{32})',p.read_text(),re.M)[1]
        if not p.with_suffix('').exists() or guid in seen:raise ValueError(p)
        seen.add(guid)
    for c in read('Data/cards_Alt.json')['cards']:
        if c['code'] not in codes or not re.fullmatch('[A-Za-z0-9_-]{1,80}',c['art']):raise ValueError(c)
    ids={p.stem for p in (assets/'Texture/Resources/BSC/Actors').glob('*.png')}
    for name in ['DuelLinks_Profile','DuelLinks_NPC_NAME']:
        rows=read('Data/'+name+'.json')['actors']
        if {r['id'] for r in rows}!=ids or len(rows)!=len(ids):raise ValueError(name)
        for r in rows:
            if name.endswith('Profile') and r['deck'] not in range(1,5):raise ValueError(r)
print(len(cards),'cards',counts)
