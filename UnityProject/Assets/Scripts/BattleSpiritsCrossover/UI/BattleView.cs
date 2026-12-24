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
  if(!PrepareTagRound(ref leg))return;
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
  offset=0;PaceNext(.75f);skipScene=false;Open("Battle");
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
 void CastFX(Piece u,bool featured=false){
  focus=null;
  skipScene=false;
  // ObserveBoard handles all new field entries, including free and nested summons.
  PaceNext(featured?1.4f:1.1f);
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
  float duration=(strike?.87f:full?.55f:.32f)*AIScale;
  float travel=duration*.32f;
  if(!full)strip.gameObject.SetActive(false);
  if(full&&strike&&Raised(u.id)){
   travel=duration*.48f;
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
  if(valid)CombatStrike(attacker,defender);
  ResolveInput(d.Resolve,()=>{
   if(valid&&mine){
    int hit=before-opponent.life;peakDamage=Mathf.Max(peakDamage,hit);
    int score=power+hit*100000;if(score>bestPower){bestPower=score;mvp=attacker.id;}
   }
   PaceNext(1.16f);
   focus=null;Refresh();
  });
 }
 // Schedule once when a command hands priority over. Never restart the clock
 // during an Update, reader repaint or a pending nested choice.
 void PaceNext(float fallback){
  var d=duel;
  if(d!=null&&!d.over&&!d.PendingChoice&&d.AwaitingBot){
   var style=practiceRound||league||Get("expert",1)==1?Profile(enemy):null;
   // The next decision may overlap a readable post-action hold, never shorten it.
   fallback=Mathf.Max(fallback,ClubBot.DecisionDelay(d,style,false,keys[Rival],relayLeg==2));
  }
  // Empty Flash and block responses also get a separate frame and minimum beat.
  next=Time.unscaledTime+Mathf.Max(smoke?0f:.21f,Mathf.Max(.48f,fallback)*AIScale);
 }
 void BotTick(){
  var d=duel;
  if(d.PendingChoice||choosing)return;
  if(quiz!=null&&d.turn!=3){if(!LiveReader)QuizDone();return;}
  if(d.over){if(!LiveReader&&Time.unscaledTime>=next)Finish();return;}
  if(Time.unscaledTime<next||!smoke&&FieldBeatRemaining>0)return;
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
  int reserve=d.bot.reserve,otherCount=d.me.field.Count;
  var attacker=d.pending;
  bool expert=practiceRound||league||Get("expert",1)==1;
  var style=expert?Profile(enemy):null;
  ResolveInput(()=>{if(expert)ClubBot.Act(d,style);else d.Step();},()=>{
   var played=before.FirstOrDefault(v=>d.bot.field.Contains(v)||d.bot.trash.Contains(v));
   if(played!=null){
    bool flashCast=(window==1||window==3)&&played.card.kind=="Magic";
    CastFX(played,flashCast||played.id==keys[Rival]||Rare(played.card));return;
   }
   bool changed=count!=d.bot.field.Count||hand!=d.bot.hand.Count||reserve!=d.bot.reserve||otherCount!=d.me.field.Count;
   bool declared=attacker==null&&d.pending!=null;
   PaceNext(declared?.87f:changed?1.12f:window!=d.window?.75f:.48f);
   focus=null;Refresh();
  });
 }
 void Finish(){
  if(page!="Battle")return;
  if(quiz!=null){QuizDone();return;}
  won=duel.deckOut?duel.active==duel.bot:duel.me.life>0;
  if(relayLeg==0||!won||tagSeries==null||tagSeries.PlayerWins==1)AnalyzeFinish();
  else RecordBoard();
  SaveMatch();
  if(ResolveTagRound())return;
  if(won&&relayLeg>0)UnlockMilestone(3);
  Set(won?"wins":"losses",1+Get(won?"wins":"losses"));
  if(league&&won){
   Set("stage",relayLeg!=0?0:(enemy+1)%6);
   if(enemy==5||relayLeg!=0){Set("cups",Get("cups")+1);Set("bc",bc+600);}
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
    if(enemy==5||relayLeg!=0){Set("prism1",1);bonus+="   /   PRISM SLEEVE UNLOCKED";}
   }
  }else{Set("gold",gold+50);
  }Open("Result");SpeakPack(league||practiceRound?enemy:avatar,((league||practiceRound)?!won:won)?"win":"loss",!league&&!practiceRound);
 }
 void Result()=>ResultScreen();
}
}

