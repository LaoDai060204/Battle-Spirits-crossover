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
  float lastSample;
  void Update(){
   if(quality<=0)return;
   int rate=quality==1?15:30;
   int f=Mathf.FloorToInt(Time.unscaledTime*rate);
   if(f==frame)return;
   float now=Time.unscaledTime;
   // Integrate only the extra speed. The normal phase stays in sync with the wake.
   if(frame<0)time=now;
   else time+=(now-lastSample)*(danger>=0?1.06f:1);
   lastSample=now;frame=f;SetVerticesDirty();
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
  // Four mirrored scrolls cut into the rail. Keep the lane between them clear.
  static void Engrave(VertexHelper vh,Color silver){
   for(int sx=-1;sx<=1;sx+=2)for(int sy=-1;sy<=1;sy+=2){
    Vector2 origin=new Vector2(549*sx,254*sy);
    Vector2 last=origin+new Vector2(-95*sx,31*sy);
    for(int k=0;k<=32;k++){
     float u=k/32f,angle=1.57f+u*8.25f,r=31-28*u;
     Vector2 next=origin+new Vector2(sx*r*Mathf.Cos(angle),sy*r*Mathf.Sin(angle));
     silver.a=.089f-.058f*u;
     Stroke(vh,last,next,1.2f+3*Mathf.Sin(u*Mathf.PI),silver);
     last=next;
    }
    silver.a=.066f;
    Stroke(vh,origin+new Vector2(31*sx,0),origin+new Vector2(42*sx,-219*sy),1.3f,silver);
    Stroke(vh,origin+new Vector2(18*sx,24*sy),origin+new Vector2(31*sx,31*sy),2,silver);
   }
  }
  // Fade to transparent at the rim instead of drawing opaque square sparks.
  static void Glint(VertexHelper vh,Vector2 point,float radius,float alpha){
   int center=vh.currentVertCount;
   vh.AddVert(point,new Color(.72f,.98f,1,alpha),Vector2.zero);
   Color rim=new Color(.12f,.61f,1,0);
   vh.AddVert(point+Vector2.up*radius,rim,Vector2.zero);
   vh.AddVert(point+Vector2.right*radius,rim,Vector2.zero);
   vh.AddVert(point+Vector2.down*radius,rim,Vector2.zero);
   vh.AddVert(point+Vector2.left*radius,rim,Vector2.zero);
   for(int i=0;i<4;i++)vh.AddTriangle(center,center+1+i,center+1+(i+1)%4);
  }
  // Inlaid crest on the dyed half of the cloth. Keep its contrast below the
  // silver divider and draw it in the existing mesh, even on the fallback mat.
  static void Crest(VertexHelper vh,Color dye,Color silver){
   const float axis=314;
   Color ink=new Color(.016f,.032f,.049f,.31f);
   Color sheen=Color.Lerp(dye,silver,.38f);
   sheen.a=.115f;
   Color wash=dye;wash.a=.19f;
   Color clear=dye;clear.a=0;
   for(int side=-1;side<=1;side+=2){
    Vector2 P(float x,float y)=>new Vector2(axis+side*x,y);
    void Face(Vector2 a,Vector2 b,Vector2 c,Color first,Color second,Color third){
     int i=vh.currentVertCount;
     vh.AddVert(a,first,Vector2.zero);
     vh.AddVert(b,second,Vector2.zero);
     vh.AddVert(c,third,Vector2.zero);
     vh.AddTriangle(i,i+1,i+2);
    }
    Face(P(0,285),P(362,285),P(0,-285),wash,clear,wash);
    Face(P(362,285),P(412,285),P(0,-285),clear,wash,clear);
    // Swept horns, brow ridge, eye slit and three overlapping cheek plates.
    Face(P(12,115),P(196,272),P(92,94),ink,sheen,ink);
    Face(P(12,115),P(196,272),P(77,128),sheen,clear,sheen);
    Face(P(0,61),P(237,167),P(87,54),ink,clear,ink);
    Face(P(0,61),P(237,167),P(74,93),sheen,clear,sheen);
    Face(P(31,51),P(104,73),P(57,40),sheen,wash,sheen);
    Face(P(0,161),P(32,108),P(0,72),clear,sheen,ink);
    Face(P(0,61),P(30,29),P(0,-51),sheen,ink,sheen);
    for(int k=0;k<3;k++){
     float y=-75-60*k,w=159-37*k;
     Face(P(0,y),P(w,y+118),P(w*.42f,y+72),ink,clear,ink);
     Face(P(0,y),P(w,y+118),P(w*.44f,y+31),sheen,clear,sheen);
    }
    // Bevel the existing end ornaments without extending into the card rows.
    silver.a=.29f;
    Vector2 mid=new Vector2(side*676,0);
    Vector2 top=mid+Vector2.up*15,bottom=mid-Vector2.up*15;
    Vector2 left=mid-Vector2.right*24,right=mid+Vector2.right*24;
    Face(top,left,mid,silver,sheen,silver);
    Face(top,right,mid,silver,sheen,silver);
    Face(bottom,left,mid,ink,sheen,silver);
    Face(bottom,right,mid,ink,sheen,silver);
   }
  }
  protected override void OnPopulateMesh(VertexHelper vh){
   vh.Clear();
   var c=tint;
   Engrave(vh,c);
   Color light=Arena.MatColor(style);
   c=Color.Lerp(c,light,.56f);
   float breath=.5f+.5f*Mathf.Sin(time*.81f);
   Crest(vh,light,tint);
   for(int layer=0;layer<3;layer++){
    float r=layer==0?74:layer==1?163:178;
    float offset=time*(layer%2==0?.09f:-.06f);
    for(int i=0;i<80;i++){
     float a=offset+i*Mathf.PI/40;
     c.a=.029f+.008f*breath+.006f*Mathf.Cos(a*3+time*.65f);
     if(layer!=2&&i%20<18)Stroke(vh,Point(a,r),Point(a+Mathf.PI/40,r),layer==0?3:1.6f,c);
     if(layer==2)Stroke(vh,Point(a,r-6),Point(a,r+(i%5==0?12:1)),i%5==0?3:1,c);
    }
   }
   int sides=5+style%4;
   for(int i=0;i<sides;i++){
    float a=i*2*Mathf.PI/sides-time*.06f;
    c.a=.036f+.009f*breath;Stroke(vh,Point(a,157),Point(a+4*Mathf.PI/sides,157),1.8f,c);
    c.a=.056f+.034f*breath;Stroke(vh,Point(a,157),Point(a,168),4,c);
   }
   // Low ribbon stays below the support row, behind the hand.
   float wakeTime=time*.26f;
   Vector2 Wave(float x,float phase)=>new Vector2(x,-279+29*Mathf.Sin(x*.015f+wakeTime*1.6f+phase)+9*Mathf.Cos(x*.027f-wakeTime+phase));
   for(int i=0;i<104;i++){
    float x=-520+i*10;
    float opacity=Mathf.Sin(i*Mathf.PI/104);
    for(int j=0;j<(quality==2?3:1);j++){
     float phase=j*.32f;
     Vector2 a=Wave(x,phase),b=Wave(x+10,phase);
     if(j==0){
      light.a=.036f*opacity;
      Stroke(vh,a,b,29,light);
      Stroke(vh,a,b,12,new Color(.15f,.7f,1,.066f*opacity));
     }
     Stroke(vh,a,b,1.8f,new Color(.34f,.9f,1,.099f*opacity));
    }
    if(quality==0||i%(quality==1?6:3)!=0)continue;
    var point=Wave(Mathf.Repeat(x+time*41+520,1040)-520,0)+Vector2.up*(Mathf.Sin(i*171.7f+time)*(12+i%7*4));
    float pulse=.5f+.5f*Mathf.Cos(time*1.35f+i*27);
    float fade=Mathf.Clamp01((520-Mathf.Abs(point.x))/110)*pulse;
    if(fade<.035f)continue;
    Glint(vh,point,10+i%5*2,.21f*fade);
    Glint(vh,point,3+i%4,.58f*fade);
   }
   for(int row=0;row<2;row++){
    Color hue=danger==row?new Color32(244,63,94,255):row==0?new Color32(56,189,248,255):new Color32(45,212,191,255);
    float sign=row==0?1:-1;
    for(int k=0;k<5;k++){
     Vector2 a=new Vector2(0,sign*(284+k));
     hue.a=(danger==row?.41f+.14f*Mathf.Sin(time*1.85f):.055f)/(1+k);
     Stroke(vh,a+Vector2.left*570,a+Vector2.right*570,1.5f,hue);
    }
    for(int i=0;i<(quality==2?16:quality==1?6:0);i++){
     float t=Mathf.Repeat(i*.618f+time*(.08f+i%5*.018f),1);
     float x=Mathf.Sin(i*74.15f)*561+Mathf.Sin(5*t+i)*14;
     Vector2 p=new Vector2(x,sign*(257-244*t));
     hue.a=.21f*Mathf.Sin(t*Mathf.PI);
     Stroke(vh,p,p+Vector2.up*(2+i%6),1+i%3,hue);
    }
   }
  }
 }
}
