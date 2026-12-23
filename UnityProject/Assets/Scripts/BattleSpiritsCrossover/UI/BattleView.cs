using UnityEngine;
using System.Collections;
using System.Linq;
namespace BattleSpiritsCrossover {
public sealed partial class Arena {
 Duel duel;
 Piece focus;
 float next;
 bool won;
 bool practiceRound;
 partial void MatchSplash(ref bool handled);
 partial void MatchFanfare(int cardId,float screenX,bool special,bool strike);
 void Launch(bool campaign,bool ladder=false,bool practice=false,int leg=0){
  CancelPayment();choosing=busy=false;
  relayLeg=leg;
  practiceRound=practice;
  ClearEffects();arrivals.Clear();candidate=0;hideTray=flipped=showTerms=false;
  quiz=null;seen.Clear();peakDamage=bestPower=0;mvp=-1;bonus="";
  league=ladder;
  story=campaign;
  BeginMatch();
  duel.clubPlus=!campaign&&!ladder&&!practice&&Get("clubPlus")==1;
  ApplyDailyMatch();
  offset=0;next=Time.unscaledTime+.4f;skipScene=false;Open("Battle");
  bool handled=false;
  if(!smoke)MatchSplash(ref handled);
  if(handled)return;
  if(!smoke&&Get("pace",1)!=2&&!effects.light)StartCoroutine(GateOpen());
  else SpeakPack(enemy,"start",false);
 }
 int offset;
 void Choose(Piece u){
  if(duel.AwaitingBot||duel.ResolvingCombat){Inspect(u.id);return;}
  if(focus==u){ReadPrint(u.id);return;}
  focus=u;flipped=showTerms=false;Refresh();
 }
 void ClearPick(){focus=null;flipped=showTerms=false;Refresh();}
 void Pause(){
  var p=Panel();
  PauseGlass(p);
  PauseShortcuts(p);
  Txt(p,"MATCH LOG",U("Pause/Txt_MATCH_LOG"),Gold);
  Txt(p,string.Join("\n",duel.history.Skip(Mathf.Max(0,duel.history.Count-10))),U("Pause/Txt_n"));
  Btn(PresentationLabel,U("Pause/Btn_standees"),()=>{
   CyclePresentation();Close();Refresh();
  },false,p);
  Btn("EFFECTS",U("Pause/Btn_EFFECTS"),()=>{PreviewEffects();returnToPause=modal;},false,p);
  Btn("RESUME",U("Pause/Btn_RESUME"),Close,true,p);
  Btn("GUIDE",U("Pause/Btn_GUIDE"),()=>{Close();Guide();returnToPause=modal;},false,p);
  Btn("CONCEDE",U("Pause/Btn_CONCEDE"),()=>{duel.me.life=0;Finish();},false,p);
 }
 void ClearCombatOverlays(){
  HideBattleHover();
  foreach(var item in combatOverlays)if(item){item.gameObject.SetActive(false);Destroy(item.gameObject);}
  combatOverlays.Clear();
 }
 void CastFX(Piece u){
  focus=null;
  skipScene=false;
  // ObserveBoard handles all new field entries, including free and nested summons.
  PaceNext(Get("fast")==1?.19f:Rare(u.card)||u.id==keys[Rival]?.56f:.41f);
  if(u.card.kind=="Magic"){
   Refresh();StartCoroutine(ShowMove(u,false,null));return;
  }

  Refresh();
 }
 IEnumerator ShowMove(Piece u,bool strike,Piece block){
  var owner=duel;
  int moveTurn=owner.turn;
  int generation=coreSequence;
  int attackBP=strike?duel.Power:0;
  bool Current()=>owner==duel&&page=="Battle"&&viewing==null&&owner.turn==moveTurn&&generation==coreSequence;
  skipScene=false;
  int pace=Get("pace",1);

  int defense=strike&&block!=null?duel.Defense:0;
  if(strike)audioOut.PlayOneShot(boom,.32f);
  bool mine=strike?duel.active==duel.me:duel.me.field.Contains(u)||duel.me.trash.Contains(u);
  bool key=!strike&&u.id==(mine?Key():keys[Rival]);
  bool special=!strike&&(key||Rare(u.card));
  bool first=!strike&&seen.Add(u.id+(mine?0:db.cards.Length));
  bool full=pace==0||pace==1&&(first||special||strike&&Rare(u.card));
  if(special||!strike&&duel.flash)expressionUntil[mine?0:1]=Time.unscaledTime+1.1f;
  if(special)SpeakPack(mine?avatar:enemy,"summon",mine);
  var pane=Node(fx,"Cut-in",U("CutIn/Node_Cutin"));
  combatOverlays.Add(pane);
  var passive=EnsureUI<CanvasGroup>(pane);
  passive.blocksRaycasts=passive.interactable=false;
  var strip=Img(pane,plate,U("CutIn/Img_plate"),mine?Teal:Red);
  Img(strip.transform,plate,U("CutIn/Img_plate__2"),Ink);
  Art(strip.transform,u.id,U("CutIn/Art"));
  Txt(strip.transform,(strike?"ATTACK   /   "+duel.Power+" BP": "CAST   /   "+u.card.kind)+"\n"+u.card.title,U("CutIn/Txt_ATTACK"),Gold);
  Txt(strip.transform,strike?(block==null?"DIRECT HIT":"BLOCK   /   "+block.card.title):Ability(u.card),U("CutIn/Txt_DIRECT_HIT"));
  int who=mine?avatar:enemy;
  if(strike&&block!=null){
   Art(strip.transform,block.id,U("CutIn/Art__2"));
   Img(strip.transform,plate,U("CutIn/Img_plate__3"),new Color(.06f,.25f,.48f));
   Txt(strip.transform,"GUARD   /   "+duel.Defense+" BP",U("CutIn/Txt_GUARD"));
  }else if(who==4)Img(strip.transform,toya,U("CutIn/Img_toya"));
  else Portrait(strip.transform,who,U("CutIn/Portrait"));
  Color accent=tones[u.card.side];
  if(motifs.TryGetValue(u.card.code,out var signature)){
   accent=signature.hue;
   strip.color=accent;
   Txt(strip.transform,signature.name.ToUpperInvariant(),U("CutIn/Txt"),accent);
  }
  if(full)FrameCutIn(strip,accent);
  var trail=Img(pane,glow,U("CutIn/Img_glow"),accent);
  Vector2 src=strike&&locations.TryGetValue(u,out var pos0)?pos0:new Vector2(mine?1280:425,mine?780:40);
  Vector2 dst=strike?TargetPoint(block,mine):locations.TryGetValue(u,out var pos1)?pos1:new Vector2(800,414);
  if(!strike)PlayCue(ClubCue.Place,.56f,screenX:dst.x);
  MatchFanfare(u.id,dst.x,special,strike);
  Vector2 dir=dst-src;bool sent=false;
  var line=Box(pane,U("CutIn/Box"),mine?Teal:Red);
  line.rectTransform.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(-dir.y,dir.x)*Mathf.Rad2Deg);
  float duration=!full?.18f:.44f;
  float travel=duration*.32f;
  if(!full)strip.gameObject.SetActive(false);
  if(full&&strike&&Raised(u.id)){
   travel=.29f;
  }
  for(float t=0;t<1&&!skipScene;t+=Time.unscaledDeltaTime/duration){
   if(!Current())break;
   if(!pane||!pane.gameObject.activeSelf||!strip||!line||!trail)break;
   float intro=t*duration/(duration-travel)*.68f;
   float off=intro<.18f?-1+Mathf.SmoothStep(0,1,intro/.18f):Mathf.SmoothStep(0,1,(intro-.54f)/.23f);
   strip.rectTransform.anchoredPosition=new Vector2(800+off*1750,-413);
   float k=Mathf.Clamp01(1-(1-t)*duration/travel);
   if(!sent&&k>0&&full){
    sent=true;
    Emit(DuelCue.Trail,src,accent,dst);
    if(strike){
     Signature(u.id,src,!mine,.69f);
     StartCoroutine(Charge(u.id,src,dst,travel,block!=null));
     if(block!=null)StartCoroutine(Deflect(block.id,dst,duration*.77f));
    }
   }
   Vector2 pos=Vector2.Lerp(src,dst,k*k);
   trail.rectTransform.anchoredPosition=new Vector2(pos.x,-pos.y);
   line.rectTransform.sizeDelta=new Vector2(Vector2.Distance(src,pos),7);
   line.rectTransform.anchoredPosition=new Vector2((src.x+pos.x)/2,-(src.y+pos.y)/2);
   yield return null;
  }
  combatOverlays.Remove(pane);
  if(pane){pane.gameObject.SetActive(false);Destroy(pane.gameObject);}
  if(!Current()||skipScene)yield break;
  var cue=strike?(block!=null?DuelCue.Guard:DuelCue.Hit)
    :DuelCue.Flash;
  if(!skipScene){
   Emit(cue,dst,accent);
   Signature(u.id,dst,!mine,strike?.85f:1f);
  }
  if(strike&&block!=null&&!skipScene&&full&&!effects.light)yield return new WaitForSecondsRealtime(.06f);
  if(!Current())yield break;
  if(!skipScene)yield return Impact(dst,strike,block!=null,accent,defense,attackBP,Rare(u.card)||u.id==(mine?Key():keys[Rival]));
 }
 // The animation captures combat stats synchronously, then runs independently.
 // The command owns scoring and commits once, including after a nested choice.
 void ResolveCombat(Duel d){
  var attacker=d.pending;var defender=d.blocker;var opponent=d.other;
  bool valid=d.active.field.Contains(attacker)&&(defender==null||opponent.field.Contains(defender));
  bool mine=d.active==d.me;
  int before=opponent.life,power=valid?d.Power:0;
  if(valid)StartCoroutine(ShowMove(attacker,true,defender));
  ResolveInput(d.Resolve,()=>{
   if(valid&&mine){
    int hit=before-opponent.life;peakDamage=Mathf.Max(peakDamage,hit);
    int score=power+hit*100000;if(score>bestPower){bestPower=score;mvp=attacker.id;}
   }
   PaceNext(Get("fast")==1?.19f:.59f);
   focus=null;Refresh();
  });
 }
 // Schedule once when a command hands priority over. Never restart the clock
 // during an Update, reader repaint or a pending nested choice.
 void PaceNext(float fallback){
  var d=duel;
  if(d!=null&&!d.over&&!d.PendingChoice&&d.AwaitingBot){
   var style=practiceRound||league||Get("expert",1)==1?Profile(enemy):null;
   fallback=ClubBot.DecisionDelay(d,style,Get("fast")==1,keys[Rival],relayLeg==2);
  }
  next=Time.unscaledTime+fallback;
 }
 void BotTick(){
  var d=duel;
  if(d.PendingChoice||choosing)return;
  if(quiz!=null&&d.turn!=3){if(!LiveReader)QuizDone();return;}
  if(d.over){if(!LiveReader&&Time.unscaledTime>=next)Finish();return;}
  if(Time.unscaledTime<next)return;
  if(d.ResolvingCombat){ResolveCombat(d);return;}
  if(d.AwaitingPlayer){
   if(d.flash&&!hasResponse){d.Pass();PaceNext(0);ClearPick();}
   else if(d.window==2&&!hasResponse){d.Defend(null);PaceNext(0);ClearPick();}
   return;
  }
  if(d.AwaitingBot)TakeBotAction(d);
 }
 void TakeBotAction(Duel d){
  var before=d.bot.hand.ToArray();
  int count=d.bot.field.Count,hand=d.bot.hand.Count,window=d.window;
  bool expert=practiceRound||league||Get("expert",1)==1;
  var style=expert?Profile(enemy):null;
  ResolveInput(()=>{if(expert)ClubBot.Act(d,style);else d.Step();},()=>{
  var played=before.FirstOrDefault(v=>d.bot.field.Contains(v)||d.bot.trash.Contains(v));
  if(played!=null){CastFX(played);return;}
  bool quick=count==d.bot.field.Count&&hand==d.bot.hand.Count&&window==d.window;
  PaceNext(Get("fast")==1?.16f:quick?.28f:.52f);focus=null;Refresh();
  });
 }
 void Finish(){
  if(page!="Battle")return;
  if(quiz!=null){QuizDone();return;}
  won=duel.deckOut?duel.active==duel.bot:duel.me.life>0;
  AnalyzeFinish();
  SaveMatch();
  if(relayLeg==1&&won){
   Open("Ranked");var intermission=Panel();
   MediaLabel(intermission,"TAG FINAL    /    1 OF 2 WON",800,254,900,62,Gold);
   MediaLabel(intermission,Title(side)+"    >    "+Title(relayPartner),800,360,1050,60,Teal);
   ActionKey(intermission,"FACE MIYABI",800,535,430,()=>{
    Close();side=relayPartner;enemy=5;Launch(false,true,false,2);
   },true);
   return;
  }
  Set(won?"wins":"losses",1+Get(won?"wins":"losses"));
  if(league&&won){
   Set("stage",(enemy+1)%6);
   if(enemy==5){Set("cups",Get("cups")+1);Set("bc",bc+600);}
  }
  if(won){
   Set("xp",Get("xp")+18);Set("bc",bc+200);Set("gold",gold+3000);
   if(story){
    if(chapter>=Get("chapter")){
     bonus=db.cards[keys[chapter]].title+"   "+Grant(keys[chapter],"Story");
     if(chapter<2){Set("prism"+chapter,1);bonus+=chapter==0?"   + PLAYMAT":"   + SLEEVE";}
    }
    Set("chapter",Mathf.Max(Get("chapter"),chapter+1));
   }
   if(league){
    Set("bonusPacks",Get("bonusPacks")+1);bonus="+1 PACK   /   OPEN IN SHOP";
    if(enemy==5){Set("prism1",1);bonus+="   /   PRISM SLEEVE UNLOCKED";}
   }
  }else{Set("gold",gold+50);
  }Open("Result");SpeakPack(league||practiceRound?enemy:avatar,((league||practiceRound)?!won:won)?"win":"loss",!league&&!practiceRound);
 }
 void Result(){
  Hero(avatar);
  Color finish=won?Gold:Red;
  Tile(root,1214,212,747,224,finish,glow);
  Tile(root,1214,212,658,108,finish,plate);
  Tile(root,1214,212,635,98,Footer,plate);
  Tile(root,1214,212,603,91,won?new Color(.34f,.20f,.015f,.8f):Ink,plate);
  Tile(root,1214,162,568,2,White);
  Tile(root,1214,262,568,2,finish);
  for(int dir=-1;dir<=1;dir+=2){
   int x=1214+dir*271;
   Tile(root,x,212,16,91,finish).rectTransform.localRotation=Quaternion.Euler(0,0,-29);
   Tile(root,x-dir*15,212,3,91,White).rectTransform.localRotation=Quaternion.Euler(0,0,-29);
   Tile(root,x,212,140,122,finish,glow);
  }
  Tile(root,1214,369,680,174,White,plate);
  Tile(root,1214,369,664,168,Teal,plate);
  Tile(root,1214,369,655,164,Ink,plate);
  Tile(root,1214,519,673,124,Teal,plate);
  Tile(root,1214,519,661,120,Footer,plate);
  Label(root,"MATCH REWARDS",1214,484,500,42,White,25,true);
  var title=Txt(root,won?"VICTORY":"DEFEAT",U("Result/Txt_VICTORY"),finish);
  title.fontStyle=FontStyle.BoldAndItalic;
  var depth=EnsureUI<UnityEngine.UI.Shadow>(title);
  depth.effectColor=new Color(0,0,0,.88f);depth.effectDistance=new Vector2(2,-3);
  Txt(root,"LOCAL PROGRESS   /   "+Get("xp")+" XP",U("Result/Txt_LOCAL_PROGRESS"));
  Box(root,U("Result/Box"),Ink);Box(root,U("Result/Box__2",w:6.25f*(Get("xp")%100)),Teal);
  RewardTally(Txt(root,won?(league&&enemy==5?"CHAMPION   +18 XP   +800 BC   +3000 GOLD":"+18 XP     +200 BC     +3000 GOLD"):"REGROUP    /    +50 GOLD",U("Result/Txt_CHAMPION_18_XP_800_BC"),Gold));
  if(story)MediaLabel(root,names[chapter]+"    /    "+(won?new[]{"Keep that card. You earned your place at the club.","The final table is yours. Make every core count.","Take the cup. Next time, I want a rematch."}[chapter]:"Play me again. Watch what I keep in reserve."),1112,834,900,52,White);
  Recap();
 }
}
}
