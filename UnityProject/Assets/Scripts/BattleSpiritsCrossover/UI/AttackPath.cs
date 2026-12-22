using UnityEngine;
using UnityEngine.UI;
using System.Collections;
namespace BattleSpiritsCrossover {
 [RequireComponent(typeof(CanvasRenderer))]
 public sealed class AttackPath:MaskableGraphic {
  public Vector2 source,destination;
  public Color hue;
  public bool guarded,tracking;
  int frame=-1;
  void Update(){
   int f=Mathf.FloorToInt(Time.unscaledTime*40);
   if(frame!=f){frame=f;SetVerticesDirty();}
  }
  static Vector2 ScreenPoint(Vector2 p)=>new Vector2(p.x-800,450-p.y);
  static void Bar(VertexHelper v,Vector2 a,Vector2 b,float width,Color color){
   var d=(b-a).normalized;
   var n=new Vector2(-d.y,d.x)*(width*.5f);
   int k=v.currentVertCount;
   v.AddVert(a-n,color,Vector2.zero);v.AddVert(a+n,color,Vector2.zero);
   v.AddVert(b+n,color,Vector2.zero);v.AddVert(b-n,color,Vector2.zero);
   v.AddTriangle(k,k+1,k+2);v.AddTriangle(k,k+2,k+3);
  }
  protected override void OnPopulateMesh(VertexHelper vh){
   vh.Clear();
   Vector2 a=ScreenPoint(source),b=ScreenPoint(destination),dir=(b-a).normalized;
   var normal=new Vector2(-dir.y,dir.x);
   if((b-a).sqrMagnitude<64)return;
   if(tracking){
    float reach=Vector2.Distance(a,b);if(reach<12)return;
    var control=(a+b)*.5f+normal*Mathf.Min(86,reach*.28f);var prev=a;
    for(int j=1;j<=32;j++){
     float t=j/32f;var pt=(1-t)*(1-t)*a+2*t*(1-t)*control+t*t*b;
     Color halo=hue;halo.a=.17f;
     Bar(vh,prev,pt,10,halo);
     Bar(vh,prev,pt,3,hue);prev=pt;
    }
    var tangent=(b-control).normalized;var across=new Vector2(-tangent.y,tangent.x);
    Bar(vh,b,b-tangent*14+across*8,4,hue);
    Bar(vh,b,b-tangent*14-across*8,4,hue);
    return;
   }
   float inset=Mathf.Min(30,Vector2.Distance(a,b)*.24f);
   a+=dir*inset;b-=dir*inset;
   float length=(b-a).magnitude;
   var c=hue;
   // Feather the broad directional ribbon into a subtle luminous fringe.
   for(int j=0;j<5;j++){
    c.a=j==4?.62f:.022f*(j+1);
    Bar(vh,a,b,84-j*10,c);
   }
   c=Color.Lerp(hue,Color.white,.38f);c.a=.82f;
   for(float s=Mathf.Repeat(frame*3.5f,24);s<length;s+=24){
    var p=a+dir*s;
    Bar(vh,p,p-dir*11+normal*18,8,c);
    Bar(vh,p,p-dir*11-normal*18,8,c);
   }
   Bar(vh,b+dir*12,b-dir*13+normal*24,8,c);
   Bar(vh,b+dir*12,b-dir*13-normal*24,8,c);
   if(!guarded)return;
   for(int i=-12;i<12;i++){
    float angle=i*.09f;
    Vector2 Arc(float t)=>ScreenPoint(destination)+normal*(65*Mathf.Sin(t))-dir*(62*Mathf.Cos(t));
    Bar(vh,Arc(angle),Arc(angle+.09f),17,new Color(.23f,.59f,1,.5f));
    Bar(vh,Arc(angle),Arc(angle+.09f),4,new Color(.78f,.97f,1));
   }
  }
 }
 public sealed partial class Arena {
  IEnumerator Impact(Vector2 at,bool strike,bool blocked,Color hue){
   var layer=Node(fx,"Impact",U("Impact/Node_Impact",x:at.x,y:at.y));
   Color color=blocked?new Color(.32f,.76f,1):hue;
   var ring=Img(layer,Gate(),U("Impact/Img_Gate"),color);
   var orbit=Img(layer,Gate(),U("Impact/Img_Gate__2"),Gold);
   var burst=Img(layer,glow,U("Impact/Img_glow"),White);
   var energy=blocked?color:strike?new Color(1,.21f,.93f):hue;
   // The strike enters from the top. Align the beam's lower pivot to the hit
   // and extend it slightly past the screen to cover the angled trajectory.
   float span=at.y+16;
   var shaft=Box(layer,U("Impact/Box",y:-span,h:span),energy);
   shaft.rectTransform.pivot=new Vector2(.5f,0);
   shaft.rectTransform.anchoredPosition=Vector2.zero;
   shaft.rectTransform.localRotation=Quaternion.Euler(0,0,strike?-3:0);
   // White-hot core and two crossing rings follow the impact through its entire lifetime.
   var core=Tile(shaft.transform,7,Mathf.RoundToInt(span*.5f),5,Mathf.RoundToInt(span),White);
   var shock=effects.light?null:Tile(layer,0,0,389,389,energy,glow);
   if(shock)shock.transform.SetAsFirstSibling();
   var label=Txt(layer,blocked?"GUARD   "+duel.Defense+" BP":strike?"LIFE  -1":"",U("Impact/Txt_GUARD",y:at.y<140?54:-110),White);
   float time=Get("pace",1)==2?.16f:strike?.35f:.20f;
   var board=root;
   Vector2 resting=board.anchoredPosition;
   bool recoil=strike&&!effects.light&&Get("backgroundQuality",1)!=0;
   for(float t=0;t<1&&!skipScene;t+=Time.unscaledDeltaTime/time){
    if(board&&recoil){
     float amplitude=(blocked?5:9)*Mathf.Exp(-8*t);
     board.anchoredPosition=resting+new Vector2(Mathf.Sin(57*t),Mathf.Sin(44*t))*amplitude;
    }
    float scale=1-(1-t)*(1-t);
    ring.rectTransform.localScale=Vector3.one*(.26f+scale);
    ring.rectTransform.localRotation=Quaternion.Euler(0,0,110*scale);
    float separation=18*Mathf.Sin(scale*Mathf.PI);
    ring.rectTransform.anchoredPosition=Vector2.left*separation;
    orbit.rectTransform.anchoredPosition=Vector2.right*separation;
    orbit.rectTransform.localScale=Vector3.one*(.65f+.52f*scale);
    orbit.rectTransform.localRotation=Quaternion.Euler(40,0,-190*scale);
    burst.rectTransform.localScale=Vector3.one*(1.7f-t);
    ring.color=Color.Lerp(color,Color.clear,t*t);
    orbit.color=Color.Lerp(Gold,Color.clear,t*t);
    burst.color=Color.Lerp(White,Color.clear,scale);
    float fade=Mathf.Clamp01(t*3);
    shaft.color=Color.Lerp(energy,Color.clear,fade);
    core.color=Color.Lerp(White,Color.clear,fade);
    if(shock){
     shock.rectTransform.localScale=Vector3.one*(.56f+scale);
     shock.color=Color.Lerp(energy,Color.clear,t*t);
    }
    label.color=Color.Lerp(White,Color.clear,t*t*t);
    yield return null;
   }
   if(board&&recoil)board.anchoredPosition=resting;
   Destroy(layer.gameObject);
  }
 }
}
