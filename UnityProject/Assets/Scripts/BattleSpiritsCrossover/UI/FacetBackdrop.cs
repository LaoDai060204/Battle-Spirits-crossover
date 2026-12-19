using UnityEngine;
using UnityEngine.UI;

namespace BattleSpiritsCrossover {
 // Full viewport geometry. The rasterizer resolves the edges at the current output size.
 [RequireComponent(typeof(CanvasRenderer))]
 public sealed class FacetBackdrop:MaskableGraphic {
  static Color Shade(Vector2 p,float strength){
   float distance=(p-new Vector2(-350,-94)).magnitude;
   float light=Mathf.Clamp01(1-distance/980);
   return Color.Lerp(new Color(.005f,.041f,.082f),new Color(.012f,.43f,.45f),strength*(.11f+light*light));
  }
  static void Facet(VertexHelper v,Vector2 a,Vector2 b,Vector2 c,float level){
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
