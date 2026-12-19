"""Bake H264 from the native Forge recipes with Python, NumPy, SciPy, g++ and FFmpeg."""
import ctypes as ct,sys,pathlib,subprocess,tempfile,concurrent.futures
import numpy as np
from scipy.spatial.transform import Rotation
here=pathlib.Path(__file__).resolve().parent
sys.path.insert(0,str(here.parent))
import Forge
W=640
def rot(a):return Rotation.from_euler('zxy',np.array(a)[[2,0,1]],degrees=True).as_matrix()
def bake(r):
    path=here.parents[1]/'Video/Art'/(r['code']+'.mp4')
    colors=np.array([list(bytes.fromhex(c)) for c in r['colors']],dtype='f')
    parts=[]
    for line in np.array(r['parts']).reshape(-1,12)/1000:
        b,c=int(line[0]),int(line[1]);a,d=line[2:5],line[5:8]
        def add(pos,axes):
            parts.append((b,pos-r['bones'][b]['p'],np.linalg.inv(axes@axes.T),colors[c],np.linalg.norm(axes,axis=0).max()))
        if line[-1]:
            delta=d-a;axis=delta/np.linalg.norm(delta)
            x=np.cross(axis,[0,0,1] if abs(axis[2])<.9 else [0,1,0]);x/=np.linalg.norm(x)
            for i in range(7):
                u=(i+.5)/7;radius=max(.006,line[8]*(1-u)+line[9]*u)
                add(a+delta*u,np.array([x*radius,np.cross(axis,x)*radius*line[10],delta*.132]).T)
        else:add(a,np.diag(d))
    ids,local,Q,col,rad=[np.array(k) for k in zip(*parts)]
    keys=np.array([b['keys'][:39] for b in r['bones']]).reshape(-1,13,3)/10
    anchor=np.array([b['p'] for b in r['bones']])
    image=np.empty((W,W,3),'u1')
    with subprocess.Popen(['ffmpeg','-loglevel','error','-y','-f','rawvideo','-pix_fmt','rgb24','-s',f'{W}x{W}','-r','24','-i','-','-c:v','libx264','-threads','2','-vf','scale=480:480','-preset','fast','-crf','29','-pix_fmt','yuv420p','-movflags','+faststart',str(path)],stdin=subprocess.PIPE) as enc:
        for i in range(40):
            t=i/39;k=min(11,int(t*12));u=t*12-k
            R=Rotation.from_euler('zxy',(keys[:,k]*(1-u)+keys[:,k+1]*u)[:,[2,0,1]],degrees=True).as_matrix()
            P=anchor.copy()
            for j,b in enumerate(r['bones']):
                par=b['parent']
                if par<0:R[j]=np.diag([1,-1,1])@rot([-6,(60 if r['form']=='turbo' else 23)+22*(1-t),0])@R[j]
                else:
                    P[j]=P[par]+R[par]@(anchor[j]-anchor[par])
                    R[j]=R[par]@R[j]
            M=R[ids];pos=P[ids]+(M@local[:,:,None])[:,:,0]
            lo=(pos-rad[:,None]).min(0);hi=(pos+rad[:,None]).max(0)
            s=W*.88*(1-.8*(1-min(1,t*2.35))**3)/max((hi-lo)[:2])
            shape=(M@Q@M.transpose(0,2,1)/s**2).reshape(-1,9)
            buff=np.ascontiguousarray(np.column_stack(((pos-(lo+hi)*.5)*s+[W/2,W/2,0],shape,col,rad*s)),dtype='f')
            render(image.ctypes.data,W,t,colors[2].ctypes.data,buff.ctypes.data,len(ids))
            enc.stdin.write(image.tobytes())
        enc.stdin.close()
        if enc.wait():raise RuntimeError(path)
if __name__=='__main__':
    with tempfile.TemporaryDirectory() as temp:
        lib=temp+'/render.so'
        subprocess.run(['g++','-shared','-fPIC','-O3',str(here/'render.cpp'),'-o',lib],check=True)
        render=ct.CDLL(lib).render;render.restype=None
        render.argtypes=[ct.c_void_p,ct.c_int,ct.c_float,ct.c_void_p,ct.c_void_p,ct.c_int]
        with concurrent.futures.ThreadPoolExecutor(4) as pool:list(pool.map(bake,Forge.library()))
