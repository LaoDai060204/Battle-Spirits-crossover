"""Build the runtime miniature library. Python 3, standard library only.
Coordinates are absolute in bind space, front faces -Z. Each row controls
silhouette, armour, face, three enamel colours and four choreography tracks.
Motion columns: entrance yaw, idle beats/min, strike, brace, dominant side.
"""
from pathlib import Path
from math import sin,cos,pi
import base64,gzip,json
res=Path(__file__).resolve().parents[1]/'Assets/Resources/BSC'
designs="""003 hound comet 352468 ff5522 ffc84a -295 51 pounce roll 1
019 hound bull 423441 eedbc4 9753ed 138 26 ram lower -1
024 mage fairy 45bfdd c4eaff 8970ff 390 43 gust veil 1
X03 wyrm drake a41c33 ff7938 ffe2ad -215 37 bite flare -1
X04 knight moth 423565 b6a7fa e7dcfa 300 62 dive veil -1
X06 knight duke 211c36 988ba2 ff193e -150 28 cleave cross 1
002 pet rabbit ffa443 fff6cf ffa121 270 59 pounce duck -1
033 mage lily 504144 b29162 ff925b 162 32 cast veil -1
034 fish saw 305068 a1b6c8 0affbc -380 41 drill roll 1
X09 wyrm kelp 156756 82db41 42eefd 314 33 coil flare 1
004 bird ruby a70844 fd4163 d9a3ff -246 58 dive flare -1
009 knight hood 231f31 655278 d4b695 115 34 stab duck -1
010 hound bone 331547 873795 e95aff -182 50 bite cross 1
012 hound pug f3dba2 47205d 9966fe 208 39 ram roll 1
014 hound skull 211e31 d9c5a1 e4424d -252 29 bite lower -1
X01 mage katana e12643 f9eee5 38cdde 260 38 cleave veil -1
X03 bird fire b40535 f54427 ffc749 415 49 gust flare 1
X04 mage harp 543059 d9bbef edf2fe -195 24 cast cross 1
X05 mage royal 86142c ce4341 f5b949 183 27 cast veil 1
X06 pet mask 42325e dfcbbb ce67fa -358 42 dive veil 1
039 knight rifle 132343 dffc25 50bcff -119 45 shoot lower 1
040 bike turbo 241c32 fdbd17 ffffaf 378 69 drill roll -1
041 knight punk ee1761 b0ef47 26ffff 255 60 kick cross -1
043 knight claw 282841 b2b8c4 a4fb32 -192 40 cleave flare -1
044 knight blade 007e99 ddecff e33f76 148 35 stab cross 1
046 knight heart d52d85 f3ca5f 32faff -320 57 kick duck 1
047 knight cape 161531 5b387a 26e0ff -161 31 stab veil -1
051 knight cannon 1e263e 8997af ffd550 129 30 shoot cross -1
052 knight tank 362640 f82771 ffe23c -140 22 ram lower 1
X06 knight crown 153186 e33130 ffd54a 209 48 punch roll 1
X07 knight gold cd7321 ffd554 fb3450 -430 65 kick flare -1
001 pet eye 795589 d4abd6 b7ffff 355 36 cast duck -1
005 knight club 6f2327 b24737 ffc484 -132 25 cleave lower -1
X01 mage nurse 3a205b 9472cf f7baff 290 31 gust veil -1
002 fish puffer 467a42 96bc60 f5d6a8 -232 38 ram flare 1
003 fish bulb 43429c e75826 98ff50 199 54 shoot roll -1
005 fish mola 195245 afc97b 65ffaa -166 44 dive lower 1
X02 wyrm abyss 103748 207f84 79f8ff 241 29 coil veil -1
001 bird chick f69527 fff1bc fd5153 -274 63 pounce duck 1
004 bird falcon 801831 eee9f3 94c6ff 325 55 dive cross 1
003 fish shark 0e455f dce7db ff175e -218 52 bite roll -1
004 fish drill 394962 80868a bdff60 405 34 drill lower -1"""
sides=(-1,1)
def joint(name,parent,x,y,z):
    bones.append(dict(name=name,parent=parent,p=[x,y,z]))
    return len(bones)-1

def orb(b,c,x,y,z,w,h,d):
    parts.append([b,c,x,y,z,w,h,d,0,0,0,0])
def rod(b,c,a,end,r,tip=0,flat=1):
    # A capped tapered limb or blade with elliptical radial sections.
    parts.append([b,c,*a,*end,r,tip,flat,1])
