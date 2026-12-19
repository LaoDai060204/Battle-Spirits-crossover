using System;
using System.Collections.Generic;
using System.Linq;
namespace BattleSpiritsCrossover {
 public static class PackRules {
  public const int Size=5,Price=300,Guarantee=10,Rate=5;
  public static bool Rare(Card c)=>c.code.Contains("-X")||c.code.Contains("-CX");
  public static int[] Draw(Card[] cards,int side,int count,ref int pity,Func<int,int> random){
   if(count!=1&&count!=5)throw new ArgumentOutOfRangeException(nameof(count));
   var ids=Enumerable.Range(0,cards.Length).Where(i=>cards[i].side==side).ToArray();
   var rare=ids.Where(i=>Rare(cards[i])).ToArray();
   var common=ids.Where(i=>!Rare(cards[i])).ToArray();
   if(rare.Length==0||common.Length==0)return Array.Empty<int>();
   int progress=Math.Min(Guarantee-1,Math.Max(0,pity));
   var result=new List<int>();
   for(int j=0;j<count;j++){
    bool found=false;
    for(int i=0;i<Size;i++){
     bool hit=random(100)<Rate||(!found&&progress==Guarantee-1&&i==Size-1);
     var pool=hit?rare:common;
     result.Add(pool[random(pool.Length)]);
     found|=hit;
    }
    progress=found?0:progress+1;
   }
   pity=progress;
   return result.ToArray();
  }
 }
}
