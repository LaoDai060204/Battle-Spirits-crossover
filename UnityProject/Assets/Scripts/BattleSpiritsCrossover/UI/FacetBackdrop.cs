using UnityEngine;
using UnityEngine.UI;

namespace BattleSpiritsCrossover {
 // Full viewport geometry. The rasterizer resolves the edges at the current output size.
 [RequireComponent(typeof(CanvasRenderer))]
 public sealed class FacetBackdrop:MaskableGraphic {
  Color key,fill;
  bool field;
  public void SetLighting(Color tone,Color reflection,bool battle){
   key=tone;fill=reflection;field=battle;
   SetVerticesDirty();
  }
  Color Shade(Vector2 p,float strength){
   if(field){
    Vector2 q=p-new Vector2(0,35);
    float edge=Mathf.Clamp01(q.x*q.x/640000+q.y*q.y/202500);
    float wash=Mathf.Clamp01(.5f+(q.x+q.y*.5f)/1500);
    Color slate=Color.Lerp(new Color32(46,51,59,255),new Color32(10,16,28,255),edge);
    return color*Color.Lerp(slate,Color.Lerp(key,fill,wash),(.04f+.12f*edge)*strength);
   }
   float distance=(p-new Vector2(-350,-94)).magnitude;
   float light=Mathf.Clamp01(1-distance/980);
   return color*Color.Lerp(new Color32(11,18,32,255),new Color32(19,30,48,255),strength*(.22f+light*light));
  }
  void Facet(VertexHelper v,Vector2 a,Vector2 b,Vector2 c,float level){
   int i=v.currentVertCount;
   v.AddVert(a,Shade(a,level),Vector2.zero);
   v.AddVert(b,Shade(b,level),Vector2.zero);
   v.AddVert(c,Shade(c,level),Vector2.zero);
   v.AddTriangle(i,i+1,i+2);
  }
  protected override void OnPopulateMesh(VertexHelper v){
   v.Clear();
   for(int row=0;row<8;row++){
    for(int col=-1;col<13;col++){
     Vector2 a=new Vector2(-800+(col+.5f*(row%2))*144,-450+row*125);
     Vector2 b=a+new Vector2(144,0);
     Vector2 c=a+new Vector2(row%2==0?72:-72,125);
     Vector2 d=c+new Vector2(144,0);
     float s=.68f+.26f*Mathf.Sin(col*4.32f+row*15.16f);
     Facet(v,a,c,b,s);
     Facet(v,b,c,d,.54f+.2f*Mathf.Cos(col*12+row*7));
    }
   }
  }
 }
}
