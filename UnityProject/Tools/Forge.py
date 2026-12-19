"""Build the runtime miniature library. Python 3, standard library only.
Coordinates are absolute in bind space, front faces -Z. Each row controls
silhouette, armour, face, three enamel colours and four choreography tracks.
Motion columns: entrance yaw, idle beats/min, strike, brace, dominant side.
"""
from pathlib import Path
from math import sin,cos,pi,tau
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
def panel(b,c,a,d,e):
    parts.append([b,c,*a,*d,*e,2])
def wing(root,s,x,y,z,length,feathers=6):
    b=joint('Wing',root,s*x,y,z)
    k=joint('Fan',b,s*(x+.42*length),y+.36*length,z+.12)
    rod(b,0,(s*x,y,z),(s*(x+.54*length),y+.43*length,z+.14),.095,.055)
    if f in ('moth','fairy','mask','drake','kelp'):
        # Lobes on separate folding spars, with an inset cell or membrane.
        for j,(dx,dy) in enumerate([(1,.94),(.85,.28),(.66,-.5)]):
            if f=='drake':dx*=.73
            pivot=(s*x,y,z)
            tip=(s*(x+dx*length),y+dy*length,z+.33)
            a=(s*(x+dx*.6*length),y+(dy*.64+.25)*length,z+.11)
            d=(s*(x+dx*.74*length),y+(dy*.67-.35)*length,z+.21)
            bone=k if j<2 else b
            panel(bone,1,pivot,a,tip);panel(bone,0,pivot,tip,d)
            rod(bone,6,pivot,tip,.037,.011)
            rod(bone,6,a,tip,.031,.009)
            if f in ('fairy','moth'):
                cx=s*(x+.65*dx*length);cy=y+.63*dy*length
                orb(bone,3,cx,cy,z+.09,.106,.14,.034)
                orb(bone,7,cx,cy,z+.053,.066,.098,.02)
                orb(bone,4,cx,cy+.03,z+.028,.026,.054,.01)
        return
    for j in range(feathers):
        u=j/(feathers-1)
        a=(s*(x+(.39-.27*u)*length),y+(.34-.26*u)*length,z+.13)
        end=(s*(x+length*(1-.34*u*u)),y+length*(.86-1.22*u),z+.32+.19*u)
        bone=k if u<.6 else b
        if f=='fire':end=(end[0]*1.21,end[1]+.29*cos(5*u),end[2])
        for side in sides:
            panel(bone,1 if side<0 else 0,a,(a[0]*.4+end[0]*.6,a[1]*.4+end[1]*.6+.17*side,end[2]-.16),end)
        rod(bone,6,a,end,.055,.012,.45)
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
    if f in ('punk','gold','tank','crown'):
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
        if f in ('duke','moth','claw','royal'):
            rod(head,1,(s*.18,2.08,0),(s*(.39 if heavy else .33),2.45,.22),.102)
        if f in ('moth','fairy'):wing(chest,s,.19,1.54,.16,1.25 if f!='gold' else .95)
        if f in ('cannon','tank'):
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
        if s==hand and f in ('katana','duke','blade','lily','harp','cape','club'):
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
        if f=='drill':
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
    if f in ('falcon','drake','kelp','comet','bone','skull','shark'):
        for i in range(4):
            rod(root,1,(0,1.22 if beast or bird else 1.5,i*.147),(0,1.65+.06*(i%2) if beast or bird else 1.94,i*.147+.22),.125)
    b,h,d=tail(root,1 if beast or bird else 1.2,depth*.62,6 if serpent else 3,.26 if serpent else .16,.32 if serpent else .23)
    for s in sides:
        if fish or bird or serpent:
            rod(b,1,(0,h,d),(s*(.11 if fish else .43),h+s*.45,d+.42),.15)
        if bird or f in ('mask','drake','kelp'):
            wing(root,s,.275,1.23,.05,.82 if f in ('rabbit','chick') else 1.39)
        if f in ('drake','kelp','falcon','abyss','comet'):
            rod(head,1,(s*.231,y+.176,z),(s*.38,y+.62,z+.21),.14)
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

