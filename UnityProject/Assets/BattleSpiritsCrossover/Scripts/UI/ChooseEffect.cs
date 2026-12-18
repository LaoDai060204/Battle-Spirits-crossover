using UnityEngine;
using System.Collections.Generic;
namespace BattleSpiritsCrossover {
 public sealed partial class Arena {
  void AskEffect(Piece source,bool quick){
   if(duel.Actor!=duel.me||!(quick?duel.CanFlash(source):duel.CanPlay(source))){Choose(source);return;}
   var choices=duel.Choices(source,quick);
   if(choices.Count>1){TargetPage(source,quick,choices,0);return;}
   ApplyEffect(source,quick,choices.Count==1?choices[0]:null);
  }
  void ApplyEffect(Piece source,bool quick,Piece target){
   if(duel.Actor!=duel.me)return;
   if(quick?duel.Flash(source,target):duel.Play(source,target)){
    Close();CastFX(source);
   }
  }
  void TargetPage(Piece source,bool quick,List<Piece> targets,int offset){
   Close();var p=Panel();
   Txt(p,"CHOOSE TARGET    /    "+source.card.title,100,52,1400,83,41,Gold);
   Txt(p,Ability(source.card),116,135,1368,96,27);
   int total=Mathf.Min(5,targets.Count-offset);
   for(int i=0;i<total;i++){
    Piece unit=targets[offset+i];
    Player owner=duel.me.field.Contains(unit)||duel.me.trash.Contains(unit)?duel.me:duel.bot;
    bool trash=owner.trash.Contains(unit);
    float x=800+(i-(total-1)*.5f)*281-116;
    string zone=trash?"TRASH":owner==duel.me?"ALLY":"ENEMY";
    Txt(p,zone+"   #"+(1+(trash?owner.trash:owner.field).IndexOf(unit)),x,233,232,42,24,Teal);
    Face(p,unit.id,x,282,232,false,()=>ApplyEffect(source,quick,unit));
    Txt(p,unit.card.title,x-12,630,256,53,20);
    string stats=trash?"COST "+unit.card.cost:unit.cores+" CORE   /   "+owner.BP(unit)+" BP";
    Txt(p,stats,x-12,688,256,45,20,Gold);
   }
   if(offset>0)Btn("PREVIOUS",108,801,290,65,()=>TargetPage(source,quick,targets,offset-5),false,p);
   if(offset+5<targets.Count)Btn("NEXT",920,801,290,65,()=>TargetPage(source,quick,targets,offset+5),false,p);
   Txt(p,"Select the first target. Additional targets are automatic.",247,744,1106,51,22);
  }
  string Ability(Card card){
   string bonus=duel!=null&&duel.clubPlus?Duel.ClubText(card.code):"";
   return bonus!=""?"CLUB+    "+bonus:card.Rule;
  }
 }
}
