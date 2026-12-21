using UnityEngine;
using UnityEngine.UI;
namespace BattleSpiritsCrossover {
 [RequireComponent(typeof(RawImage))]
 public sealed class MetalButton:BaseMeshEffect {
  public bool major;
  public Color trim=new Color32(65,90,111,255);
  [System.NonSerialized] public bool accent,header;
  [System.NonSerialized] public Text caption;
  [System.NonSerialized] public float focus,sweep,pressure;
  void Caption(){
   if(caption)caption.color=major&&accent?new Color32(11,18,32,255):Color.white;
  }
  public void Mark(bool selected){
   accent=selected;Caption();graphic.SetVerticesDirty();
  }
  public void Paint(float f,float s,float p){
   if(focus==f&&sweep==s&&pressure==p)return;
   focus=f;sweep=s;pressure=p;graphic.SetVerticesDirty();
  }
  public override void ModifyMesh(VertexHelper v){
   if(!IsActive())return;
   v.Clear();
   var rect=graphic.rectTransform.rect;float h=rect.height,w=rect.width;
   if(h<=0||w<=0)return;
   float skew=major?h*.213f:0;
   Vector2 At(float x,float y)=>new Vector2(rect.x+x+skew*(1-y/h),rect.yMax-y);
   void Fill(float x,float y,float x2,float y2,Color top,Color bottom){
    var uv=new Vector2(.5f,.5f);int n=v.currentVertCount;
    v.AddVert(At(x,y),top,uv);v.AddVert(At(x2,y),top,uv);
    v.AddVert(At(x2,y2),bottom,uv);v.AddVert(At(x,y2),bottom,uv);
    v.AddTriangle(n,n+1,n+2);v.AddTriangle(n,n+2,n+3);
   }
   Color gold=new Color32(255,212,59,255),green=new Color32(45,212,191,255);
   Color glass=new Color32(15,26,43,major?(byte)217:(byte)230);
   Color inside=Color.Lerp(glass,new Color(.16f,.20f,.27f,glass.a),focus);
   float b=major&&accent?2.4f:1+focus*1.4f;
   inside=Color.Lerp(inside,Color.white,.13f*pressure);
   float end=w-skew;
   if(header){
    Fill(0,0,end,h,green,green);
    Fill(3,0,end-3,h-2,glass,glass);
    return;
   }
   Color edge=major&&accent?gold:Color.Lerp(trim,gold,focus);
   float cut=major?0:Mathf.Min(6,Mathf.Min(w,h)*.20f);
   if(major){
    Fill(0,0,end,b,edge,edge);Fill(0,h-b,end,h,edge,edge);
    Fill(0,b,b,h-b,edge,edge);Fill(end-b,b,end,h-b,edge,edge);
    var top=accent?gold:inside;
    var bottom=accent?Color.Lerp(gold,Color.white,.22f*pressure):inside;
    Fill(b,b,end-b,h-b,top,bottom);
    Fill(b,b,b+3.33f,h-b,accent?Color.white:green,accent?Color.white:green);
   }else{
    // Two concentric octagons keep the glass transparent right up to the bevel.
    void Ring(float inset,Color tint){
     float c=cut+.42f*inset;
     void Point(float x,float y)=>v.AddVert(At(x,y),tint,new Vector2(.5f,.5f));
     Point(c,inset);Point(w-c,inset);Point(w-inset,c);Point(w-inset,h-c);
     Point(w-c,h-inset);Point(c,h-inset);Point(inset,h-c);Point(inset,c);
    }
    Ring(0,edge);Ring(b,inside);
    for(int i=0;i<8;i++){
     int j=(i+1)%8;
     v.AddTriangle(i,j,j+8);v.AddTriangle(i,j+8,i+8);
    }
    for(int i=9;i<15;i++)v.AddTriangle(8,i,i+1);
    if(accent)Fill(cut,h-2.5f,end-cut,h,green,green);
   }
   float margin=cut+b;
   var sheen=new Color(1,1,1,.06f);
   Fill(margin,b,end-margin,b+1,sheen,sheen);
   if(focus>0){
    var rim=new Color(gold.r,gold.g,gold.b,focus*.19f);
    Fill(margin,b,end-margin,b+5,rim,Color.clear);
    Fill(margin,h-b-5,end-margin,h-b,Color.clear,rim);
    float width=(end-2*margin)*.17f;
    float x=margin+sweep*(end-2*margin-width);
    var shine=new Color(1,1,1,.5f*focus*Mathf.Sin(sweep*Mathf.PI));
    Fill(x,0,x+width,b,shine,shine);
   }
  }
 }
}