def wing(root,s,x,y,z,length,feathers=6):
    b=joint('Wing',root,s*x,y,z)
    k=joint('Fan',b,s*(x+.42*length),y+.36*length,z+.12)
    rod(b,0,(s*x,y,z),(s*(x+.54*length),y+.43*length,z+.14),.095,.055)
    for j in range(feathers):
        u=j/(feathers-1)
        a=(s*(x+(.39-.27*u)*length),y+(.34-.26*u)*length,z+.13)
        end=(s*(x+length*(1-.34*u*u)),y+length*(.86-1.22*u),z+.32+.19*u)
        rod(k if u<.6 else b,1 if j%2 else 0,a,end,.18,.018,.45)
        rod(k if u<.6 else b,2,a,(end[0]*1.05,end[1]+.04,end[2]),.041)
def face(b,y,z,r,mask=False):
    orb(b,0,0,y,z,r,r*.96,r*.91)
    if mask:orb(b,3,0,y,z-.54*r,r*.97,.59*r,.46*r)
    for s in sides:
        orb(b,3,s*r*.42,y,z-r*.82,r*.3,r*.32,r*.15)
        orb(b,2,s*r*.42,y+.02,z-r*.92,r*.24,r*(.18 if mask else .255),r*.11)
        orb(b,4,s*r*.43,y+.05,z-r*1.015,r*.075,r*.075,.018)
        if mask:rod(b,1,(0,y+.07,z-r),(s*1.14*r,y+.8*r,z-r*.6),.07)
def tail(root,y,z,n,r,step):
    for j in range(n):
        a=(0,y,z);y+=.075+j*.015;z+=step
        root=joint('Tail',root,*a)
        rod(root,j%2,a,(0,y,z),r,r*.8)
        r*=.81
    return root,y,z
def warrior(root):
    robe=style=='mage'
    heavy=f in ('tank','club','cannon','claw')
    width=.49 if heavy else .34
    chest=joint('Chest',root,0,1.04,0)
    head=joint('Head',chest,0,1.67,0)
    orb(root,3,0,.98,0,.29,.21,.23)
    orb(chest,0,0,1.34,0,width,.44,.25)
    orb(chest,1,0,1.06,0,.33,.083,.25)
    orb(chest,3,0,1.08,-.23,.14,.11,.06)
    orb(chest,2,0,1.08,-.28,.09,.08,.035)
    orb(chest,2,0,1.46,-.25,.1,.15,.06)
    face(head,1.94,0,.335,not robe)
    if robe:
        orb(head,5,0,1.91,-.103,.29,.29,.23)
        for s in sides:
            orb(head,3,s*.117,1.935,-.312,.047,.066,.023)
            orb(head,4,s*.124,1.959,-.334,.017,.018,.009)
        rod(root,0,(0,.98,0),(0,.11,.06),.235,.555)
        rod(root,1,(0,.16,.06),(0,.09,.06),.55,.57)
    if f=='hood':
        orb(head,0,0,2.02,.05,.411,.412,.38)
        orb(head,3,0,1.96,-.26,.306,.3,.073)
    if f=='nurse':
        orb(head,1,0,2.22,0,.34,.145,.29)
        orb(head,2,0,2.26,-.24,.044,.095,.038)
        orb(head,2,0,2.26,-.24,.099,.041,.038)
    if f in ('hood','duke','cape','royal','rifle','club'):
        cape=joint('Mantle',chest,0,1.62,.18)
        for j in range(-3,4):
            rod(cape,1 if j in (-3,3) else 0,(j*.085,1.61,.17),(j*.22,.3+.08*abs(j),.58),.09,.175,.5)
    if f in ('punk','gold','heart','club','tank','crown'):
        for j in range(6):
            rod(head,1 if f!='punk' else 0,(0,2.12,-.2+.08*j),(0,2.6-.04*j,-.1+.135*j),.124)
    for s in sides:
        for j in range(3):
            rod(chest,1,(0,1.32+j*.1,.21),(s*width,1.4+j*.1,.1),.036,.02)
        rod(chest,1,(0,1.29,-.23),(s*width,1.57,-.13),.076,.035)
        if robe:
            hair=joint('Mantle',head,s*.235,2,.06)
            for j in range(3):
                rod(hair,1,(s*.22,2.08,.12*j),(s*(.36+j*.115),.95+j*.155,.25+j*.12),.13,.025)
            rod(head,1,(0,2.19,-.18),(s*.28,1.95,-.28),.13,.03)
        if f not in ('hood','harp','nurse','katana','rifle','club'):
            rod(head,1,(s*.18,2.08,0),(s*(.39 if heavy else .33),2.45,.22),.102)
        if f in ('moth','fairy','gold','lily'):wing(chest,s,.19,1.54,.16,1.25 if f!='gold' else .95)
        if f in ('cannon','tank','claw'):
            rod(chest,3,(s*.42,1.77,.42),(s*.42,1.86,-.42),.125,.105)
            orb(chest,2,s*.42,1.86,-.43,.08,.08,.03)
        leg=joint('Hip',root,s*.166,.94,0)
        shin=joint('Knee',leg,s*.263,.55,-.06)
        rod(leg,3,(s*.166,.97,0),(s*.263,.52,-.06),.14,.105)
        rod(shin,0,(s*.263,.57,-.06),(s*.33,.135,0),.144,.103)
        orb(shin,1,s*.265,.54,-.15,.092,.11,.065)
        orb(shin,3,s*.33,.105,-.056,.133,.104,.21)
        arm=joint('Arm',chest,s*width,1.55,0)
        elbow=joint('Elbow',arm,s*(width+.18),1.2,-.04)
        x=s*(width+.18)
        rod(arm,3,(s*width,1.55,0),(x,1.18,-.04),.135,.101)
        orb(arm,1,s*width,1.55,0,.247 if heavy else .165,.16,.185)
        rod(elbow,0,(x,1.23,-.04),(x,1,-.32),.19 if heavy else .134,.118)
        orb(elbow,1,x,1,-.32,.17 if heavy else .126,.142,.14)
        if f=='rifle' and s==hand:
            rod(elbow,3,(x,1.1,-.18),(x,.66,-1.04),.11,.073)
            rod(elbow,2,(x,1.18,-.22),(x,.93,-.71),.06,.049)
        if s==hand and f in ('katana','duke','blade','lily','harp','cape','club','claw','royal'):
            rod(elbow,3,(x,.78,-.21),(x,1.24,-.46),.045,.045)
            rod(elbow,2,(x-.2,1.16,-.42),(x+.2,1.16,-.42),.043,.043)
            rod(elbow,1,(x,1.16,-.42),(x+s*.29,2.19,-.86),.095,.23 if f=='club' else .008,.68)
            if f in ('royal','harp','lily'):orb(elbow,2,x+s*.29,2.18,-.86,.13,.16,.13)