namespace BattleSpiritsCrossover {
 using System.Collections.Generic;
 using UnityEngine.UI;
 public sealed partial class Arena {
  sealed class StackViews {
   public RectTransform pile,stack,last;
   public Text deckCount,trashCount;
   public int waiting,inbound;
  }
  readonly StackViews[] stacks={new StackViews(),new StackViews()};
  StackViews RegisterStack(Player p){
   var s=stacks[p==duel.me?0:1];
   s.stack=s.pile=s.last=null;
   return s;
  }
  readonly Dictionary<Piece,RectTransform> handViews=new Dictionary<Piece,RectTransform>(24);
  void RegisterHand(Piece u,RectTransform view)=>handViews[u]=view;
  static readonly string[] cardDigits=Counts(false),trashDigits=Counts(true);
  static string[] Counts(bool trash){
   var result=new string[121];
   for(int i=0;i<result.Length;i++)result[i]=(trash?"TRASH ":"")+i;
   return result;
  }
  void SyncStack(int sideIndex){
   if(duel==null)return;
   var p=sideIndex==0?duel.me:duel.bot;
   var s=stacks[sideIndex];
   int count=Mathf.Clamp(p.deck.Count+s.waiting,0,120);
   if(s.deckCount){
    s.deckCount.text=cardDigits[count];
    s.deckCount.color=count==0?Red:White;
   }
   if(s.stack)s.stack.anchoredPosition=new Vector2(1542,-(sideIndex==0?462:289)-Mathf.Clamp((count+6)/7,1,9));
   if(s.last)s.last.gameObject.SetActive(s.inbound==0);
   if(s.trashCount)s.trashCount.text=trashDigits[Mathf.Clamp(p.trash.Count-s.inbound,0,120)];
  }
  enum CardZone { Deck,Hand,Field,Trash }
  struct CardSeat {
   public Vector2 pos;
   public float angle,width;
   public CardZone zone;
   public bool inFan;
   public CardSeat(CardZone zone,float x,float y,float width,float angle){
    inFan=false;this.zone=zone;this.width=width;this.angle=angle;pos=new Vector2(x,y);
   }
  }
  sealed class CardFlight {
   public Piece piece;
   public CardSeat from,to;
   public RectTransform body,face;
   public RawImage back,shadow,rim,shade;
   public CanvasGroup target,figure;
   public float alpha,figureAlpha,age,hold,duration;
   public bool hit,lifted,wake,combat,brief,hidden,flip;
   public int side;
   public string step;
  }
  Duel cardDuel;
  int cardTurn,cardWindow,cardLog,fanSize,fanPage;
  bool openingQueued;
  readonly Dictionary<Piece,CardSeat> seats=new Dictionary<Piece,CardSeat>(120);
  readonly List<CardFlight> flights=new List<CardFlight>(16);
  CardFlight RentCard(){
   for(int i=0;i<flights.Count;i++)if(flights[i].piece==null)return flights[i];
   var f=new CardFlight();
   f.body=Tile(fx,0,0,100,146,Footer).rectTransform;
   f.body.name="Card flight";
   var pass=EnsureUI<CanvasGroup>(f.body);
   pass.interactable=pass.blocksRaycasts=false;
   f.shadow=Tile(fx,0,0,104,150,new Color(.01f,.02f,.05f,.44f));
   f.back=Tile(f.body,50,73,97,141,White,skins);
   f.shade=Tile(f.body,50,73,100,146,Color.clear);
   f.rim=Tile(f.body,50,73,108,154,Teal,tileHighlight);
   flights.Add(f);
   return f;
  }
  void ReleaseCard(CardFlight f){
   if(f.target){f.target.alpha=f.alpha;f.target.blocksRaycasts=f.hit;}
   if(f.figure)f.figure.alpha=f.figureAlpha;
   f.target=f.figure=null;
   f.piece=null;
   if(f.body)f.body.gameObject.SetActive(false);
   if(f.shadow)f.shadow.gameObject.SetActive(false);
  }
  void SettleCards(){
   for(int i=0;i<flights.Count;i++)if(flights[i].piece!=null)ReleaseCard(flights[i]);
   for(int i=0;i<2;i++){stacks[i].waiting=stacks[i].inbound=0;SyncStack(i);}
  }
  void ResetCardMotion(){
   SettleCards();cardDuel=null;seats.Clear();handViews.Clear();openingQueued=false;
  }
  void DealOpening(){
   if(!openingQueued)return;
   openingQueued=false;
   BeginCardStep("OPEN");
  }
  void BeginCardStep(string title){
   if(openingQueued)DealOpening();
   for(int i=0;i<flights.Count;i++){
    var f=flights[i];
    if(f.piece!=null&&f.step==title)f.step=null;
   }
  }
  RectTransform FieldPrint(Piece u){
   if(!fieldArt.TryGetValue(u,out var art)||!art)return null;
   return art.parent.parent.parent as RectTransform;
  }
  void ObserveCardMotion(){
   if(viewing!=null||duel==null||smoke||quiz!=null){ResetCardMotion();return;}
   bool fresh=cardDuel!=duel;
   bool turn=fresh||cardTurn!=duel.turn;
   if(fresh||openingQueued||turn||cardWindow!=duel.window||cardLog!=duel.history.Count)SettleCards();
   if(fresh||openingQueued){
    seats.Clear();
    openingQueued=duel.turn==1&&duel.me.field.Count==0&&duel.bot.field.Count==0;
   }
   bool reflow=!fresh&&!openingQueued&&fanSize!=duel.me.hand.Count&&fanPage==offset&&!ReducedMotion;
   fanSize=duel.me.hand.Count;fanPage=offset;
   cardDuel=duel;cardTurn=duel.turn;cardWindow=duel.window;cardLog=duel.history.Count;
   for(int i=0;i<2;i++){
    var p=i==0?duel.me:duel.bot;
    bool ordered=(turn||openingQueued)&&duel.active==p&&!duel.over;
    int drawn=0,refreshed=0;
    for(int j=0;j<p.hand.Count;j++){
     var u=p.hand[j];
     var seat=new CardSeat(CardZone.Hand,i==0?1425:610,i==0?772:40,96,0);
     if(handViews.TryGetValue(u,out var view)){
      seat.inFan=true;
      seat.pos=new Vector2(view.anchoredPosition.x,-view.anchoredPosition.y);
      seat.width=view.rect.width;seat.angle=view.localEulerAngles.z;
     }
     if(!seats.TryGetValue(u,out var old)&&openingQueued)old=DeckSeat(i);
     if(i==0&&reflow&&old.inFan&&seat.inFan&&view&&view.TryGetComponent<HandDrag>(out var drag))
      drag.Reflow(old.pos.x);
     if(old.width>0&&old.zone!=CardZone.Hand){
      bool draw=old.zone==CardZone.Deck;
      string step=openingQueued&&j<4?"OPEN":ordered&&draw?"DRAW STEP":null;
      QueueFlight(i,u,old,seat,step,step=="OPEN"?j*.12f:draw?drawn++*.14f:0);
     }
     seats[u]=seat;
    }
    foreach(var u in p.field){
     if(!locations.TryGetValue(u,out var at))continue;
     var tile=FieldPrint(u);
     var seat=new CardSeat(CardZone.Field,at.x,at.y,tile?tile.rect.width:85,u.exhaustion*90);
     if(seats.TryGetValue(u,out var old)){
      if(old.zone!=CardZone.Field)QueueFlight(i,u,old,seat,null,0);
      else if(old.angle>seat.angle)QueueFlight(i,u,old,seat,ordered?"REFRESH STEP":null,.076f*refreshed++);
     }
     seats[u]=seat;
    }
    var grave=new CardSeat(CardZone.Trash,1467,i==0?609:109,63,-19);
    foreach(var u in p.trash){
     if(seats.TryGetValue(u,out var old)&&old.zone!=CardZone.Trash)QueueFlight(i,u,old,grave,null,0);
     seats[u]=grave;
    }
    foreach(var u in p.deck)seats[u]=DeckSeat(i);
    SyncStack(i);
   }
   // Rebind after every board rebuild. Identity belongs to the physical copy.
   for(int j=0;j<flights.Count;j++){
    var f=flights[j];if(f.piece==null)continue;
    if(!seats.TryGetValue(f.piece,out var now)||f.to.zone!=now.zone){
     // An effect can route a card away before its delayed lift/landing.
     var stack=stacks[f.side];
     if(!f.lifted&&f.from.zone==CardZone.Deck)stack.waiting=Mathf.Max(0,stack.waiting-1);
     if(f.to.zone==CardZone.Trash)stack.inbound=Mathf.Max(0,stack.inbound-1);
     SyncStack(f.side);ReleaseCard(f);continue;
    }
    f.to=now;
    RectTransform view=null;
    if(now.zone==CardZone.Hand)handViews.TryGetValue(f.piece,out view);
    if(now.zone==CardZone.Field){
     view=FieldPrint(f.piece);
     if(view&&view.parent!=root){
      var pad=view.parent.parent.parent;
      if(pad&&pad.TryGetComponent<SpiritStand>(out var stand)&&stand.figure&&!f.wake){
       f.figure=EnsureUI<CanvasGroup>(stand.figure);
       f.figureAlpha=f.figure.alpha;f.figure.alpha=0;
      }
      view=f.wake?view.parent as RectTransform:pad as RectTransform;
     }
    }
    if(view){
     f.target=EnsureUI<CanvasGroup>(view);f.alpha=f.target.alpha;f.hit=f.target.blocksRaycasts;
     f.target.alpha=0;f.target.blocksRaycasts=false;
    }
   }
  }
  static CardSeat DeckSeat(int i)=>new CardSeat(CardZone.Deck,1542,i==0?462:289,92,-42);
  void QueueFlight(int i,Piece u,CardSeat from,CardSeat to,string step,float stagger){
   var f=RentCard();
   f.side=i;f.piece=u;f.from=from;f.to=to;f.step=step;f.lifted=false;
   f.wake=to.zone==CardZone.Field&&from.zone==CardZone.Field;
   bool draw=from.zone==CardZone.Deck;
   bool trash=to.zone==CardZone.Trash;
   f.combat=trash&&CombatLoss(u);
   f.brief=ReducedMotion;
   f.hold=f.combat?CombatHold/AIScale:0;
   f.age=-stagger*(f.brief?.25f:1)-f.hold;
   f.duration=f.brief?.135f:f.wake?.32f:draw?.42f:.36f;
   f.hidden=i==1&&to.zone==CardZone.Hand&&draw;
   f.flip=!f.hidden&&(draw||i==1&&(from.zone==CardZone.Hand||to.zone==CardZone.Hand));
   int skin=i==0?Look("skin"):RivalSkin;
   f.back.uvRect=skin==0?UV(skins,423,286,326,469):UV(skins,873+189*(skin%4),266+187*(skin/4),147,162);
   if(!f.hidden){
    if(!f.face)f.face=Mini(f.body,u.id,50,73,100);
    else DressTile(f.face,u.id);
    f.shade.transform.SetAsLastSibling();f.rim.transform.SetAsLastSibling();
   }
   if(draw)stacks[i].waiting++;
   if(trash)stacks[i].inbound++;
   f.shadow.transform.SetAsLastSibling();f.body.SetAsLastSibling();
   PoseCard(f,0);
  }
  void TickCardMotion(){
   if(cardDuel==null)return;
   if(page!="Battle"||duel!=cardDuel||viewing!=null){ResetCardMotion();return;}
   float dt=Time.unscaledDeltaTime/AIScale;
   for(int i=0;i<flights.Count;i++){
    var f=flights[i];
    if(f.piece==null||f.step!=null)continue;
    f.age+=dt;
    bool draw=f.from.zone==CardZone.Deck;
    bool trash=f.to.zone==CardZone.Trash;
    if(!f.lifted&&f.age>=0){
     f.lifted=true;
     if(draw){
      stacks[f.side].waiting--;SyncStack(f.side);TableCue(ClubCue.Draw,f.from.pos.x);
     }else if(f.wake)TableCue(ClubCue.Flash,f.to.pos.x);
     else if(trash&&!f.combat&&f.from.zone==CardZone.Field)TableCue(ClubCue.SpiritBreak,f.from.pos.x);
    }
    float settle=f.to.zone==CardZone.Field&&!f.brief&&!f.wake?.115f:0;
    if(f.age>=f.duration+settle){
     if(trash){stacks[f.side].inbound--;SyncStack(f.side);}
     else if(!f.wake)TableCue(ClubCue.Place,f.to.pos.x);
     ReleaseCard(f);continue;
    }
    PoseCard(f,Mathf.Clamp01(f.age/f.duration));
   }
  }
  void PoseCard(CardFlight f,float t){
   bool show=f.wake||f.combat||f.age>=0&&f.step==null;
   if(f.body.gameObject.activeSelf!=show)f.body.gameObject.SetActive(show);
   if(f.shadow.gameObject.activeSelf!=show)f.shadow.gameObject.SetActive(show);
   if(!show)return;
   bool trash=f.to.zone==CardZone.Trash;
   float k=t*t*(3-2*t),arc=4*k*(1-k);
   float swell=f.brief?0:arc;
   Vector2 middle=(f.from.pos+f.to.pos)*.5f;
   if(!f.brief&&!f.wake)middle.y+=middle.y<300?142:-164;
   Vector2 pos=Vector2.Lerp(Vector2.Lerp(f.from.pos,middle,k),Vector2.Lerp(middle,f.to.pos,k),k);
   float angle=Mathf.LerpAngle(f.from.angle,f.to.angle,k);
   if(f.wake){
    float q=t-1;
    angle=f.to.angle+(f.from.angle-f.to.angle)*q*q*(-2.27f*q-1.27f);
   }
   if(f.combat&&!f.brief){
    float recoil=Mathf.Clamp01(1+f.age/.105f)*(1-k);
    pos.y+=(f.side==0?18:-18)*recoil;
    angle+=11*recoil;
   }
   bool reverse=f.to.zone==CardZone.Hand&&f.from.zone!=CardZone.Deck;
   float turn=f.flip?Mathf.SmoothStep(0,180,(t-.2f)/.56f):0;
   bool back=f.hidden||f.flip&&(reverse?turn>=90:turn<90);
   f.back.enabled=back;
   if(f.face&&f.face.gameObject.activeSelf==back)f.face.gameObject.SetActive(!back);
   float yaw=turn>=90?turn-180:turn;
   float punch=f.wake||f.to.zone!=CardZone.Field||f.brief?0:.08f*k*(1-Mathf.SmoothStep(0,1,(f.age-f.duration)/.115f));
   float scale=.01f*Mathf.Lerp(f.from.width,f.to.width,k)*(1+punch+swell*(f.wake?.045f:.19f));
   f.body.anchoredPosition=new Vector2(pos.x,-pos.y);
   f.body.localScale=Vector3.one*scale;
   f.body.localRotation=Quaternion.Euler(0,0,angle)*Quaternion.Euler(trash?24*swell:0,yaw,0);
   // A short catch of light at the leading edge of the flip, then a thin
   // landing rim. Never expose an opponent hand face, even for a single tick.
   float edge=f.flip&&!f.brief?Mathf.Abs(yaw)/90f:0;
   float land=!f.brief&&!trash&&!f.wake?Mathf.Clamp01(1-Mathf.Abs(t-.82f)*6f):0;
   f.shade.color=new Color(.015f,.02f,.055f,trash?.54f*arc:.38f*edge);
   f.rim.color=f.side==1?new Color(1,.39f,.43f,f.wake?.88f*swell:.44f*land):
     new Color(.41f,1,.76f,f.wake?.96f*swell:.55f*land);
   f.shadow.rectTransform.anchoredPosition=f.body.anchoredPosition+new Vector2(2+6*swell,-3-16*swell);
   f.shadow.rectTransform.localScale=Vector3.one*(scale*(1-.16f*swell));
   f.shadow.rectTransform.localRotation=Quaternion.Euler(0,0,angle);
   f.shadow.color=new Color(.01f,.02f,.05f,.43f-.21f*swell);
  }
 }
}
