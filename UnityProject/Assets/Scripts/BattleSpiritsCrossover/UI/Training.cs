using System;
using System.Linq;
using UnityEngine;
namespace BattleSpiritsCrossover {
 public sealed partial class Arena {
  [Serializable] sealed class Profiles { public BotProfile[] profiles=null; }
  BotProfile[] profiles;
  BotProfile Profile(int index){
   if(profiles==null)profiles=files.Json<Profiles>("Data/Windbot/Profiles.json")?.profiles??Array.Empty<BotProfile>();
   return index<profiles.Length&&profiles[index]!=null?profiles[index]:new BotProfile();
  }
  Texture2D clubroomLight;
  void DrawClubroom(RectTransform p){
   // Paint the window grid and table in perspective once. The portrait layers stay independent.
   if(!clubroomLight){
    clubroomLight=Paint(960,540,(u,v)=>{
     float y=1-v,x=u-.54f;
     float sun=Mathf.Clamp01(1-1.6f*Mathf.Abs(u-.74f));
     Color room=Color.Lerp(new Color(.10f,.21f,.36f),new Color(.85f,.52f,.32f),sun);
     if(y<.61f){
      float pane=Mathf.Abs(Mathf.Repeat(7*x/(1+.25f*x),1)-.5f);
      float lintel=y+.095f*x;
      if(pane>.475f||Mathf.Abs(lintel-.16f)<.009f||lintel<.075f)room*=.34f;
      else room+=new Color(.31f,.31f,.22f)*Mathf.Clamp01(.8f-2*Mathf.Abs(lintel-.34f));
     }else{
      float depth=y-.44f;
      float seam=Mathf.Abs(Mathf.Repeat(4*x/depth,1)-.5f);
      room*=seam<.018f||Mathf.Abs(Mathf.Repeat(.7f/depth,1)-.5f)<.014f?.69f:.29f;
      if(y>.68f&&Mathf.Abs(x)<1.3f*(y-.51f)){
       float edge=1.3f*(y-.51f)-Mathf.Abs(x);
       room=Color.Lerp(new Color(.08f,.13f,.21f),new Color(.93f,.64f,.33f),edge<.006f||y<.687f?1:.14f*sun);
      }
     }
     room*=.77f-.58f*Mathf.Clamp01(2*x*x+2*(y-.5f)*(y-.5f));
     room.a=1;return room;
    });
    decodedPrints.Add(clubroomLight);
   }
   var light=StageLight(chapter);
   var tint=chapter==0?White:Color.Lerp(new Color(.13f,.29f,.68f),light,.45f);
   Tile(p,800,450,1600,900,tint,clubroomLight);
   light.a=.65f;
   Tile(p,1160,288,880,564,light,glow);
   Tile(p,392,493,720,442,new Color(.12f,.51f,.81f,.36f),glow);
  }
  void GuideCards(RectTransform p){
   Txt(p,"HOW TO PLAY",U("Guide/Txt_HOW_TO_PLAY"),White);
   string[] steps={"START  /  MAIN","CORES","COMBAT","INSPECT"};
   string[] hints={
    "Start with 5 Life, 4 cores and 4 cards. Lose at 0 Life or with an empty deck at Start.\nSelect a card and PLAY to pay reduced cost and minimum cores. A Nexus can start at zero.",
    "Select a permanent to add or return a core.\nRemoving the last sustaining core depletes a Spirit.",
    "After turn one, select a ready Spirit and ATTACK. Defender has first Flash. Use Magic or pass.\nTwo passes close Flash. Confirm Block or take Life damage. Equal BP destroys both Spirits.",
    "Select once to preview, twice to zoom. Right click a card for a quick view.\nChoose SKIP to decline optional Club+ effects."
   };
   for(int i=0;i<steps.Length;i++){
    int y=210+154*i;
    Tile(p,800,y,1320,132,Teal);
    Img(p,Texture2D.whiteTexture,U("Guide/Img_plate",y:154*i),new Color(.94f,.97f,1));
    Tile(p,264,y,200,47,Teal,plate);
    DeskShade(Tile(p,264,y,188,40,White,plate),Ink,new Color(.10f,.28f,.32f));
    Label(p,(i+1)+" / 4",264,y,154,38,White,21,true);
    var heading=Label(p,steps[i],927,y-38,1018,32,new Color(.01f,.37f,.33f),20,true);
    heading.alignment=TextAnchor.MiddleLeft;
    var hint=Txt(p,hints[i],U("Guide/Txt_lessonsi",y:154*i),Ink);
    hint.alignment=TextAnchor.MiddleLeft;
   }
  }
  void BannerInk(UnityEngine.UI.Text label){
   if(!label)return;
   var edge=EnsureUI<UnityEngine.UI.Outline>(label);
   edge.effectDistance=new Vector2(1.5f,-1.5f);
   edge.effectColor=new Color(.01f,.02f,.05f,.96f);
  }
  Challenge quiz;
  void QuizList()=>LessonMenu(false);
  void LessonMenu(bool tutorial){
   Close();
   if(page=="Battle")Open("Story");
   var p=Panel();
   var book=files.Json<Challenges>("Puzzle/CardEffect/Challenges.json");
   var rows=tutorial?book?.lessons:book?.challenges;
   if(tutorial)ActionKey(p,"RULES",1340,106,223,()=>{Close();Guide();});
   Heading(p,tutorial?"CLUB PRACTICE   /   GUIDED DUELS":"BATTLE SUKI QUIZ   /   ONE TURN",800,105,808);
   int n=0,cleared=0;
   int[] groupClears=new int[3];
   foreach(var item in rows??Array.Empty<Challenge>()){
    if(item==null||!item.Valid(db))continue;
    int x=tutorial?800:315+485*(n/4),y=285+99*(n%4);
    if(n%4==0)MediaLabel(p,tutorial?"LEARN ON THE FIELD":new[]{"BASICS","COMBOS","LETHAL"}[n/4],x,194,420,45,Teal);
    bool done=Get("clear."+item.key)>0;
    if(done){cleared++;groupClears[n/4]++;}
    int width=tutorial?1150:466;
    Label(p,(done?"CLEARED":"GOAL")+"   "+(n+1).ToString("00"),x,y-41,width,24,done?Teal:Sky,14,true);
    int step=n+1;
    KeyButton(p,item.goal,x,y,width,54,()=>{
     if(!p||p!=modal)return;
     StartQuiz(item);
     if(!tutorial)return;
     var intro=Panel();
     intro.Find("BACK").gameObject.SetActive(false);
     var shade=intro.Find("Box");
     if(shade&&shade.TryGetComponent<UnityEngine.UI.RawImage>(out var bg))bg.color=new Color(0,0,0,.28f);
     Tile(intro,800,229,1360,150,Teal,plate);
     Tile(intro,800,229,1349,142,White,plate);
     Tile(intro,332,226,176,134,White,actors[avatar]).uvRect=new Rect(.18f,.59f,.64f,.41f);
     Tile(intro,418,229,5,138,Teal);
     Tile(intro,548,187,198,38,Ink,plate);
     Label(intro,"STEP   "+step+" / 4",548,187,176,36,White,17,true);
     Label(intro,LessonHint(),920,227,930,42,Ink,21,true).alignment=TextAnchor.MiddleLeft;
     KeyButton(intro,"BEGIN",1204,270,200,42,()=>Close(),true);
     KeyButton(intro,"SKIP",1440,81,168,37,()=>Close());
    },done);
    if(++n==(tutorial?4:12))break;
   }
   if(n>0){
    Label(p,cleared+" / "+n+(tutorial?" PRACTICE":" QUIZZES"),227,97,274,36,White,17,true);
    for(int i=0;i<n;i++){
     int cell=240/n;
     Tile(p,107+cell*i+cell/2,124,cell-3,5,i<cleared?Teal:Border);
    }
    for(int group=0;group*4<n;group++){
     int x=tutorial?800:315+485*group;
     int count=Math.Min(4,n-group*4);
     bool mastered=groupClears[group]==4;
     Tile(p,x,619,216,34,Footer,plate);
     Label(p,mastered?"MASTERED    4 / 4":groupClears[group]+" / "+count+"    CLEARED",
      x,619,206,32,mastered?Gold:Teal,16,true);
    }
   }
   if(n==0)MediaLabel(p,"Restore Puzzle/CardEffect/Challenges.json",800,410,900,53,Red);
   Label(p,"FIRST CLEAR PER "+(tutorial?"LESSON":"QUIZ")+"    +300 G    /    ENOUGH FOR ONE BOOSTER PACK",800,679,1240,48,White,18,true);
   ActionKey(p,tutorial?"BATTLE SUKI QUIZ":"PRACTICE LESSONS",800,753,480,()=>LessonMenu(!tutorial));
  }
  void StartQuiz(Challenge item){
   bool restarting=page=="Battle"&&quiz==item;
   Close();ClearEffects();arrivals.Clear();seen.Clear();focus=null;skipScene=false;quiz=item;story=league=practiceRound=false;enemy=1;
   matchLog=null;duel=item.Create(db);
   myLife=duel.me.life;theirLife=duel.bot.life;
   hideTray=false;offset=candidate=0;next=0;Open("Battle");
   if(restarting){
    var message=Tile(root,800,223,339,40,Footer);
    Label(message.transform,"FIELD RESET",170,20,328,34,Teal,17,true);
    message.name="Reset confirmation";
    StartCoroutine(ResetFeedback(message.gameObject.AddComponent<CanvasGroup>()));
    PlayCue(ClubCue.Draw,.32f);
   }
  }
  System.Collections.IEnumerator ResetFeedback(CanvasGroup group){
   group.blocksRaycasts=false;
   for(float t=0;group&&t<.82f;t+=Time.unscaledDeltaTime){
    group.alpha=Mathf.Clamp01((.82f-t)/.18f);
    yield return null;
   }
   if(group)Destroy(group.gameObject);
  }
  string LessonHint(){
   var me=duel.me;
   if(duel.flash&&duel.Actor==me)return me.hand.Any(FlashPayable)?"Select the Magic card, then USE FLASH. Choose PAY COST and confirm.":"PASS to close your Flash window.";
   if(duel.pending!=null)return "Resolve this attack before choosing another Spirit.";
   if(duel.attack)return "ATTACK   /   "+me.field.Count(duel.CanAttack)+" attackers ready   /   "+duel.bot.life+" opposing Life left.";
   if(quiz.key=="level"&&!me.field.Any(x=>x.high))return "Select your Spirit, then + CORE. Use a normal core to reach Lv2.";
   if(me.hand.Count==0)return "Choose END MAIN, then select a ready Spirit.";
   if(quiz.key=="level")return "Use Bite, pay with the Soul Core and drain the guard.";
   if(quiz.key=="soul")return "Use your blue symbol and Soul Core to exhaust the guard.";
   if(quiz.key=="pay")return "Matching symbol reduces 3 to 2. Select the card and pay 2 + 1 to summon.";
   return quiz.goal;
  }
  void QuizDone(){
   Close();var p=Panel();focus=null;
   var back=p.GetComponentsInChildren<UnityEngine.UI.Button>().First(b=>b.name=="BACK");
   back.onClick.RemoveAllListeners();
   back.onClick.AddListener(()=>Open("Story"));
   bool win=quiz.Solved(duel);
   bool first=win&&Get("clear."+quiz.key)==0;
   if(first){Set("clear."+quiz.key,1);Set("gold",gold+300);}
   if(win)CheckMilestones();
   Heading(p,win?(first?"SOLVED    +300 G":"SOLVED    /    ALREADY CLEARED"):"TRY AGAIN",800,327,718);
   ActionKey(p,"LESSON LIST",800,646,355,()=>LessonMenu(new[]{"pay","level","soul","window"}.Contains(quiz.key)));
   ActionKey(p,"RESET",588,530,300,()=>{if(p&&modal==p&&quiz!=null)StartQuiz(quiz);});
   ActionKey(p,"CHAPTERS",1012,530,300,()=>Open("Story"));
  }
  readonly System.Collections.Generic.HashSet<int> seen=new System.Collections.Generic.HashSet<int>();
  int peakDamage,mvp,bestPower;
  string bonus;
  void RewardTally(UnityEngine.UI.Text label){
   if(!label)return;
   label.raycastTarget=false;
   BannerInk(label);
   label.fontStyle=FontStyle.Bold;
   if(!smoke)StartCoroutine(CountRewards(label,won,league&&enemy==5));
  }
  System.Collections.IEnumerator CountRewards(UnityEngine.UI.Text label,bool victory,bool champion){
   // Presentation only. Finish already committed the winnings.
   string final=label.text;
   for(float t=0;label&&label.isActiveAndEnabled&&t<1;t+=Time.unscaledDeltaTime/.74f){
    float progress=1-(1-t)*(1-t)*(1-t);
    int xp=Mathf.FloorToInt(18*progress);
    int credits=Mathf.FloorToInt((champion?800:200)*progress);
    int coins=Mathf.FloorToInt((victory?3000:50)*progress);
    label.text=(victory?(champion?"CHAMPION   ":"")+"+"+xp+" XP   +"+credits+" BC   ":"REGROUP    /    ")+"+"+coins+" GOLD";
    yield return null;
   }
   if(label&&label.isActiveAndEnabled)label.text=final;
  }
  void Recap(){
   var screen=root;
   bool Current()=>screen&&root==screen&&!modal;
   Glass(root,1214,651,661,131);
   Tile(root,885,651,4,130,Teal);
   Label(root,"TURN "+duel.turn+"     /     DAMAGE "+TotalDamage+"     /     FLASH "+PlayerFlashCount+"     /     BEST HIT "+peakDamage,1214,605,624,31,White,18,true);
   int star=mvp>=0&&mvp<db.cards.Length?mvp:Key();
   string tag=mvp<0?"KEY":star==Key()?"MVP   /   KEY":"MVP";
   Label(root,tag+"     "+(star>=0?db.cards[star].title:"-"),1214,635,626,30,Gold,17,true);
   Label(root,TacticalTip,1214,665,626,30,White,17);
   Label(root,bonus,1214,696,626,26,Teal,16,true);
   if(won&&firstStage&&!smoke){
    if(relayLeg==2)Set("relayCleared",1);
    Tile(root,1214,282,354,33,Gold,plate);
    Label(root,"FIRST CLEAR",1214,282,326,30,Footer,18,true);
   }
   ActionKey(root,"REMATCH",787,762,210,()=>{
    if(!Current())return;
    if(dailyMatch){StartDaily();return;}
    if(relayLeg!=0){side=relayLead;enemy=4;Launch(false,true,false,1);return;}
    // Replaying a completed round must not advance or reset League standings.
    if(league&&won){Launch(false,false,true);return;}
    Launch(story,league,practiceRound);
   },!won);
   ActionKey(root,"NEXT",1007,762,206,()=>{
    if(!Current())return;
    if(story){
     if(won&&chapter<2)chapter++;
     Open("Story");
    }else if(league||practiceRound&&!dailyMatch)Open("Ranked");
    else Open(dailyMatch?"Main":"FreeBattle");
   },won);
   ActionKey(root,"EDIT DECK",1232,762,218,()=>{
    if(!Current())return;
    if(relayLeg!=0)side=relayLead;
    BeginEdit();
   });
   ActionKey(root,"MAIN MENU",1456,762,205,()=>{if(Current())Open("Main");});
   if(smoke)return;
   int count=0;
   void Award(string text,Color color){
    var label=MediaLabel(root,text,1050,530,245,48,color);
    label.raycastTarget=false;
    label.alignment=TextAnchor.MiddleCenter;
    StartCoroutine(FlyReward(label.rectTransform,count++));
   }
   Award(won?"+3,000 G":"+50 G",Gold);
   if(won)Award(league&&enemy==5?"+800 BC":"+200 BC",Teal);
   if(won&&league)Award("+1 PACK",White);
   if(won&&bonus.Contains("SLEEVE"))Award("+ SLEEVE",Gold);
   if(won&&bonus.Contains("PLAYMAT"))Award("+ PLAYMAT",Gold);
  }
  System.Collections.IEnumerator FlyReward(RectTransform token,int i){
   token.gameObject.SetActive(false);
   yield return new WaitForSecondsRealtime(.12f+i*.27f);
   if(!token||token.parent!=root)yield break;
   token.gameObject.SetActive(true);
   for(float t=0;token&&token.gameObject.activeInHierarchy&&t<1;t+=Time.unscaledDeltaTime*1.18f){
    token.localScale=Vector3.one*(1.16f-.54f*t);
    token.anchoredPosition=Vector2.Lerp(new Vector2(1050+i*17,-530),new Vector2(1350,-58),Mathf.Clamp01(t))+Vector2.left*90*Mathf.Sin(Mathf.Clamp01(t)*Mathf.PI);
    yield return null;
   }
   if(token)Destroy(token.gameObject);
  }
 }
}
