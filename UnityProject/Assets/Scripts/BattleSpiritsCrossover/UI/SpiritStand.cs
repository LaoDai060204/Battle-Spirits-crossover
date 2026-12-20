using UnityEngine;
using UnityEngine.UI;

namespace BattleSpiritsCrossover {
 // The relief and its shadows leave input to the card pedestal.
 public sealed class SpiritStand:MonoBehaviour {
  public RectTransform figure,shadow;
  public Pulse button;
  public bool selected,spent;
  public float phase;
  public float rise;
  public SpiritRelief relief;
  int lastLight=-1;
  Vector2 home;
  float emphasis;
  void Start(){home=figure.anchoredPosition;}
  void LateUpdate(){
   float time=Time.unscaledTime;
   float t=Mathf.Clamp01((time-rise)*2.6f);
   float lift=1-Mathf.Pow(1-t,3);
   emphasis=Mathf.MoveTowards(emphasis,button.hover||selected?1:0,Time.unscaledDeltaTime*6);
   float bob=(spent?1:3)*Mathf.Sin(2.2f*time+phase);
   figure.anchoredPosition=home+new Vector2(Mathf.Sin(time+phase)*1.65f,bob+emphasis*6-32*(1-lift));
   figure.localScale=Vector3.one*(.65f+.35f*lift+.06f*emphasis);
   int frame=(int)(time*20);
   if(relief&&lastLight!=frame){
    float wave=Mathf.Sin(time*.88f+phase);
    relief.Pose(wave*(6+emphasis*5),3*Mathf.Cos(time*.79f+phase),.35f,Mathf.Repeat(time*.34f+phase,1));
    lastLight=frame;
   }
   shadow.localScale=Vector3.one*(1-.025f*bob-.08f*emphasis);
  }
 }
 public sealed partial class Arena {
  readonly System.Collections.Generic.Dictionary<int,Texture2D> models=new System.Collections.Generic.Dictionary<int,Texture2D>();
  readonly System.Collections.Generic.Dictionary<Piece,float> arrivals=new System.Collections.Generic.Dictionary<Piece,float>();
  Texture2D Model(int id){
   var c=db.cards[id];
   if(!c.model)return null;
   if(!models.TryGetValue(id,out var value)){
    value=Picture(c.code,"Platforms/StandaloneWindows64/MonsterCutin","Picture/Closeup");
    models[id]=value=value?value:Resources.Load<Texture2D>("BSC/Models/"+c.code);
   }
   return value;
  }
  Texture2D gate;
  Texture2D Gate(){
   if(gate!=null)return gate;
   gate=Paint(768,768,(u,v)=>{
    float x=u*2-1,y=v*2-1,r=Mathf.Sqrt(x*x+y*y);
    float angle=Mathf.Atan2(y,x);
    float arc=Mathf.SmoothStep(0,1,.45f+1.5f*Mathf.Cos(6*angle));
    float ticks=Mathf.Abs(Mathf.Sin(angle*32))<.16f&&r>.79f&&r<.86f ? .8f : 0;
    float a=Mathf.Clamp01(1-Mathf.Abs(r-.89f)*85)+arc*Mathf.Clamp01(1-Mathf.Abs(r-.945f)*62)
     +Mathf.Clamp01(1-Mathf.Abs(r-.73f)*70)+ticks+.34f*Mathf.Max(0,1-r);
    return new Color(1,1,1,Mathf.Clamp01(a));
   });
   return gate;
  }
  void FieldUnit(Piece u,float x,float y,float w,float span,int bp,bool selected){
   float width=Mathf.Min(194,span-4);
   float h=u.tired&&u.exhaustion==1?w:1.46f*w;
   float breadth=u.tired&&u.exhaustion==1?w*1.46f:w;
   var side=u==duel.pending?Gold:u==duel.blocker?new Color(.44f,.78f,1):Teal;
   if(selected){
    Img(root,glow,U("FieldSpirit/Img_glow",x:x-breadth*1.25f,y:y-h,w:2.5f*breadth,h:2*h),side);
    foreach(int dx in new[]{-1,1})foreach(int dy in new[]{-1,1}){
     float px=x+dx*(breadth*.5f+6),py=y+dy*(h*.5f+6);
     Box(root,U("FieldSpirit/Box",x:px-(dx>0?14:0),y:py-1.5f),side);
     Box(root,U("FieldSpirit/Box__2",x:px-1.5f,y:py-(dy>0?14:0)),side);
    }
   }
   // Keep the rig standing while the print below it rotates to indicate REST.
   var art=Raised(u.id)?ProjectionArt(u.id):null;
   Color tint=selected?Gold:tones[u.card.side];
   RectTransform target;
   bool shield=duel.bot.field.Contains(u)&&duel.flash&&duel.Protected(duel.bot,u);
   if(art==null){
    var flat=Face(root,u.id,U("FieldSpirit/Face",x:x-w/2,y:y-w*.73f,w:w),false,()=>Choose(u));
    target=flat;flat.localRotation=Quaternion.Euler(0,0,90*u.exhaustion);
   }else{
    var pad=Node(root,"Spirit "+u.card.code,U("FieldSpirit/Node_Spirit",x:x-width/2,y:y-100,w:width));
    target=pad;pad.localScale=new Vector3(1,.68f,1);
    var hit=Box(pad,U("FieldSpirit/Box__3",w:width),Color.clear);
    float center=width*.5f;
    float deckWidth=Mathf.Min(width*.61f,100);
    var face=CardImage(u.id);
    float floorHeight=deckWidth*face.height/face.width;
    var plinth=Node(pad,"Tilted print",U("FieldSpirit/Node_Tilted_print",x:center-deckWidth/2,y:-floorHeight/2,w:deckWidth,h:floorHeight));
    plinth.localRotation=Quaternion.Euler(68,0,0);
    var print=Node(plinth,"Orientation",U("FieldSpirit/Node_Orientation",w:deckWidth,h:floorHeight));
    print.localRotation=Quaternion.Euler(0,0,90*u.exhaustion);
    Box(print,U("FieldSpirit/Box__4",w:deckWidth+4,h:floorHeight+5),Ink);
    Box(print,U("FieldSpirit/Box__5",w:deckWidth+4,h:floorHeight+4),tint);
    var baseTile=PlaceUI(Instantiate(cardTemplate,print,false),(int)(deckWidth/2),(int)(floorHeight/2),(int)deckWidth,(int)floorHeight);
    DressTile(baseTile,u.id);
    Img(pad,glow,U("FieldSpirit/Img_glow__2",w:width),new Color(tint.r,tint.g,tint.b,.72f));
    var circle=Img(pad,Gate(),U("FieldSpirit/Img_Gate",w:width),tint);
    var shadow=Img(pad,glow,U("FieldSpirit/Img_glow__3",x:center-width*.43f,w:width*.86f),new Color(0,0,0,.93f));
    float scale=Mathf.Min((width-6)/art.width,152f/art.height);
    float aw=art.width*scale,ah=art.height*scale;
    var rig=Node(pad,"Stand",U("FieldSpirit/Node_Stand",x:center-aw/2,y:-ah,w:aw,h:ah));
    var outline=Img(rig,art,U("FieldSpirit/Img_art",w:aw+4,h:ah),new Color(0,.015f,.04f,.7f));
    var aura=Img(rig,art,U("FieldSpirit/Img_art__2",w:aw+2,h:ah+2),new Color(tint.r,tint.g,tint.b,.68f));
    var sculpture=Img(rig,art,U("FieldSpirit/Img_art__3",w:aw,h:ah),u.tired?new Color(.66f,.72f,.86f):White);
    var button=Bind(pad,circle,()=>Choose(u),true);
    hit.raycastTarget=true;
    if(!arrivals.TryGetValue(u,out var bornAt))arrivals[u]=bornAt=Time.unscaledTime;
    var stand=pad.gameObject.GetComponent<SpiritStand>();
    stand.relief=Surface(sculpture,u.id,false,false,true);
    outline.raycastTarget=aura.raycastTarget=sculpture.raycastTarget=false;
    if(stand.relief.figure){
     outline.enabled=aura.enabled=false;
     // The pedestal is foreshortened. Compensate so the camera image stays square.
     float height=Mathf.Min(width/pad.localScale.y,174f);
     float size=height*pad.localScale.y;
     rig.sizeDelta=new Vector2(size,height);
     rig.anchoredPosition+=new Vector2(0,(height-ah)*.5f);
     sculpture.rectTransform.sizeDelta=rig.sizeDelta;
     sculpture.rectTransform.anchoredPosition=new Vector2(size*.5f,-height*.5f);
    }
    // Copy the pedestal coordinate space so all figures render above all prints.
    var host=new GameObject("Figure "+u.id,typeof(RectTransform),typeof(CanvasGroup));
    var anchor=(RectTransform)host.transform;
    anchor.SetParent(root,false);
    anchor.anchorMin=pad.anchorMin;anchor.anchorMax=pad.anchorMax;anchor.pivot=pad.pivot;
    anchor.sizeDelta=pad.sizeDelta;anchor.anchoredPosition=pad.anchoredPosition;
    anchor.localScale=pad.localScale;anchor.localRotation=pad.localRotation;
    var pass=host.GetComponent<CanvasGroup>();
    pass.blocksRaycasts=false;pass.interactable=false;pass.alpha=shield?.46f:1;
    rig.SetParent(anchor,false);raisedLayer.Add(anchor);
    if(u==deferredSummon){landingRig=rig;rig.gameObject.SetActive(false);}
    stand.figure=rig;stand.shadow=shadow.rectTransform;stand.rise=bornAt;
    stand.button=button;stand.phase=x*.013f;stand.selected=selected;stand.spent=u.tired;
   }
   if(!shield&&viewing==null)target.GetComponent<Pulse>().right=()=>{
    if(!busy&&!modal&&!transitioning)Inspect(u.id);
   };
   var pulse=target.GetComponent<Pulse>();
   if(pulse&&u.card.bp>0&&u.ToNext>0){
    var tip=MediaLabel(root,"+"+u.ToNext+" CORE   >   Lv"+(u.Level+1)+"   "+Mathf.Max(0,u.NextBP+u.boost)+" BP",(int)x,(int)y-102,327,38,Gold);
    tip.gameObject.SetActive(false);
    pulse.onHover+=()=>{if(tip){tip.gameObject.SetActive(true);tip.transform.SetAsLastSibling();}};
    pulse.leave+=()=>{if(tip)tip.gameObject.SetActive(false);};
   }
   if(shield){
    var group=target.GetComponent<CanvasGroup>()??target.gameObject.AddComponent<CanvasGroup>();group.alpha=.46f;group.blocksRaycasts=false;
   }
   hudPass.Add(()=>{
   float wide=art!=null?Mathf.Min(110,span-3):breadth;
   float bottom=y+(art!=null?65:h*.5f);
   Box(root,U("FieldSpirit/Box__6",x:x-wide/2,y:bottom-42,w:wide),new Color(.02f,.03f,.04f,.87f));
   Txt(root,"Lv"+u.Level+"   "+(u==duel.me.soulHost||u==duel.bot.soulHost?"S":"C")+u.cores,U("FieldSpirit/Txt_Lv",x:x-wide*.5f,y:bottom-42,w:wide),tint);
   Txt(root,u.card.bp>0?bp.ToString():"NEXUS",U("FieldSpirit/Txt_NEXUS",x:x-wide*.5f,y:bottom-25,w:wide),bp>u.BaseBP?Color.green:bp<u.BaseBP?Red:White);
   if(u.boost!=0){
    Img(root,plate,U("FieldSpirit/Img_plate",x:x-wide/2,y:y-14,w:wide),Ink);
    Txt(root,u.boost.ToString("+0;-0;0"),U("FieldSpirit/Txt_000",x:x-wide/2,y:y-14,w:wide),u.boost>0?Teal:Red);
   }
   if(u==duel.me.soulHost||u==duel.bot.soulHost){
    var soul=Tile(root,(int)(x-wide*.41f),(int)bottom-33,11,11,Gold);
    soul.rectTransform.localRotation=Quaternion.Euler(0,0,45);
   }
   if(shield||symbols||u.tired||u==duel.blocker){
    string label=shield?"PROTECTED":u==duel.blocker?"BLOCK":u.tired?"REST":"COST "+u.card.cost;
    Img(root,plate,U("FieldSpirit/Img_plate__2",x:x-wide/2,y:y-h*.5f,w:wide),Ink);
    Txt(root,label,U("FieldSpirit/Txt_label",x:x-wide/2,y:y-h*.5f,w:wide),Gold);
   }
   });
  }
 }
}