# Per-form art direction. Two secondary enamels, entry flare, counterturn,
# anticipation, contact (out of 12), torso pitch, follow-through, limb accent.
profiles={}
for line in """comet ff361b ffa11c 39 -24 2 8 -27 18 38
bull 201624 e7d8ae 18 27 5 10 -32 -9 25
fairy 80eaff f476bf 62 32 4 8 14 29 42
drake 6e1430 ffa72f 45 -48 3 9 -24 25 44
moth 221a43 c8c6ff 79 26 3 7 -18 32 38
duke 513447 ff2333 23 -52 5 9 -22 46 54
rabbit fff1c6 ff9428 31 14 3 8 -15 11 29
lily 664035 ffdb84 42 21 5 10 13 -29 48
saw 192834 43ffd2 28 -19 3 9 -12 18 36
kelp c5ef5d 14dfe3 66 47 4 8 -19 38 28
ruby 700525 ffcb61 72 -28 2 7 -25 14 52
hood 372749 987f94 16 37 5 8 -26 42 31
bone 3b0e54 d362fc 34 22 3 8 -32 -25 45
pug 2d1a4e c2a2fc 12 -18 4 10 -19 14 19
skull e8d8ac b41930 27 31 3 9 -29 23 52
katana 472739 ff4160 21 56 5 8 -17 54 51
fire ffc43c f71443 88 -35 4 9 12 41 62
harp c287e1 292440 48 26 5 9 18 22 46
royal ffcc64 8b1a3b 33 -29 6 10 16 -34 36
mask ecd8ae 7916c9 55 39 3 7 -22 -28 43
rifle cbe1f0 d5fc25 24 -30 4 8 17 11 34
turbo 211832 ef3943 18 45 3 9 -18 32 28
punk 61fa56 f72d7c 32 -37 3 8 23 36 54
claw d6f755 0bd5ef 46 46 5 9 -21 48 58
blade b7d8ef 20d1ee 35 -31 4 7 -24 33 41
heart f8d238 eefbff 58 22 3 9 17 -38 47
cape 31253a 11cde9 41 -44 5 8 -25 28 39
cannon d73227 e2d33a 29 19 6 10 24 18 41
tank ffae15 eef8ff 13 -25 5 9 -28 26 26
crown eb2635 ffce27 36 43 3 7 -27 48 44
gold ffe47a da4a24 64 -59 4 9 28 40 58
eye f9d5fd 81dcff 47 17 5 9 21 23 25
club 773127 723452 14 43 6 10 -36 57 63
nurse 652383 d49be1 61 32 5 8 18 -42 51
puffer 686951 b2e52e 22 -18 4 9 -15 17 32
bulb fe873e 59ee7e 32 38 5 10 25 -26 33
mola 112f21 55fc67 46 -28 4 7 -21 19 47
abyss 0b232c 369baf 49 53 5 10 -32 51 36
chick fff0bd ff6437 53 -16 3 8 -19 22 43
falcon 462454 f2c2c3 67 39 2 8 -37 28 57
shark 820a35 ef1654 26 -37 3 8 -26 -22 52
drill 23252d a0e04f 38 21 4 10 -14 35 37""".splitlines():
    form,edge,accent,*values=line.split()
    profiles[form]=edge,accent,tuple(map(int,values))

