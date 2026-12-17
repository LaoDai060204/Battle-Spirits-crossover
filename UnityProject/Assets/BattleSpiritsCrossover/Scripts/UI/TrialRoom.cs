using System.Collections;
using UnityEngine;
namespace BattleSpiritsCrossover {
 public sealed partial class Arena {
  void TrialRoom(){
   var panel=Panel();
   Txt(panel,"BOT LAB     /     "+Title(side),112,46,1376,74,46,Gold);
   Txt(panel,"100 tactical matches    •    25 per opponent    •    alternating first player",83,137,1434,66,27,Teal);
   StartCoroutine(Benchmark(panel,(int[])decks[side].Clone()));
  }
  IEnumerator Benchmark(RectTransform panel,int[] recipe){
   var progress=Txt(panel,"Starting",133,676,1334,75,33,Gold);
   var timer=System.Diagnostics.Stopwatch.StartNew();
   int wins=0,turns=0;
   for(int i=0;i<4;i++){
    var opponent=db.Recipe(i);
    int row=0,y=232+i*103;
    Txt(panel,Title(i),100,y,378,72,27);
    Box(panel,490,y+18,719,34,Ink);
    var bar=Box(panel,490,y+18,719,34,tones[i]);
    bar.rectTransform.pivot=new Vector2(0,.5f);
    bar.rectTransform.anchoredPosition=new Vector2(490,-y-35);
    bar.rectTransform.localScale=new Vector3(0,1,1);
    var counter=Txt(panel,"",1220,y,262,72,25);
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
     turns+=d.turn;
     int count=i*25+j+1;
     bar.rectTransform.localScale=new Vector3(row/25f,1,1);
     counter.text=row+" W   /   "+(j+1-row)+" L";
     progress.text=count+" / 100    •    "+wins+" wins    •    "+(turns/(float)count).ToString("0.0")+" turns per match";
    }
   }
   Txt(panel,"Training only. No rewards or league progress.",214,758,1172,52,24,Teal);
  }
 }
}
