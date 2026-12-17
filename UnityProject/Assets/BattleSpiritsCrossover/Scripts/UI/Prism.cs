using UnityEngine;
using UnityEngine.UI;
namespace BattleSpiritsCrossover {
 // UV-free diagonal specular band clipped to the face by segment endpoints.
 [RequireComponent(typeof(CanvasRenderer))]
 public sealed class Prism:MaskableGraphic {
  public float strength;
  int frame=-1;
  void Update(){
   int t=(int)(Time.unscaledTime*30);
   if(t!=frame){frame=t;SetVerticesDirty();}
  }
  protected override void OnPopulateMesh(VertexHelper v){
   v.Clear();
   Rect r=rectTransform.rect;
   float phase=Mathf.Repeat(Time.unscaledTime*.33f,1);
   float center=phase*2.2f-.55f;
   if(center>1.55f)return;
   const int columns=24;
   for(int j=0;j<=columns;j++){
    float t=j/(float)columns;
    float x=center+.31f*(t-.5f);
    float low=Mathf.Clamp01(-x/.39f), high=Mathf.Clamp01((1-x)/.39f);
    Color color=Color.HSVToRGB(Mathf.Repeat(t+.3f*phase,1),.52f,1);
    color.a=strength*(.36f*Mathf.Sin(t*Mathf.PI)+.64f*Mathf.Pow(1-Mathf.Abs(t-.5f)*2,14));
    for(int k=0;k<2;k++){
     float y=k==0?low:high;
     v.AddVert(new Vector3(r.xMin+Mathf.Clamp01(x+.39f*y)*r.width,r.yMin+y*r.height,0),color,Vector2.zero);
    }
    if(j==0)continue;
    int a=2*j-2;v.AddTriangle(a,a+1,a+2);v.AddTriangle(a+1,a+3,a+2);
   }
  }
 }
}
