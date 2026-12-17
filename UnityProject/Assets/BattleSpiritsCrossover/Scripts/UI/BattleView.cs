using UnityEngine;
using System.Collections;
using System.Linq;
namespace BattleSpiritsCrossover {
public sealed partial class Arena {
 Duel duel;
 Piece focus;
 float next;
 bool won;
 void Launch(bool campaign,bool ladder=false){
  league=ladder;
  story=campaign;
  duel=new Duel(db,Read(side),db.Recipe(Rival),System.Environment.TickCount);
  offset=0;next=Time.unscaledTime+.4f;Open("Battle");
 }
 int offset;
 float Slot(int n,int i)=>797+(i-(n-1)*.5f)*Mathf.Min(209,1144f/Mathf.Max(1,n));
 void Board(){
  var d=duel;bool mine=d.active==d.me,control=d.Actor==d.me,blocking=d.window==2&&control;
  Box(root,0,0,1600,900,Mat(Get("mat")));
  SetMotion(Get("mat"),.56f);
  Img(root,glow,225,-162,1120,1110,new Color(.1f,.66f,.64f,.25f));
  var seal=Node(root,"Living arena",0,101,1600,540).gameObject.AddComponent<FieldSigil>();
  seal.raycastTarget=false;seal.style=Get("mat");
  seal.tint=Color.Lerp(tones[seal.style%4],Teal,.38f);
  seal.danger=d.me.life<=2?1:d.bot.life<=2?0:-1;
  Box(root,12,371,1576,2,Teal);
  string step=d.flash?"FLASH "+(d.window==1?"I":"II"):d.window==2?"BLOCK":d.attack?"ATTACK":"MAIN";
  Img(root,plate,-42,8,618,67,mine?Teal:Red);
  Txt(root,(mine?"PLAYER":"ENEMY")+"   /   "+d.turn+"     "+step+" STEP",7,12,520,57,28,Ink);
  for(int i=0;i<d.bot.hand.Count;i++)Sleeve(root,0,610+i*Mathf.Min(44f,247f/d.bot.hand.Count),-39,78,116);
  Txt(root,"×"+d.bot.hand.Count,895,16,64,45,20);
  for(int z=0;z<2;z++){
   bool top=z==0;var s=top?d.bot:d.me;var col=top?Red:Teal;
   int y=top?100:388;
   Portrait(root,top?enemy:avatar,32,y,100,106);
   Txt(root,names[top?enemy:avatar],18,y+110,134,40,24);
   Txt(root,"LIFE   "+s.life+"\nCORE   "+s.reserve+"\nSOUL   "+(s.soul?"READY":s.soulHost!=null?"FIELD":"SPENT"),6,y+148,166,102,20,col);
   Sleeve(root,top?0:Get("skin"),1402,y+5,99,145);
   Txt(root,"DECK   "+s.deck.Count+"\nTRASH   "+s.trash.Count+"\nSPENT   "+s.Spent,1361,y+154,183,92,20,col);
   for(int i=0;i<s.field.Count;i++){
    var u=s.field[i];float w=Mathf.Min(131,700f/s.field.Count),x=Slot(s.field.Count,i);
    if(focus==u||d.pending==u||d.blocker==u||blocking&&!top&&d.Ready(u))
     Img(root,glow,x-w*1.4f,y-75,w*2.8f,367,Gold);
    var t=Face(root,u.id,x-w/2,y+106-w*.73f,w,false,()=>Choose(u));
    t.localRotation=Quaternion.Euler(0,0,90*u.exhaustion);
    int bp=u==d.pending?d.Power:u==d.blocker?d.Defense:s.BP(u);
    float span=Mathf.Min(189,1130f/s.field.Count);
    Txt(root,(s.soulHost==u?"S ":"")+"Lv"+u.Level+" / "+u.cores+"c\n"+(bp>0?bp+" BP":"NEXUS"),x-span/2,y+201,span,53,19,col);
   }
  }
  Txt(root,d.log,961,6,620,70,19,Gold);
  int n=d.me.hand.Count;offset=n>8?CardRail.Index(offset,n):0;
  if(n>8){
   Btn("<",38,655,58,49,()=>{offset--;Refresh();});Btn(">",106,655,58,49,()=>{offset++;Refresh();});
  }
  Txt(root,"HAND  "+n,19,605,149,47,19);
  for(int i=offset;i<offset+Mathf.Min(n,8);i++){
   var u=d.me.hand[i%n];var x=205+(i-offset)*136;
   if(control&&(d.CanFlash(u)||d.CanPlay(u)))Box(root,x-3,826,109,6,Teal);
   var card=Face(root,u.id,x,focus==u?645:673,103,false,()=>Choose(u));
   var drag=card.gameObject.AddComponent<HandDrag>();
   drag.zone=root;drag.allowed=()=>!busy&&modal==null&&d.Actor==d.me;
   drag.drop=direction=>{
    if(direction!=0){if(n>8){offset+=direction;Refresh();}return;}
    if(d.flash?d.Flash(u):d.Play(u))CastFX(u);else Choose(u);
   };
   card.localRotation=Quaternion.Euler(0,0,2*(Mathf.Min(8,n)*.5f-(i-offset)));
  }
  Btn("MENU",17,733,160,54,Pause);
  if(focus!=null){
   var u=focus;
   Btn("ZOOM",1308,646,252,49,()=>Inspect(u.id));
   if(control&&d.CanFlash(u))Btn("FLASH / "+d.me.Fee(u),1297,712,276,60,()=>{if(d.Flash(u))CastFX(u);},true);
   else if(control&&d.CanPlay(u))Btn("PLAY / "+(d.me.Fee(u)+u.card.Minimum),1297,712,276,60,()=>{if(d.Play(u))CastFX(u);},true);
   else if(mine&&!d.attack&&d.me.field.Contains(u)){
    if(u.cores<u.card.level&&d.me.reserve>0)Btn("+ CORE",1287,715,136,56,()=>{d.Core(u,1);Refresh();});
    if(u.cores>0)Btn(u.cores==u.card.Minimum?"RECALL":"- CORE",1430,715,146,56,()=>{
     if(u.cores==u.card.Minimum){
      var m=Panel();Txt(m,"Deplete "+u.card.title+" and send it to Trash?",230,280,1140,130,34);
      Btn("CONFIRM",548,493,503,74,()=>{d.Core(u,-1);focus=null;Refresh();},true,m);
     }else{d.Core(u,-1);Refresh();}
    });
   }else if(control&&d.CanAttack(u))Btn("ATTACK",1297,718,276,64,()=>{if(d.Declare(u)){focus=null;Refresh();}},true);
  }
  if(control&&focus!=null&&d.me.hand.Contains(focus)&&!d.CanPlay(focus)&&!d.CanFlash(focus)){
   string reason=d.flash?"Not eligible for Flash":d.attack?"Main Step only":d.me.field.Count>=20&&focus.card.kind!="Magic"?"Field full":"Need "+(d.me.Fee(focus)+focus.card.Minimum)+" cores";
   Txt(root,reason,1289,702,285,59,21,Gold);
  }
  if(d.flash&&control){
   Txt(root,"Use highlighted Flash magic or pass. Two passes close this window.",90,835,981,52,23,Gold);
   Btn("PASS",1190,822,380,66,()=>{d.Pass();focus=null;Refresh();},true);
  }else if(blocking){
   Txt(root,"Select a ready blocker against "+d.Power+" BP"+(d.Forced?"   /   BLOCK REQUIRED":""),91,839,970,49,26,Gold);
   if(!d.Forced)Btn("TAKE HIT",1190,822,380,66,()=>{d.Defend(null);focus=null;Refresh();},true);
  }else if(mine&&d.window==0){
   Txt(root,d.attack?"Select a ready Spirit and press ATTACK.":"Drag a card onto your field or select PLAY. Select a unit to move cores.",25,837,1054,49,23);
   Btn(d.turn==1||d.attack?"END TURN":"ATTACK STEP",1146,822,425,66,()=>{
    if(d.turn==1||d.attack)d.End();else d.attack=true;
    focus=null;next=Time.unscaledTime+.54f;Refresh();
   },true);
  }else Txt(root,"Resolving   /   "+step,120,837,1300,48,24,Teal);
 }
 void Choose(Piece u){
  if(duel.window==2&&duel.other==duel.me&&duel.me.field.Contains(u)&&duel.Ready(u)){duel.Defend(u);focus=null;Refresh();return;}
  if(focus==u)Inspect(u.id);else{focus=u;Refresh();}
 }
 void Pause(){
  var p=Panel();
  Txt(p,"MATCH LOG",200,39,1200,77,44,Gold);
  Txt(p,string.Join("\n",duel.history.Skip(Mathf.Max(0,duel.history.Count-10))),150,139,1300,446,24);
  Btn("RESUME",170,650,385,73,Close,true,p);
  Btn("GUIDE",596,650,385,73,()=>{Close();Guide();},false,p);
  Btn("CONCEDE",1020,650,385,73,()=>{duel.me.life=0;Finish();},false,p);
 }
 void CastFX(Piece u){focus=null;Refresh();StartCoroutine(ShowMove(u,false,null));}
 IEnumerator ShowMove(Piece u,bool strike,Piece block){
  busy=true;audioOut.PlayOneShot(boom,.75f);
  bool mine=strike?duel.active==duel.me:duel.me.field.Contains(u)||duel.me.trash.Contains(u);
  var pane=Node(fx,"Cut-in",0,0,1600,900);
  var strip=Img(pane,plate,0,246,1600,334,mine?Teal:Red);
  Img(strip.transform,plate,8,6,1584,322,Ink);
  Art(strip.transform,u.id,121,10,436,313);
  Txt(strip.transform,(strike?"ATTACK   /   "+duel.Power+" BP":"SUMMON   /   "+u.card.kind)+"\n"+u.card.title,574,30,615,155,41,Gold);
  Txt(strip.transform,strike?(block==null?"DIRECT HIT":"BLOCK   /   "+block.card.title):u.card.Rule,594,185,565,110,26);
  int who=mine?avatar:enemy;
  if(who==4)Img(strip.transform,toya,1154,0,211,311);
  else Portrait(strip.transform,who,1190,44,206,225);
  var trail=Img(pane,glow,0,0,128,128,Gold);
  Vector2 src=new Vector2(800,mine?510:212),dst=new Vector2(87,mine?159:454);
  if(strike){
   var row=duel.active.field;src.x=Slot(row.Count,row.IndexOf(u));
   if(block!=null){row=duel.other.field;dst.x=Slot(row.Count,row.IndexOf(block));dst.y=mine?212:510;}
  }else{src=new Vector2(760,mine?800:25);dst=new Vector2(803,mine?516:215);}
  Vector2 dir=dst-src;
  var line=Box(pane,0,0,5,8,mine?Teal:Red);
  line.rectTransform.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(-dir.y,dir.x)*Mathf.Rad2Deg);
  float duration=Get("fast")==1 ? 0.48f:1.06f;
  for(float t=0;t<1;t+=Time.unscaledDeltaTime/duration){
   float off=t<.18f?-1+Mathf.SmoothStep(0,1,t/.18f):Mathf.SmoothStep(0,1,(t-.54f)/.23f);
   strip.rectTransform.anchoredPosition=new Vector2(800+off*1750,-413);
   float k=Mathf.Clamp01((t-.68f)/.32f);
   Vector2 pos=Vector2.Lerp(src,dst,k*k);
   trail.rectTransform.anchoredPosition=new Vector2(pos.x,-pos.y);
   line.rectTransform.sizeDelta=new Vector2(Vector2.Distance(src,pos),7);
   line.rectTransform.anchoredPosition=new Vector2((src.x+pos.x)/2,-(src.y+pos.y)/2);
   yield return null;
  }
  StartCoroutine(Sparks(dst,true));Destroy(pane.gameObject);
  if(strike)duel.Resolve();
  next=Time.unscaledTime+(Get("fast")==1 ? 0.19f:.59f);
  focus=null;busy=false;
  if(duel.over)Finish();else Refresh();
 }
 void BotTick(){
  var d=duel;
  if(d.over){Finish();return;}
  if(Time.unscaledTime<next)return;
  if(d.window==4){
   if(!d.active.field.Contains(d.pending)||d.blocker!=null&&!d.other.field.Contains(d.blocker)){
    d.Resolve();Refresh();return;
   }
   StartCoroutine(ShowMove(d.pending,true,d.blocker));return;
  }
  if(d.Actor==d.me){
   if(d.flash&&!d.me.hand.Any(d.CanFlash)){d.Pass();Refresh();}
   else if(d.window==2&&!d.me.field.Any(d.Ready)){d.Defend(null);Refresh();}
   return;
  }
  var before=d.bot.hand.ToArray();
  if(league||Get("expert",1)==1)ClubBot.Act(d);else d.Step();
  var played=before.FirstOrDefault(v=>!d.bot.hand.Contains(v));
  if(played!=null){CastFX(played);return;}
  next=Time.unscaledTime+(Get("fast")==1 ? 0.16f:.52f);focus=null;Refresh();
 }
 void Finish(){
  if(page!="Battle")return;
  won=duel.deckOut?duel.active==duel.bot:duel.me.life>0;
  Set(won?"wins":"losses",1+Get(won?"wins":"losses"));
  if(league&&won){
   Set("stage",(enemy+1)%6);
   if(enemy==5){Set("cups",Get("cups")+1);Set("bc",bc+600);}
  }
  if(won){
   Set("xp",Get("xp")+18);Set("bc",bc+200);Set("gold",gold+3000);
   if(story)Set("chapter",Mathf.Max(Get("chapter"),chapter+1));
  }Open("Result");
 }
 void Result(){
  Hero(avatar);Txt(root,won?"VICTORY":"DEFEAT",742,164,772,123,78,Gold,FontStyle.BoldAndItalic);
  Txt(root,"LOCAL PROGRESS   /   "+Get("xp")+" XP",738,324,772,74,34);
  Box(root,803,410,625,15,Ink);Box(root,803,410,6.25f*(Get("xp")%100),15,Teal);
  Txt(root,won?(league&&enemy==5?"CHAMPION   +18 XP   +800 BC   +3000 GOLD":"+18 XP     +200 BC     +3000 GOLD"):"Regroup and try again.",710,484,825,94,34,Gold);
  Btn(league?"STANDINGS":"REMATCH",741,661,374,82,()=>{if(league)Open("Ranked");else Launch(story);});Btn("NEXT",1125,661,380,82,()=>Open(story?"Story":"Main"),true);
 }
}
}
