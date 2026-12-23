using UnityEngine;
using UnityEngine.UI;
namespace BattleSpiritsCrossover {
 [RequireComponent(typeof(RawImage))]
 public sealed class MetalButton:BaseMeshEffect {
  public bool major;
  public Color trim=new Color32(65,90,111,255);
  [System.NonSerialized] public bool accent,header,rival;
  [System.NonSerialized] public Color rivalTint;
  [System.NonSerialized] public Text caption;
  [System.NonSerialized] public float focus,sweep,pressure;
  void Caption(){
   if(caption)caption.color=Color.white;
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
   float skew=rival?h*.20f:major?h*(header?.42f:.68f):0;
   // Compress only the rendered face, keeping the hit rectangle stationary.
   float sx=1-.025f*pressure,sy=sx;
   Vector2 At(float x,float y)=>new Vector2(rect.center.x+(x+skew*(1-y/h)-w*.5f)*sx,
    rect.center.y+(h*.5f-y)*sy);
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
   void Reflection(float inset,float top,float bottom){
    float span=end-2*inset;
    if(span<=0||focus<=0||sweep>=1||bottom<=top)return;
    float width=span*.105f,lean=Mathf.Min((bottom-top)*.29f,span*.09f);
    float center=inset+width+(span-2*width-lean)*sweep;
    var shine=new Color(1,.94f,.69f,.28f*focus*Mathf.Sin(Mathf.PI*sweep));
    var fade=new Color(1,.94f,.69f,0);
    int n=v.currentVertCount;
    for(int k=-1;k<=1;k++){
     float x=center+k*width;
     v.AddVert(At(x+lean,top),k==0?shine:fade,Vector2.zero);
     v.AddVert(At(x,bottom),k==0?shine:fade,Vector2.zero);
    }
    for(int j=n;j<n+4;j+=2){
     v.AddTriangle(j,j+2,j+3);v.AddTriangle(j,j+3,j+1);
    }
   }
   float active=accent||pressure>0?1:focus;
   if(rival){
    // One mesh for the slanted foil rim, faction wash and nameplate.
    var rim=Color.Lerp(new Color32(211,228,236,255),gold,active);
    var dark=new Color32(12,17,23,255);
    var light=Color.Lerp(rivalTint,Color.white,.34f+focus*.12f);
    if(accent){
     var glow=new Color(1,.77f,.04f,.27f);
     Fill(-6,-6,end+6,h+6,glow,glow);
    }
    Fill(0,0,end,h,rim,rim);
    Fill(4,4,end-4,h-4,Color.Lerp(rivalTint,dark,.52f),light);
    Reflection(4,4,h-76);
    Fill(4,h-76,end-4,h-4,dark,dark);
    Fill(4,h-42,end-4,h-41,rim,rim);
    if(accent){
     for(int i=0;i<2;i++){
      float x=i==0?-9:end+4;
      Fill(x,-9,x+5,23,Color.white,gold);
      Fill(x,h-23,x+5,h+9,gold,Color.white);
      float l=i==0?-9:end-33;
      Fill(l,-9,l+42,-4,gold,Color.white);
      Fill(l,h+4,l+42,h+9,Color.white,gold);
     }
    }
    return;
   }
   if(header){
    Fill(0,0,end,h,green,green);
    Fill(2,1,end-2,h-2,inside,glass);
    return;
   }
   Color edge=Color.Lerp(trim,gold,active);
   float cut=major?0:Mathf.Min(8,Mathf.Min(w,h)*.20f);
   if(major){
    Color silver=new Color32(184,201,212,255);
    Color glow=edge;
    Color core=accent?new Color32(83,61,4,255):new Color32(16,18,21,255);
    if(accent){
     Fill(-9,-6,end+9,h+6,new Color(1,.83f,0,.19f),new Color(1,.83f,0,.19f));
     Fill(-4,-3,end+4,h+3,new Color(1,.83f,0,.32f),new Color(1,.83f,0,.32f));
    }
    Fill(0,0,end,h,Color.white,silver);
    Fill(0,1,end,h*.49f,silver,Color.white);
    Fill(16,2,end-16,h-2,glow,glow);
    Fill(24,5,end-24,h-5,core,Color.Lerp(core,Color.black,.38f));
    if(accent){
     Fill(24,5,end-24,16,gold,core);
     Fill(24,h-16,end-24,h-5,core,gold);
     Fill(6,3,13,h-3,green,green);
    }
    Fill(24,5,end-24,6,new Color(1,1,1,.58f),new Color(1,1,1,.58f));
    Fill(24,6,end-24,h*.46f,new Color(.79f,.92f,1,.16f),new Color(.79f,.92f,1,.018f));
    Reflection(24,5,h-5);
    return;
   }else{
    // Two concentric octagons keep the glass transparent right up to the bevel.
    void Ring(float inset,Color tint){
     float c=cut+.42f*inset;
     void Point(float x,float y){
      Color shade=inset==0?tint:Color.Lerp(new Color(.18f,.26f,.34f,tint.a),tint,.52f+.48f*y/h);
      v.AddVert(At(x,y),shade,new Vector2(.5f,.5f));
     }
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
   var sheen=new Color(.81f,.95f,1,.27f);
   Fill(margin,b,end-margin,b+1,sheen,sheen);
   Reflection(margin,b+1,h-b);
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
