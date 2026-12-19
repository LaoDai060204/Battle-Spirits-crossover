using UnityEngine;
using UnityEngine.UI;
namespace BattleSpiritsCrossover {
 [RequireComponent(typeof(RawImage))]
 public sealed class MetalButton:BaseMeshEffect {
  public bool major;
  public void Mark(bool value){
   if(accent==value)return;
   accent=value;graphic.SetVerticesDirty();
  }
  public Color trim=new Color(.03f,.96f,.89f);
  [System.NonSerialized] public bool accent;
  [System.NonSerialized] public float focus,sweep,pressure;
  static readonly Color gold=new Color(1,.84f,.16f),ice=new Color(.88f,.99f,1);
  public void Paint(float f,float s,float p){
   if(focus==f&&sweep==s&&pressure==p)return;
   focus=f;sweep=s;pressure=p;graphic.SetVerticesDirty();
  }
  public override void ModifyMesh(VertexHelper v){
   if(!IsActive())return;
   v.Clear();
   var rect=graphic.rectTransform.rect;
   float w=rect.width,h=rect.height;
   float slant=Mathf.Min(w*.14f,h*.66f),span=w-slant;
   Color rim=Color.Lerp(accent?gold:trim,gold,focus);
   float energy=Mathf.Max(accent?.6f:0,focus);
   Vector2 uv=new Vector2(.5f,.87f);
   Vector2 P(float x,float y)=>new Vector2(rect.x+x+slant*(1-y/h),rect.yMax-y);
   void Plate(float x,float y,float right,float bottom,Color top,Color low){
    int k=v.currentVertCount;
    v.AddVert(P(x,y),top,uv);v.AddVert(P(right,y),top,uv);
    v.AddVert(P(right,bottom),low,uv);v.AddVert(P(x,bottom),low,uv);
    v.AddTriangle(k,k+1,k+2);v.AddTriangle(k,k+2,k+3);
   }
   Color shade=new Color(.008f,.019f,.034f);
   Plate(1,6,span+2,h+6,new Color(0,0,0,.6f),new Color(0,0,0,.24f));
   if(energy>0)for(int i=4;i>0;i--){
    float n=i*(major?3:1.5f);
    Color halo=rim;halo.a=energy*.104f;
    Plate(-n,-n*.64f,span+n,h+n*.64f,halo,halo);
   }
   float rail=major?16:Mathf.Min(5,span*.09f);
   Color silver=Color.Lerp(ice,gold,energy);
   Plate(0,0,span,h,silver,new Color(.23f,.32f,.41f));
   Plate(0,h*.54f,span,h,Color.Lerp(silver,shade,.6f),silver);
   Plate(rail,1,span-rail,h-1,rim,Color.Lerp(shade,rim,.58f));
   Color upper=Color.Lerp(new Color(.09f,.14f,.17f),new Color(1,.79f,.29f),energy);
   float border=major?5:2;
   Plate(rail+4,border,span-rail-4,h-border,upper,Color.Lerp(shade,new Color(1,.48f,.1f),energy));
   Plate(rail+4,h*.47f,span-rail-4,h-border,Color.Lerp(shade,new Color(.68f,.22f,.03f),energy),Color.Lerp(shade,rim,.56f*energy));
   Plate(rail,0,span-rail,1,ice,ice);
   if(major){
    Plate(3,4,rail-2,h*.48f,ice,silver);
    Plate(span-rail+1,h*.53f,span-3,h-3,silver,ice);
    Plate(rail+6,6,rail+10,h-6,trim,trim);
    Plate(span-rail-10,6,span-rail-6,h-6,trim,trim);
    if(energy>.05f){
     Color arrow=gold;arrow.a=energy;
     for(int j=0;j<2;j++){
      float a=-26-j*17+focus*6;int k=v.currentVertCount;
      for(int side=0;side<2;side++){
       float y=h*.5f,sign=side==0?-1:1;
       v.AddVert(new Vector2(rect.x+a,y*-1+rect.yMax+sign*17),arrow,uv);
       v.AddVert(new Vector2(rect.x+a+8,rect.yMax-y+sign*17),arrow,uv);
       v.AddVert(new Vector2(rect.x+a+23,rect.yMax-y),arrow,uv);
       v.AddVert(new Vector2(rect.x+a+15,rect.yMax-y),arrow,uv);
       v.AddTriangle(k,k+1,k+2);v.AddTriangle(k,k+2,k+3);k+=4;
      }
     }
    }
   }
   if(sweep>0&&sweep<1){
    float x=Mathf.Lerp(rail+5,span-rail-5,sweep);
    float a=Mathf.Sin(sweep*Mathf.PI);
    for(int j=1;j<=5;j++){
     float b=Mathf.Min(j*6,Mathf.Min(x-rail,span-rail-x));
     Plate(x-b,2,x+b,h-2,new Color(1,1,1,a*.08f),new Color(1,1,1,0));
    }
    Plate(x-6,0,x+6,3,Color.white,ice);
   }
   if(pressure>0)Plate(0,0,span,h,new Color(1,1,1,.44f*pressure),new Color(1,1,1,.1f*pressure));
  }
 }
}
