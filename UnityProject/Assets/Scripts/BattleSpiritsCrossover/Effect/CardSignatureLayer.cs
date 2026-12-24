using System;
using UnityEngine;
using UnityEngine.UI;
namespace BattleSpiritsCrossover {
 public enum SignatureShape { Phoenix,Wings,Claw,Slash,Wave,Bubble,Eclipse,Meteor,Cyclone,Bloom,Thorn,Hive,Scope,Circuit,Pixel,Glyph,Star }
 [Serializable] public sealed class SignatureBook {public SignatureSpec[] entries;}
 [Serializable] public sealed class SignatureSpec {
  public string code,name,pattern,color;
  public int count;
  public float size,seconds;
  [NonSerialized] public SignatureShape shape;
  [NonSerialized] public Color hue;
  public bool Parse(){
   return !string.IsNullOrEmpty(code)&&!string.IsNullOrEmpty(name)&&
    Enum.TryParse(pattern,out shape)&&Enum.IsDefined(typeof(SignatureShape),shape)&&
    ColorUtility.TryParseHtmlString(color,out hue)&&count>=2&&count<=10&&size>=40&&size<=200&&seconds>=.3f&&seconds<=2;
  }
 }
 [RequireComponent(typeof(CanvasRenderer))]
 public sealed class CardSignatureLayer:MaskableGraphic {
  struct Cue {public SignatureSpec spec;public Vector2 at;public float born,length,scale,mirror;}
  readonly Cue[] cues=new Cue[4];
  int cursor,frame=-1;
  bool animating;
  public bool lite;
  public void Play(SignatureSpec spec,Vector2 at,bool top,bool fast,float scale=1)=>
   Play(spec,at,top,fast?.54f:1f,scale);
  public void Play(SignatureSpec spec,Vector2 at,bool top,float timingScale,float scale=1){
   // Reuse expired slots before replacing a visible signature. Stagger
   // same-frame triggers by up to 90 ms without a coroutine or input lock.
   var point=new Vector2(at.x-800,450-at.y);
   int index=cursor,free=-1,simultaneous=0;
   float oldest=float.PositiveInfinity,now=Time.unscaledTime;
   for(int i=0;i<cues.Length;i++){
    int slot=(cursor+i)%cues.Length;
    var old=cues[slot];
    if(old.spec==null||now-old.born>=old.length){
     if(free<0)free=slot;
     continue;
    }
    if(old.spec==spec&&now-old.born<.09f&&old.mirror==(top?-1:1)&&(old.at-point).sqrMagnitude<64){
     cues[slot].scale=Mathf.Max(old.scale,scale);
     SetVerticesDirty();return;
    }
    if(old.born>=now)simultaneous++;
    if(old.born<oldest){oldest=old.born;index=slot;}
   }
   if(free>=0)index=free;
   float delay=Mathf.Min(3,simultaneous)*.03f*timingScale;
   cues[index]=new Cue{spec=spec,at=point,born=now+delay,
    length=spec.seconds*timingScale,mirror=top?-1:1,scale=scale};
   cursor=(index+1)%cues.Length;animating=true;SetVerticesDirty();
  }
  internal bool HasCues=>animating;
  public void ResetLayer(){Array.Clear(cues,0,cues.Length);animating=false;cursor=0;frame=-1;SetVerticesDirty();}
  protected override void OnDisable(){
   ResetLayer();
   base.OnDisable();
  }
  void Update(){
   if(!animating)return;
   int f=Mathf.FloorToInt(Time.unscaledTime*(lite?30:60));
   if(frame!=f){frame=f;SetVerticesDirty();}
  }
  const float Tau=Mathf.PI*2;
  static Vector2 Polar(float a)=>new Vector2(Mathf.Cos(a),Mathf.Sin(a));
  static void Line(VertexHelper v,Vector2 a,Vector2 b,float width,Color c){
   Vector2 d=(b-a).normalized,n=new Vector2(-d.y,d.x)*(.5f*width);
   int k=v.currentVertCount;
   v.AddVert(a-n,c,Vector2.zero);v.AddVert(a+n,c,Vector2.zero);
   v.AddVert(b+n,c,Vector2.zero);v.AddVert(b-n,c,Vector2.zero);
   v.AddTriangle(k,k+1,k+2);v.AddTriangle(k,k+2,k+3);
  }
  protected override void OnPopulateMesh(VertexHelper v){
   v.Clear();animating=false;
   for(int i=0;i<cues.Length;i++){
    var s=cues[i];if(s.spec==null)continue;
    float t=(Time.unscaledTime-s.born)/s.length;
    if(t>=1){cues[i]=default;continue;}
    animating=true;if(t>=0)Draw(v,s,t);
   }
  }
  void Draw(VertexHelper v,Cue s,float t){
   var kind=s.spec.shape;int n=s.spec.count;
   float f=1-t,k=1-f*f,pulse=Mathf.Sin(Mathf.PI*t),r=s.spec.size*s.scale;
   float alpha=Mathf.Clamp01(t*9)*Mathf.Clamp01(f*2.1f)*(s.scale<1?.74f:1f);
   Color ink=s.spec.hue;ink.a=alpha;
   Color glow=ink;glow.a*=.13f;
   Color bright=Color.Lerp(ink,Color.white,.72f);bright.a=alpha;
   Vector2 P(float x,float y)=>new Vector2(x,y*s.mirror);
   void Beam(Vector2 a,Vector2 b,float w,bool hot=false){
    if(!lite)Line(v,a,b,w*2.7f,glow);
    Line(v,a,b,w,hot?bright:ink);
   }
   void Loop(Vector2 center,float radius,int sides,float spin,float flat=1){
    Vector2 last=center+Vector2.Scale(Polar(spin),new Vector2(radius,radius*flat));
    for(int h=1;h<=sides;h++){
     var next=center+Vector2.Scale(Polar(spin+Tau*h/sides),new Vector2(radius,radius*flat));
     Beam(last,next,2.3f);last=next;
    }
   }
   Vector2 o=s.at;
   int steps=lite?7:13;
   for(int i=0;i<n;i++){
    float q=i/(float)n,a=q*Tau,seed=Mathf.Repeat(i*.618034f+.13f,1);
    Vector2 radial=Polar(a+t*1.4f),tangent=new Vector2(-radial.y,radial.x);
    switch(kind){
     case SignatureShape.Phoenix:case SignatureShape.Wings:{
      bool fire=kind==SignatureShape.Phoenix;
      for(int sign=-1;sign<=1;sign+=2){
       var root=o+P(sign*.08f,-.12f)*r;
       var joint=o+P(sign*(.18f+.41f*k),.15f+.34f*pulse-q*.44f)*r;
       var tip=o+P(sign*(.24f+k*(1.06f-.43f*q)),.15f+.68f*pulse-q*1.24f+.09f*Mathf.Sin(9*t+q))*r;
       Beam(root,joint,4);Beam(joint,tip,(fire?7:4)*f+1,i%3==0);
       if(fire)Beam(tip,tip+P(sign*.06f,.22f)*r*pulse,2,true);
      }
      if(fire)Beam(o,o+P((q-.5f)*.65f,-k*(.48f+seed*.57f))*r,3);
      break;
     }
     case SignatureShape.Claw:case SignatureShape.Slash:{
      float sign=kind==SignatureShape.Slash&&i%2==0?-1:1;
      Vector2 h=o+P((q-.5f)*.88f,0)*r;
      Vector2 cut=P(sign*.76f,.92f)*r;
      Vector2 head=h+cut*(1-2*k);
      Beam(head,head+cut*Mathf.Min(1.32f,2*k),10*f+1);
      Beam(head,head+cut*Mathf.Min(1,2*k),3,true);break;
     }
     case SignatureShape.Wave:{
      Vector2 last=o;
      for(int j=0;j<=steps;j++){
       float x=j*2f/steps-1;
       var pt=o+P(x*k,(q-.5f)*.78f+Mathf.Sin(4*x+q*3-t*8)*.23f)*r;
       if(j>0)Beam(last,pt,3+3*pulse,i==0);last=pt;
      }break;
     }
     case SignatureShape.Bubble:
      Loop(o+P(Mathf.Cos(a)*.71f,Mathf.Sin(a)*.5f+t-.42f)*r,r*(.07f+.19f*seed)*pulse,lite?9:16,a);break;
     case SignatureShape.Eclipse:case SignatureShape.Cyclone:{
      bool dark=kind==SignatureShape.Eclipse;
      Vector2 last=o;
      for(int j=0;j<=steps;j++){
       float u=j/(float)steps;
       float radius=dark?(1-k)*(.2f+u):k*(1-.65f*u);
       var d=Polar(a+(dark?-1:1)*(u*2.4f+t*5));
       var pt=o+P(d.x*radius,dark?d.y*radius:d.y*radius*.36f+u-.48f)*r;
       if(j>0)Beam(last,pt,1+u*5,j==steps);last=pt;
      }break;
     }
     case SignatureShape.Meteor:{
      var pt=o+P((q-.5f)*1.45f+.48f*f,1.8f*f-.5f*seed)*r;
      Beam(pt,pt+P(.25f,.61f)*r*pulse,8);
      Beam(pt,pt+P(.125f,.3f)*r*pulse,3,true);break;
     }
     case SignatureShape.Thorn:case SignatureShape.Bloom:{
      var tip=o+radial*r*k;
      float width=kind==SignatureShape.Bloom?.24f:.068f;
      var mid=o+radial*r*k*.56f;
      for(int sign=-1;sign<=1;sign+=2){
       var petal=mid+tangent*(width*sign*r*pulse);
       Beam(o,petal,3);Beam(petal,tip,3,sign==1);
      }break;
     }
     case SignatureShape.Hive:
      Loop(o+radial*r*k*.68f,r*.27f*pulse,6,t);break;
     case SignatureShape.Scope:{
      var h=o+Polar(a)*r*(.28f+.7f*f);
      Beam(h,h+Polar(a)*r*.26f,5,true);
      if(i==0)Loop(o,r*(.28f+.7f*f),lite?18:36,t);break;
     }
     case SignatureShape.Circuit:case SignatureShape.Pixel:{
      var pt=o+P((q-.5f)*1.85f,(seed-.5f)*1.55f)*r*k;
      if(kind==SignatureShape.Circuit){
       var bend=new Vector2(pt.x,o.y);Beam(o,bend,2);Beam(bend,pt,3);
      }
      Loop(pt,r*(.04f+.13f*seed)*pulse,4,Mathf.PI*.25f);break;
     }
     case SignatureShape.Glyph:
      Loop(o+radial*r*k*.71f,r*.17f,3+i%4,a-t*3);Beam(o+radial*r*.22f,o+radial*r*k*.51f,2,true);break;
     case SignatureShape.Star:{
      var tip=o+radial*r*k*(i%2==0?1.14f:.74f);
      Beam(o+tangent*r*.12f,tip,5);Beam(o-tangent*r*.12f,tip,3,true);break;
     }
    }
   }
  }
 }
}
