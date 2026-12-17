using UnityEngine;
using UnityEngine.UI;
namespace BattleSpiritsCrossover {
 // Local mesh coordinates are relative to the battle line. One UI graphic for all marks.
 [RequireComponent(typeof(CanvasRenderer))]
 public sealed class FieldSigil:MaskableGraphic {
  public Color tint;
  public int style;
  public int danger;
  int frame=-1;
  float time;
  void Update(){
   int f=Mathf.FloorToInt(Time.unscaledTime*30);
   if(f==frame)return;
   frame=f;time=f/30f;SetVerticesDirty();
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
   c.a=.115f;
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
     c.a=.18f+.13f*Mathf.Cos(a*3+time*1.3f);
     if(layer!=2&&i%30<27)Stroke(vh,Point(a,r),Point(a+Mathf.PI/60,r),layer==0?3:1.6f,c);
     if(layer==2)Stroke(vh,Point(a,r-6),Point(a,r+(i%5==0?12:1)),i%5==0?3:1,c);
    }
   }
   int sides=5+style%4;
   for(int i=0;i<sides;i++){
    float a=i*2*Mathf.PI/sides-time*.12f;
    c.a=.22f;Stroke(vh,Point(a,157),Point(a+4*Mathf.PI/sides,157),1.8f,c);
    c.a=.7f;Stroke(vh,Point(a,157),Point(a,168),4,c);
   }
   for(int row=0;row<2;row++){
    var hue=row==0?new Color(1,.31f,.23f):new Color(.07f,.98f,.88f);
    float sign=row==0?1:-1;
    for(int k=0;k<5;k++){
     Vector2 a=new Vector2(0,sign*(261+k));
     hue.a=(danger==row?.58f+.36f*Mathf.Sin(time*6):.43f)/(1+k);
     Stroke(vh,a+Vector2.left*570,a+Vector2.right*570,1.5f,hue);
    }
    for(int i=0;i<42;i++){
     float t=Mathf.Repeat(i*.618f+time*(.08f+i%5*.018f),1);
     float x=Mathf.Sin(i*74.15f)*561+Mathf.Sin(5*t+i)*14;
     Vector2 p=new Vector2(x,sign*(257-244*t));
     hue.a=.74f*Mathf.Sin(t*Mathf.PI);
     Stroke(vh,p,p+Vector2.up*(2+i%6),1+i%3,hue);
    }
   }
  }
 }
}