def creature(root):
    if style=='bike':
        for s in sides:
            wheel=joint('Wheel',root,0,.45,s*.78)
            for j in range(16):
                t=j*pi/8
                orb(wheel,3,0,.45+.34*sin(t),s*.78+.34*cos(t),.14,.105,.105)
                rod(wheel,1,(0,.45,s*.78),(0,.45+.31*sin(t),s*.78+.31*cos(t)),.028,.021)
            rod(root,1,(s*.14,.45,-.78),(s*.14,1.34,-.39),.065,.044)
            rod(root,1,(s*.12,.45,.78),(s*.12,.7,-.05),.075,.084)
            rod(root,3,(0,1.35,-.39),(s*.43,1.39,-.32),.04,.05)
            rod(root,1,(s*.23,.65,0),(s*.3,1.12,1.04),.14,.079)
        orb(root,0,0,.71,0,.33,.36,.54)
        orb(root,1,0,1,-.31,.32,.28,.48)
        orb(root,3,0,1,.43,.26,.083,.5)
        orb(root,2,0,1.09,-.76,.19,.114,.083)
        return
    beast=style=='hound'
    fish=style=='fish'
    bird=style=='bird'
    serpent=style=='wyrm'
    y=1 if beast or bird else 1.2
    size=.68 if f in ('puffer','eye','chick','mola') else .46
    depth=.81 if beast or fish else .48
    orb(root,0,0,y,0,size,size,depth)
    orb(root,1,0,y-size*.38,-.084,size*.844,size*.74,depth*.942)
    if serpent:
        root2=root
        for j in range(4):
            root2=joint('Neck',root2,0,y,-.14*j)
            rod(root2,j%2,(0,y,-.14*j),(0,y+.24,-.14*j-.14),.28-j*.02,.26-j*.02)
            y+=.24
        head=joint('Head',root2,0,y,-.54)
        z=-.69
    else:
        z=-depth*.86
        y+=.22 if beast else .32 if bird else .025
        head=joint('Head',root,0,y,z+.18)
    if f=='eye':
        orb(head,4,0,y,-.44,.27,.27,.16)
        orb(head,2,0,y,-.56,.17,.18,.079)
        orb(head,3,0,y,-.63,.045,.15,.025)
    elif fish:
        for s in sides:
            orb(head,3,s*.254,y+.08,z-.086,.113,.11,.077)
            orb(head,2,s*.254,y+.084,z-.14,.079,.074,.04)
        if f in ('drill','saw'):
            rod(head,1,(0,y,z),(0,y,-1.82),.26)
            for i in range(6):
                r=.25-i*.035
                orb(head,3,0,y,z-.17*i,r,r,.057)
        if f=='saw':
            for j in range(12):
                u=j*pi/6
                rod(root,1,(0,1.15+.29*sin(u),.55+.29*cos(u)),(0,1.15+.55*sin(u),.55+.55*cos(u)),.09)
        if f=='bulb':orb(head,1,0,y+.32,z,.38,.38,.38)
    else:face(head,y,z,.34 if bird else .42,f=='mask')
    if bird:
        rod(head,2,(0,y-.06,z-.23),(0,y-.118,z-.65),.137)
    elif beast or serpent or f=='shark':
        snout=z-(.18 if fish else .41)
        orb(head,1,0,y-.087,snout,.275,.132,.241)
        jaw=joint('Jaw',head,0,y-.14,snout+.13)
        orb(jaw,0,0,y-.23,snout,.232,.069,.23)
        for s in sides:rod(head,4,(s*.16,y-.127,snout-.14),(s*.145,y-.297,snout-.152),.052)
    if f=='puffer':
        for j in range(32):
            u=(j+.5)/16-1;a=j*2.4
            v=[(1-u*u)**.5*cos(a),u,(1-u*u)**.5*sin(a)]
            rod(root,1,[.55*v[0],1.2+.55*u,.56*v[2]],[v[0],1.2+u,v[2]],.099)
    if f!='eye':
        for i in range(4):
            rod(root,1,(0,1.22 if beast or bird else 1.5,i*.147),(0,1.65+.06*(i%2) if beast or bird else 1.94,i*.147+.22),.125)
    b,h,d=tail(root,1 if beast or bird else 1.2,depth*.62,6 if serpent else 3,.26 if serpent else .16,.32 if serpent else .23)
    for s in sides:
        if fish or bird or serpent:
            rod(b,1,(0,h,d),(s*(.11 if fish else .43),h+s*.45,d+.42),.15)
        if bird or f in ('mask','drake','kelp','rabbit'):
            wing(root,s,.275,1.23,.05,.82 if f in ('rabbit','chick') else 1.39)
        if f in ('bull','skull','bone','drake','kelp','rabbit','falcon','eye','abyss','pug','comet'):
            rod(head,1,(s*.231,y+.176,z),(s*(.75 if f=='bull' else .38),y+(.95 if f=='rabbit' else -.23 if f=='pug' else .62),z+.21),.14,.066 if f in ('rabbit','pug') else .01)
        if fish or f=='abyss':
            fin=joint('Wing',root,s*.32,1.22,0)
            rod(fin,1,(s*.34,1.22,-.12),(s*1.02,.88,.59),.21,.008,.44)
            rod(fin,2,(s*.41,1.23,-.18),(s*.93,.98,.36),.049)
        if beast or bird or f=='rabbit':
            for back in ([-.48,.49] if beast else [0]):
                x=s*(.32 if beast else .19)
                r=.153 if beast else .073
                hip=joint('Hip',root,x,.86,back)
                knee=joint('Knee',hip,x,.47,back+.12)
                rod(hip,0,(x,.88,back),(x,.47,back+.12),r*1.29,r)
                rod(knee,1,(x,.47,back+.12),(x,.13,back),r,r*.7)
                orb(knee,0,x,.12,back-.055,r*1.09,.122,r*1.51)
        if f=='comet':
            for j in range(4):
                rod(root,2 if j%2 else 1,(s*.14,1.1+.07*j,.42),(s*.38,1.28+.15*j,1.64+.1*j),.12)
        if f in ('bone','comet','fire','kelp','skull'):
            for j in range(5):
                rod(root,2,(s*.29,1.13,.15*j),(s*(.5+.07*j),1.53,.37+.19*j),.087)
        if f=='mask':rod(head,2,(s*.09,y,z-.39),(s*.77,y+.21,z-.54),.065)

