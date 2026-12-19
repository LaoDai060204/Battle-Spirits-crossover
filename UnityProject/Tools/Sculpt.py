"""Bake UV-skinned volumes from the supplied transparent Spirit art.
Requires numpy, scipy and Pillow. Run after Forge.py. Coordinates in the
anatomy table are percentages of the original canvas, measured from top left.
"""
from pathlib import Path
import base64, gzip, json, struct
import numpy as np
from PIL import Image
from scipy import ndimage as nd
from scipy.spatial import Delaunay

ROOT = Path(__file__).resolve().parents[1]/'Assets'
OUT = ROOT/'Animation/Resources/BSC/Sculpt'
ART = ROOT/'Texture/Resources/BSC/Models'
# Body and head centres, head radii, then limbs from shoulder to extremity.
# h=hand, w=wing, f=hind limb, t=tail, m=mantle, j=jaw, r=ribbon, k=wheel.
ANATOMY = """
comet 46 48 21 64 13 19 h33192210 h31581392 t58479008 f57564679
bull 56 52 61 34 12 22 h57515891 h71488188 f35472289 t34221938
fairy 47 45 56 18 8 9 w59269008 w63379142 h49392735 m45331191 r58368569
drake 44 48 50 18 10 10 w39120803 w49389528 t54619160 h46597475 f39511291
moth 50 46 48 32 7 8 w43281212 w56359006 h47371142 h54397269 f48473291 f53456180
duke 54 46 46 29 9 10 h39342244 h69367270 m50512689 f57445793 r29484804
rabbit 43 65 33 54 15 17 r29383504 r45428560 h38661686 f53664394
lily 49 49 50 33 7 9 h62447744 h36423362 m48404991 r46442431 r60417517
saw 51 56 72 31 14 13 w48381858 w48264106 t42441172 k60467471
kelp 50 54 35 29 10 9 w40337808 w64488627 t43341782 r59548595
ruby 57 64 46 59 8 6 w56455305 w65468518 t48482061 f60674391
hood 48 52 32 28 12 15 h52352262 h28401046 m54289443 f45483091 f54476792
bone 45 47 70 61 12 9 h58557991 h46491993 t51368009 f38401481
pug 54 43 37 39 21 21 h33392983 h47504992 f72388369 t74417307
skull 45 54 41 20 16 16 j44282331 h34571691 h53557393 t64519457
katana 52 53 50 31 6 10 h57426839 h44475256 r41351662 m57418886 f50434494
fire 53 56 69 41 7 8 w45251011 w60438306 t46381288 f61468273
harp 58 48 59 19 14 13 h44433120 h73393652 m55334593 r71348966
royal 60 44 65 22 7 8 h52273609 h76317557 f55460989 f64393889 m65428465
mask 48 48 47 34 11 14 w38311116 w56308507 t46437774
rifle 52 40 53 13 10 9 h38343019 h68213729 f48442891 f57458992 m40371274
turbo 48 45 36 27 14 13 k41474285 k71408961 h35220525 h41298011
punk 50 40 49 17 9 9 h41253325 h59267037 f45433093 f55416591 r44125705
claw 49 45 48 24 9 10 h36331244 h63388654 f43502089 f58458387
blade 60 47 63 23 13 12 h46300734 h78308453 f56430788 f66479195
heart 55 37 51 15 10 10 h41261434 h63237521 f49471866 f59473986
cape 41 43 41 17 10 9 h35351056 h57356907 m60378964 f42471590 f49456387
cannon 47 39 47 13 9 9 h32261859 h64347154 f42452693 f55426491
tank 50 56 49 25 13 17 h34292854 h69268947 f39482196 f61577394
crown 58 45 62 20 10 12 h40341141 h75338775 f50453494 f66438993 m45361172
gold 47 47 46 24 8 10 h39301343 h62358224 f43450790 f54469180 r52239309
eye 52 56 48 55 12 15 t38181485 r57277016 r39275021
club 48 48 43 18 10 12 h32372467 h66318751 f40363191 f58478290 r35528206
nurse 50 47 48 24 7 9 h39231907 h61238508 m49364191 r34411065 r63358473
puffer 50 53 60 31 16 15 t44292138 w53578775 w45341570
bulb 51 47 38 54 15 14 w53498955 w43594488 t64458731 r41372024
mola 56 51 68 69 16 15 w54518409 w43211271 t43333813
abyss 49 46 71 27 19 13 j65457649 w45240954 w48296388 t42383494
chick 43 54 41 35 14 14 w33211429 w60248813 t58408753 f40533891
falcon 45 56 28 32 10 9 w51287405 w37401821 t56488385 f48433886
shark 50 54 31 47 16 15 j41453266 w53237015 w52348139 t60556093
drill 57 52 43 45 19 23 w66398888 t68518392 r41441184
"""
PROFILES={s.split()[0]:s.split()[1:] for s in ANATOMY.strip().splitlines()}
NAMES=dict(h='Arm',w='Wing',f='Hip',t='Tail',m='Mantle',j='Jaw',r='Ribbon',k='Wheel')
# The original rig is kept intact as a fallback. Retarget its tracks to the
# pose painted on the card, with smooth joint influence near the shoulders.
def bake(old):
    form=old['form']
    src=Image.open(ART/(old['code']+'.png')).convert('RGBA')
    ratio=np.array(src.size)/max(src.size)
    width,height=np.round(ratio*244).astype(int)
    rgba=np.array(src.resize((width,height),Image.Resampling.LANCZOS))
    alpha=rgba[:,:,3]
    mask=nd.binary_closing(alpha>79,iterations=1)
    labels,n=nd.label(mask)
    mask &= np.bincount(labels.ravel())[labels]>9
    # Dense sampling of contour and face. The interior is decimated.
    dist=nd.distance_transform_edt(mask)
    yy,xx=np.indices(mask.shape)
    rim=mask & ~nd.binary_erosion(mask)
    interior=(xx%4==0)&(yy%4==0)
    data=PROFILES[form]
    bx,by,hx,hy,rx,ry=map(float,data[:6])
    face=((xx/width*100-hx)/rx)**2+((yy/height*100-hy)/ry)**2
    use=mask & (rim|interior|((face<1.4)&(xx%2==0)&(yy%2==0))|((dist<4)&((xx+yy)%3==0)))
    y,x=np.where(use)
    xy=np.column_stack([x,y])
    triangles=Delaunay(xy).simplices
    # Keep only triangles whose edges and centroid are inside the alpha hull.
    pts=xy[triangles]
    keep=np.ones(len(pts),bool)
    for sample in [pts.mean(axis=1),*((pts[:,i]+pts[:,i-1])*.5 for i in range(3))]:
        ix,iy=np.rint(sample).astype(int).T
        keep &= mask[iy,ix]
    triangles=triangles[keep]
    used,remap=np.unique(triangles,return_inverse=True)
    triangles=remap.reshape(-1,3)
    x,y=x[used],y[used]
    u,v=100*(x+.5)/width,100*(y+.5)/height
    # Build lobes for the skull, rib cage, muzzle and articulated limbs.
    # Signed displacements position near and far limbs at different depths.
    dx,dy=ratio
    ell=lambda a,b,r,s: np.exp(-1.22*(((u-a)/r)**2+((v-b)/s)**2))
    skull=ell(hx,hy,rx,ry)
    core=ell(bx,by,22,26)
    lobes=[core*.83+.035,skull*2.5]
    depth=[core*.088,skull*min(.16,rx*dx*.011)]
    shift=[0,-.074]
    nodes=[('Body',bx,by,0,-1),('Head',hx,hy+ry*.53,-.065,0)]
    for key in data[6:]:
        k=key[0]
        a,b,c,d=[int(key[i:i+2]) for i in (1,3,5,7)]
        radius=dict(w=13,h=8,f=9,t=9,r=6,m=13,j=7,k=12)[k]
        offset=dict(w=.057,h=-.064,f=.009,t=.067,r=.05,m=.07,j=-.09,k=0)[k]
        if k in 'hf' and c>bx:offset+=.033
        steps=2 if k in 'hwft' else 1
        parent=1 if k=='j' else 0
        for j in range(steps):
            t=j/steps
            name=NAMES[k] if not j else dict(h='Elbow',w='Fan',f='Knee',t='Tail')[k]
            nodes.append((name,a+(c-a)*t,b+(d-b)*t,offset,parent))
            parent=len(nodes)-1
            lobe=np.zeros(len(u))
            for z in np.linspace((j+.42)/steps,(j+1)/steps,5):
                lobe=np.maximum(lobe,ell(a+(c-a)*z,b+(d-b)*z,radius,radius))
            lobes.append(lobe*1.5)
            depth.append(lobe*(.023 if k in 'wmr' else .06))
            shift.append(offset)
    scores=np.array(lobes)
    weights=scores**1.65
    weights/=weights.sum(axis=0)
    center=np.array(shift)@weights
    thickness=(nd.gaussian_filter(dist,1.4)[y,x]/244)**.67*.36
    thickness+=np.max(depth,axis=0)
    thickness*=np.minimum(1,np.sqrt(dist[y,x]/6))
    # A raised facial plane plus finer texture-driven creases. The reverse
    # side has a separate convex profile and does not carry mirrored eyes.
    lum=rgba[:,:,:3].mean(axis=2)/255
    bevel=(nd.gaussian_filter(lum,1)-nd.gaussian_filter(lum,4))[y,x]
    front=center-thickness-.017*bevel-.022*ell(hx,hy+.23*ry,.38*rx,.42*ry)
    rear=center+thickness*.81+.02*core
    front=np.minimum(front,center-.009)
    rear=np.maximum(rear,center+.009)
    # A narrower facial profile keeps the far eye visible at a three-quarter angle.
    front*=.71
    rear*=.84
    joints=[]
    for i,(name,a,b,z,parent) in enumerate(nodes):
        group=[bone for bone in old['bones'] if bone['name']==name]
        if not group:group=[bone for bone in old['bones'] if bone['name'] in ('Tail','Wing','Arm','Body')]
        bone=min(group,key=lambda q:abs(q['p'][0]-(a-bx)/40))
        keys=np.array(bone['keys']).reshape(4,13,3).astype(float)
        if not i:
            # Preserve the sweeping entrance, then settle precisely on the illustration.
            keys[0,:,0]*=.56
            keys[0,:,2]*=.55
            keys[1]*=.44
            keys[2:]*=.58
        else:
            keys*=.26 if name in ('Arm','Wing','Fan','Tail','Mantle','Ribbon') else .18
            if name=='Wheel':keys*=.06
            keys[1]*=.59
        joints.append(dict(name=name,parent=parent,p=[round((a*.01-.5)*dx*3,5),round((1-b*.01)*dy*3,5),round(z*3,5)],keys=np.rint(keys).astype(int).ravel().tolist()))
    indices=np.argsort(-weights,axis=0)[:3]
    vals=np.take_along_axis(weights,indices,axis=0)
    vals/=vals.sum(axis=0)
    # Smooth colour field for the back and sides.
    coverage=nd.gaussian_filter(alpha.astype(float),6)
    dye=[nd.gaussian_filter(chan.astype(float)*alpha,6)[y,x]/np.maximum(1,coverage[y,x]) for chan in rgba[:,:,:3].transpose(2,0,1)]
    columns=[x,y,np.round(front*320)+128,np.round(rear*320)+128,*indices,np.floor(vals[0]*255),np.floor(vals[1]*255),*dye]
    vertices=np.clip(np.stack(columns,axis=1),0,255).astype('u1')
    assert np.all(vertices[:,2]<vertices[:,3]) and 0<len(x)<32768
    # Front and back use matching topology. Stitch every open edge.
    edges=np.vstack([triangles[:,[i,(i+1)%3]] for i in range(3)])
    _,first,count=np.unique(np.sort(edges,axis=1),axis=0,return_index=True,return_counts=True)
    assert max(count)==2
    border=edges[first[count==1]]
    # A thin lock of hair can touch a wing at just one point. Split the fans
    # there so stitching never produces four faces sharing one vertical edge.
    for idx in np.where(np.bincount(border[:,0])>1)[0]:
        neighbours=set(np.where((triangles==idx).any(axis=1))[0])
        while neighbours:
            fan={neighbours.pop()}
            todo=list(fan)
            while todo:
                face=triangles[todo.pop()]
                linked={i for i in neighbours if len(set(face)&set(triangles[i]))==2}
                neighbours-=linked
                fan.update(linked)
                todo.extend(linked)
            if neighbours:
                patch=triangles[list(fan)]
                patch[patch==idx]=len(vertices)
                triangles[list(fan)]=patch
                vertices=np.vstack((vertices,vertices[idx]))
    edges=np.vstack([triangles[:,[i,(i+1)%3]] for i in range(3)])
    _,first,count=np.unique(np.sort(edges,axis=1),axis=0,return_index=True,return_counts=True)
    border=edges[first[count==1]]
    assert len(set(border[:,0]))==len(border) and len(vertices)*2<65536
    header=json.dumps(dict(bones=joints),separators=(',',':')).encode()
    payload=struct.pack('<6i',len(header),width,height,len(vertices),len(triangles),len(border))+header+vertices.tobytes()+triangles.astype('<u2').tobytes()+border.astype('<u2').tobytes()
    return base64.b64encode(gzip.compress(payload,mtime=0))+b'\n'

if __name__=='__main__':
    OUT.mkdir(exist_ok=True)
    rigs=json.loads(gzip.decompress(base64.b64decode((OUT.parent/'Figurines.txt').read_bytes())))['rigs']
    assert set(PROFILES)=={r['form'] for r in rigs}
    for r in rigs:
        (OUT/(r['code']+'.txt')).write_bytes(bake(r))
    print('Baked',len(rigs),'skinned meshes')
