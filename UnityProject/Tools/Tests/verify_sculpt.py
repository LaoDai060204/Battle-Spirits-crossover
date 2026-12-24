"""Validate packed volumes independently of the Unity reader (Python 3)."""
import base64
import gzip
import json
import struct
from pathlib import Path

assets = Path(__file__).resolve().parents[2] / 'Assets'
library = assets / 'Animation/Resources/BSC/Sculpt'
codes = {c['code'] for c in json.loads((assets/'Resources/BSC/Catalog.json').read_bytes())['cards'] if c['model']}
assert codes == {p.stem for p in library.glob('*.txt')}
vertices = triangles = bones = 0
tracks = [set() for i in range(4)]
for code in sorted(codes):
    raw = gzip.decompress(base64.b64decode((library/(code+'.txt')).read_bytes()))
    h,w,l,n,t,e = struct.unpack_from('<6i',raw)
    assert 0<h<262144 and 0<w<256 and 0<l<256 and 2<n<32768 and 0<t<=n*2 and 2<e<=n
    assert len(raw)==24+h+n*12+t*6+e*4
    joints=json.loads(raw[24:24+h])['bones']
    for i,b in enumerate(joints):
        assert (b['parent']==-1 if not i else 0<=b['parent']<i) and len(b['keys'])==156
    for m in range(4):
        track=tuple(tuple(b['keys'][39*m:39*(m+1)]) for b in joints)
        assert track not in tracks[m] and any(max(a)!=min(a) for a in track),code
        tracks[m].add(track)
    header=(assets/'Texture/Resources/BSC/Models'/(code+'.png')).read_bytes()[:24]
    sw,sh=struct.unpack('>II',header[-8:])
    assert [round(s*244/max(sw,sh)) for s in (sw,sh)]==[w,l]
    start=24+h
    points=[]
    for x,y,z,back,a,b,c,u,v,r,g,blue in struct.iter_unpack('12B',raw[start:start+n*12]):
        assert x<w and y<l and z<back and max(a,b,c)<len(joints) and u+v<=255
        points.append((x,y))
    start+=n*12
    edges=set()
    for i,j,k in struct.iter_unpack('<3H',raw[start:start+6*t]):
        (x,y),(u,v),(a,b)=points[i],points[j],points[k]
        assert (u-x)*(b-y)>(v-y)*(a-x),code
        for edge in ((i,j),(j,k),(k,i)):
            assert edge not in edges
            edges.add(edge)
    border=list(struct.iter_unpack('<2H',raw[start+6*t:]))
    assert set(border)=={(i,j) for i,j in edges if (j,i) not in edges}
    assert len({i for i,j in border})==e and {i for i,j in border}=={j for i,j in border}
    vertices+=2*n
    triangles+=2*(t+e)
    bones+=len(joints)
print(len(codes),'sculpts,',vertices,'vertices,',triangles,'triangles,',bones,'joints,',sum(map(len,tracks)),'tracks')
