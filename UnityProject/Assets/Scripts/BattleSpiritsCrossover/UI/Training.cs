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
   Heading(p,tutorial?"CLUB PRACTICE   /   GUIDED DUELS":"BATTLE SUKI QUIZ   /   ONE TURN",800,105,808);
   int n=0,cleared=0;
   foreach(var item in rows??Array.Empty<Challenge>()){
    if(item==null||!item.Valid(db))continue;
    int x=tutorial?800:315+485*(n/4),y=285+99*(n%4);
    if(n%4==0)MediaLabel(p,tutorial?"LEARN ON THE FIELD":new[]{"BASICS","COMBOS","LETHAL"}[n/4],x,194,420,45,Teal);
    bool done=Get("clear."+item.key)>0;
    if(done)cleared++;
    int width=tutorial?1150:466;
    Label(p,(done?"CLEARED":"GOAL")+"   "+(n+1).ToString("00"),x,y-41,width,24,done?Teal:Sky,14,true);
    KeyButton(p,item.goal,x,y,width,54,()=>{
     StartQuiz(item);
     if(!tutorial)return;
     var intro=Panel();
     intro.Find("BACK").gameObject.SetActive(false);
     intro.Find("Box").GetComponent<UnityEngine.UI.RawImage>().color=new Color(0,0,0,.28f);
     Tile(intro,800,229,1360,150,Teal,plate);
     Tile(intro,800,229,1349,142,White,plate);
     Tile(intro,332,226,176,134,White,actors[avatar]).uvRect=new Rect(.18f,.59f,.64f,.41f);
     Label(intro,LessonHint(),860,215,844,84,Ink,22,true);
     KeyButton(intro,"BEGIN",1204,270,200,42,()=>Close(),true);
     KeyButton(intro,"SKIP",1440,81,168,37,()=>Close());
    },done);
    if(++n==(tutorial?4:12))break;
   }
   if(n>0){
    Label(p,cleared+" / "+n+(tutorial?" PRACTICE":" QUIZZES"),227,97,274,36,White,17,true);
    Tile(p,227,124,240,3,Border);
    int filled=240*cleared/n;
    if(filled>0)Tile(p,107+filled/2,124,filled,3,Teal);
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
   Heading(p,win?(first?"SOLVED    +300 G":"SOLVED    /    ALREADY CLEARED"):"TRY AGAIN",800,327,718);
   ActionKey(p,"LESSON LIST",800,646,355,()=>LessonMenu(new[]{"pay","level","soul","window"}.Contains(quiz.key)));
   ActionKey(p,"RESET",588,530,300,()=>StartQuiz(quiz));
   ActionKey(p,"CHAPTERS",1012,530,300,()=>Open("Story"));
  }
  readonly System.Collections.Generic.HashSet<int> seen=new System.Collections.Generic.HashSet<int>();
  int peakDamage,mvp,bestPower;
  string bonus;
  void RewardTally(UnityEngine.UI.Text label){
   label.fontStyle=FontStyle.Bold;
   if(!smoke)StartCoroutine(CountRewards(label,won,league&&enemy==5));
  }
  System.Collections.IEnumerator CountRewards(UnityEngine.UI.Text label,bool victory,bool champion){
   // Presentation only. Finish already committed the winnings.
   string final=label.text;
   for(float t=0;label&&t<1;t+=Time.unscaledDeltaTime/.74f){
    float progress=1-(1-t)*(1-t)*(1-t);
    int xp=Mathf.FloorToInt(18*progress);
    int credits=Mathf.FloorToInt((champion?800:200)*progress);
    int coins=Mathf.FloorToInt((victory?3000:50)*progress);
    label.text=(victory?(champion?"CHAMPION   ":"")+"+"+xp+" XP   +"+credits+" BC   ":"REGROUP    /    ")+"+"+coins+" GOLD";
    yield return null;
   }
   if(label)label.text=final;
  }
  void Recap(){
   Glass(root,1214,640,661,106);
   Label(root,"TURN "+duel.turn+"    /    BEST HIT "+peakDamage+" LIFE    /    MVP   "+(mvp<0?"-":db.cards[mvp].title),1214,615,636,48,White,17,true);
   Label(root,bonus,1214,660,634,36,Teal,16,true);
   ActionKey(root,league&&won?"NEXT OPPONENT":"REMATCH",827,762,313,()=>{
    if(relayLeg!=0&&!won){side=relayLead;enemy=4;Launch(false,true,false,1);return;}
    if(league&&won)enemy=Get("stage");
    Launch(story,league,practiceRound);
   },true);
   ActionKey(root,"EDIT DECK",1134,762,272,()=>{
    if(relayLeg!=0)side=relayLead;
    BeginEdit();
   });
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
