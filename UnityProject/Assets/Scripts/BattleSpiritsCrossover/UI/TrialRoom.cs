using System.Collections;
using UnityEngine;
namespace BattleSpiritsCrossover {
 public sealed partial class Arena {
  void TrialRoom(){
   var panel=Panel();
   Heading(panel,"BOT LAB     /     "+Title(side),800,83,925);
   Txt(panel,"100 tactical matches    •    25 per opponent    •    alternating first player",U("TrialRoom/Txt_100_tactical_matches"),Teal);
   StartCoroutine(Benchmark(panel,(int[])decks[side].Clone()));
  }
  IEnumerator Benchmark(RectTransform panel,int[] recipe){
   Glass(panel,800,692,1416,134);
   var progress=Label(panel,"Starting",800,661,1320,42,White,20,true);
   // Before reductions, include the minimum core that must stay on each Spirit.
   int[] curve=new int[4];
   for(int id=0;id<recipe.Length;id++){
    int cores=db.cards[id].cost+db.cards[id].Minimum;
    curve[Mathf.Clamp((cores-1)/2,0,3)]+=recipe[id];
   }
   Label(panel,"CORE CURVE   /   BEFORE REDUCTION",346,721,466,38,Teal,16,true);
   for(int i=0;i<curve.Length;i++){
    int x=696+221*i;
    Label(panel,new[]{"0–2","3–4","5–6","7+"}[i]+" CORES",x-38,721,136,35,White,15);
    Label(panel,curve[i].ToString(),x+54,721,54,35,Sky,19,true);
   }
   var timer=System.Diagnostics.Stopwatch.StartNew();
   int wins=0,turns=0;var stuck=new int[recipe.Length];
   for(int i=0;i<4;i++){
    var opponent=db.Recipe(i);
    int row=0,y=232+i*103;
    Glass(panel,800,y+35,1416,86);
    Label(panel,Title(i),289,y+35,374,48,White,18,true);
    Box(panel,U("Benchmark/Box",y:y+18),Border);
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
     progress.text="MATCHES   "+count+" / 100        WIN %   "+(100f*wins/count).ToString("0.0")+"%        AVG TURNS   "+(turns/(float)count).ToString("0.0");
    }
   }
   if(System.Linq.Enumerable.Max(stuck)>0)Txt(panel,"MOST LEFT IN HAND   /   "+db.cards[System.Array.IndexOf(stuck,System.Linq.Enumerable.Max(stuck))].title,U("Benchmark/Txt_Training_only_No_rewards_o"),Teal);
  }
 }
}
