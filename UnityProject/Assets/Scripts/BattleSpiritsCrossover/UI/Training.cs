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
  Challenge quiz;
  void QuizList()=>LessonMenu(false);
  void LessonMenu(bool tutorial){
   Close();
   if(page=="Battle")Open("Story");
   var p=Panel();
   var book=files.Json<Challenges>("Puzzle/CardEffect/Challenges.json");
   var rows=tutorial?book?.lessons:book?.challenges;
   if(tutorial)ActionKey(p,"RULES",1340,106,223,()=>{Close();Guide();});
   MediaLabel(p,tutorial?"CLUB PRACTICE   /   GUIDED DUELS":"BATTLE SUKI QUIZ   /   ONE TURN",800,105,1060,66,Gold);
   int n=0;
   foreach(var item in rows??Array.Empty<Challenge>()){
    if(item==null||!item.Valid(db))continue;
    int x=tutorial?800:315+485*(n/4),y=285+99*(n%4);
    if(n%4==0)MediaLabel(p,tutorial?"LEARN ON THE FIELD":new[]{"BASICS","COMBOS","LETHAL"}[n/4],x,194,420,45,Teal);
    bool done=Get("clear."+item.key)>0;
    ActionKey(p,(done?"OK  /  ":"")+(n+1)+"   "+item.goal,x,y,tutorial?1150:466,()=>{
     StartQuiz(item);
     if(!tutorial)return;
     var intro=Panel();
     intro.Find("BACK").gameObject.SetActive(false);
     intro.Find("Box").GetComponent<UnityEngine.UI.RawImage>().color=new Color(0,0,0,.28f);
     Glass(intro,800,801,1558,158);
     Heading(intro,"CLUB PRACTICE",222,722,336);
     Label(intro,LessonHint(),663,806,1192,104,White,20);
     KeyButton(intro,"BEGIN",1411,809,225,47,()=>Close(),true);
     KeyButton(intro,"SKIP",1440,81,168,37,()=>Close());
    },done);
    if(++n==(tutorial?4:12))break;
   }
   if(n==0)MediaLabel(p,"Restore Puzzle/CardEffect/Challenges.json",800,410,900,53,Red);
   MediaLabel(p,"FIRST CLEAR    +300 G",800,679,680,48,Gold);
   ActionKey(p,tutorial?"BATTLE SUKI QUIZ":"PRACTICE LESSONS",800,753,480,()=>LessonMenu(!tutorial));
  }
  void StartQuiz(Challenge item){
   Close();ClearEffects();arrivals.Clear();seen.Clear();focus=null;skipScene=false;quiz=item;story=league=practiceRound=false;enemy=1;
   matchLog=null;duel=item.Create(db);
   myLife=duel.me.life;theirLife=duel.bot.life;
   hideTray=false;offset=candidate=0;next=0;Open("Battle");
  }
  string LessonHint(){
   var me=duel.me;
   if(duel.flash&&duel.Actor==me)return me.hand.Any(FlashPayable)?"Select the Magic card, then USE FLASH. Choose PAY COST and confirm.":"PASS to close your Flash window.";
   if(duel.attack)return "Select a ready Spirit and press ATTACK. Take "+duel.bot.life+" more Life this turn.";
   if(quiz.key=="level"&&!me.field.Any(x=>x.high))return "Select your Spirit, then + CORE. Use a normal core to reach Lv2.";
   if(me.hand.Count==0)return "Enter ATTACK STEP, then select a ready Spirit.";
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
   MediaLabel(p,win?(first?"SOLVED    +300 G":"SOLVED"):"TRY AGAIN",800,327,960,100,Gold);
   ActionKey(p,"LESSON LIST",800,646,355,()=>LessonMenu(new[]{"pay","level","soul","window"}.Contains(quiz.key)));
   ActionKey(p,"RESET",588,530,300,()=>StartQuiz(quiz));
   ActionKey(p,"CHAPTERS",1012,530,300,()=>Open("Story"));
  }
  readonly System.Collections.Generic.HashSet<int> seen=new System.Collections.Generic.HashSet<int>();
  int peakDamage,mvp,bestPower;
  string bonus;
  void Recap(){
   MediaLabel(root,"TURN "+duel.turn+"    /    BEST HIT "+peakDamage+" LIFE    /    MVP   "+(mvp<0?"-":db.cards[mvp].title),1110,604,838,62,Teal);
   MediaLabel(root,bonus,1110,655,790,36,Gold);
   ActionKey(root,league&&won?"NEXT OPPONENT":"REMATCH",827,762,313,()=>{
    if(relayLeg!=0&&!won){side=relayLead;enemy=4;Launch(false,true,false,1);return;}
    if(league&&won)enemy=Get("stage");
    Launch(story,league,practiceRound);
   },true);
   ActionKey(root,"EDIT DECK",1134,762,272,BeginEdit);
   ActionKey(root,"MAIN MENU",1419,762,266,()=>Open("Main"));
   if(smoke)return;
   int count=0;
   void Award(string text,Color color){
    var label=MediaLabel(root,text,1050,530,245,48,color);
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
   if(!token)yield break;
   token.gameObject.SetActive(true);
   for(float t=0;token&&t<1;t+=Time.unscaledDeltaTime*1.18f){
    token.localScale=Vector3.one*(1.16f-.54f*t);
    token.anchoredPosition=Vector2.Lerp(new Vector2(1050+i*17,-530),new Vector2(1350,-58),Mathf.Clamp01(t))+Vector2.left*90*Mathf.Sin(Mathf.Clamp01(t)*Mathf.PI);
    yield return null;
   }
   if(token)Destroy(token.gameObject);
  }
 }
}
