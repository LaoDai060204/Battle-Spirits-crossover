using UnityEngine;
using UnityEngine.UI;
namespace BattleSpiritsCrossover {
 // One non-interactive overlay, one fixed pool. Coordinates enter in board space.
 [RequireComponent(typeof(CanvasRenderer))]
 public sealed class DuelEffectLayer:MaskableGraphic {
  struct Shot {
   public DuelEffectProfile style;
   public Vector2 start,end;
   public Color tint;
   public float born,length;
   public bool directional;
  }
  const int Capacity=24;
  readonly Shot[] pool=new Shot[Capacity];
  readonly DuelEffectProfile[] profiles=new DuelEffectProfile[12];
  int cursor,lastTick;
  bool activeShots;
  internal bool HasShots=>activeShots;
  public bool light;
  public void Configure(DuelEffectLibrary data){
   raycastTarget=false;
   if(data==null||data.profiles==null){Debug.LogWarning("Duel effects library missing");return;}
   foreach(var profile in data.profiles)
    if(profile!=null&&(uint)profile.cue<profiles.Length)profiles[(int)profile.cue]=profile;
  }
  public DuelEffectProfile Profile(DuelCue cue)=>profiles[(int)cue];
  static Vector2 ToLocal(Vector2 p)=>new Vector2(p.x-800,450-p.y);
  // Prefer a free slot, then the oldest cue in the lowest priority tier.
  // Cosmetic feedback must never evict a live life break or impact.
  static int Priority(DuelCue cue){
   switch(cue){
    case DuelCue.Life:return 3;
    case DuelCue.Hit:case DuelCue.Guard:return 2;
    case DuelCue.Summon:case DuelCue.Break:case DuelCue.Flash:return 1;
    default:return 0;
   }
  }
  public void Play(DuelCue cue,Vector2 start,Vector2 end,Color team,bool fast)=>
   Play(cue,start,end,team,fast?.55f:1f);
  public void Play(DuelCue cue,Vector2 start,Vector2 end,Color team,float timingScale)=>
   Play(cue,start,end,team,timingScale,false);
  public void Play(DuelCue cue,Vector2 start,Vector2 end,Color team,float timingScale,bool directional){
   var p=Profile(cue);if(!p)return;
   float now=Time.unscaledTime;
   var a=ToLocal(start);var b=ToLocal(end);
   int index=-1,priority=Priority(cue)+1,free=-1;
   for(int i=0;i<Capacity;i++){
    int slot=(cursor+i)%Capacity;
    var prior=pool[slot];
    float age=now-prior.born;
    if(!prior.style||age>=prior.length){if(free<0)free=slot;continue;}
    // Preserve travel direction and distinct core ticks. Never restart a burst
    // just because the same origin was observed twice in a single frame.
    if(prior.style==p&&age<(cue==DuelCue.Buff?.034f:.085f)&&
       (prior.start-a).sqrMagnitude<64&&(prior.end-b).sqrMagnitude<64)return;
    int tier=Priority(pool[slot].style.cue);
    if(tier<priority){priority=tier;index=slot;}
   }
   if(free>=0)index=free;
   if(index<0)return;
   // The declaration ends on the same beat as the attacking beam. Other
   // cues follow the authored profile, including the full summon tail.
   float duration=cue==DuelCue.Attack?.87f:Mathf.Clamp(p.duration,.1f,2f);
   pool[index]=new Shot{style=p,start=a,end=b,tint=Color.Lerp(p.tint,team,p.teamBlend),
    born=now,length=duration*timingScale,directional=directional};
   cursor=(index+1)%Capacity;activeShots=true;SetVerticesDirty();
  }
  public void ClearAll(){
   System.Array.Clear(seals,0,seals.Length);nextSeal=0;
   System.Array.Clear(pool,0,pool.Length);activeShots=false;cursor=0;lastTick=-1;SetVerticesDirty();
  }
  protected override void OnDisable(){
   ClearAll();
   base.OnDisable();
  }
  void Update(){
   if(!activeShots)return;
   int tick=Mathf.FloorToInt(Time.unscaledTime*(light?30:60));
   if(tick==lastTick)return;
   lastTick=tick;SetVerticesDirty();
  }
  static Vector2 Rad(float angle)=>new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
  static Color Fade(Color c,float f){c.a*=Mathf.Clamp01(f);return c;}
  static void Line(VertexHelper v,Vector2 a,Vector2 b,float width,Color c){
   Vector2 dir=(b-a).normalized,n=new Vector2(-dir.y,dir.x)*(width*.5f);
   int k=v.currentVertCount;
   v.AddVert(a-n,c,Vector2.zero);v.AddVert(a+n,c,Vector2.zero);
   v.AddVert(b+n,c,Vector2.zero);v.AddVert(b-n,c,Vector2.zero);
   v.AddTriangle(k,k+1,k+2);v.AddTriangle(k,k+2,k+3);
  }
  void Ring(VertexHelper v,Vector2 p,float r,float flat,float phase,float width,Color c,int sides=40){
   if(light&&sides>12)sides/=2;
   Vector2 last=p+Vector2.Scale(Rad(phase),new Vector2(r,r*flat));
   for(int i=1;i<=sides;i++){
    Vector2 next=p+Vector2.Scale(Rad(phase+i*6.2831853f/sides),new Vector2(r,r*flat));
    Line(v,last,next,width,c);last=next;
   }
  }
  // A declaration pulse runs along the persistent target rail. Stop before the
  // portrait so selecting an attacker never looks like life damage.
  void RushPulse(VertexHelper v,Shot shot,float t,Color tint){
   Vector2 delta=shot.end-shot.start;
   float span=delta.magnitude;
   if(span<82)return;
   Vector2 dir=delta/span,n=new Vector2(-dir.y,dir.x);
   float advance=(span-55)*Mathf.SmoothStep(0,1,t);
   int tails=light?1:3;
   for(int i=0;i<tails;i++){
    float reach=advance-25*i;
    if(reach<0)break;
    float scale=1-.16f*i;
    Vector2 tip=shot.start+dir*(30+reach);
    Color core=Fade(Color.Lerp(tint,Color.white,.67f),scale*(1-t*t));
    for(int sign=-1;sign<=1;sign+=2){
     Vector2 wing=tip-dir*(17*scale)+n*(sign*24*scale);
     if(!light)Line(v,tip,wing,14*scale,Fade(tint,.34f));
     Line(v,tip,wing,6*scale,core);
    }
   }
  }
  // Two opposed arc segments leave the central figure and its stats visible.
  void Crest(VertexHelper v,Vector2 at,float radius,float phase,float sweep,float width,Color tint){
   int steps=light?6:14;
   Vector2 last=Rad(phase)*radius;
   for(int i=1;i<=steps;i++){
    Vector2 next=Rad(phase+sweep*i/steps)*radius;
    float weight=width*(1-.78f*i/steps);
    Line(v,at+last,at+next,weight,tint);
    Line(v,at-last,at-next,weight,tint);
    last=next;
   }
  }
  // A second, small ring buffer shares this non-interactive canvas. No object,
  // particle material or coroutine is allocated per crest, fracture or clash.
  public enum Stamp { Arrival, Shatter, Clash, Crystal }
  struct Seal {
   public Stamp stamp;
   public int suit;
   public bool gold;
   public Vector2 point;
   public Color tint;
   public float start,life,radius;
  }
  readonly Seal[] seals=new Seal[12];
  int nextSeal;
  public void Mark(Stamp stamp,Vector2 at,int suit,Color tint,float strength,bool fast,bool gold=false)=>
   Mark(stamp,at,suit,tint,strength,fast?.62f:1f,gold);
  public void Mark(Stamp stamp,Vector2 at,int suit,Color tint,float strength,float timingScale,bool gold=false){
   float life=(stamp==Stamp.Arrival?.79f:stamp==Stamp.Clash?.35f:stamp==Stamp.Crystal?.54f:.76f)*timingScale;
   var point=ToLocal(at);
   float now=Time.unscaledTime;
   for(int i=0;i<seals.Length;i++){
    ref var old=ref seals[i];
    if(old.life>0&&old.stamp==stamp&&old.suit==suit&&now-old.start<.08f&&(point-old.point).sqrMagnitude<64){
     old.gold|=gold;
     old.radius=Mathf.Max(old.radius,Mathf.Clamp(strength,18,156));
     SetVerticesDirty();return;
    }
   }
   int index=-1;
   for(int i=0;i<seals.Length;i++){
    int slot=(nextSeal+i)%seals.Length;
    var old=seals[slot];
    if(old.life<=0||Time.unscaledTime-old.start>=old.life){index=slot;break;}
    if(index<0&&old.stamp!=Stamp.Clash&&old.stamp!=Stamp.Crystal)index=slot;
   }
   if(index<0){
    if(stamp!=Stamp.Clash&&stamp!=Stamp.Crystal)return;
    index=nextSeal;
   }
   seals[index]=new Seal{stamp=stamp,point=point,gold=gold,suit=suit,tint=tint,
    start=now,life=life,radius=Mathf.Clamp(strength,18,156)};
   nextSeal=(index+1)%seals.Length;activeShots=true;SetVerticesDirty();
  }
  static void Facet(VertexHelper v,Vector2 basePoint,Vector2 tip,float width,Color c){
   var d=tip-basePoint;
   var n=new Vector2(-d.y,d.x).normalized*width;
   var middle=basePoint+d*.41f;
   int k=v.currentVertCount;
   v.AddVert(basePoint,Fade(c,.12f),Vector2.zero);
   v.AddVert(middle+n,c,Vector2.zero);
   v.AddVert(tip,Color.Lerp(c,new Color(1,1,1,c.a),.72f),Vector2.zero);
   v.AddVert(middle-n,Fade(c,.48f),Vector2.zero);
   v.AddTriangle(k,k+1,k+2);v.AddTriangle(k,k+2,k+3);
  }
  void SealMesh(VertexHelper v,Seal s,float t){
   const float tau=6.2831853f;
   // Two to four frames of contraction, then a single hot edge on release.
   if(s.stamp==Stamp.Crystal){
    // Each HUD socket is 19 px across. Keep the initial rim inside it
    // and send the facets out to the right, away from the Life numeral.
    Color mint=new Color(.23f,1,.76f);
    float rim=Mathf.Clamp01(1-t*3.6f);
    if(rim>0){
     Ring(v,s.point,10,1,0,5,Fade(mint,.76f*rim),8);
     Ring(v,s.point,9,1,0,2,Fade(Color.white,rim),8);
    }
    int pieces=light?5:9;
    float spread=1-(1-t)*(1-t);
    for(int j=0;j<pieces;j++){
     float a=tau*j/pieces+s.point.x*.05f;
     float seed=Mathf.Repeat(.618f*j+.24f,1);
     Vector2 axis=Rad(a);
     Vector2 center=s.point+axis*(4+spread*(13+seed*17))
      +Vector2.right*(spread*23)+Vector2.up*(12*t-21*t*t);
     Vector2 half=Rad(a+t*(seed*8-4))*(4+3*seed)*(1-t*t);
     Color shard=Color.Lerp(mint,Color.white,seed);
     Facet(v,center-half,center+half,3*(1-t),Fade(shard,1-t*t));
    }
    return;
   }
   if(s.stamp!=Stamp.Shatter){
    if(t<.16f){
     float u=t/.16f;
     Ring(v,s.point,s.radius*(.76f-.43f*u*u),s.stamp==Stamp.Arrival?.52f:1,0,1+2*u,Fade(s.tint,.25f+.6f*u),24);
     return;
    }
    t=(t-.16f)/.84f;
   }
   float f=1-t,k=1-f*f,r=s.radius;
   var p=s.point;
   var c=Fade(s.tint,1-t*t);
   var core=Fade(Color.white,.82f*f);
   if(s.stamp==Stamp.Clash){
    var axis=Rad(.72f);
    float reach=r*(.44f+.49f*k);
    for(int i=0;i<2;i++){
     var d=i==0?axis:Rad(-.92f)*.64f;
     Line(v,p-d*reach,p+d*reach,14*f,Fade(c,.16f));
     Line(v,p-d*reach,p+d*reach,4*f,core);
     Facet(v,p,p+d*reach,9*f,c);Facet(v,p,p-d*reach,9*f,c);
    }
    Ring(v,p,r*k,.63f,t,3*f,core,28);return;
   }
   if(s.stamp==Stamp.Shatter){
    int n=light?6:13;
    for(int i=0;i<n;i++){
     float a=tau*i/n,seed=Mathf.Repeat(.67f*i+.32f,1);
     var dir=Rad(a);
     var q=p+dir*(r*k*(.42f+.57f*seed))-Vector2.up*(t*t*r*.56f);
     Facet(v,q,q+Rad(a+t*5)*(r*.36f*f),r*.079f*f,i%3==0?core:c);
    }
    return;
   }
   // Secondary colours travel from the base through the crest to the loose sparks.
   Color highlight;
   float swirl,decay;
   switch(s.suit){
    case 0:highlight=new Color(1,.74f,.16f);swirl=3.7f;decay=k;break;
    case 1:highlight=new Color(1,.24f,.84f);swirl=-2.8f;decay=t*t;break;
    case 2:highlight=new Color(.78f,1,.16f);swirl=5.4f;decay=t;break;
    case 3:highlight=new Color(.18f,1,.99f);swirl=-1.7f;decay=k;break;
    case 4:highlight=new Color(.29f,.71f,1);swirl=.19f;decay=t*t;break;
    default:highlight=new Color(1,.47f,.06f);swirl=1.32f;decay=t;break;
   }
   core=Fade(Color.Lerp(highlight,Color.white,.42f),1-decay);
   c=Fade(Color.Lerp(s.tint,highlight,k*.68f),1-t*t);
   int sparks=light?6:12;
   for(int i=0;i<sparks;i++){
    float seed=Mathf.Repeat(i*.382f,1);
    float u=Mathf.Clamp01((t-seed*.19f)*1.24f);
    var axis=Rad(i*tau/sparks+swirl*(s.suit==1?u*u:1-(1-u)*(1-u)));
    var spark=p+axis*r*(.35f+.84f*u);
    if(s.suit==0)spark.y+=r*u*.66f;
    if(s.suit==3)spark.y=p.y+(spark.y-p.y)*.44f+r*u*(1-u);
    var tail=new Vector2(-axis.y,axis.x)*(swirl*r*.047f*(1-u));
    Facet(v,spark-tail,spark+axis*8,1+seed*2,Fade(Color.Lerp(c,core,seed),Mathf.Sin(Mathf.PI*u)));
   }
   // Refraction is approximated with a moving double rim, never a framebuffer copy.
   float radius=r*(.39f+.61f*k);
   if(s.gold){
    Color gilt=new Color(1,.78f,.22f,f);
    Ring(v,p,radius+8,.52f,t,3*f,gilt,48);
    if(!light){
     Ring(v,p,radius+12,.52f,-t,1.5f,Fade(gilt,.7f),48);
     Crest(v,p,radius+6,4*k,.82f,4*f,Color.Lerp(gilt,core,.64f));
    }
   }
   Ring(v,p,radius,.52f,t,2.5f,Fade(c,.72f),32);
   if(!light)Ring(v,p,radius+6*f,.52f,-t,7*f,Fade(c,.19f),32);
   int count=light?5:10;
   switch(s.suit){
    case 0: // Fire helix and rising embers
     for(int i=0;i<count;i++){
      float a=i*tau/count+3*k;
      var q=p+Vector2.Scale(Rad(a),new Vector2(radius,.42f*radius));
      var tip=q+new Vector2(-Mathf.Sin(a)*r*.32f,r*(i%2==0?.68f:.34f)*f);
      Facet(v,q,tip,7*f,c);
      Facet(v,tip,tip+Vector2.up*(9+18*t),2*f,core);
     }
     break;
    case 1: // Opposed lips of a tilted rift
     var spine=Rad(1.21f)*radius;
     Facet(v,p-spine,p+spine,r*.23f*f,new Color(.05f,.01f,.12f,.78f*f));
     for(int side=-1;side<=1;side+=2){
      var elbow=p+Vector2.right*(side*r*.26f*f);
      Line(v,p-spine,elbow,4*f,c);Line(v,elbow,p+spine,3*f,c);
      for(int i=0;i<count/2;i++){
       var spark=elbow+Rad(i+side)*r*k;
       Facet(v,spark,spark+spine*.16f,3*f,c);
      }
     }
     break;
    case 2: // Curved twin wind blades
     Crest(v,p,radius,5*k,1.9f,8*f,c);
     Crest(v,p,radius*.78f,5*k+.46f,1.35f,3*f,core);
     for(int i=0;i<3;i++){
      var b=p+Vector2.up*(i-1)*radius*.36f;
      Facet(v,b-Rad(.38f)*radius,b+Rad(.38f)*radius,3*f,c);
     }
     break;
    case 3: // Layered ocean swells
     for(int i=0;i<3;i++){
      var wave=p+Vector2.up*(r*(k*.6f-i*.29f));
      Ring(v,wave,radius*(1-.16f*i),.34f,0,4*f,i==1?core:c,28);
      if(!light)Crest(v,wave,radius*.61f,2.6f*k+i,1.1f,3*f,c);
     }
     break;
    case 4: // Six-fold ice lattice
     Ring(v,p,radius*.72f,1,.52f,2,c,6);
     for(int i=0;i<6;i++){
      var d=Rad(i*tau/6+.52f);
      var b=p+d*radius*.52f;
      Facet(v,p+d*radius*.18f,p+d*radius,5*f,c);
      Line(v,b,b+Rad(i*tau/6+1.2f)*r*.3f,2*f,core);
      Line(v,b,b+Rad(i*tau/6-.16f)*r*.3f,2*f,core);
     }
     break;
    default: // Radiant halo and individual feather vanes
     Ring(v,p,radius*.72f,1,0,3*f,c,32);
     for(int i=0;i<count;i++){
      var d=Rad(i*tau/count+t);
      var b=p+d*radius*.68f;
      var tip=b+Rad(i*tau/count+t+.38f)*r*.55f;
      Facet(v,b,tip,6*f,c);Line(v,b,tip,1.4f,core);
     }
     break;
   }
  }
  protected override void OnPopulateMesh(VertexHelper v){
   v.Clear();activeShots=false;
   for(int j=0;j<Capacity;j++){
    var s=pool[j];if(!s.style)continue;
    float t=Mathf.Clamp01((Time.unscaledTime-s.born)/s.length);
    if(t>=1){pool[j]=default;continue;}
    activeShots=true;Draw(v,s,t);
   }
   for(int j=0;j<seals.Length;j++){
    var seal=seals[j];if(seal.life<=0)continue;
    float age=(Time.unscaledTime-seal.start)/seal.life;
    if(age>=1){seals[j]=default;continue;}
    activeShots=true;SealMesh(v,seal,age);
   }
  }
  // Face the attacker. The hot edge sits just outside the persistent guard
  // arc and feathers out at both ends, leaving the card center readable.
  void Intercept(VertexHelper v,Shot s,float t){
   Vector2 axis=(s.end-s.start).normalized,side=new Vector2(-axis.y,axis.x);
   float f=1-t,k=1-f*f,radius=80+8*k;
   Color ice=new Color(.18f,.83f,1,1-t*t);
   int steps=light?10:20;
   Vector2 prev=s.start+(axis*Mathf.Cos(1.04f)-side*Mathf.Sin(1.04f))*radius;
   for(int i=1;i<=steps;i++){
    float angle=2.08f*i/steps-1.04f;
    Vector2 next=s.start+(axis*Mathf.Cos(angle)+side*Mathf.Sin(angle))*radius;
    float weight=1-.72f*Mathf.Abs(angle);
    if(!light)Line(v,prev,next,21*weight*f,Fade(ice,.32f));
    Line(v,prev,next,10*weight*f,ice);
    Line(v,prev,next,4*weight*f,Fade(Color.white,f));
    prev=next;
   }
   Vector2 contact=s.start+axis*radius;
   for(int sign=-1;sign<=1;sign+=2){
    var tangent=side*sign;
    Facet(v,contact,contact+tangent*(37+26*k),6*f,Fade(Color.white,f));
    for(int i=0;i<(light?1:3);i++){
     var d=(axis*(.36f+.68f*i)+tangent).normalized;
     var a=contact+d*k*(21+8*i);
     Facet(v,a,a+d*f*(31-5*i),4*f,ice);
    }
   }
  }
  // A violet flare opens into a wake along the beam past the portrait. Keep a
  // short reach so the burst stays inside the play area.
  void DirectImpact(VertexHelper v,Shot s,float t){
   Vector2 axis=(s.start-s.end).normalized,side=new Vector2(-axis.y,axis.x);
   float f=1-t,k=1-f*f;
   Color violet=new Color(.86f,.28f,1,1-t*t);
   float flare=1-Mathf.SmoothStep(0,1,t/.56f);
   if(flare>0){
    for(int i=0;i<4;i++){
     var d=Rad(.785398f+1.570796f*i);
     Facet(v,s.start,s.start+d*(38+22*flare),11*flare,violet);
     Line(v,s.start,s.start+d*(23+17*flare),4*flare,Fade(Color.white,flare));
    }
   }
   if(!light)Ring(v,s.start,18+51*k,1,0,32*f,Fade(violet,.37f),32);
   Ring(v,s.start,34+31*k,1,0,13*f,Fade(violet,.68f),24);
   Ring(v,s.start,34+31*k,1,0,3*f,Fade(Color.white,f),24);
   int rays=light?3:5;
   for(int i=-rays;i<=rays;i++){
    float angle=1.52f*i/rays;
    var d=axis*Mathf.Cos(angle)+side*Mathf.Sin(angle);
    var start=s.start+d*(20+38*k);
    var tip=start+d*((i%2==0?50:29)*f);
    Facet(v,start,tip,7*f,violet);
    Line(v,start,tip,2*f,Fade(Color.white,f));
   }
  }
  void Draw(VertexHelper v,Shot s,float t){
   var kind=s.style.cue;
   float f=1-t,travel=1-f*f,r=Mathf.Clamp(s.style.radius,8,200);
   Color c=Fade(s.tint,1-t*t),white=Fade(Color.white,f);
   int count=Mathf.Clamp(s.style.count,3,36);
   if(light)count=Mathf.Max(3,count/2);
   Vector2 p=s.start;
   if(s.directional&&kind==DuelCue.Guard){Intercept(v,s,t);return;}
   if(s.directional&&kind==DuelCue.Hit){DirectImpact(v,s,t);return;}
   if(kind==DuelCue.Trail||kind==DuelCue.Grave){
    bool grave=kind==DuelCue.Grave;
    Vector2 At(float q)=>Vector2.Lerp(s.start,s.end,q)+Vector2.up*(4*q*(1-q)*(grave?85:16));
    p=At(t);
    for(int i=0;i<count;i++){
     float q=Mathf.Max(0,t-i*.36f/count),k=1-i/(float)count;
     var a=At(q);var b=At(Mathf.Max(0,q-.36f/count));
     Line(v,a,b,k*r*.45f,Fade(c,.24f*k));Line(v,a,b,k*r*.16f,Fade(c,k));
    }
    Ring(v,p,r*f*.42f,1,t*6,3,white,grave?4:10);return;
   }
   if(kind==DuelCue.Life){
    // Highlight the updated counter once per damage event, even on a
    // multi-symbol hit. Gallery previews remain at the selected point.
    p=s.end;
    Color mint=new Color(.23f,1,.76f,f*f);
    Ring(v,p,48,1,0,6,Fade(mint,.48f),4);
    Ring(v,p,48,1,0,2,Color.Lerp(white,mint,travel),4);
    Ring(v,p,48+travel*12,1,0,1.5f,mint,4);
    return;
   }
   if(kind==DuelCue.Guard){
    float radius=r*(.52f+.30f*travel);
    Ring(v,p,radius,1,.5236f,7,Fade(c,.22f),6);
    Ring(v,p,radius,1,.5236f,2.5f,white,6);
    for(int i=0;i<6;i++){
     Vector2 facet=p+Rad(i*1.0472f)*(radius*.58f);
     Ring(v,facet,radius*.325f,1,.5236f,1.8f,Fade(c,.74f),6);
    }
    Crest(v,p,radius+10,2.8f*travel,2.18f,5,c);
    return;
   }
   if(kind==DuelCue.Highlight){
    float d=r*(1.28f-.28f*travel);
    for(int i=0;i<4;i++){
     Vector2 a=Rad(i*1.570796f),b=Rad((i+1)*1.570796f),q=p+(a+b)*d;
     Line(v,q,q-a*r*.42f,4,c);Line(v,q,q-b*r*.42f,4,c);
    }
    return;
   }
   bool summon=kind==DuelCue.Summon,up=summon||kind==DuelCue.Buff;
   if(up){r*=.74f;count=Mathf.Min(count,12);c.a*=.77f;white.a*=.81f;}
   if(summon)p.y-=43;
   if(kind==DuelCue.Flash){
    Ring(v,p,r*travel,1,3*t,4,c,4);Ring(v,p,r*f,1,-3*t,3,white,4);
    Line(v,p+Vector2.up*116,p,10*f,Fade(c,.27f));Line(v,p+Vector2.up*116,p,2*f,white);
   }
   if(kind==DuelCue.Attack)RushPulse(v,s,t,c);
   if(kind==DuelCue.Hit){
    Crest(v,p,r*(.3f+.88f*travel),-4.2f*travel,2.52f,8*f,white);
    if(!light&&t>.14f){
     float echo=(t-.14f)/.86f;
     Crest(v,p,r*(.22f+.74f*echo),4*echo,2.08f,6*f,Fade(c,.85f));
    }
   }
   if(kind==DuelCue.Attack||kind==DuelCue.Hit){
    Vector2 d=(s.end-s.start).normalized;
    if(d.sqrMagnitude<.01f)d=new Vector2(.72f,.69f);
    Line(v,p-d*r*f,p+d*r*travel,12*f,Fade(c,.68f));
    Line(v,p-d*r*f,p+d*r*travel,3*f,white);
   }
   if(kind!=DuelCue.Break)Ring(v,p,r*(.25f+.75f*travel),up?.33f:1,t,4*f,c);
   if(up)Ring(v,p,r*(.4f+.6f*travel),.33f,t*4,2,white,6);
   for(int i=0;i<count;i++){
    float phase=i*6.283185f/count,seed=Mathf.Repeat(i*.618034f+.32f,1);
    Vector2 dir=Rad(phase),a=p+dir*r*travel*(.45f+.6f*seed);
    if(up){
     a=p+new Vector2(dir.x*r*.84f,dir.y*r*.2f+travel*r*(.3f+seed));
     dir=Vector2.up;
    }
    if(kind==DuelCue.Break){a.y-=r*t*t*1.24f;dir=Rad(phase+7*t);}
    float width=kind==DuelCue.Break?11:3;
    Line(v,a,a+dir*(r*.31f*f),width*f,i%4==0?white:c);
   }
  }
 }
}
