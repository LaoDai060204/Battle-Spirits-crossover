"""Decode every shipping cut-in and character line with ffmpeg."""
from pathlib import Path
import subprocess,json,hashlib,sys
root=Path(__file__).resolve().parents[2]
hashes=set()
def check(p,video):
    data=p.read_bytes()
    assert hashlib.sha256(data).digest() not in hashes,p
    hashes.add(hashlib.sha256(data).digest())
    args=['-vf','scale=16:16','-pix_fmt','gray','-f','rawvideo'] if video else ['-ac','1','-ar','8000','-f','s16le']
    raw=subprocess.check_output(['ffmpeg','-v','error','-xerror','-threads','1','-i',str(p),*args,'-'])
    if video:
        assert len(raw)==256*40 and len(set(raw[i:i+256] for i in range(0,len(raw),256)))>=30,p
    else:assert len(raw)>4000 and len(set(raw))>64,p
movies=root/'Video/Art'
manifest=json.loads((movies/'manifest.json').read_text())
cards=json.loads((root/'Data/pack/Catalog.json').read_text())['cards']
assert set(manifest)=={c['code']+'.mp4' for c in cards if c['model']}
if any(movies.glob('*.mp4')) or '--require-movies' in sys.argv:
    for name,digest in manifest.items():
        assert hashlib.sha256((movies/name).read_bytes()).hexdigest()==digest,name
        check(movies/name,True)
else:
    print('Optional video pack absent. Checking voices only.')
for name in ['Akuto','Hime','Miyabi','Rei','Shion','Toya']:
    folder=root/'Sound/Voice'/name
    captions=json.loads((folder/'lines.json').read_text())
    for cue in ('start','summon','attack','guard','win','loss'):
        assert captions[cue]
        check(folder/(cue+'.ogg'),False)
print('Decoded',len(hashes),'unique media assets')
