using UnityEngine;
using UnityEngine.UI;

namespace BattleSpiritsCrossover {
 // An upright, transparent illustration above a tilted print. Never intercepts the card's input.
 public sealed class SpiritStand:MonoBehaviour {
  public RectTransform figure,shadow;
  public Pulse button;
  public bool selected,spent;
  public float phase;
  public float rise;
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
   shadow.localScale=Vector3.one*(1-.025f*bob-.08f*emphasis);
  }
 }
 public sealed partial class Arena {
  readonly System.Collections.Generic.Dictionary<int,Texture2D> models=new System.Collections.Generic.Dictionary<int,Texture2D>();
  readonly System.Collections.Generic.Dictionary<Piece,float> arrivals=new System.Collections.Generic.Dictionary<Piece,float>();
  Texture2D Model(int id){
   var c=db.cards[id];
   if(!c.model)return null;
   if(!models.TryGetValue(id,out var value))models[id]=value=Resources.Load<Texture2D>("BSC/Models/"+c.code);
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
    Img(root,glow,x-breadth*1.25f,y-h,2.5f*breadth,2*h,side);
    foreach(int dx in new[]{-1,1})foreach(int dy in new[]{-1,1}){
     float px=x+dx*(breadth*.5f+6),py=y+dy*(h*.5f+6);
     Box(root,px-(dx>0?14:0),py-1.5f,14,3,side);
     Box(root,px-1.5f,py-(dy>0?14:0),3,14,side);
    }
   }
   var art=Get("standees",1)==1&&!u.tired&&u.card.bp>0?Model(u.id):null;
   Color tint=selected?Gold:tones[u.card.side];
   if(art==null){
    var flat=Face(root,u.id,x-w/2,y-w*.73f,w,false,()=>Choose(u));
    flat.localRotation=Quaternion.Euler(0,0,90*u.exhaustion);
   }else{
    var pad=Node(root,"Spirit "+u.card.code,x-width/2,y-100,width,201);
    pad.localScale=new Vector3(1,.68f,1);
    var hit=Box(pad,0,0,width,200,Color.clear);
    float center=width*.5f;
    float deckWidth=Mathf.Min(width*.61f,100);
    var face=CardImage(u.id);
    float floorHeight=deckWidth*face.height/face.width;
    var plinth=Node(pad,"Tilted print",center-deckWidth/2,164-floorHeight/2,deckWidth,floorHeight);
    plinth.localRotation=Quaternion.Euler(68,0,0);
    var print=Node(plinth,"Orientation",0,0,deckWidth,floorHeight);
    print.localRotation=Quaternion.Euler(0,0,90*u.exhaustion);
    Box(print,-2,1,deckWidth+4,floorHeight+5,Ink);
    Box(print,-2,-2,deckWidth+4,floorHeight+4,tint);
    Img(print,face,0,0,deckWidth,floorHeight);
    Img(pad,glow,0,36,width,161,new Color(tint.r,tint.g,tint.b,.72f));
    var circle=Img(pad,Gate(),0,137,width,48,tint);
    var shadow=Img(pad,glow,center-width*.43f,145,width*.86f,34,new Color(0,0,0,.93f));
    float scale=Mathf.Min((width-6)/art.width,152f/art.height);
    float aw=art.width*scale,ah=art.height*scale;
    var rig=Node(pad,"Stand",center-aw/2,157-ah,aw,ah);
    Img(rig,art,-2,2,aw+4,ah,new Color(0,.015f,.04f,.7f));
    Img(rig,art,-1,-2,aw+2,ah+2,new Color(tint.r,tint.g,tint.b,.68f));
    Img(rig,art,0,0,aw,ah,u.tired?new Color(.66f,.72f,.86f):White);
    var button=Bind(pad,circle,()=>Choose(u),true);
    hit.raycastTarget=true;
    if(!arrivals.TryGetValue(u,out var bornAt))arrivals[u]=bornAt=Time.unscaledTime;
    var stand=pad.gameObject.AddComponent<SpiritStand>();
    stand.figure=rig;stand.shadow=shadow.rectTransform;stand.rise=bornAt;
    stand.button=button;stand.phase=x*.013f;stand.selected=selected;stand.spent=u.tired;
   }
   float wide=art!=null?Mathf.Min(110,span-3):breadth;
   float bottom=y+(art!=null?65:h*.5f);
   Box(root,x-wide/2,bottom-42,wide,42,new Color(.02f,.03f,.04f,.87f));
   Txt(root,"Lv"+u.Level+"   "+(u==duel.me.soulHost||u==duel.bot.soulHost?"S":"C")+u.cores,x-wide*.5f,bottom-42,wide,18,16,tint);
   Txt(root,u.card.bp>0?bp.ToString():"NEXUS",x-wide*.5f,bottom-25,wide,25,23,White);
   if(u.boost!=0){
    Img(root,plate,x-wide/2,y-14,wide,23,Ink);
    Txt(root,u.boost.ToString("+0;-0;0"),x-wide/2,y-14,wide,23,17,u.boost>0?Teal:Red);
   }
   if(symbols||u.tired||u==duel.blocker){
    string label=u==duel.blocker?"BLOCK":u.tired?"REST":"COST "+u.card.cost;
    Img(root,plate,x-wide/2,y-h*.5f,wide,20,Ink);
    Txt(root,label,x-wide/2,y-h*.5f,wide,20,15,Gold);
   }
  }
 }
}
