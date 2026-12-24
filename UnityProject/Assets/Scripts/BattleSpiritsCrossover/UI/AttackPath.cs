using UnityEngine;
using UnityEngine.UI;
using System.Collections;
namespace BattleSpiritsCrossover {
 [RequireComponent(typeof(CanvasRenderer))]
 public sealed class AttackPath:MaskableGraphic {
  public Vector2 source,destination;
  public Color hue;
  public bool guarded,tracking;
  internal bool speedFrame,ribbon;
  internal static Color BeamColor(bool player)=>player?new Color(.02f,.96f,.72f):new Color(1,.075f,.21f);
  // Horizontal vertex gradient without a generated texture or per-frame material.
  void Ribbon(VertexHelper mesh){
   for(int i=-2;i<=2;i++){
    Color c=hue;c.a=i==0?.97f:Mathf.Abs(i)==1?.83f:.08f;
    int n=mesh.currentVertCount;
    mesh.AddVert(new Vector2(i*420,-18),c,Vector2.zero);
    mesh.AddVert(new Vector2(i*420,18),c,Vector2.zero);
    if(i== -2)continue;
    mesh.AddTriangle(n-2,n-1,n+1);mesh.AddTriangle(n-2,n+1,n);
   }
  }
  float released,flight;
  Vector2 portrait;
  bool still;
  // Only a new declaration or guard redirects the ray. Reader rebuilds keep it extended.
  internal void Fire(bool launch,bool reduced,float timing,Vector2 portraitCenter){
   still=reduced;released=Time.unscaledTime;
   portrait=portraitCenter;
   flight=launch&&!reduced?.21f*timing:0;
   SetVerticesDirty();
  }
  int frame=-1;
  Vector2 drawnTarget;
  void Update(){
   if(ribbon||still)return;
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
  // One untextured mesh. Tapered peripheral strokes leave the two BP rows clear.
  void SpeedLines(VertexHelper v){
   for(int side=-1;side<=1;side+=2){
    for(int i=0;i<22;i++){
     float t=Mathf.Repeat(i*.618034f+frame*.035f,1);
     float y=side*(178-i*15);
     var a=new Vector2(side*(745-95*t),y);
     var b=new Vector2(side*(410-85*t+45*Mathf.Sin(i*9)),y*.68f+side*42);
     float w=i%6==0?9:2;
     var tint=i%5==0?Color.white:hue;
     tint.a=.23f*Mathf.Sin(t*Mathf.PI);
     int n=v.currentVertCount;
     v.AddVert(a+Vector2.up*w,tint,Vector2.zero);
     v.AddVert(a-Vector2.up*w,tint,Vector2.zero);
     tint.a=0;
     v.AddVert(b,tint,Vector2.zero);
     v.AddTriangle(n,n+1,n+2);
    }
    var corner=new Vector2(-680,181)*side;
    var edge=corner+new Vector2(420,-68)*side;
    Bar(v,corner,edge,18,hue);
    Bar(v,corner-Vector2.up*13*side,edge-Vector2.up*13*side,2,Color.white);
   }
  }
  // Each section runs from the left shadow to the right shadow. A dark keyline
  // outside the luminous edge holds the silhouette over pale card illustrations.
  void Section(VertexHelper mesh,Vector2 center,Vector2 axis,float opacity,bool join){
   int first=mesh.currentVertCount;
   const int count=11;
   for(int i=0;i<count;i++){
    int lane=Mathf.Abs(i-5);
    Color tint=hue;
    float offset,alpha;
    switch(lane){
     case 5:offset=35;alpha=0;break;
     case 4:offset=30;alpha=.62f;tint=new Color(.025f,.04f,.08f);break;
     case 3:offset=27;alpha=.92f;tint=Color.Lerp(hue,Color.white,.56f);break;
     case 2:offset=24;alpha=.76f;break;
     case 1:offset=5;alpha=.82f;break;
     default:offset=0;alpha=.96f;tint=Color.Lerp(hue,Color.white,.56f);break;
    }
    tint.a=opacity*alpha;
    mesh.AddVert(center+axis*(i<5?-offset:offset),tint,Vector2.zero);
    if(!join||i==0)continue;
    int k=first+i;
    mesh.AddTriangle(k-count-1,k-count,k);
    mesh.AddTriangle(k-count-1,k,k-1);
   }
  }
  // Joined wings share the point, so even the outline ends exactly at the target.
  static void Chevron(VertexHelper mesh,Vector2 tip,Vector2 back,Vector2 wing,Vector2 depth,Color tint){
   int k=mesh.currentVertCount;
   for(int i=-1;i<=1;i++){
    var point=i==0?tip:tip+back+wing*i;
    mesh.AddVert(point,tint,Vector2.zero);
    mesh.AddVert(point+depth,tint,Vector2.zero);
    if(i<0)continue;
    k+=2;
    mesh.AddTriangle(k-2,k,k+1);mesh.AddTriangle(k-2,k+1,k-1);
   }
  }
  protected override void OnPopulateMesh(VertexHelper vh){
   vh.Clear();
   if(ribbon){Ribbon(vh);return;}
   if(speedFrame){SpeedLines(vh);return;}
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
   float travel=flight>0?Mathf.Clamp01((Time.unscaledTime-released)/flight):1;
   if(guarded&&travel<1){
    // Pivot the live beam off the portrait without changing the actual target.
    b=Vector2.Lerp(ScreenPoint(portrait),b,Mathf.SmoothStep(0,1,travel));
    dir=(b-a).normalized;
    normal=new Vector2(-dir.y,dir.x);
   }else if(travel<1){
    float t=Mathf.Clamp01((travel-.25f)/.75f);
    if(t<=0)return;
    b=Vector2.Lerp(a,b,t*(2-t));
   }
   float reachToTarget=Vector2.Distance(a,b);
   float radius=Mathf.Min(62,reachToTarget*.38f);
   float width=Mathf.Min(1,reachToTarget/104);
   float length=reachToTarget-12*width;
   float fadeIn=Mathf.Min(72,length*.35f);
   float fadeOut=32*width;
   var axis=normal*width;
   Section(vh,a,axis*.32f,0,false);
   Section(vh,a+dir*(fadeIn*.55f),axis*.54f,.50f,true);
   Section(vh,a+dir*fadeIn,axis*.68f,1,true);
   Section(vh,a+dir*(length-fadeOut),axis,1,true);
   Section(vh,a+dir*length,axis,.08f,true);

   // Fade each moving mark before it meets the stationary arrowhead.
   var c=Color.Lerp(hue,Color.white,.88f);
   var back=-dir*width;
   // Fixed spacing keeps the marks moving forward as a redirect shortens the ray.
   const float pitch=42;
   float phase=still?pitch*.5f:Mathf.Repeat(frame*3.5f,pitch);
   for(float s=phase;s<length-fadeOut;s+=pitch){
    if(s<24*width)continue;
    float wing=Mathf.Lerp(13,23,s/length);
    float visibility=Mathf.Clamp01((s-24*width)/(fadeIn*.62f))*Mathf.Clamp01((length-fadeOut-s)/(20*width));
    var tip=a+dir*s;
    Chevron(vh,tip,back*(wing*.68f),axis*wing,back*12,new Color(.015f,.03f,.07f,.62f*visibility));
    c.a=.97f*visibility;
    Chevron(vh,tip+back*2,back*((wing-2)*.68f),axis*(wing-2),back*8,c);
   }
   Chevron(vh,b,back*24,axis*31,back*16,new Color(.015f,.03f,.07f,.83f));
   c=Color.Lerp(hue,Color.white,.72f+.08f*Mathf.Sin(frame*.19f));
   Chevron(vh,b+back*4,back*21,axis*27,back*8,c);
   if(!guarded||travel<1)return;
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
   if(!effects.light){
    var edge=Node(strip.transform,"Speed frame",U("Battle/Node_Attack_path"));
    edge.anchoredPosition=new Vector2(800,-207);
    edge.sizeDelta=new Vector2(1600,414);
    if(edge.TryGetComponent<AttackPath>(out var mesh)){
     mesh.raycastTarget=false;mesh.speedFrame=true;mesh.hue=accent;
     // Immediately above the dark inset, below the art, text and portrait.
     edge.SetSiblingIndex(1);
    }
   }
   var lines=Lines(strip.transform);
   lines.rectTransform.anchoredPosition=new Vector2(800,-207);
   lines.Frame(ClashLayer.Mode.Panel,Vector2.zero,Vector2.zero,0,accent,effects.light);
  }
  IEnumerator Impact(Vector2 at,bool strike,bool blocked,Color hue,int defense,int attackBP=0,bool premium=false){
   if(skipScene||page!="Battle")yield break;
   float margin=Mathf.Clamp01(Mathf.Abs(attackBP-(blocked?defense:0))/10000f);
   float force=strike?.88f+.32f*margin+(premium?.09f:0):.84f;
   var owner=duel;
   var layer=Node(fx,"Impact",U("Impact/Node_Impact",x:at.x,y:at.y));
   combatOverlays.Add(layer);
   var pass=EnsureUI<CanvasGroup>(layer);
   pass.interactable=pass.blocksRaycasts=false;
   var rays=Lines(layer);
   rays.rectTransform.anchoredPosition=Vector2.zero;
   Color color=blocked?new Color(.32f,.76f,1):hue;
   var ring=Img(layer,Gate(),U("Impact/Img_Gate"),color);
   var orbit=Img(layer,Gate(),U("Impact/Img_Gate__2"),Gold);
   var burst=Img(layer,glow,U("Impact/Img_glow"),White);
   var energy=Color.Lerp(color,blocked?Sky:new Color(.94f,.32f,1),strike?.36f:0);
   // The strike enters from the top. Align the beam's lower pivot to the hit
   // and extend it slightly past the screen to cover the angled trajectory.
   float span=(at.y+16)/.94f;
   var shaft=Box(layer,U("Impact/Box",y:-span,h:span),energy);
   shaft.rectTransform.pivot=new Vector2(.5f,0);
   shaft.rectTransform.anchoredPosition=Vector2.zero;
   shaft.rectTransform.localRotation=Quaternion.Euler(0,0,strike?(at.x<800?18:-18):0);
   // White-hot core and two crossing rings follow the impact through its entire lifetime.
   var core=Tile(shaft.transform,0,0,5,Mathf.RoundToInt(span),White);
   core.rectTransform.anchorMin=core.rectTransform.anchorMax=new Vector2(.5f,.5f);
   if(strike&&!effects.light){
    // Fuse two specular streaks and a soft bloom into the moving beam.
    for(int side=-1;side<=1;side+=2){
     var streak=Tile(shaft.transform,side*16,0,2,Mathf.RoundToInt(span*.73f),White);
     streak.rectTransform.anchorMin=streak.rectTransform.anchorMax=new Vector2(.5f,.5f);
     streak.rectTransform.localRotation=Quaternion.Euler(0,0,side*1.75f);
    }
    var halo=Tile(shaft.transform,0,0,105,Mathf.RoundToInt(span*1.5f),energy,glow);
    halo.rectTransform.anchorMin=halo.rectTransform.anchorMax=new Vector2(.5f,.5f);
    halo.rectTransform.SetAsFirstSibling();
   }
   var shock=effects.light?null:Tile(layer,0,0,389,389,energy,glow);
   if(shock)shock.transform.SetAsFirstSibling();
   var label=Txt(layer,blocked?"GUARD   "+defense+" BP":strike?"LIFE  -1":"",U("Impact/Txt_GUARD",y:at.y<140?54:-110),White);
   float time=Get("pace",1)==2?.16f:strike?.35f:.20f;
   if(blocked)effects.Mark(DuelEffectLayer.Stamp.Clash,at,4,color,84*force,(effects.light||time<.2f?.62f:1f)*AIScale,premium);
   time*=AIScale;
   try{
   for(float progress=0;progress<1&&page=="Battle"&&duel==owner&&!skipScene&&layer&&pass&&layer.gameObject.activeSelf&&rays&&ring&&orbit&&burst&&shaft&&core&&label;progress+=Time.unscaledDeltaTime/time){
    // Brief local hold, with no global time-scale change.
    float t=strike&&!effects.light?Mathf.Clamp01((progress-.12f)/.88f):progress;
    rays.Frame(ClashLayer.Mode.Flash,Vector2.zero,new Vector2(800,450),t,energy,effects.light);
    float scale=1-(1-t)*(1-t);
    ring.rectTransform.localScale=Vector3.one*((.26f+scale)*force);
    ring.rectTransform.localRotation=Quaternion.Euler(0,0,110*scale);
    float separation=18*Mathf.Sin(scale*Mathf.PI);
    ring.rectTransform.anchoredPosition=Vector2.left*separation;
    orbit.rectTransform.anchoredPosition=Vector2.right*separation;
    orbit.rectTransform.localScale=Vector3.one*(.65f+.52f*scale);
    orbit.rectTransform.localRotation=Quaternion.Euler(40,0,-190*scale);
    burst.rectTransform.localScale=Vector3.one*(1.7f-t);
    ring.color=Color.Lerp(Color.Lerp(color,White,.34f),Color.clear,t*t);
    orbit.color=Color.Lerp(premium?Gold:Color.Lerp(color,Gold,.27f),Color.clear,t*t);
    var flare=Color.Lerp(White,energy,scale);flare.a=1-scale;burst.color=flare;
    float fade=Mathf.Clamp01(t*(effects.light?3:1.85f));
    pass.alpha=Mathf.Lerp(.32f,1,Mathf.SmoothStep(0,1,progress/.12f))*(1-Mathf.SmoothStep(0,1,(t-.45f)/.55f));
    shaft.rectTransform.localScale=new Vector3(force*(1-.75f*fade),1,1);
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

    combatOverlays.Remove(layer);
    if(layer){layer.gameObject.SetActive(false);Destroy(layer.gameObject);}
   }
  }
 }
}