def details(root):
    head=next((i for i,b in enumerate(bones) if b['name']=='Head'),root)
    if style in ('knight','mage'):
        chest=1
        mage=style=='mage'
        width=.49 if f in ('tank','club','cannon','claw') else .34
        for s in sides:
            def p(x,y,z):return (s*x,y,z)
            if mage:
                # Eyeliner, iris, sidelocks and floating skirt gores.
                orb(head,5,s*.11,1.92,-.291,.127,.117,.052)
                orb(head,3,s*.115,1.937,-.342,.061,.061,.015)
                orb(head,2,s*.115,1.929,-.354,.041,.052,.012)
                orb(head,3,s*.115,1.937,-.366,.019,.036,.009)
                orb(head,4,s*.098,1.957,-.375,.012,.012,.007)
                rod(head,3,p(.07,1.976,-.352),p(.205,2,-.325),.016)
                rod(head,6,p(.012,1.812,-.313),p(.059,1.823,-.307),.009)
                for j in range(4):
                    x=.082*j
                    panel(head,1,p(x,2.233,-.19),p(x+.109,2.162,-.23),p(x+.01,2.016-.025*j,-.369+.018*j))
                    panel(root,6 if j%2 else 1,p(.09*j,.98,-.22+.07*j),p(.13*j,.16,-.55+.11*j),p(.18*(j+1),.065+.045*j,-.41+.113*j))
                if f in ('lily','nurse','royal','fairy'):
                    for j in range(6):
                        a=j*pi/3
                        orb(head,7,s*(.271+.089*cos(a)),2.094+.089*sin(a),-.202,.045,.051,.031)
                    orb(head,2,s*.271,2.094,-.24,.062,.062,.04)
                if f=='nurse':
                    for j in range(3):
                        w=joint('Ribbon',head,*p(.25,2,.14*j))
                        rod(w,1,p(.26,2,.14*j),p(.73+j*.14,1.67-.21*j,.2),.093,.05)
                        rod(w,6,p(.73+j*.14,1.67-.21*j,.2),p(.6+j*.18,1.13-.21*j,.16),.055)
            else:
                # Faceted visor and jaw with a separate colour break on the temple.
                brow=.21 if f in ('punk','blade','tank','gold','crown') else .14
                panel(head,3,p(.01,1.82,-.354),p(.315,2.112,-.257),p(.293,1.847,-.291))
                panel(head,7 if f in ('rifle','gold','claw') else 4,p(.023,1.983,-.373),p(.289,1.94+brow*.57,-.31),p(.116,1.856,-.369))
                panel(head,2,p(.062,1.967,-.382),p(.241,2.01,-.343),p(.122,1.885,-.383))
                panel(head,6,p(0,1.98,-.384),p(.347,2.169,-.236),p(.293,2.017,-.319))
                panel(head,1,p(0,1.668,-.231),p(.232,1.81,-.293),p(0,1.863,-.369))
                for j in range(3):
                    rod(head,3,p(.048+j*.03,1.78,-.331+j*.01),p(.103+j*.03,1.815,-.314+j*.01),.009,.009)
                orb(head,6,s*.315,1.942,0,.063,.118,.12)
                orb(head,2,s*.359,1.942,0,.03,.078,.076)
            if f=='katana':
                panel(head,6,p(.04,2.266,-.148),p(.279,2.063,-.283),p(.18,1.971,-.413))
                rod(head,0,p(.24,2.06,-.103),p(.418,2.444,.04),.068)
            if f=='harp':
                for j in range(3):
                    panel(head,1,p(.1*j,2.23,-.17),p(.098+.1*j,2.123,-.324),p(.054+j*.106,1.961,-.385))
            if f=='royal':
                for j in range(3):
                    rod(head,6,p(.097*j,2.165,-.197),p(.158*j,2.49-.065*j,-.14),.052)
            if f=='hood':
                panel(head,0,p(0,2.5,.01),p(.44,1.86,-.1),p(0,2.043,-.437))
                rod(head,6,p(0,1.887,-.367),p(.32,1.954,-.238),.061,.074)
            if f=='duke':
                for j in range(3):panel(head,4,p(.06*j,2.25,-.148),p(.14+.07*j,2.19,-.196),p(.05+.14*j,1.91-.095*j,-.398+.073*j))
            if f in ('gold','crown','blade','turbo','punk','heart','tank','claw','moth'):
                for j in range(3):
                    panel(head,6 if j%2 else 0,p(.02,2.07,-.318+j*.065),p(.235,2.04,-.241+j*.062),p(.21+j*.108,2.54-j*.108,.06*j))
            # Layered breastplate with an inset edge and a rear spine.
            for j in range(3):
                y=1.27+j*.103
                panel(chest,6 if j==2 else 0,p(0,y,-.305),p(width+.036,y+.205,-.155),p(.13,y+.035,-.311))
                rod(chest,1,p(.02,y,-.314),p(width,y+.167,-.185),.017,.011)
                panel(chest,6,p(.03,y,.244),p(width,y+.13,.108),p(.06,y+.146,.237))
            arm=next(i for i,b in enumerate(bones) if b['name']=='Arm' and b['p'][0]*s>0)
            if not mage:
                for j in range(3):
                    reach=(.37 if f in ('duke','crown','claw','club','tank') else .24)-.028*j
                    panel(arm,6 if j==0 else 0,p(width-.13,1.63-j*.071,-.11),p(width+reach,1.86-.162*j,.038),p(width+.116,1.444-.062*j,-.173))
                    rod(arm,1,p(width+.116,1.444-.062*j,-.178),p(width+reach,1.86-.162*j,.038),.025,.006)
                for j in range(3):
                    panel(arm+1,6,p(width+.036,1.24-j*.075,-.138-j*.07),p(width+.364,1.29-j*.075,-.116-j*.08),p(width+.2,1.068-j*.07,-.286-j*.052))
                if f in ('cannon','tank'):
                    rod(chest,6,p(.49,1.55,.26),p(.75,2.15,.46),.128,.104)
                    rod(chest,3,p(.75,2.15,.46),p(.83,2.32,.51),.075,.075)
                if f=='claw':
                    for j in range(4):rod(arm+1,7 if s==hand else 6,p(.68,.98,-.32),p(.44+j*.148,.74,-.96),.071)
                if f in ('rifle','hood','cannon') and s==hand:
                    rod(arm+1,3,p(.52,1,-.3),p(.57,1.06,-1.18),.077,.05)
                    orb(arm+1,7,s*.57,1.06,-1.19,.044,.044,.015)
            if f in ('punk','blade','tank','claw','cape','rifle','heart','gold','crown','cannon'):
                # Belt cartridges and inset greaves.
                orb(chest,7,s*.134,1.047,-.25,.066,.079,.047)
                for j in range(2):
                    rod(chest,6,p(.17+j*.059,.982,-.245),p(.17+j*.059,1.132,-.222),.03,.03)
                shin=next(i for i,b in enumerate(bones) if b['name']=='Knee' and b['p'][0]*s>0)
                panel(shin,6,p(.193,.51,-.135),p(.38,.527,-.137),p(.345,.118,-.151))
                rod(shin,1,p(.298,.526,-.17),p(.345,.118,-.161),.035,.018)
                if f=='tank':orb(arm+1,0,s*.65,1,-.302,.235,.22,.203)
            if f in ('gold','katana','harp'):
                for j in range(4):
                    k=joint('Ribbon',chest,*p(.19,1.55,.19))
                    rod(k,1,p(.19,1.55,.19),p(.66+j*.124,1.87-.438*j,.91),.04 if f=='gold' else .086,.01)
        return
    if style=='bike':
        for s in sides:
            panel(root,1,(0,1.4,-.58),(s*.416,.9,-.391),(0,.685,-.997))
            panel(root,6,(0,1.292,-.707),(s*.272,1.14,-.758),(0,.908,-.971))
            rod(root,7,(0,1.258,-.798),(s*.219,1.084,-.844),.043,.02)
            rod(root,6,(s*.28,.69,.31),(s*.37,.778,1.38),.086,.054)
        return
    creature_details(root,head)

