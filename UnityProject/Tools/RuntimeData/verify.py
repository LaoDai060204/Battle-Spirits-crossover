"""Validate the external BSC layout from any working directory."""
import collections,json,pathlib,sys
root=pathlib.Path(__file__).resolve().parents[2]
def read(path):return (root/path).read_text(encoding='utf-8-sig')
def load(path):return json.loads(read(path))
def check(ok,msg):
    if not ok:raise ValueError(msg)
cards=load('Data/pack/Catalog.json')['cards']
check(cards==load('Assets/Resources/BSC/Catalog.json')['cards'],'refresh Data/pack/Catalog.json')
bycode={c['code']:c for c in cards}
check(len(cards)==len(bycode),'duplicate code')
for code,c in bycode.items():
    for kind in (['Art','Closeup'] if c['model'] else ['Art']):
        p=root/'Assets/Texture/Resources/BSC'/('Cards' if kind=='Art' else 'Models')/(code+'.png')
        with p.open('rb') as f:check(f.read(8)==b'\x89PNG\r\n\x1a\n',str(p))
for folder in ('Deck/Starter','Data/Windbot/Decks','Deck'):
    for p in (root/folder).glob('*.bscdeck'):
        lines=[x.strip() for x in read(p).splitlines() if x.strip() and not x.strip().startswith('//') and x.strip()!='#BSC 1']
        check(lines and lines[0]=='#main' and 40<=len(lines)-1<=60,str(p))
        check(max(collections.Counter(bycode[k]['title'] for k in lines[1:]).values())<=3,str(p))
for name in ('specials/CardSignatures.json','expansions/Effects.json'):
    for e in load(name)['entries']:
        check(e['code'] in bycode and 2<=e['count']<=10 and .3<=e['seconds']<=2 and 40<=e['size']<=200,e)
for p in (root/'Sound/SFX').glob('*.ogg'):
    with p.open('rb') as f:check(f.read(4)==b'OggS',str(p))
print('BSC content OK:',len(cards),'prints,',sum(c['model'] for c in cards),'closeups')
