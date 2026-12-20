using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace BattleSpiritsCrossover {
 public sealed partial class Arena {
  readonly Dictionary<Piece,Vector2> locations=new Dictionary<Piece,Vector2>();
  bool flipped,showTerms,symbols,hideTray;
  int candidate;
  static readonly Color Silver=new Color(.8f,.86f,.9f,.32f);
  readonly List<System.Action> hudPass=new List<System.Action>();
  readonly List<RectTransform> raisedLayer=new List<RectTransform>();
  void Board(){
   hudPass.Clear();raisedLayer.Clear();
   var d=duel;
   bool mine=d.active==d.me,control=d.Actor==d.me,blocking=control&&d.window==2;
   string step=d.flash?"FLASH "+(d.window==1?"I":"II"):d.window==2?"BLOCK":d.attack?"ATTACK":"MAIN";
   Box(root,U("Battle/Box"),new Color(.105f,.105f,.112f,.48f));
   Img(root,glow,U("Battle/Img_glow"),new Color(.62f,.61f,.58f,.32f));
   var seal=Node(root,"Playmat",U("Battle/Node_Playmat")).gameObject.GetComponent<FieldSigil>();
   seal.raycastTarget=false;seal.style=Look("mat");seal.tint=Silver;
   seal.danger=d.me.life<=2?1:d.bot.life<=2?0:-1;
   var edges=Node(root,"Duel perimeter",U("Battle/Lights")).GetComponent<StageLines>();
   edges.frozen=Get("backgroundQuality",1)==0;edges.enemyTurn=!mine;edges.attacking=d.attack;
   for(int k=0;k<3;k++){
    int y=129+285*k;
    Box(root,U("Battle/Box__2",y:y),Silver);
    foreach(int x in new[]{170,800,1400})Box(root,U("Battle/Box__3",x:x-4,y:y-4),Silver).rectTransform.localRotation=Quaternion.Euler(0,0,45);
   }
   for(int i=0;i<d.bot.hand.Count;i++)Sleeve(root,RivalSkin,U("Battle/Sleeve",x:i*Mathf.Min(70,280f/d.bot.hand.Count)));
   Txt(root,"× "+d.bot.hand.Count,U("Battle/Txt"));
   Img(root,plate,U("Battle/Img_plate"),mine?Teal:Red);
   Img(root,plate,U("Battle/Img_plate__2"),Ink);
   Txt(root,(mine?"PLAYER":"ENEMY")+" TURN   "+d.turn+"     /     "+step+" STEP",U("Battle/Txt_PLAYER"),White);
   Txt(root,(d.clubPlus?"CLUB+   /   ":"")+d.log,U("Battle/Txt_CLUB"),White);
   locations.Clear();
   for(int i=0;i<2;i++){
    var p=i==0?d.bot:d.me;
    SideHud(p,i==0);
    for(int lane=0;lane<2;lane++){
     bool rear=lane==1;
     var row=p.field.Where(v=>(v.card.bp==0)==rear).ToArray();
     float gap=Mathf.Min(208,1210f/Mathf.Max(1,row.Length));
     for(int j=0;j<row.Length;j++){
      Piece u=row[j];
      float x=800+(j-(row.Length-1)*.5f)*gap;
      float y=i==0?(rear?197:337):(rear?628:491);
      locations[u]=new Vector2(x,y);
      int bp=u==d.pending?d.Power:u==d.blocker?d.Defense:p.BP(u);
      bool marked=u==focus||u==d.pending||u==d.blocker||blocking&&p==d.me&&d.Ready(u);
      float w=Mathf.Min(rear?83:92,(gap-9)/1.46f);
      FieldUnit(u,x,y,w,Mathf.Min(188,gap-4),bp,marked);
     }
    }
   }
   if(d.pending!=null&&locations.TryGetValue(d.pending,out var from)){
    var target=TargetPoint(d.blocker,mine);
    var ray=Node(root,"Attack path",U("Battle/Node_Attack_path")).gameObject.GetComponent<AttackPath>();
    ray.raycastTarget=false;ray.source=from;ray.destination=target;ray.hue=mine?Teal:Red;ray.guarded=d.blocker!=null;
   }
   foreach(var model in raisedLayer)model.SetAsLastSibling();
   raisedLayer.Clear();
   foreach(var draw in hudPass)draw();hudPass.Clear();
   if(viewing!=null){HandFan();ReplayControls();return;}
   RecordBoard();ObserveBoard();
   bool prompt=control&&(blocking||d.flash);
   if(!prompt)hideTray=false;
   if(d.flash&&!hideTray){
    Tile(root,800,450,1600,900,new Color(0,0,.04f,.65f));
    MediaLabel(root,control?"YOUR FLASH":"OPPONENT FLASH",800,164,700,66,control?Teal:Red);
   }
   if(prompt&&!hideTray)Reactions(blocking);
   else HandFan();
   if(focus!=null)InPlayPrint(focus);
   else if(d.pending!=null)EffectPanel();
   Commands(control,blocking,prompt);
   if(quiz!=null){
    MediaLabel(root,LessonHint(),800,137,860,42,Gold);
    ActionKey(root,"RESET",1377,140,200,()=>StartQuiz(quiz));
   }
  }
  Vector2 TargetPoint(Piece block,bool mine){
   if(block!=null&&locations.TryGetValue(block,out var pt))return pt;
   return new Vector2(800,mine?74:779);
  }
  void SideHud(Player p,bool top){
   Color ink=top?Red:Teal;
   int ay=top?22:722;
   Img(root,plate,U("SideHud/Img_plate",y:ay),ink);
   Img(root,plate,U("SideHud/Img_plate__2",y:ay+4),Ink);
   heads[top?1:0]=Portrait(root,top?enemy:(viewing?.hero??avatar),U("SideHud/Portrait",y:ay+5));
   int banner=top?RivalMat:Mathf.Clamp(Look("banner"),0,11);
   Tile(root,800,ay+91,152,4,ThemeColor(banner));
   int y=top?158:733;
   Img(root,glow,U("SideHud/Img_glow",y:y-103),ink);
   for(int i=0;i<2;i++){
    int size=72-i*7;
    Box(root,U("SideHud/Box",x:-size*.5f,y:y-size*.5f,w:size,h:size),i==0?ink:Ink).rectTransform.localRotation=Quaternion.Euler(0,0,45);
   }
   Txt(root,p.life.ToString(),U("SideHud/Txt_plifeToString",y:y-27));
   int dir=top?1:-1;
   Img(root,plate,U("SideHud/Img_plate__3",y:y+dir*45-11),ink);
   Txt(root,"LIFE",U("SideHud/Txt_LIFE",y:y+dir*45-12),Ink);
   int ry=top?54:792;
   Img(root,plate,U("SideHud/Img_plate__4",y:ry),ink);
   Img(root,plate,U("SideHud/Img_plate__5",y:ry+3),Ink);
   Txt(root,"RESERVE   "+p.reserve,U("SideHud/Txt_RESERVE",y:ry),White);
   for(int j=0;j<p.life;j++){
    float bx=64+j%3*24,by=top?98+j/3*21:765-j/3*21;
    Box(root,U("SideHud/Box__2",x:bx,y:by),new Color(.17f,.61f,1)).rectTransform.localRotation=Quaternion.Euler(0,0,45);
    Img(root,glow,U("SideHud/Img_glow__2",x:bx-1,y:by-4),White);
   }
   SoulBadge(p,top);
   Txt(root,p.soul?"SOUL READY":p.soulHost!=null?"SOUL ON FIELD":"SOUL SPENT",U("SideHud/Txt_SOUL_READY",y:top?220:649),ink);
   int deckY=top?222:425;
   Img(root,Gate(),U("SideHud/Img_Gate",y:deckY-31),Silver);
   var pile=Node(root,"Deck",U("SideHud/Node_Deck",y:deckY));
   pile.localRotation=Quaternion.Euler(0,0,top?-38:38);
   Sleeve(pile,top?RivalSkin:Look("skin"),U("SideHud/Sleeve"));
   Txt(root,p.deck.Count.ToString(),U("SideHud/Txt_pdeckCountToString",y:deckY+29));
   int ty=top?53:600;
   Box(root,U("SideHud/Box__3",y:ty),new Color(0,0,0,.38f));
   if(p.trash.Count>0){
    int id=p.trash[p.trash.Count-1].id;
    Face(root,id,U("SideHud/Face",y:ty+24),false,()=>Choose(p.trash.Last())).localRotation=Quaternion.Euler(0,0,-18);
   }
   Txt(root,"TRASH "+p.trash.Count+(p.removed.Count>0?"  OUT "+p.removed.Count:""),U("SideHud/Txt_TRASH",y:ty),ink);
   Txt(root,"SPENT   "+p.Spent,U("SideHud/Txt_SPENT",y:ty+126),ink);
  }
  void HandFan(){
   var d=duel;int n=d.me.hand.Count,limit=Mathf.Min(n,8);
   offset=n>8?CardRail.Index(offset,n):0;
   if(n>8){
    Btn("<",U("HandFan/Btn"),()=>{offset--;Refresh();});
    Btn(">",U("HandFan/Btn__2"),()=>{offset++;Refresh();});
   }
   Txt(root,"HAND   "+n,U("HandFan/Txt_HAND"));
   float inc=Mathf.Min(110,446f/Mathf.Max(1,limit-1));
   RectTransform picked=null;
   for(int i=0;i<limit;i++){
    var u=d.me.hand[(offset+i)%n];float x=1450-(limit-1-i)*inc;
    float a=i-(limit-1)*.5f;
    float y=(u==focus?637:714)+a*a*2;
    if(viewing==null&&d.Actor==d.me&&(FlashPayable(u)||Payable(u)))Img(root,glow,U("HandFan/Img_glow",x:x-54,y:y-60),Teal);
    var card=Face(root,u.id,U("HandFan/Face",x:x,y:y),false,()=>Choose(u));
    if(viewing==null&&u.id==Key()){
     var edge=Layer(card,"FrameBorder");edge.color=Gold;
     card.GetComponent<Pulse>().idle=Gold;
     Tile(card,card.rect.width>0?(int)card.rect.width/2:50,3,(int)card.rect.width,5,Gold);
    }
    if(viewing==null&&!smoke){
     var pulse=card.GetComponent<Pulse>();
     var hint=MediaLabel(root,"COST "+u.card.cost+"  >  "+d.me.Quote(u,d.flash).fee,(int)x+58,605,227,42,Gold);
     hint.gameObject.SetActive(false);
     pulse.onHover+=()=>{if(!hint||busy)return;hint.gameObject.SetActive(true);hint.transform.SetAsLastSibling();};
     pulse.leave+=()=>{if(hint)hint.gameObject.SetActive(false);};
     pulse.liftHand=true;
     pulse.right=()=>{if(!modal&&!busy&&!transitioning)Inspect(u.id);};
     pulse.wheel=step=>{if(!busy&&!modal&&n>8){offset+=step;Refresh();}};
    }
    if(focus==u)picked=card;
    card.localRotation=Quaternion.Euler(0,0,-a*4);
    bool dealing=Time.unscaledTime-born<.035f&&!smoke;
    if(dealing)StartCoroutine(Deal(card,i*.12f));
    if(viewing!=null)continue;
    var drag=card.GetComponent<HandDrag>();drag.enabled=true;
    drag.zone=root;drag.allowed=()=>!busy&&!transitioning&&(!dealing||Time.unscaledTime-born>.58f)&&modal==null&&d.Actor==d.me;
    drag.drop=direction=>{
     if(direction!=0){if(n>8){offset+=direction;Refresh();}return;}
     AskEffect(u,d.flash);
    };
   }
   if(picked!=null)picked.SetAsLastSibling();
  }
 }
}
