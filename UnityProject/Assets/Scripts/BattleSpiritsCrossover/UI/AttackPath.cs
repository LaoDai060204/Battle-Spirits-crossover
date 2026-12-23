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
  Vector2 drawnTarget;
  void Update(){
   // Target previews have no animated chevrons. Rebuild only as the cursor moves.
   if(tracking){
    if((drawnTarget-destination).sqrMagnitude>.01f){drawnTarget=destination;SetVerticesDirty();}
    return;
   }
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
   float reachToTarget=Vector2.Distance(a,b);
   float inset=Mathf.Min(30,reachToTarget*.24f);
   // Stop the leading chevron at the shield, before the defender's portrait.
   float radius=Mathf.Min(62,reachToTarget*.38f);
   a+=dir*inset;b-=dir*(guarded?radius+Mathf.Min(12,reachToTarget*.1f):inset);
   float length=(b-a).magnitude;
   // Adjacent gradient strips avoid stacking multiple translucent full-width quads.
   float width=Mathf.Min(1,length/64);
   void Strip(float start,float end,float inner,float outer){
    int k=vh.currentVertCount;
    var x=normal*(start*width);var y=normal*(end*width);
    var tint=hue;
    tint.a=inner*.54f;vh.AddVert(a+x,tint,Vector2.zero);
    tint.a=outer*.54f;vh.AddVert(a+y,tint,Vector2.zero);
    tint.a=outer;vh.AddVert(b+y,tint,Vector2.zero);
    tint.a=inner;vh.AddVert(b+x,tint,Vector2.zero);
    vh.AddTriangle(k,k+1,k+2);vh.AddTriangle(k,k+2,k+3);
   }
   Strip(-43,-23,0,.22f);Strip(-23,0,.64f,.83f);
   Strip(0,23,.83f,.64f);Strip(23,43,.22f,0);
   var c=Color.Lerp(hue,Color.white,.32f);
   for(float s=Mathf.Repeat(frame*3.5f,24);s<length-9;s+=24){
    var p=a+dir*s;
    c.a=Mathf.Clamp01(s/20)*(.46f+.43f*s/length);
    Bar(vh,p,p+(-dir*11+normal*20)*width,9*width,c);
    Bar(vh,p,p+(-dir*11-normal*20)*width,9*width,c);
   }
   c=Color.Lerp(hue,Color.white,.58f+.15f*Mathf.Sin(frame*.19f));
   Bar(vh,b+dir*(12*width),b+(-dir*13+normal*24)*width,8*width,c);
   Bar(vh,b+dir*(12*width),b+(-dir*13-normal*24)*width,8*width,c);
   for(int sign=-1;sign<=1;sign+=2){
    var edge=normal*(sign*23*width);
    Bar(vh,a+edge,b+edge,1.4f*width,Color.Lerp(hue,Color.white,.34f));
    for(int i=0;i<3;i++){
     float u=Mathf.Repeat(frame*.028f+i*.33f+sign*.11f,1);
     var tip=a+dir*(length*u)+normal*(sign*(27+i*4)*width);
     c.a=.69f*Mathf.Sin(u*Mathf.PI);
     Bar(vh,tip-dir*Mathf.Min(36,length*u),tip,1.5f*width,c);
    }
   }
   if(!guarded)return;
   Vector2 Arc(float t)=>ScreenPoint(destination)+(normal*Mathf.Sin(t)-dir*Mathf.Cos(t))*radius;
   for(int i=-12;i<12;i++){
    float angle=i*.09f;
    var left=Arc(angle);var right=Arc(angle+.09f);
    float power=1-Mathf.Abs(angle+.045f)*.75f;
    Bar(vh,left,right,(12+14*power)*width,new Color(.23f,.59f,1,.52f*power));
    Bar(vh,left,right,(2+4*power)*width,new Color(.78f,.97f,1,power));
   }
  }
 }
 public sealed partial class Arena {
  void FrameCutIn(RawImage strip,Color accent){
   var lines=Lines(strip.transform);
   lines.rectTransform.anchoredPosition=new Vector2(800,-207);
   lines.Frame(ClashLayer.Mode.Panel,Vector2.zero,Vector2.zero,0,accent,effects.light);
  }
  IEnumerator Impact(Vector2 at,bool strike,bool blocked,Color hue,int defense){
   var owner=duel;
   var layer=Node(fx,"Impact",U("Impact/Node_Impact",x:at.x,y:at.y));
   combatOverlays.Add(layer);
   var rays=Lines(layer);
   rays.rectTransform.anchoredPosition=Vector2.zero;
   Color color=blocked?new Color(.32f,.76f,1):hue;
   var ring=Img(layer,Gate(),U("Impact/Img_Gate"),color);
   var orbit=Img(layer,Gate(),U("Impact/Img_Gate__2"),Gold);
   var burst=Img(layer,glow,U("Impact/Img_glow"),White);
   var energy=color;
   // The strike enters from the top. Align the beam's lower pivot to the hit
   // and extend it slightly past the screen to cover the angled trajectory.
   float span=at.y+16;
   var shaft=Box(layer,U("Impact/Box",y:-span,h:span),energy);
   shaft.rectTransform.pivot=new Vector2(.5f,0);
   shaft.rectTransform.anchoredPosition=Vector2.zero;
   shaft.rectTransform.localRotation=Quaternion.Euler(0,0,strike?-3:0);
   // White-hot core and two crossing rings follow the impact through its entire lifetime.
   var core=Tile(shaft.transform,0,0,5,Mathf.RoundToInt(span),White);
   core.rectTransform.anchorMin=core.rectTransform.anchorMax=new Vector2(.5f,.5f);
   var shock=effects.light?null:Tile(layer,0,0,389,389,energy,glow);
   if(shock)shock.transform.SetAsFirstSibling();
   var label=Txt(layer,blocked?"GUARD   "+defense+" BP":strike?"LIFE  -1":"",U("Impact/Txt_GUARD",y:at.y<140?54:-110),White);
   float time=Get("pace",1)==2?.16f:strike?.35f:.20f;
   var board=root;
   Vector2 resting=board.anchoredPosition;
   bool recoil=strike&&!effects.light&&Get("backgroundQuality",1)!=0;
   try{
   for(float progress=0;progress<1&&page=="Battle"&&duel==owner&&!skipScene&&layer&&layer.gameObject.activeSelf&&rays&&ring&&orbit&&burst&&shaft&&core&&label;progress+=Time.unscaledDeltaTime/time){
    // Brief local hold, with no global time-scale change.
    float t=strike&&!effects.light?Mathf.Clamp01((progress-.12f)/.88f):progress;
    rays.Frame(ClashLayer.Mode.Flash,Vector2.zero,new Vector2(800,450),t,energy,effects.light);
    if(board&&board==root&&recoil){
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
    ring.color=Color.Lerp(Color.Lerp(color,White,.34f),Color.clear,t*t);
    orbit.color=Color.Lerp(Gold,Color.clear,t*t);
    var flare=Color.Lerp(White,energy,scale);flare.a=1-scale;burst.color=flare;
    float fade=Mathf.Clamp01(t*(effects.light?3:1.85f));
    shaft.rectTransform.localScale=new Vector3(1-.75f*fade,1,1);
    shaft.color=Color.Lerp(energy,Color.clear,fade);
    core.color=Color.Lerp(White,Color.clear,fade);
    if(shock){
     shock.rectTransform.localScale=Vector3.one*(.56f+scale);
     shock.color=Color.Lerp(energy,Color.clear,t*t);
    }
    label.color=Color.Lerp(White,Color.clear,t*t*t);
    yield return null;
   }
   }finally{
    if(board&&recoil)board.anchoredPosition=resting;
    combatOverlays.Remove(layer);
    if(layer){layer.gameObject.SetActive(false);Destroy(layer.gameObject);}
   }
  }
 }
}
