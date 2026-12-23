using System.Collections;
using UnityEngine;
namespace BattleSpiritsCrossover {
 public sealed partial class Arena {
  // A daily is an isolated practice match. Normal rematches and official matches use BeginMatch unchanged.
  static readonly string[] dailyRules={"Both players start with +1 Core","Rival starts at 4 Life","Both players draw one extra card","Mirror starter decks"};
  static int DailySeed(System.DateTime utc)=>utc.Year*10000+utc.Month*100+utc.Day;
  static int DailyVariant(int seed)=>seed%4;
  static int DailyRival(int seed)=>(seed/3+seed%7)%6;
  int pendingDaily;
  bool dailyMatch;
  int PlayerFlashCount,TotalDamage;
  string TacticalTip="";
  void StartDaily(){
   pendingDaily=DailySeed(System.DateTime.UtcNow);
   enemy=DailyRival(pendingDaily);
   Close();
   Launch(false,false,true);
  }
  void ApplyDailyMatch(){
   int seed=pendingDaily;pendingDaily=0;
   dailyMatch=seed>0&&!story&&!league&&practiceRound;
   TacticalTip="";PlayerFlashCount=TotalDamage=0;
   if(!dailyMatch)return;
   int variant=DailyVariant(seed);
   var a=variant==3?db.Recipe(seed/4%4):Read(side);
   var b=variant==3?a:db.Recipe(Rival);
   duel=new Duel(db,a,b,seed);
   if(variant==0){
    duel.me.stock++;duel.me.reserve++;duel.bot.stock++;duel.bot.reserve++;
   }else if(variant==1)duel.bot.life=4;
   else if(variant==2){duel.me.Draw();duel.bot.Draw();}
   matchLog.seed=seed;matchLog.mode="daily-"+seed;
   matchLog.player=DeckFile.Encode(db,a);matchLog.opponent=DeckFile.Encode(db,b);
   duel.history.Add("DAILY   /   "+dailyRules[variant]);
  }
  void AnalyzeFinish(){
   // Record the decisive play even when Finish precedes the normal board redraw.
   RecordBoard();
   PlayerFlashCount=duel.me.flashPlays;
   int previous=5,turn=0,largest=0;
   TotalDamage=0;
   if(matchLog!=null&&matchLog.frames.Count>0){
    previous=matchLog.frames[0].rival.life;
    foreach(var frame in matchLog.frames){
     int damage=previous-frame.rival.life;
     if(damage>0)TotalDamage+=damage;
     if(damage>largest){largest=damage;turn=frame.turn;}
     previous=frame.rival.life;
    }
   }else TotalDamage=Mathf.Max(0,(dailyMatch&&matchLog!=null&&DailyVariant(matchLog.seed)==1?4:5)-duel.bot.life);
   int heavy=0;
   foreach(var card in duel.me.hand)if(card.card.cost>=6)heavy++;
   TacticalTip=!won&&heavy>=2?heavy+" high-cost cards left in hand. Try more early symbols.":
    largest>0?"TURN "+turn+"   /   Strongest push took "+largest+" Life.":
    !won&&PlayerFlashCount==0?"Keep a Core in reserve for a Flash response.":
    "FLASH   /   "+PlayerFlashCount+" played this match.";
   if(won){
    UnlockMilestone(0);
    if(story&&chapter==0)UnlockMilestone(1);
    if(story&&chapter==2)UnlockMilestone(2);
    if(league&&relayLeg==2)UnlockMilestone(3);
    if(duel.me.life==5)UnlockMilestone(6);
    if(duel.me.life==1)UnlockMilestone(7);
    if(duel.turn<=5)UnlockMilestone(11);
    if(league)UnlockMilestone(12);
    if(PlayerFlashCount>=2)UnlockMilestone(13);
    if(dailyMatch)UnlockMilestone(14);
   }
   CheckMilestones();
  }
  // Bit indices are stable save identifiers, independent of translated UI names.
  static readonly string[] badges={
   "First Victory","Shop Champion","Cross Grand Prix Winner","Tag Final Master","Quiz Ace",
   "Club Graduate","Perfect Defense","Comeback King","X-Rare Collector","Complete Set",
   "Deck Architect","Speedrunner","League Debut","Flash Tactician","Daily Challenger"
  };
  static readonly string[] badgeGoals={
   "Win a match","Win Chapter 1","Win Chapter 3","Win both Tag legs","Clear all 12 quizzes",
   "Clear all 4 lessons","Win with 5 Life","Win with 1 Life","Pull an X-Rare foil","Collect all 61 base cards",
   "Save a legal deck","Win by turn 5","Win a League round","Win with 2+ Flash plays","Win a daily challenge"
  };
  const string badgeUnlock="medals.unlocked",badgeClaim="medals.claimed";
  int testUnlocked,testClaimed,testCredits;
  static int MedalBits(int value)=>value<0?0:value&((1<<badges.Length)-1);
  int Unlocked=>MedalBits(smoke?testUnlocked:Get(badgeUnlock));
  int Claimed=>MedalBits(smoke?testClaimed:Get(badgeClaim));
  int PendingMedals=>Unlocked&~Claimed&((1<<badges.Length)-1);
  static int MedalCount(int mask){
   int n=0;for(int i=0;i<badges.Length;i++)if((mask&(1<<i))!=0)n++;
   return n;
  }
  void UnlockMilestone(int index){
   if(index<0||index>=badges.Length)return;
   int old=Unlocked,mask=old|(1<<index);
   if(mask==old)return;
   if(smoke)testUnlocked=mask;else Set(badgeUnlock,mask);
  }
  Challenges milestoneBook;
  void CheckMilestones(){
   if(smoke)return;
   if(Get("wins")>0)UnlockMilestone(0);
   if(Get("chapter")>0)UnlockMilestone(1);
   if(Get("chapter")>=3)UnlockMilestone(2);
   if(Get("cups")>0||Get("stage")>0)UnlockMilestone(12);
   if(milestoneBook==null)milestoneBook=files.Json<Challenges>("Puzzle/CardEffect/Challenges.json");
   bool AllClear(Challenge[] items,int count){
    if(items==null||items.Length!=count)return false;
    foreach(var item in items)if(item==null||!item.Valid(db)||Get("clear."+item.key)!=1)return false;
    return true;
   }
   if(AllClear(milestoneBook?.challenges,12))UnlockMilestone(4);
   if(AllClear(milestoneBook?.lessons,4))UnlockMilestone(5);
   int have=0;
   for(int i=0;i<Mathf.Min(61,db.cards.Length);i++){
    if(Owned(i)>0)have++;
    if(Rare(db.cards[i])&&Get("foil"+i)>0)UnlockMilestone(8);
   }
   if(have==61)UnlockMilestone(9);
  }
  int ClaimMedals(){
   int mask=PendingMedals,n=MedalCount(mask);
   if(n==0)return 0;
   if(smoke){testClaimed|=mask;testCredits+=n*20;return n;}
   // Stage balances and receipt together before a single save.
   PlayerPrefs.SetInt("club1."+badgeClaim,Claimed|mask);
   PlayerPrefs.SetInt("club1.gold",(int)System.Math.Min(int.MaxValue,System.Math.Max(0,gold)+n*300L));
   PlayerPrefs.SetInt("club1.bc",(int)System.Math.Min(int.MaxValue,System.Math.Max(0,bc)+n*20L));
   PlayerPrefs.Save();
   return n;
  }
  int announced;
  void MilestoneHome(){
   CheckMilestones();
   int n=MedalCount(PendingMedals);
   KeyButton(root,"DAILY   /   MEDALS   "+MedalCount(Unlocked)+" / 15",490,136,310,39,MedalBoard,n>0);
   if(!smoke&&n>0&&announced!=Unlocked){
    announced=Unlocked;
    StartCoroutine(MedalToast(root,n));
   }
  }
  IEnumerator MedalToast(RectTransform host,int count){
   var chip=Tile(host,490,181,310,39,Footer).rectTransform;
   var group=EnsureUI<CanvasGroup>(chip);group.blocksRaycasts=false;
   Label(chip,count+"  REWARDS READY",155,19,300,36,Gold,17,true);
   for(float t=0;chip&&group&&host==root&&t<2.5f;t+=Time.unscaledDeltaTime){
    group.alpha=Mathf.Clamp01((2.5f-t)*3);yield return null;
   }
   if(chip)Destroy(chip.gameObject);
  }
  void MedalBoard(){
   Close();var panel=Panel();UtilityFrame(panel,"Medals");
   Heading(panel,"CLUB MEDALS     /     "+MedalCount(Unlocked)+" OF 15",800,64,760);
   int seed=DailySeed(System.DateTime.UtcNow);
   Label(panel,"DAILY   /   "+seed+" UTC     •     "+names[DailyRival(seed)]+"     •     "+dailyRules[DailyVariant(seed)],638,160,1000,56,White,21,true);
   KeyButton(panel,"PLAY DAILY",1284,160,358,54,StartDaily,true);
   int claimed=Claimed,unlocked=Unlocked;
   for(int i=0;i<badges.Length;i++){
    int x=333+i%3*467,y=259+i/3*102;
    int bit=1<<i;
    bool complete=(unlocked&bit)!=0,paid=(claimed&bit)!=0;
    Glass(panel,x,y,448,92);
    Tile(panel,x-220,y,4,88,paid?Teal:complete?Gold:Border);
    Label(panel,badges[i],x-49,y-17,312,38,complete?White:Color.Lerp(White,Border,.36f),19,true);
    Label(panel,paid?"CLAIMED":complete?"READY":"LOCKED",x+161,y-17,107,33,paid?Teal:complete?Gold:Color.Lerp(White,Border,.36f),15,true);
    Label(panel,badgeGoals[i],x,y+19,414,36,White,17);
   }
   int n=MedalCount(PendingMedals);
   Label(panel,"Each medal awards 300 G and 20 BC",431,821,602,45,White,19);
   if(n>0)KeyButton(panel,"CLAIM   +"+(300*n)+" G    +"+(20*n)+" BC",990,821,445,55,()=>{
    if(panel==modal&&ClaimMedals()>0){Close();Refresh();MedalBoard();}
   },true);
   else Label(panel,"NO REWARDS PENDING",990,821,443,46,White,18,true);
  }
  // Shared glass, rim and vertex lighting. All decorative tiles ignore mouse input.
  void UtilityFrame(Transform parent,string title){
   bool signature=title=="Txt_CARD_EFFECTS";
   Glass(parent,800,387,1504,732);
   DeskShade(Tile(parent,800,64,1500,78,White),Ink,new Color32(16,87,90,255));
   Tile(parent,800,64,signature?610:1060,76,new Color(.35f,.84f,1,.25f),glow);
   Tile(parent,800,104,1500,2,Teal);
   GlassPane(parent,800,830,1600,140);
   Tile(parent,800,760,1600,1,Border);
   Tile(parent,800,898,1600,2,Teal);
   if(signature){
    Glass(parent,1030,450,924,415);
    Tile(parent,541,424,1,583,Border);
    Tile(parent,333,414,411,587,new Color(.3f,.87f,1,.18f),glow);
   }else if(title=="Txt_EFFECT_GALLERY"){
    Glass(parent,800,449,660,532);
    Tile(parent,800,449,646,490,new Color(.16f,.55f,.79f,.28f),glow).name="Preview light";
    Tile(parent,800,714,166,2,Teal);
   }
   // Collection creates the two filters before drawing its frame.
   for(int i=parent.childCount-1;i>=0;i--){
    var child=parent.GetChild(i);
    if(child.TryGetComponent<MetalButton>(out _))child.SetAsLastSibling();
   }
  }
  static void FitLabLine(UnityEngine.UI.Text line){
   line.horizontalOverflow=HorizontalWrapMode.Wrap;
   line.resizeTextForBestFit=true;
   line.resizeTextMinSize=12;
   line.resizeTextMaxSize=line.fontSize;
   line.lineSpacing=1;
  }
  void TrialRoom(){
   var panel=Panel();
   UtilityFrame(panel,"BotLab");
   FitLabLine(Txt(panel,"BOT LAB     /     "+Title(side),U("TrialRoom/Txt_BOT_LAB"),White));
   Txt(panel,"100 tactical matches    •    25 per opponent    •    alternating first player",U("TrialRoom/Txt_100_tactical_matches"),Teal);
   StartCoroutine(Benchmark(panel,(int[])decks[side].Clone()));
  }
  IEnumerator Benchmark(RectTransform panel,int[] recipe){
   Glass(panel,800,683,1416,114);
   var progress=Label(panel,"Starting",800,661,1320,42,White,20,true);
   // Before reductions, include the minimum core that must stay on each Spirit.
   int[] curve=new int[4];
   string[] ranges={"0–2","3–4","5–6","7+"};
   for(int id=0;id<recipe.Length;id++){
    int cores=db.cards[id].cost+db.cards[id].Minimum;
    curve[Mathf.Clamp((cores-1)/2,0,3)]+=recipe[id];
   }
   Label(panel,"CORE CURVE   /   BEFORE REDUCTION",346,721,466,38,Teal,16,true);
   for(int i=0;i<curve.Length;i++){
    int x=696+221*i;
    Label(panel,ranges[i]+" CORES",x-38,721,136,35,White,15);
    Label(panel,curve[i].ToString(),x+54,721,54,35,Sky,19,true);
   }
   var timer=System.Diagnostics.Stopwatch.StartNew();
   int wins=0,turns=0;var stuck=new int[recipe.Length];
   for(int i=0;i<4;i++){
    var opponent=db.Recipe(i);
    int row=0,y=232+i*103;
    Glass(panel,800,y+35,1416,86);
    Tile(panel,101,y+35,4,74,tones[i]);
    FitLabLine(Label(panel,Title(i),289,y+35,350,62,White,20,true));
    var track=Box(panel,U("Benchmark/Box",y:y+22),Ink).rectTransform;
    GlassRim(panel,850,y+35,722,30);
    var bar=Box(panel,U("Benchmark/Box__2",y:y+22),Gold);
    DeskShade(bar,new Color32(220,128,22,255),Gold);
    bar.rectTransform.pivot=new Vector2(0,.5f);
    bar.rectTransform.sizeDelta=track.sizeDelta;
    bar.rectTransform.anchoredPosition=track.anchoredPosition-Vector2.right*(track.sizeDelta.x*.5f);
    bar.rectTransform.localScale=new Vector3(0,1,1);
    var counter=Txt(panel,"0 W   /   0 L",U("Benchmark/Txt",y:y),White);
    FitLabLine(counter);
    for(int j=0;j<25;j++){
     bool first=(i+j)%2==0;
     var d=new Duel(db,first?recipe:opponent,first?opponent:recipe,8100+i*25+j);
     for(int k=0;k<3000&&!d.over;k++){
      ClubBot.Act(d);
      if(timer.ElapsedMilliseconds>=4){
       yield return null;
       if(!panel||panel!=modal)yield break;
       timer.Restart();
      }
     }
     if(!d.over){progress.text="Stopped at action limit";yield break;}
     if(first==(d.deckOut?d.active==d.bot:d.me.life>0)){wins++;row++;}
     foreach(var item in (first?d.me:d.bot).hand)stuck[item.id]++;
     turns+=d.turn;
     int count=i*25+j+1;
     bar.rectTransform.localScale=new Vector3(row/25f,1,1);
     counter.text=row+" W   /   "+(j+1-row)+" L";
     progress.text="MATCHES   "+count+" / 100        WIN %   "+(100f*wins/count).ToString("0.0")+"%        AVG TURNS   "+(turns/(float)count).ToString("0.0");
    }
   }
   int most=0;
   for(int i=1;i<stuck.Length;i++)if(stuck[i]>stuck[most])most=i;
   if(stuck.Length>0&&stuck[most]>0)FitLabLine(Txt(panel,"MOST LEFT IN HAND   /   "+db.cards[most].title,U("Benchmark/Txt_Training_only_No_rewards_o"),Teal));
  }
 }
}
