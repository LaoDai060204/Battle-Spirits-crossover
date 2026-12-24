using UnityEngine;
using UnityEngine.UI;
namespace BattleSpiritsCrossover {
 public sealed partial class Arena {
  enum FaceMood { Neutral,Confident,Pressed,Victory,Defeat }
  // Author separate files with the same registration as the base portrait. Cache
  // even failed optional lookups, so the HUD never scans Resources every frame.
  readonly Texture2D[,] faceSlots=new Texture2D[6,5];
  readonly bool[,] faceChecked=new bool[6,5];
  Texture2D ExpressionFor(int actor,FaceMood mood){
   int slot=(int)mood;
   if(!faceChecked[actor,slot]){
    faceChecked[actor,slot]=true;
    faceSlots[actor,slot]=Resources.Load<Texture2D>("BSC/Actors/Expressions/"+actorFiles[actor]+"/"+mood);
   }
   var face=faceSlots[actor,slot];
   if(face)return face;
   return mood==FaceMood.Neutral?actors[actor]:ExpressionFor(actor,FaceMood.Neutral);
  }
  readonly int[] hudActors={-1,-1};
  readonly RawImage[] moodTargets=new RawImage[2];
  void UpdateExpression(RawImage portrait,int slot,float accent,float tense){
   if(!portrait)return;
   if(portrait!=moodTargets[slot]){
    moodTargets[slot]=portrait;
    hudActors[slot]=slot==1?enemy:(viewing!=null?viewing.hero:avatar);
   }
   int actor=hudActors[slot];
   if(actor<0||actor>=actors.Length)return;
   var face=ExpressionFor(actor,accent>.42f?FaceMood.Confident:tense>.35f?FaceMood.Pressed:FaceMood.Neutral);
   if(face&&portrait.texture!=face)portrait.texture=face;
  }
 }

 // Reveal complete glyph quads, avoiding incremental strings and word-wrap jumps.
 internal sealed class StoryInk:BaseMeshEffect {
  int visible;
  internal void Reveal(int count){
   if(count==visible)return;
   visible=count;
   if(graphic)graphic.SetVerticesDirty();
  }
  public override void ModifyMesh(VertexHelper mesh){
   if(!IsActive())return;
   var vertex=UIVertex.simpleVert;
   for(int i=visible*4;i<mesh.currentVertCount;i++){
    mesh.PopulateUIVertex(ref vertex,i);vertex.color=Color.clear;mesh.SetUIVertex(vertex,i);
   }
  }
 }
 [RequireComponent(typeof(RawImage))]
 public sealed class PortraitBlend:BaseMeshEffect {
  internal bool slanted;
  Texture lastTexture;
  bool hero;
  static readonly float[] stops={0,.045f,.105f,.18f,.82f,.895f,.955f,1};
  // Frame the upper body from the top edge. Match the source pixel
  // ratio even for replacement portraits with different dimensions.
  internal static void FitBust(RawImage image){
   var tex=image.texture;
   if(!tex)return;
   var r=image.rectTransform.rect;
   float aspect=(r.width/Mathf.Max(1,r.height))*tex.height/Mathf.Max(1,tex.width);
   float height=Mathf.Min(.60f,1f/aspect);
   float width=aspect*height;
   image.uvRect=new Rect((1-width)*.5f,1-height,width,height);
  }
  // Animate the crop rather than stretching the player's HUD slot.
  internal static void Frame(RawImage image,float time,float accent,float pressure){
   float breath=.004f*Mathf.Sin(time*1.8f);
   float zoom=breath+.027f*accent+.012f*pressure;
   float lift=.009f*accent-.012f*pressure;
   image.uvRect=new Rect(.285f+zoom,.67f+zoom*.67f+breath+lift,.43f-2*zoom,.29f-1.34f*zoom);
   image.color=Color.Lerp(Color.white,new Color(1,.87f,.85f),pressure);
  }
  public override void ModifyMesh(VertexHelper vh){
   if(!IsActive())return;
   vh.Clear();
   var rect=graphic.rectTransform.rect;
   var texture=graphic.mainTexture;
   if(texture!=lastTexture){lastTexture=texture;hero=texture&&texture.name=="Hero";}
   var crop=((RawImage)graphic).uvRect;
   for(int y=0;y<stops.Length;y++)for(int x=0;x<stops.Length;x++){
    float u=stops[x],v=stops[y];
    var c=graphic.color;
    c.a*=Mathf.SmoothStep(0,1,Mathf.Min(u,1-u)*6.2f)*Mathf.SmoothStep(0,1,v*7)*Mathf.SmoothStep(0,1,(1-v)*22);
    int k=vh.currentVertCount;
    // Slide both geometry and UV by the same amount to keep eyes upright.
    float sample=slanted?u+(v-u)*Mathf.Min(.32f,.20f*rect.height/Mathf.Max(1,rect.width)):u;
    vh.AddVert(rect.min+Vector2.Scale(rect.size,new Vector2(sample,v)),c,new Vector2(crop.x+crop.width*sample,hero?.059f+.934f*v:crop.y+crop.height*v));
    if(x>0&&y>0){int j=k-stops.Length;vh.AddTriangle(j-1,k-1,k);vh.AddTriangle(j-1,k,j);}
   }
  }
 }
}
