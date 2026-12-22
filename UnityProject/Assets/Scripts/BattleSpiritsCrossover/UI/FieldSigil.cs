using UnityEngine;
using UnityEngine.UI;
namespace BattleSpiritsCrossover {
 // Local mesh coordinates are relative to the battle line. One UI graphic for all marks.
 [RequireComponent(typeof(CanvasRenderer))]
 public sealed class FieldSigil:MaskableGraphic {
  public Color tint;
  public int style;
  public int quality=1;
  public int danger;
  int frame=-1;
  float time;
  void Update(){
   if(quality<=0)return;
   int rate=quality==1?15:30;
   int f=Mathf.FloorToInt(Time.unscaledTime*rate);
   if(f==frame)return;
   frame=f;time=(float)f/rate;SetVerticesDirty();
  }
  static Vector2 Point(float a,float r)=>new Vector2(Mathf.Cos(a)*r,Mathf.Sin(a)*r*.57f);
  static void Stroke(VertexHelper vh,Vector2 a,Vector2 b,float width,Color c){
   Vector2 d=(b-a).normalized;
   Vector2 n=new Vector2(-d.y,d.x)*(width*.5f);
   int i=vh.currentVertCount;
   vh.AddVert(a-n,c,Vector2.zero);vh.AddVert(a+n,c,Vector2.zero);
   vh.AddVert(b+n,c,Vector2.zero);vh.AddVert(b-n,c,Vector2.zero);
   vh.AddTriangle(i,i+1,i+2);vh.AddTriangle(i,i+2,i+3);
  }
  protected override void OnPopulateMesh(VertexHelper vh){
   vh.Clear();
   var c=tint;
   c.a=.013f;
   for(int j=-6;j<=6;j++){
    Stroke(vh,new Vector2(j*82,268),new Vector2(j*104,-268),1.2f,c);
   }
   for(int j=-5;j<=5;j++){
    float y=j*52;
    Stroke(vh,new Vector2(-571+y*.11f,y),new Vector2(571-y*.11f,y),1,c);
   }
   for(int layer=0;layer<4;layer++){
    float r=layer==0?74:layer==1?163:layer==2?178:338;
    float offset=time*(layer%2==0?.19f:-.12f);
    for(int i=0;i<120;i++){
     float a=offset+i*Mathf.PI/60;
     c.a=.019f+.010f*Mathf.Cos(a*3+time*1.3f);
     if(layer!=2&&i%30<27)Stroke(vh,Point(a,r),Point(a+Mathf.PI/60,r),layer==0?3:1.6f,c);
     if(layer==2)Stroke(vh,Point(a,r-6),Point(a,r+(i%5==0?12:1)),i%5==0?3:1,c);
    }
   }
   int sides=5+style%4;
   for(int i=0;i<sides;i++){
    float a=i*2*Mathf.PI/sides-time*.12f;
    c.a=.025f;Stroke(vh,Point(a,157),Point(a+4*Mathf.PI/sides,157),1.8f,c);
    c.a=.085f;Stroke(vh,Point(a,157),Point(a,168),4,c);
   }
   // Low ribbon stays below the support row, behind the hand.
   Vector2 Wave(float x,float phase)=>new Vector2(x,-279+29*Mathf.Sin(x*.015f+time*1.6f+phase)+9*Mathf.Cos(x*.027f-time+phase));
   for(int i=0;i<104;i++){
    float x=-520+i*10;
    float opacity=Mathf.Sin(i*Mathf.PI/104);
    for(int j=0;j<(quality==2?3:1);j++){
     float phase=j*.32f;
     Vector2 a=Wave(x,phase),b=Wave(x+10,phase);
     if(j==0)Stroke(vh,a,b,12,new Color(.15f,.7f,1,.082f*opacity));
     Stroke(vh,a,b,1.8f,new Color(.34f,.9f,1,.30f*opacity));
    }
    if(quality==0||quality==1&&i%3!=0)continue;
    var point=Wave(Mathf.Repeat(x+time*92+520,1040)-520,0)+Vector2.up*(Mathf.Sin(i*171.7f+time)*13);
    float pulse=.5f+.5f*Mathf.Cos(time*3+i*27);
    float fade=Mathf.Clamp01((520-Mathf.Abs(point.x))/110)*pulse;
    Stroke(vh,point-Vector2.up*6,point+Vector2.up*6,12,new Color(.24f,.79f,1,.12f*fade));
    Stroke(vh,point-Vector2.up*2,point+Vector2.up*2,3,new Color(.72f,.97f,1,.97f*fade));
   }
   for(int row=0;row<2;row++){
    Color hue=danger==row?new Color32(244,63,94,255):row==0?new Color32(56,189,248,255):new Color32(45,212,191,255);
    float sign=row==0?1:-1;
    for(int k=0;k<5;k++){
     Vector2 a=new Vector2(0,sign*(284+k));
     hue.a=(danger==row?.58f+.36f*Mathf.Sin(time*4.19f):.055f)/(1+k);
     Stroke(vh,a+Vector2.left*570,a+Vector2.right*570,1.5f,hue);
    }
    for(int i=0;i<(quality==2?32:quality==1?12:0);i++){
     float t=Mathf.Repeat(i*.618f+time*(.08f+i%5*.018f),1);
     float x=Mathf.Sin(i*74.15f)*561+Mathf.Sin(5*t+i)*14;
     Vector2 p=new Vector2(x,sign*(257-244*t));
     hue.a=.42f*Mathf.Sin(t*Mathf.PI);
     Stroke(vh,p,p+Vector2.up*(2+i%6),1+i%3,hue);
    }
   }
  }
 }
}
