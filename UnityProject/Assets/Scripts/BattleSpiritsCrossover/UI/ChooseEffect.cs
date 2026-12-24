using UnityEngine;
using System.Collections.Generic;
namespace BattleSpiritsCrossover {
 public sealed partial class Arena {
  void ApplyEffect(Piece source,bool quick,Piece target,Piece[] group=null){
   if(page!="Battle"||choosing||undoCost==null)return;
   if(!duel.AwaitingPlayer||duel.PendingChoice||!duel.me.hand.Contains(source)){CancelPayment();Close();Refresh();return;}
   bool ok=false;
   ResolveInput(()=>ok=quick?duel.Flash(source,target):duel.Play(source,target,skipClub,group),()=>{
   duel.me.keepSoul=false;skipClub=false;
   if(ok){
    undoCost=null;
    Close();CastFX(source);
   }else{CancelPayment();Close();Refresh();}
   });
  }
  void TargetBanner(RectTransform panel,string title){
   var shade=panel.Find("Box");
   if(shade&&shade.TryGetComponent<UnityEngine.UI.RawImage>(out var veil))veil.color=new Color(.043f,.071f,.125f,.45f);
   Glass(panel,800,450,1510,774);
   Tile(panel,800,66,1510,2,Teal);
   Tile(panel,800,101,1110,55,Gold,plate);
   Tile(panel,800,101,1102,51,new Color(.015f,.18f,.20f),plate);
   Label(panel,title,800,101,995,51,White,24,true);
  }
  void TargetPage(Piece source,bool quick,List<Piece> targets,int offset){
   Close();var p=Panel();
   TargetBanner(p,"CHOOSE TARGET    /    "+source.card.title);
   Label(p,Ability(source.card),800,181,1160,96,White,17);
   Node(p,"Choose path",U("Battle/Node_Attack_path")).TryGetComponent<AttackPath>(out var ray);
   var origin=Mini(p,source.id,124,151,104);
   var group=EnsureUI<CanvasGroup>(origin);
   if(group)group.blocksRaycasts=false;
   if(ray){
    ray.raycastTarget=false;ray.source=new Vector2(124,151);ray.hue=Gold;
    StartCoroutine(TrackTarget(ray,p));
   }
   if(!quick&&(source.skill=="revive"||source.skill=="rush"||duel.clubPlus&&!string.IsNullOrEmpty(source.card.clubSkill)))
    ActionKey(p,"SKIP",621,835,226,()=>{if(!p||modal!=p)return;skipClub=true;ApplyEffect(source,false,null);});
   int total=Mathf.Min(5,targets.Count-offset);
   for(int i=0;i<total;i++){
    Piece unit=targets[offset+i];
    Player owner=duel.me.field.Contains(unit)||duel.me.trash.Contains(unit)?duel.me:duel.bot;
    bool trash=owner.trash.Contains(unit);
    float x=800+(i-(total-1)*.5f)*281-116;
    string zone=trash?"TRASH":owner==duel.me?"ALLY":"ENEMY";
    Txt(p,zone+"   #"+(1+(trash?owner.trash:owner.field).IndexOf(unit)),U("TargetPicker/Txt",x:x),Teal);
    Tile(p,(int)x+116,451,238,345,Gold);
    Face(p,unit.id,U("TargetPicker/Face",x:x),false,()=>{if(p&&modal==p)ApplyEffect(source,quick,unit);});
    Txt(p,unit.card.title,U("TargetPicker/Txt_unitcardtitle",x:x-12));
    string stats=trash?"COST "+unit.card.cost:unit.cores+" CORE   /   "+owner.BP(unit)+" BP";
    Txt(p,stats,U("TargetPicker/Txt_stats",x:x-12),Gold);
   }
   if(ray)ray.transform.SetAsLastSibling();
   if(offset>0)Btn("PREVIOUS",U("TargetPicker/Btn_PREVIOUS"),()=>TargetPage(source,quick,targets,offset-5),false,p);
   if(offset+5<targets.Count)Btn("NEXT",U("TargetPicker/Btn_NEXT"),()=>TargetPage(source,quick,targets,offset+5),false,p);
   Txt(p,"Select a target. Further choices follow when needed.",U("TargetPicker/Txt_Select_the_first_target_Ad"));
  }
  System.Collections.IEnumerator TrackTarget(AttackPath ray,RectTransform parent){
   ray.tracking=true;
   ray.destination=StagePointer();
   while(parent&&parent==modal&&parent.gameObject.activeInHierarchy&&ray&&ray.isActiveAndEnabled){
    ray.destination=Vector2.Lerp(ray.destination,StagePointer(),1-Mathf.Exp(-48*Time.unscaledDeltaTime));
    yield return null;
   }
   if(ray){ray.tracking=false;ray.enabled=false;}
  }
  string Ability(Card card){
   string bonus=duel!=null&&duel.clubPlus?(card.clubText??""):"";
   return bonus!=""?"CLUB+    "+bonus:card.Rule;
  }
 }
}
