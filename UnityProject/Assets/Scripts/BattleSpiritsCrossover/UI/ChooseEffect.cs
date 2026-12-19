using UnityEngine;
using System.Collections.Generic;
namespace BattleSpiritsCrossover {
 public sealed partial class Arena {
  void ApplyEffect(Piece source,bool quick,Piece target,Piece[] group=null){
   if(duel.Actor!=duel.me)return;
   bool ok=false;
   ResolveInput(()=>ok=quick?duel.Flash(source,target):duel.Play(source,target,skipClub,group),()=>{
   duel.me.keepSoul=false;
   if(ok){
    undoCost=null;
    Close();CastFX(source);
   }else{CancelPayment();Close();Refresh();}
   });
  }
  void TargetPage(Piece source,bool quick,List<Piece> targets,int offset){
   Close();var p=Panel();
   Txt(p,"CHOOSE TARGET    /    "+source.card.title,U("TargetPicker/Txt_CHOOSE_TARGET"),Gold);
   Txt(p,Ability(source.card),U("TargetPicker/Txt_Abilitysourcecard"));
   var ray=Node(p,"Choose path",U("Battle/Node_Attack_path")).GetComponent<AttackPath>();
   var origin=Mini(p,source.id,124,151,104);
   origin.gameObject.AddComponent<CanvasGroup>().blocksRaycasts=false;
   ray.raycastTarget=false;ray.source=new Vector2(124,151);ray.hue=Teal;
   StartCoroutine(TrackTarget(ray,p));
   if(!quick&&(source.skill=="revive"||source.skill=="rush"||duel.clubPlus&&!string.IsNullOrEmpty(source.card.clubSkill)))
    ActionKey(p,"SKIP",621,835,226,()=>{skipClub=true;ApplyEffect(source,false,null);});
   int total=Mathf.Min(5,targets.Count-offset);
   for(int i=0;i<total;i++){
    Piece unit=targets[offset+i];
    Player owner=duel.me.field.Contains(unit)||duel.me.trash.Contains(unit)?duel.me:duel.bot;
    bool trash=owner.trash.Contains(unit);
    float x=800+(i-(total-1)*.5f)*281-116;
    string zone=trash?"TRASH":owner==duel.me?"ALLY":"ENEMY";
    Txt(p,zone+"   #"+(1+(trash?owner.trash:owner.field).IndexOf(unit)),U("TargetPicker/Txt",x:x),Teal);
    Face(p,unit.id,U("TargetPicker/Face",x:x),false,()=>ApplyEffect(source,quick,unit));
    Txt(p,unit.card.title,U("TargetPicker/Txt_unitcardtitle",x:x-12));
    string stats=trash?"COST "+unit.card.cost:unit.cores+" CORE   /   "+owner.BP(unit)+" BP";
    Txt(p,stats,U("TargetPicker/Txt_stats",x:x-12),Gold);
   }
   ray.transform.SetAsLastSibling();
   if(offset>0)Btn("PREVIOUS",U("TargetPicker/Btn_PREVIOUS"),()=>TargetPage(source,quick,targets,offset-5),false,p);
   if(offset+5<targets.Count)Btn("NEXT",U("TargetPicker/Btn_NEXT"),()=>TargetPage(source,quick,targets,offset+5),false,p);
   Txt(p,"Select a target. Further choices follow when needed.",U("TargetPicker/Txt_Select_the_first_target_Ad"));
  }
  System.Collections.IEnumerator TrackTarget(AttackPath ray,RectTransform parent){
   while(parent&&parent==modal&&ray){ray.destination=StagePointer();yield return null;}
  }
  string Ability(Card card){
   string bonus=duel!=null&&duel.clubPlus?(card.clubText??""):"";
   return bonus!=""?"CLUB+    "+bonus:card.Rule;
  }
 }
}