def creature_details(root,head):
    _,y,z=bones[head]['p']
    z=-.69 if style=='wyrm' else z-.18
    fish=style=='fish'
    bird=style=='bird'
    if f=='saw':
        rod(head,6,(0,1.3,-.56),(0,1.52,-1.223),.287,.098)
        for j in range(8):
            rod(head,4,(0,1.199+.036*j,-.741-.069*j),(0,1.104+.036*j,-.757-.069*j),.039)
    if f=='eye':
        tip=root
        for i in range(9):
            a=i*.34
            start=(-.78*sin(a),1.2-.64*cos(a),.23)
            tip=joint('Tail',tip,*start)
            rod(tip,1,start,(-.78*sin(a+.34),1.2-.64*cos(a+.34),.23),.039-.003*i,.035-.003*i)
        orb(head,7,0,y-.42,-.558,.083,.115,.074)
        orb(head,4,.062,y+.076,-.679,.042,.044,.02)
    if f=='saw':
        disc=joint('Wheel',root,0,.85,-.94)
        for j in range(16):
            a=tau*j/16
            def ring(t,r):return (0,.85+r*sin(t),-.94+r*cos(t))
            panel(disc,6,ring(a,.11),ring(a,.387),ring(a+.4,.39))
            panel(disc,1,ring(a,.37),ring(a+.25,.49),ring(a+.4,.37))
            rod(disc,7,ring(a,.263),ring(a+.4,.263),.018,.018)
        rod(disc,1,(-.11,.85,-.94),(.11,.85,-.94),.118,.118)
    for s in sides:
        def p(x,h,d):return (s*x,y+h,z+d)
        if f=='eye':
            orb(head,0,s*.378,y+.48,.02,.163,.188,.13)
            orb(head,1,s*.378,y+.48,-.081,.122,.149,.062)
            continue
        eye=.254 if fish else .145 if bird else .177
        ey=.084 if fish else .012
        ez=-.193 if fish else -.353 if bird else -.442
        orb(head,3,*p(eye,ey,ez),.052,.067,.025)
        orb(head,4,*p(eye-.014,ey+.028,ez-.021),.019,.021,.009)
        if f not in ('rabbit','pug','chick','mask'):
            panel(head,6,p(eye-.118,ey+.02,ez-.02),p(eye+.19,ey+.174,ez+.093),p(eye,ey+.154,ez+.035))
        if f in ('bull','bone','skull'):
            panel(head,1,p(0,.368,-.246),p(.243,.108,-.437),p(0,-.158,-.658))
            rod(head,6,p(.251,.185,-.132),p(.68,.297,-.077),.115,.072)
            rod(head,6,p(.68,.297,-.077),p(.557,.62,-.048),.077)
            for j in range(5):
                rod(root,1,(s*.15,1.41,.16*j-.37),(s*.46,.97,.16*j-.37),.043,.018)
            if f=='skull':
                orb(root,1,s*.386,1.098,-.23,.19,.235,.194)
                orb(root,3,s*.491,1.13,-.376,.088,.1,.054)
                orb(root,7,s*.508,1.145,-.408,.05,.06,.032)
        if f=='pug':
            rod(head,6,p(.234,.199,-.065),p(.467,-.126,.038),.153,.107)
            for j in range(5):
                orb(head,6,*p(.061*j,-.176+.011*j,-.629+.017*j),.019,.046,.025)
        if f in ('rabbit','chick'):
            orb(head,4,*p(.118,-.118,-.32),.178,.126,.089)
            if f=='rabbit':
                orb(head,4,*p(.386,.309,.003),.209,.106,.114)
                rod(head,4,p(.198,.217,-.047),p(.96,.459,.23),.103,.097)
                rod(head,7,p(.241,.244,-.14),p(.942,.46,.147),.053,.031)
        if f=='mask':
            panel(head,6,p(0,.498,-.25),p(.418,.182,-.235),p(0,-.418,-.469))
            rod(head,3,p(.067,0,-.439),p(.284,.1,-.349),.033,.014)
        if f in ('comet','ruby','fire','falcon','kelp','drake','abyss'):
            for j in range(4):
                panel(head,6 if j%2 else 1,p(.04,.29-.085*j,-.2),p(.28,.035-.112*j,-.29),p(.405+.09*j,.654-.191*j,.35))
            for j in range(5):
                b=joint('Ribbon',root,s*.1,1.23,.35)
                rod(b,7 if j%2 else 6,(s*.105,1.235,.32),(s*(.15+.15*j),1.65-.147*j,1.485+.236*j),.093,.006)
        if style in ('hound','wyrm') or f=='shark':
            for j in range(4):
                zz=-.59+.094*j if not fish else -.37+.068*j
                rod(head,4,p(.176+.014*j,-.137,zz),p(.187+.014*j,-.244-.026*(j%2),zz),.03)
            for j in range(3):
                panel(root,6 if j==0 else 0,(s*.19,1.43,.21*j-.46),(s*.457,1.02,.21*j-.367),(s*.604,1.534,.212*j-.02))
        if fish:
            for j in range(4):
                rod(root,6,(s*.327,1.453,.121*j-.34),(s*.43,1.136,.128*j-.43),.032,.013)
            if f=='puffer':
                for j in range(6):
                    a=j*pi/3
                    panel(root,6,(s*.48,1.2+.23*sin(a),.37*cos(a)),(s*.48,1.2+.33*sin(a+.82),.42*cos(a+.82)),(s*.882,1.2+.56*sin(a),.68*cos(a)))
            if f in ('shark','mola','bulb'):
                panel(root,6,(0,1.56,-.15),(0,1.55,.48),(0,2.114,.32))
                for j in range(3):
                    panel(root,7,(s*.24,1.54,.152*j-.33),(s*.415,1.21,.152*j-.266),(s*.274,1.35,.152*j+.066))
            if f=='drill':
                for j in range(7):
                    a=j*.139
                    rod(head,6,p(.225-a*.18,0,-a),p(0,.22-a*.18,-a-.095),.035,.027)
        if bird:
            for j in range(3):
                panel(root,1,(s*.27,1.228-.134*j,-.25),(0,1.139-.11*j,-.491),(s*.195,.926-.134*j,-.403))
                rod(root,6,(s*.19,.12,-.064),(s*(.082+.107*j),.057,-.366),.043,.006)