# Sample joint channels at authoring time. Unity interpolates local XYZ tracks.
def key(b,t,mode,idx):
    name=b['name'];x,y,z=b['p'];s=1 if x>=0 else -1
    side=s*hand
    a=t*pi
    wave=sin(2*a+z*2+idx*.43)
    crest=sin(a)**2
    power=1+(idx%7)*.055
    attack=mode==2;guard=mode==3;enter=mode==0
    k=sin(pi*min(t/.43,1)) if guard else sin(a)
    wind=sin(pi*min(1,t/.34))
    hit=sin(pi*max(0,(t-.34)/.66))
    if attack:k=sin(pi*max(0,(t-.34)/.96))-.47*wind
    if guard:k=.78*sin(a)**.45+.22*k
    if mode==1:k=.095*wave
    v=k*power
    swing=(sin(2*a) if enter else k)*power
    if name=='Body':
        if enter:return [(-34 if style in ('bird','fish') else 19)*v,spin*(1-t)**3,hand*15*swing]
        if attack:
            return dict(pounce=[-38*v,9*v,0],ram=[-28*v,0,8*v],gust=[25*v,-30*v,0],
              bite=[-23*v,18*swing,8*v],dive=[-55*v,14*v,25*v],cleave=[-18*v,-57*v*hand,21*v*hand],
              cast=[16*v,36*v*hand,-7*v],drill=[0,12*v,360*t*hand],coil=[-39*v,67*v,23*v],
              stab=[-26*v,31*v*hand,0],shoot=[12*v,28*v*hand,0],kick=[19*v,46*v*hand,12*v],
              punch=[-15*v,52*v*hand,17*v])[strike]
        if guard:return [dict(roll=8,lower=-24,veil=15,cross=-9,flare=19,duck=-31)[brace]*v,hand*19*v,(45 if brace=='roll' else 6)*v*hand]
        return [3*wave,8*sin(2*a),2*wave]
    if name=='Wheel':return [(720 if attack else 360 if enter else 0)*t,0,0]
    if name=='Head':return [(-19 if guard else 16)*v,hand*(7*wave if mode==1 else -23*v),5*v]
    if name=='Chest':return [-15*v,hand*(26 if attack else 9)*v,0]
    if name=='Jaw':return [-35*abs(v),0,0]
    if name=='Neck':return [-9*v,7*swing,2*v]
    if name=='Tail':return [6*wave,12*wave+11*swing,0]
    if name=='Mantle':return [-12*abs(v),9*wave,5*wave]
    if name in ('Wing','Fan'):
        fold=58 if guard and brace!='flare' else -31
        return [0,s*fold*v*(.32 if name=="Fan" else 1),s*((19 if name=='Wing' else 8)*wave+18*v)]
    if name=='Arm':
        if guard:return [69*k,-s*42*k,s*14*k]
        return [(85 if side>0 and attack else 31)*v,s*23*swing,s*(57 if enter or strike in ('gust','cast') else 22)*k]
    if name=='Elbow':return [(43 if guard else -24 if attack else 17)*k,s*19*k,0]
    if name=='Hip':return [(79 if attack and strike=='kick' and side>0 else 22*side if not guard else 26)*k,0,s*6*k]
    if name=='Knee':return [(-42 if guard else -22)*abs(k),0,0]
    raise ValueError(name)

