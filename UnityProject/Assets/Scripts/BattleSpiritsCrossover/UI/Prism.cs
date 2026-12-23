using UnityEngine;
using UnityEngine.UI;
namespace BattleSpiritsCrossover {
 // Clipped vertex colour keeps the default uGUI material, stencil and RectMask2D.
 [RequireComponent(typeof(CanvasRenderer))]
 public sealed class Prism:MaskableGraphic {
  int rate,frame;
  float strength,center,tilt;
  bool rainbow,metal,art;
  Rect bounds;
  DuelEffectLayer effects;
  public void Configure(bool holo,bool silver,bool showArt,float intensity,int hz,DuelEffectLayer settings=null){
   effects=settings;
   rainbow=holo&&hz>0&&!(effects&&effects.light);metal=silver;art=showArt;strength=intensity;rate=holo?hz:0;
   frame=-1;tilt=0;center=rainbow?.32f:.24f;
   raycastTarget=false;SetVerticesDirty();
  }
  void Update(){
   if(rate==0||canvasRenderer.cull||canvasRenderer.GetInheritedAlpha()<=0)return;
   // The effect gallery can toggle Lite while existing tiles remain bound.
   if(effects&&effects.light){
    if(rainbow){rainbow=false;center=.24f;tilt=0;frame=-1;SetVerticesDirty();}
    return;
   }
   rainbow=true;
   int tick=(int)(Time.unscaledTime*rate);
   if(frame==tick)return;
   frame=tick;
#if ENABLE_INPUT_SYSTEM
   var mouse=UnityEngine.InputSystem.Mouse.current;
   Vector2 pointer=mouse!=null?mouse.position.ReadValue():new Vector2(-1,-1);
#else
   Vector2 pointer=Input.mousePosition;
#endif
   float target=0;
   Rect r=rectTransform.rect;
   if(RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform,pointer,null,out var p)&&r.Contains(p))
    target=.31f*((p.x-r.center.x)/r.width-.45f*(p.y-r.center.y)/r.height);
   tilt=Mathf.Lerp(tilt,target,1-Mathf.Exp(-12f/rate));
   center=Mathf.Repeat(Time.unscaledTime*.245f,1)*2.22f-.82f+tilt;
   SetVerticesDirty();
  }
  void Point(VertexHelper v,float x,float y,Color tint){
   v.AddVert(new Vector3(bounds.xMin+x*bounds.width,bounds.yMin+y*bounds.height,0),tint,Vector2.zero);
  }
  // Isolines of x - .42y. Clip both endpoints independently to each frame rail.
  void Band(VertexHelper v,float left,float bottom,float right,float top,float axis,bool paper){
   const float slope=.42f;
   float width=paper?.19f:rainbow?.145f:metal?.083f:.27f;
   if(axis+width<left-slope*top||axis-width>right-slope*bottom)return;
   int n=paper?8:rate==30?24:16;
   for(int j=0;j<=n;j++){
    float t=j*2f/n-1;
    float x=axis+t*width;
    float lo=Mathf.Clamp((left-x)/slope,bottom,top),hi=Mathf.Clamp((right-x)/slope,bottom,top);
    float falloff=1-Mathf.Abs(t);
    var tint=paper?new Color(1,.96f,.84f):rainbow?
     Color.Lerp(Color.HSVToRGB(Mathf.Repeat(.12f+.61f*t,1),.68f,1),new Color(1,.85f,.38f),falloff*falloff):
     Color.Lerp(new Color(.31f,.86f,1),Color.white,falloff);
    tint.a=strength*falloff*falloff*(paper?.085f:.48f+.52f*falloff*falloff);
    int a=v.currentVertCount;
    Point(v,Mathf.Clamp(x+slope*lo,left,right),lo,tint);
    Point(v,Mathf.Clamp(x+slope*hi,left,right),hi,tint);
    if(j==0)continue;
    v.AddTriangle(a-2,a-1,a);v.AddTriangle(a-1,a+1,a);
   }
  }
  protected override void OnPopulateMesh(VertexHelper v){
   v.Clear();bounds=rectTransform.rect;
   const float dx=.018f,dy=.012f;
   // Directional bevel for satin stock, including a dark return along the foot.
   Color light=new Color(1,.97f,.85f,.36f),shade=new Color(.03f,.04f,.09f,.5f);
   for(int i=0;i<4;i++){
    float x=i==1||i==2?1:0,y=i>=2?0:1;
    Point(v,x,y,i<2?light:shade);
    Point(v,Mathf.Lerp(dx,1-dx,x),Mathf.Lerp(dy,1-dy,y),Color.clear);
   }
   for(int i=0;i<8;i+=2){
    int b=(i+2)%8;
    v.AddTriangle(i,b,i+1);v.AddTriangle(i+1,b,b+1);
   }
   for(int i=0;i<(rainbow?1:3);i++){
    float axis=center+(i-1)*(rainbow?0:.54f);
    Band(v,0,0,1,dy,axis,false);Band(v,0,1-dy,1,1,axis,false);
    Band(v,0,dy,dx,1-dy,axis,false);Band(v,1-dx,dy,1,1-dy,axis,false);
   }
   if(!rainbow)return;
   if(art)Band(v,.23f,.565f,.91f,.85f,center,true);
   // Deterministic pinpoints within the outside 18 print units. No particle objects.
   for(int j=0;j<36;j++){
    float u=.04f+.92f*Mathf.Repeat(j*.618034f,1);
    float x=j%4<2?u:j%4==2?.009f:.991f;
    float y=j%4>=2?u:j%4==0?.006f:.994f;
    float glow=1-9*Mathf.Abs(x-.42f*y-center);
    if(glow<=0)continue;
    float d=.003f+.005f*glow;
    Color c=new Color(1,.96f,.73f,glow*strength*1.65f);
    int a=v.currentVertCount;
    Point(v,x-d,y,c);Point(v,x,y+.68f*d,c);Point(v,x+d,y,c);Point(v,x,y-.68f*d,c);
    v.AddTriangle(a,a+1,a+2);v.AddTriangle(a,a+2,a+3);
   }
  }
 }
}
