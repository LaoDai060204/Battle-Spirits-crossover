using UnityEngine;
using UnityEngine.UI;
namespace BattleSpiritsCrossover {
 [RequireComponent(typeof(RawImage))]
 public sealed class MetalButton:BaseMeshEffect {
  public bool major;
  public Color trim=new Color32(65,90,111,255);
  [System.NonSerialized] public bool accent,header,search;
  [System.NonSerialized] public Text caption;
  [System.NonSerialized] public float focus,sweep,pressure;
  void Caption(){
   if(caption)caption.color=search||major&&accent?new Color32(11,18,32,255):Color.white;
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
   Color inside=Color.Lerp(glass,new Color(.14f,.22f,.32f),focus);
   bool selected=major?accent:focus>.05f;
   float b=selected?2.4f:1;
   float end=w-skew;
   if(header){
    Fill(0,0,end,h,green,green);
    Fill(3,0,end-3,h-2,glass,glass);
    return;
   }
   Color edge=selected?gold:trim;
   Fill(0,0,end,b,edge,edge);Fill(0,h-b,end,h,edge,edge);
   Fill(0,b,b,h-b,edge,edge);Fill(end-b,b,end,h-b,edge,edge);
   if(search)inside=new Color32(226,232,240,249);
   Fill(b,b,end-b,h-b,major&&accent?gold:inside,major&&accent?new Color(1,.59f,.19f):inside);
   Fill(b,b,end-b,b+1,new Color(1,1,1,.06f),new Color(1,1,1,.06f));
   if(major)Fill(b,b,b+3.33f,h-b,accent?Color.white:green,accent?Color.white:green);
   if(!major&&accent)Fill(0,h-2.5f,end,h,green,green);
   if(pressure>0)Fill(0,0,end,h,new Color(1,1,1,.25f*pressure),Color.clear);
  }
 }
}