def build(idx,row,c):
    global bones,parts,style,f,hand,spin,strike,brace
    code,style,f,dye,trim,light,spin,bpm,strike,brace,hand=row.split()
    assert c['code'].endswith('-'+code)
    spin=int(spin);hand=int(hand)
    bones=[];parts=[]
    root=joint('Body',-1,0,1,0)
    (warrior if style in ('mage','knight') else creature)(root)
    for bone in bones:
        bone['keys']=[round(d*10) for mode in range(4) for j in range(13) for d in key(bone,j/12,mode,idx)]
    return dict(code=c['code'],form=f,bpm=int(bpm),colors=[dye,trim,light,'171528','fffdfa','f4b9a5'],
        bones=bones,parts=[round(v*1000) for part in parts for v in part])
def library():
    cards=[c for c in json.loads((res/'Catalog.json').read_text())['cards'] if c['model']]
    assert len(cards)==len(designs.splitlines())==42
    return [build(i,row,c) for i,(row,c) in enumerate(zip(designs.splitlines(),cards))]
if __name__=='__main__':
    rigs=library()
    for mode in range(4):
        assert len({tuple(tuple(b['keys'][39*mode:39*(mode+1)]) for b in r['bones']) for r in rigs})==42
    payload=json.dumps(dict(rigs=rigs),separators=(',',':')).encode()
    (res.parents[1]/'Animation/Resources/BSC/Figurines.txt').write_text(base64.b64encode(gzip.compress(payload,mtime=0)).decode()+'\n')
    print(len(rigs),'rigs',sum(len(r['bones']) for r in rigs),'bones')
