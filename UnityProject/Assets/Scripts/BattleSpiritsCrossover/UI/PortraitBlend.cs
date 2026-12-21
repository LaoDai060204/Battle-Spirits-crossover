using UnityEngine;
using UnityEngine.UI;
namespace BattleSpiritsCrossover {
 [RequireComponent(typeof(RawImage))]
 public sealed class PortraitBlend:BaseMeshEffect {
  static readonly float[] stops={0,.045f,.105f,.18f,.82f,.895f,.955f,1};
  // Animate the crop rather than stretching the player's HUD slot.
  internal static void Frame(RawImage image,float time,float accent,float pressure){
   float breath=.004f*Mathf.Sin(time*1.8f);
   float zoom=breath+.04f*accent+.019f*pressure;
   float lift=.009f*accent-.012f*pressure;
   image.uvRect=new Rect(.285f+zoom,.67f+zoom*.67f+breath+lift,.43f-2*zoom,.29f-1.34f*zoom);
   image.color=Color.white;
  }
  public override void ModifyMesh(VertexHelper vh){
   if(!IsActive())return;
   vh.Clear();
   var rect=graphic.rectTransform.rect;
   bool hero=graphic.mainTexture&&graphic.mainTexture.name=="Hero";var crop=((RawImage)graphic).uvRect;
   for(int y=0;y<stops.Length;y++)for(int x=0;x<stops.Length;x++){
    float u=stops[x],v=stops[y];
    var c=graphic.color;
    c.a*=Mathf.SmoothStep(0,1,Mathf.Min(u,1-u)*6.2f)*Mathf.SmoothStep(0,1,v*7)*Mathf.SmoothStep(0,1,(1-v)*22);
    int k=vh.currentVertCount;
    vh.AddVert(rect.min+Vector2.Scale(rect.size,new Vector2(u,v)),c,new Vector2(crop.x+crop.width*u,hero?.059f+.934f*v:crop.y+crop.height*v));
    if(x>0&&y>0){int j=k-stops.Length;vh.AddTriangle(j-1,k-1,k);vh.AddTriangle(j-1,k,j);}
   }
  }
 }
}