def pose(b,t,mode,idx):
    v=key(b,t,mode,idx) if b['name']!='Ribbon' else [0,0,0]
    flare,twist,prep,impact,pitch,cut,accent=profile
    n=b['name'];x,y,z=b['p'];s=1 if x>=0 else -1
    frame=t*12
    def pulse(start,peak,end):
        if frame<=start or frame>=end:return 0
        u=(frame-start)/(peak-start) if frame<=peak else (end-frame)/(end-peak)
        return u*u*(3-2*u)
    if n=='Ribbon':
        wave=sin(2*pi*t+z*2+x)
        v=[8*wave,10*s*wave,5*wave]
    # Wind-up and contact are authored in the same 12-frame space as the clips.
    if mode==0:
        bloom=pulse(0,prep+1,impact+1)
        land=pulse(prep+1,impact,12)
        if n=='Body':v=[v[0]+.55*pitch*land,v[1]+twist*bloom,v[2]*.55]
        if n=='Head':v[0]+=flare*.41*(bloom-land)
        if n in ('Wing','Arm','Ribbon'):v[2]+=s*flare*(bloom-.42*land)
        if n in ('Knee','Mantle'):v[0]-=accent*.59*land
    if mode==2:
        wind=pulse(0,prep,impact)
        hit=pulse(prep,impact,12)
        snap=hit-.66*wind
        follow=pulse(prep+1,min(11,impact+1),12)
        if n=='Body':
            v=[pitch*snap,hand*cut*snap,hand*(360*t if strike=='drill' else .39*twist*snap)]
        elif n=='Arm':
            drive=1 if s==hand or strike in ('cast','shoot','gust') else -.38
            v=[(56+accent*.65)*snap*drive,s*cut*(wind-hit*.54),s*accent*(wind if strike!='cast' else hit)]
        elif n=='Elbow':v=[-accent*wind+20*hit,hand*cut*follow,hand*accent*.47*hit]
        elif n=='Hip' and strike=='kick' and s==hand:v=[102*hit-24*wind,hand*22*hit,hand*15*hit]
        elif n=='Knee' and strike=='kick' and s==hand:v=[-76*wind+7*hit,0,0]
        elif n=='Jaw':v=[-accent*wind-18*hit,0,0]
        elif n=='Head':v=[-.53*pitch*hit+14*wind,-.65*hand*cut*snap,-.17*twist*hit]
        elif n in ('Wing','Fan'):v=[9*wind,s*accent*snap,s*flare*(wind-.49*hit)*(.45 if n=='Fan' else 1)]
        elif n in ('Tail','Ribbon','Mantle'):v=[v[0]+accent*.31*follow,v[1]-hand*cut*.37*follow,s*accent*.41*wind]
        elif n=='Neck':v=[pitch*.32*snap,cut*.18*wind,0]
    return v

def build(idx,row,c):
    global bones,parts,style,f,hand,spin,strike,brace,profile
    code,style,f,dye,trim,light,spin,bpm,strike,brace,hand=row.split()
    assert c['code'].endswith('-'+code)
    spin=int(spin);hand=int(hand)
    edge,accent,profile=profiles[f]
    bones=[];parts=[]
    root=joint('Body',-1,0,1,0)
    (warrior if style in ('mage','knight') else creature)(root)
    details(root)
    for bone in bones:
        bone['keys']=[round(d*10) for mode in range(4) for j in range(13) for d in pose(bone,j/12,mode,idx)]
    return dict(code=c['code'],form=f,bpm=int(bpm),contact=profile[3],arc=profile[5],colors=[dye,trim,light,'171528','fffdfa','f4b9a5',edge,accent],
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
