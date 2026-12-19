using System;
using System.Linq;
using UnityEngine;
namespace BattleSpiritsCrossover {
 public sealed partial class Arena {
  [Serializable] sealed class Challenges { public Challenge[] challenges=null; }
  [Serializable] sealed class Challenge { public string goal=null,guard=null;public string[] allies=null;public int life=1; }
  [Serializable] sealed class Profiles { public BotProfile[] profiles=null; }
  BotProfile[] profiles;
  BotProfile Profile(int index){
   if(profiles==null)profiles=files.Json<Profiles>("Data/Windbot/Profiles.json")?.profiles??Array.Empty<BotProfile>();
   return index<profiles.Length&&profiles[index]!=null?profiles[index]:new BotProfile();
  }
  Challenge quiz;
  void QuizList(){
   Close();var p=Panel();
   MediaLabel(p,"BATTLE SUKI QUIZ   /   WIN IN ONE TURN",800,175,1040,69,Gold);
   int i=0;
   foreach(var item in files.Json<Challenges>("Puzzle/CardEffect/Challenges.json")?.challenges??Array.Empty<Challenge>()){
    if(item?.allies==null||item.allies.Length<1||item.allies.Length>4||item.life<1||item.life>5||
      !item.allies.All(id=>db.cards.Any(c=>c.code==id&&c.bp>0))||
      !string.IsNullOrEmpty(item.guard)&&!db.cards.Any(c=>c.code==item.guard&&c.bp>0))continue;
    ActionKey(p,"0"+(i+1)+"    /    "+item.goal,800,305+116*i,1200,()=>StartQuiz(item));
    if(++i==4)break;
   }
   if(i==0)MediaLabel(p,"Restore Puzzle/CardEffect/Challenges.json",800,410,900,53,Red);
  }
  void StartQuiz(Challenge item){
   Close();ClearEffects();arrivals.Clear();seen.Clear();focus=null;skipScene=false;quiz=item;story=league=practiceRound=false;enemy=1;
   matchLog=null;duel=new Duel(db,db.Recipe(0),db.Recipe(1),937);
   duel.turn=3;duel.attack=true;duel.bot.life=item.life;duel.me.hand.Clear();duel.bot.hand.Clear();
   void Spawn(Player owner,string code){
    int id=Array.FindIndex(db.cards,c=>c.code==code);
    owner.field.Add(new Piece{id=id,card=db.cards[id],cores=1});owner.reserve--;
   }
   foreach(string id in item.allies)Spawn(duel.me,id);
   if(!string.IsNullOrEmpty(item.guard))Spawn(duel.bot,item.guard);
   hideTray=false;offset=0;next=0;Open("Battle");
  }
  void QuizDone(){
   Close();var p=Panel();focus=null;
   var back=p.GetComponentsInChildren<UnityEngine.UI.Button>().First(b=>b.name=="BACK");
   back.onClick.RemoveAllListeners();
   back.onClick.AddListener(()=>Open("Story"));
   MediaLabel(p,duel.bot.life<=0?"SOLVED":"TRY AGAIN",800,327,960,100,Gold);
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
