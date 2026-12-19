using System.Linq;
using System.Collections.Generic;
using UnityEngine;
namespace BattleSpiritsCrossover {
 public sealed partial class Arena {
  bool keepSoul,skipClub;
  int Surplus()=>duel.me.field.Where(x=>x!=duel.me.soulHost).Sum(x=>Mathf.Max(0,x.cores-x.card.Minimum));
  bool Payable(Piece u){
   var d=duel;
   return d.CanPlay(u)||!d.over&&!d.attack&&d.active==d.me&&d.me.hand.Contains(u)&&
    (u.card.kind=="Magic"||d.me.field.Count<20)&&d.me.reserve+Surplus()>=d.me.Fee(u)+u.card.Minimum;
  }
  void AskEffect(Piece source,bool quick){
   if(quiz!=null)return;
   if(duel.Actor!=duel.me||!(quick?duel.CanFlash(source):Payable(source))){Choose(source);return;}
   ConfirmCost(source,quick,false);
  }
  void ConfirmCost(Piece u,bool quick,bool useSoul){
   Close();var p=Panel();var me=duel.me;
   int limit=me.reserve+(quick?0:Surplus());
   int baseCost=Mathf.Max(0,u.card.cost-Mathf.Min(u.card.reduce,me.field.Count(x=>x.card.side==u.card.side)));
   bool forced=me.soul&&baseCost+u.card.Minimum>=limit;
   bool option=me.soul&&!forced&&(u.card.SoulMagic||u.skill=="lum"||u.skill=="raraia");
   keepSoul=me.soul&&!forced&&!(option&&useSoul);
   int fee=keepSoul?baseCost:me.Fee(u);
   int need=fee+u.card.Minimum;
   int borrow=Mathf.Max(0,need+(keepSoul?1:0)-me.reserve);
   MediaLabel(p,u.card.title,800,199,1200,84,Gold);
   MediaLabel(p,"COST "+u.card.cost+"  >  "+fee+"     /     PLACE "+u.card.Minimum+" CORE",800,317,1110,64,White);
   MediaLabel(p,"RESERVE "+(need-borrow)+"    +    SPARE FIELD CORES "+borrow,800,396,1060,50,Teal);
   if(option)ActionKey(p,(useSoul?"[X]":"[ ]")+" USE SOUL CORE",800,495,454,()=>ConfirmCost(u,quick,!useSoul),useSoul);
   else MediaLabel(p,forced?"SOUL CORE REQUIRED":"STANDARD CORES",800,494,747,56,forced?Gold:White);
   ActionKey(p,"CONFIRM",800,610,390,()=>{
    Close();skipClub=false;
    var returned=new List<Piece>();
    foreach(var unit in me.field.ToArray()){
     if(unit==me.soulHost)continue;
     while(returned.Count<borrow&&unit.cores>unit.card.Minimum&&duel.Core(unit,-1))returned.Add(unit);
    }
    payment=returned;
    if(returned.Count!=borrow){CancelPayment();Notice("Insufficient spare cores");return;}
    me.keepSoul=keepSoul;
    var choices=duel.Choices(u,quick);
    if(keepSoul&&u.skill=="lum")choices.RemoveAll(x=>duel.bot.BP(x)>3000);
    bool optional=duel.clubPlus&&!quick&&!string.IsNullOrEmpty(u.card.clubSkill)&&choices.Count>0;
    if(choices.Count>1||optional){TargetPage(u,quick,choices,0);return;}
    ApplyEffect(u,quick,choices.Count==1?choices[0]:null);
   },true);
  }
  List<Piece> payment;
  void CancelPayment(){
   if(payment==null)return;
   duel.me.keepSoul=false;
   foreach(var unit in payment)duel.Core(unit,1);
   payment=null;
  }
 }
}
