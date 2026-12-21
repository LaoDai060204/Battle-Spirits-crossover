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
  public void Play(DuelCue cue,Vector2 start,Vector2 end,Color team,bool fast){
   var p=Profile(cue);if(!p)return;
   int index=cursor;
   for(int i=0;i<Capacity;i++){
    int slot=(cursor+i)%Capacity;
    if(!pool[slot].style||Time.unscaledTime-pool[slot].born>=pool[slot].length){index=slot;break;}
   }
   pool[index]=new Shot{style=p,start=ToLocal(start),end=ToLocal(end),tint=Color.Lerp(p.tint,team,p.teamBlend),
    born=Time.unscaledTime,length=Mathf.Clamp(p.duration,.1f,2f)*(fast?.55f:1f)};
   cursor=(index+1)%Capacity;activeShots=true;SetVerticesDirty();
  }
  public void ClearAll(){
   System.Array.Clear(pool,0,pool.Length);activeShots=false;cursor=0;lastTick=-1;SetVerticesDirty();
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
  protected override void OnPopulateMesh(VertexHelper v){
   v.Clear();activeShots=false;
   for(int j=0;j<Capacity;j++){
    var s=pool[j];if(!s.style)continue;
    float t=Mathf.Clamp01((Time.unscaledTime-s.born)/s.length);
    if(t>=1){pool[j]=default;continue;}
    activeShots=true;Draw(v,s,t);
   }
  }
  void Draw(VertexHelper v,Shot s,float t){
   var kind=s.style.cue;
   float f=1-t,travel=1-f*f,r=Mathf.Clamp(s.style.radius,8,200);
   Color c=Fade(s.tint,1-t*t),white=Fade(Color.white,f);
   int count=Mathf.Clamp(s.style.count,3,36);
   if(light)count=Mathf.Max(3,count/2);
   Vector2 p=s.start;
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
   if(kind==DuelCue.Guard){
    float radius=r*(.63f+.37f*travel);
    Ring(v,p,radius,1,.5236f,10,Fade(c,.35f),6);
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
   if(summon)p.y-=43;
   if(kind==DuelCue.Flash){
    Ring(v,p,r*travel,1,3*t,4,c,4);Ring(v,p,r*f,1,-3*t,3,white,4);
    Line(v,p+Vector2.up*420,p,18*f,Fade(c,.45f));Line(v,p+Vector2.up*420,p,4*f,white);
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
    Line(v,p-d*r*f,p+d*r*travel,20*f,c);
    Line(v,p-d*r*f,p+d*r*travel,5*f,white);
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
    if(kind==DuelCue.Life)a.y-=r*.5f*t*t;
    float width=kind==DuelCue.Break?11:3;
    Line(v,a,a+dir*(r*.31f*f),width*f,i%4==0?white:c);
   }
  }
 }
}
