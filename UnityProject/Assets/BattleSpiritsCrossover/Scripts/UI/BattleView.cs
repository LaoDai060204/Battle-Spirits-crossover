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
  ClearEffects();arrivals.Clear();candidate=0;hideTray=flipped=showTerms=false;
  league=ladder;
  story=campaign;
  duel=new Duel(db,Read(side),db.Recipe(Rival),System.Environment.TickCount);
  duel.clubPlus=!campaign&&!ladder&&Get("clubPlus")==1;
  offset=0;next=Time.unscaledTime+.4f;Open("Battle");
 }
 int offset;
 void Choose(Piece u){
  if(focus==u){ReadPrint(u.id);return;}
  focus=u;flipped=showTerms=false;Refresh();
 }
 void ClearPick(){focus=null;flipped=showTerms=false;Refresh();}
 void Pause(){
  var p=Panel();
  Txt(p,"MATCH LOG",200,39,1200,77,44,Gold);
  Txt(p,string.Join("\n",duel.history.Skip(Mathf.Max(0,duel.history.Count-10))),150,139,1300,446,24);
  Btn(Get("standees",1)==1?"SPIRITS   /   2.5D":"SPIRITS   /   FLAT",507,752,584,66,()=>{
   Set("standees",1-Get("standees",1));Close();Refresh();
  },false,p);
  Btn("EFFECTS",166,752,310,66,PreviewEffects,false,p);
  Btn("RESUME",170,650,385,73,Close,true,p);
  Btn("GUIDE",596,650,385,73,()=>{Close();Guide();},false,p);
  Btn("CONCEDE",1020,650,385,73,()=>{duel.me.life=0;Finish();},false,p);
 }
 void CastFX(Piece u){
  focus=null;
  deferredSummon=u;
  Refresh();
  deferredSummon=null;
  StartCoroutine(ShowMove(u,false,null));
 }
 IEnumerator ShowMove(Piece u,bool strike,Piece block){
  busy=true;audioOut.PlayOneShot(!strike&&placement?placement:boom,.75f);
  bool mine=strike?duel.active==duel.me:duel.me.field.Contains(u)||duel.me.trash.Contains(u);
  var pane=Node(fx,"Cut-in",0,0,1600,900);
  var strip=Img(pane,plate,0,246,1600,334,mine?Teal:Red);
  Img(strip.transform,plate,8,6,1584,322,Ink);
  Art(strip.transform,u.id,121,10,436,313);
  Txt(strip.transform,(strike?"ATTACK   /   "+duel.Power+" BP":(u.card.kind=="Magic"?"CAST":"SUMMON")+"   /   "+u.card.kind)+"\n"+u.card.title,574,18,615,128,41,Gold);
  Txt(strip.transform,strike?(block==null?"DIRECT HIT":"BLOCK   /   "+block.card.title):Ability(u.card),594,195,565,110,26);
  int who=mine?avatar:enemy;
  if(strike&&block!=null){
   Art(strip.transform,block.id,1168,9,290,251);
   Img(strip.transform,plate,1140,259,315,57,new Color(.06f,.25f,.48f));
   Txt(strip.transform,"GUARD   /   "+duel.Defense+" BP",1151,262,290,50,24);
  }else if(who==4)Img(strip.transform,toya,1154,0,211,311);
  else Portrait(strip.transform,who,1190,44,206,225);
  Color accent=tones[u.card.side];
  if(motifs.TryGetValue(u.card.code,out var signature)){
   accent=signature.hue;
   strip.color=accent;
   Txt(strip.transform,signature.name.ToUpperInvariant(),584,152,590,39,24,accent,FontStyle.BoldAndItalic);
  }
  var trail=Img(pane,glow,0,0,128,128,accent);
  Vector2 src=strike&&locations.TryGetValue(u,out var pos0)?pos0:new Vector2(mine?1280:425,mine?780:40);
  Vector2 dst=strike?TargetPoint(block,mine):locations.TryGetValue(u,out var pos1)?pos1:new Vector2(800,414);
  Vector2 dir=dst-src;bool sent=false;
  var line=Box(pane,0,0,5,8,mine?Teal:Red);
  line.rectTransform.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(-dir.y,dir.x)*Mathf.Rad2Deg);
  float duration=Get("fast")==1 ? 0.48f:1.06f;
  for(float t=0;t<1;t+=Time.unscaledDeltaTime/duration){
   float off=t<.18f?-1+Mathf.SmoothStep(0,1,t/.18f):Mathf.SmoothStep(0,1,(t-.54f)/.23f);
   strip.rectTransform.anchoredPosition=new Vector2(800+off*1750,-413);
   float k=Mathf.Clamp01((t-.68f)/.32f);
   if(!sent&&k>0){
    sent=true;
    Emit(DuelCue.Trail,src,accent,dst);
    if(strike)Signature(u.id,src,!mine,.69f);
   }
   Vector2 pos=Vector2.Lerp(src,dst,k*k);
   trail.rectTransform.anchoredPosition=new Vector2(pos.x,-pos.y);
   line.rectTransform.sizeDelta=new Vector2(Vector2.Distance(src,pos),7);
   line.rectTransform.anchoredPosition=new Vector2((src.x+pos.x)/2,-(src.y+pos.y)/2);
   yield return null;
  }
  Destroy(pane.gameObject);
  var cue=strike?(block!=null?DuelCue.Guard:DuelCue.Hit)
    :(u.card.kind=="Magic"?DuelCue.Flash:DuelCue.Summon);
  Emit(cue,dst,accent);
  Signature(u.id,dst,!mine,strike?.85f:1f);
  yield return Impact(dst,strike,block!=null,strike?(mine?Teal:Red):new Color(1,.25f,.95f));
  if(strike)duel.Resolve();
  next=Time.unscaledTime+(Get("fast")==1 ? 0.19f:.59f);
  focus=null;busy=false;
  if(duel.over){
   if(strike){Refresh();busy=true;yield return new WaitForSecondsRealtime(.38f);busy=false;}
   Finish();
  }else Refresh();
 }
 void BotTick(){
  var d=duel;
  if(d.over){Finish();return;}
  if(focus!=null||Time.unscaledTime<next)return;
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
  var played=before.FirstOrDefault(v=>d.bot.field.Contains(v)||d.bot.trash.Contains(v));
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
