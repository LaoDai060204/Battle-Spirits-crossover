using System.Collections;
using UnityEngine;
namespace BattleSpiritsCrossover {
 public sealed partial class Arena {
  void TrialRoom(){
   var panel=Panel();
   Txt(panel,"BOT LAB     /     "+Title(side),U("TrialRoom/Txt_BOT_LAB"),Gold);
   Txt(panel,"100 tactical matches    •    25 per opponent    •    alternating first player",U("TrialRoom/Txt_100_tactical_matches"),Teal);
   StartCoroutine(Benchmark(panel,(int[])decks[side].Clone()));
  }
  IEnumerator Benchmark(RectTransform panel,int[] recipe){
   var progress=Txt(panel,"Starting",U("Benchmark/Txt_Starting"),Gold);
   var timer=System.Diagnostics.Stopwatch.StartNew();
   int wins=0,turns=0;var stuck=new int[recipe.Length];
   for(int i=0;i<4;i++){
    var opponent=db.Recipe(i);
    int row=0,y=232+i*103;
    Txt(panel,Title(i),U("Benchmark/Txt_Titlei",y:y));
    Box(panel,U("Benchmark/Box",y:y+18),Ink);
    var bar=Box(panel,U("Benchmark/Box__2",y:y+18),tones[i]);
    bar.rectTransform.pivot=new Vector2(0,.5f);
    bar.rectTransform.anchoredPosition=new Vector2(490,-y-35);
    bar.rectTransform.localScale=new Vector3(0,1,1);
    var counter=Txt(panel,"",U("Benchmark/Txt",y:y));
    for(int j=0;j<25;j++){
     bool first=(i+j)%2==0;
     var d=new Duel(db,first?recipe:opponent,first?opponent:recipe,8100+i*25+j);
     for(int k=0;k<3000&&!d.over;k++){
      ClubBot.Act(d);
      if(timer.ElapsedMilliseconds>=4){
       yield return null;
       if(panel==null||panel!=modal)yield break;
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
     progress.text=count+" / 100    •    "+wins+" wins    •    "+(turns/(float)count).ToString("0.0")+" turns per match";
    }
   }
   Txt(panel,"MOST LEFT IN HAND   /   "+db.cards[System.Array.IndexOf(stuck,System.Linq.Enumerable.Max(stuck))].title,U("Benchmark/Txt_Training_only_No_rewards_o"),Teal);
  }
 }
}
