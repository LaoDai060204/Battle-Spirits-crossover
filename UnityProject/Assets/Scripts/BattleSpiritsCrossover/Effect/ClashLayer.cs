using UnityEngine;
using UnityEngine.UI;
namespace BattleSpiritsCrossover {
 [RequireComponent(typeof(CanvasRenderer))]
 public sealed class ClashLayer:MaskableGraphic {
  public enum Mode { Gate, Rush, Barrier, Crack, Panel, Flash }
  Mode mode;
  Vector2 point,origin;
  float t;
  bool lite;
  Color hue;
  VertexHelper mesh;
  static Vector2 Local(Vector2 a)=>new Vector2(a.x-800,450-a.y);
  static Vector2 Polar(float a)=>new Vector2(Mathf.Cos(a),Mathf.Sin(a));
  public void Frame(Mode kind,Vector2 start,Vector2 at,float time,Color color,bool light){
   mode=kind;point=Local(at);origin=Local(start);
   t=Mathf.Clamp01(time);hue=color;lite=light;SetVerticesDirty();
  }
  void Line(Vector2 a,Vector2 b,float w,Color c,float opacity){
   if(opacity<=0)return;
   c.a=Mathf.Clamp01(opacity);
   var d=b-a;var n=new Vector2(-d.y,d.x).normalized*(.5f*w);
   int k=mesh.currentVertCount;
   mesh.AddVert(a-n,c,Vector2.zero);mesh.AddVert(a+n,c,Vector2.zero);
   mesh.AddVert(b+n,c,Vector2.zero);mesh.AddVert(b-n,c,Vector2.zero);
   mesh.AddTriangle(k,k+1,k+2);mesh.AddTriangle(k,k+2,k+3);
  }
  void Glow(Vector2 a,Vector2 b,float w,float opacity){
   if(!lite)Line(a,b,w*5,hue,opacity*.14f);
   Line(a,b,w*2,hue,opacity*.58f);Line(a,b,w,Color.white,opacity);
  }
  void Gate(){
   float fade=Mathf.Sin(Mathf.PI*t);
   float radius=(lite?123:186)*Mathf.Min(1,t*5)*(1-.65f*Mathf.SmoothStep(0,1,(t-.66f)*3));
   Vector2 Ground(float a,float factor)=>point+Vector2.Scale(Polar(a),new Vector2(radius,radius*.31f))*factor;
   int n=lite?48:96;
   for(int i=0;i<n;i++){
    float a=i*6.283185f/n+t*2;
    float b=a+6.283185f/n;
    if(i%12<10)Glow(Ground(a,1),Ground(b,1),2,fade);
    Line(Ground(a,.8f),Ground(b,.8f),2,hue,fade);
    Line(Ground(a,1.06f),Ground(a,i%4==0?1.19f:1.1f),2,hue,fade);
   }
   for(int i=0;i<8;i++){
    float a=i*Mathf.PI*.25f-t;
    Line(Ground(a,.8f),Ground(a+Mathf.PI*.75f,.8f),2,hue,fade*.74f);
   }
   for(int i=0;i<(lite?14:42);i++){
    float h=Mathf.Repeat(i*.373f+t*(.8f+i%4*.15f),1);
    var p=Ground(i*2.4f+t,.94f)+Vector2.up*h*427;
    Glow(p,p+Vector2.up*(5+i%5*8),i%3+1,fade*(1-h));
   }
  }
  void Shield(){
   float fade=Mathf.Min(1,Mathf.Min(t*6,(1-t)*4));
   float radius=(1-Mathf.Pow(1-Mathf.Min(t*3,1),3))*26;
   var blue=new Color(.14f,.71f,1);
   hue=blue;
   for(int q=-2;q<=2;q++)for(int r=-2;r<=2;r++){
    if(Mathf.Abs(q+r)>2)continue;
    Vector2 p=point+new Vector2(q*1.5f,(r+q*.5f)*1.732f)*radius;
    float pulse=Mathf.Clamp01(1-Mathf.Abs((t-.45f)*7-(p-point).magnitude/43));
    for(int j=0;j<6;j++){
     var a=p+Polar(j*Mathf.PI/3)*radius*.94f;
     var b=p+Polar((j+1)*Mathf.PI/3)*radius*.94f;
     Line(a,b,3,blue,fade*.8f);
     Line(a,b,1.5f,Color.white,fade*(pulse+.28f));
     if(!lite)Line((p+a)*.5f,(p+b)*.5f,radius*.76f,blue,fade*(.12f+pulse*.22f));
    }
   }
   for(int i=0;i<6;i++)Glow(point+Polar(i*Mathf.PI/3+t)*radius*5,point+Polar((i+1)*Mathf.PI/3+t)*radius*5,3,fade);
  }
  int panelTick;
  void Update(){
   if(mode!=Mode.Panel)return;
   int tick=(int)(Time.unscaledTime*(lite?24:48));
   if(panelTick!=tick){panelTick=tick;SetVerticesDirty();}
  }
  void Panel(){
   // Sloped corner rails leave the centre free for BP and ability copy.
   float clock=panelTick/(lite?24f:48f);
   for(int sign=-1;sign<=1;sign+=2){
    Vector2 edge=new Vector2(-800,202)*sign;
    var slope=new Vector2(1,-.049f)*sign;
    Glow(edge,edge+slope*520,2,.93f);
    for(int i=0;i<(lite?6:16);i++){
     float phase=Mathf.Repeat(i*.618f+clock*(.8f+.25f*(i%3)),1);
     Vector2 tail=edge+slope*(phase*1270);
     tail.y=sign*(196-i%5*3);
     var tip=tail+slope*(54+i%4*62);
     Line(tail,tip,i%3==0?4:1.4f,i%3==0?hue:Color.white,.77f*Mathf.Sin(phase*Mathf.PI));
    }
   }
  }
  void Flash(){
   float fade=(1-t)*(1-t);
   int rays=lite?10:24;
   for(int i=0;i<rays;i++){
    var axis=Polar(i*6.283185f/rays+.17f);
    var tip=point+axis*((1-fade)*(90+i%5*19)+21);
    Glow(tip-axis*(fade*(13+i%3*12)),tip,1.2f+i%3,fade);
   }
   int steps=lite?24:56;
   for(int i=0;i<steps;i++){
    float a=i*6.283185f/steps;
    float radius=25+114*(1-fade);
    if(i%7<6)Glow(point+Polar(a)*radius,point+Polar(a+6.283185f/steps)*radius,1.8f,fade);
   }
  }
  void Rush(){
   Vector2 dir=(point-origin).normalized,side=new Vector2(-dir.y,dir.x);
   float fade=Mathf.Sin(Mathf.PI*t);
   for(int i=-6;i<=6;i++){
    var end=point+side*i*9;
    float reach=(point-origin).magnitude*(.46f+.33f*Mathf.Cos(i));
    Line(end-dir*reach,end,3,hue,fade*.44f);
    if(!lite&&i%2==0)Glow(end-dir*reach*.82f,end-dir*reach*.26f,1.35f,fade*.75f);
   }
   Glow(point-dir*135,point+dir*19,9,fade);
   for(int i=0;i<3;i++){
    var a=point+side*(i-1)*34;
    Glow(a-side*69-dir*53,a+side*68+dir*53,5,fade);
   }
  }
  void Crack(){
   for(int i=0;i<(lite?9:24);i++){
    var dir=Polar(i*2.4f);
    var p=point+dir*((1-Mathf.Pow(1-t,3))*(55+i%7*24));
    Glow(p,p+dir*(1-t)*37,2,1-t);
   }
  }
  protected override void OnPopulateMesh(VertexHelper vh){
   vh.Clear();mesh=vh;
   switch(mode){case Mode.Panel:Panel();break;case Mode.Flash:Flash();break;case Mode.Gate:Gate();break;case Mode.Rush:Rush();break;
    case Mode.Barrier:Shield();break;case Mode.Crack:Crack();break;}
   mesh=null;
  }
 }
}
