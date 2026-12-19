using UnityEngine;
using System.Linq;
namespace BattleSpiritsCrossover {
 public sealed partial class Arena {
  void InPlayPrint(Piece u){
   int id=u.id;
   var tex=CardImage(id);
   float width=748f*tex.width/tex.height;
   var panel=Node(root,"Inspection",U("Inspection/Node_Inspection",w:width));
   Box(panel,U("Inspection/Box",w:width+8),Gold).raycastTarget=true;
   if(flipped)Sleeve(panel,duel.bot.field.Contains(u)||duel.bot.trash.Contains(u)?0:Look("skin"),U("Inspection/Sleeve",w:width));
   else Img(panel,tex,U("Inspection/Img_tex",w:width));
   Btn("ZOOM ART",U("Inspection/Btn_ZOOM_ART"),()=>{
    var m=Panel();Art(m,id,U("Inspection/Art"));
   },false,panel);
   Btn(flipped?"FRONT":"FLIP",U("Inspection/Btn_FRONT"),()=>{flipped=!flipped;Refresh();},false,panel);
   Btn("GLOSSARY",U("Inspection/Btn_GLOSSARY"),()=>{showTerms=!showTerms;Refresh();},showTerms,panel);
   Btn("×",U("Inspection/Btn",x:width-45),ClearPick,false,panel);
   if(showTerms){
    Box(panel,U("Inspection/Box__2",w:width-12),Ink);
    Txt(panel,u.card.title,U("Inspection/Txt_ucardtitle",w:width-36),Gold);
    Txt(panel,Ability(u.card),U("Inspection/Txt_Abilityucard",w:width-50));
    Txt(panel,"BP   /   Battle power. Tied units both fall.\nLV   /   Level depends on cores assigned.\nREST   /   Cannot attack or block while exhausted.\nFLASH   /   Respond before or after a block.",U("Inspection/Txt_BP_Battle_power_Tied",w:width-38),Teal);
   }
  }
  string SkillLine(Piece u){
   switch(u.skill){
    case "challenge":return "A ready defender must block.";
    case "drain3":return u.high&&duel.active.depletedEnemy?"Direct hit deals +1 Life damage.":"Lv2 bonus requires depletion this turn.";
    case "sea":return "Once per turn, exhaust a rival and refresh a Spirit.";
    case "phoenix":return "At Lv2, can deal an extra Life hit after combat.";
    case "fang":return "Attack bonus +2000 BP. At Lv2, draw if holding 5 or fewer.";
    case "rush":case "mono":return u.high?"Lv2 attack bonus +2000 BP.":"Lv2 grants +2000 BP when attacking.";
    case "para":return "Lv2 attack can destroy a Spirit costing 5 or less.";
    case "max":return "Lv2 attack can destroy a Spirit costing 3 or less.";
    case "nurse":return "Lv2 drains an ordinary core. Draw if the target is depleted.";
    case "assassin":return "Lv2 can destroy a blocker costing up to 6 when defeated.";
    case "legacy":return "Draw a card when destroyed.";
    default:return "After a block, compare BP. Equal BP destroys both.";
   }
  }
  void EffectPanel(){
   var d=duel;var u=d.pending;
   bool stop=d.blocker!=null;
   var hue=d.active==d.me?Teal:Red;
   var p=Node(root,"Current effect",U("EffectPanel/Node_Current_effect"));
   Box(p,U("EffectPanel/Box"),Silver);
   Box(p,U("EffectPanel/Box__2"),new Color(.04f,.05f,.065f,.94f));
   Img(p,plate,U("EffectPanel/Img_plate"),hue);
   Txt(p,stop?"EFFECT   /   BLOCK":"EFFECT   /   ATTACK",U("EffectPanel/Txt_EFFECT_BLOCK"),Ink);
   Txt(p,u.card.title,U("EffectPanel/Txt_ucardtitle"),Gold);
   Txt(p,d.Power+" BP",U("EffectPanel/Txt_BP"));
   Box(p,U("EffectPanel/Box__3"),Silver);
   string result=stop?d.blocker.card.title+"\n"+d.Defense+" BP\n"+(d.Power>d.Defense?"Attacker leads":d.Power==d.Defense?"Equal power":"Defender leads"):
    d.window==2?(d.Forced?"Block required":"Block or lose 1 Life"):SkillLine(u);
   Txt(p,result,U("EffectPanel/Txt_result"));
   Txt(p,d.flash?"FLASH    /    "+(d.priority==d.me?"YOUR MOVE":"CPU"):d.window==2?"DEFENSE":"RESOLVING",U("EffectPanel/Txt_FLASH"),hue);
  }
  Piece[] Options(bool blocking)=>blocking?duel.me.field.Where(duel.Ready).ToArray():duel.me.hand.Where(FlashPayable).Concat(duel.me.field.Where(duel.CanNest)).ToArray();
  void Reactions(bool blocking){
   var list=Options(blocking);if(list.Length==0)return;
   candidate=CardRail.Index(candidate,list.Length);
   int at=System.Array.IndexOf(list,focus);
   if(at>=0)candidate=at;
   Box(root,U("Reactions/Box"),new Color(.025f,.028f,.034f,.94f)).raycastTarget=true;
   Box(root,U("Reactions/Box__2"),Teal);
   Txt(root,blocking?"CHOOSE A BLOCKER":"FLASH RESPONSE",U("Reactions/Txt_CHOOSE_A_BLOCKER"),Teal);
   int start=Mathf.Clamp(candidate-2,0,Mathf.Max(0,list.Length-5));
   int count=Mathf.Min(5,list.Length);
   for(int j=0;j<count;j++){
    int k=j+start;
    var u=list[k];float x=1030+(j-(count-1)*.5f)*144-52;
    Box(root,U("Reactions/Box__3",x:x-5),candidate==k?Gold:Teal);
    Face(root,u.id,U("Reactions/Face",x:x),false,()=>{candidate=k;Choose(u);});
    Img(root,plate,U("Reactions/Img_plate",x:x),Ink);
    Txt(root,blocking?duel.me.BP(u)+" BP":duel.CanNest(u)?"REFRESH":"COST "+duel.me.Quote(u,true).fee,U("Reactions/Txt_BP",x:x),White);
   }
   if(list.Length>1){
    Btn("<",U("Reactions/Btn"),()=>Cycle(list,-1));
    Btn(">",U("Reactions/Btn__2"),()=>Cycle(list,1));
   }
  }
  void Cycle(Piece[] list,int amount){
   candidate=CardRail.Index(candidate+amount,list.Length);
   focus=list[candidate];flipped=showTerms=false;Refresh();
  }
  void AttackPrompt(Piece source,int offset=0){
   var d=duel;
   void Commit(Piece target,bool skip){
    Close();
    ResolveInput(()=>d.Declare(source,target,skip),()=>{next=Time.unscaledTime+.6f;ClearPick();});
   }
   if(!d.AttackOption(source)){Commit(null,false);return;}
   Close();var p=Panel();
   MediaLabel(p,"CLUB+    /    "+source.card.title,800,115,1220,70,Gold);
   MediaLabel(p,source.card.clubText??"",800,207,1150,88,White);
   if(source.card.clubSkill=="attackBoost"){
    Mini(p,source.id,800,460,220);
    ActionKey(p,"APPLY BOOST",800,688,360,()=>Commit(null,false),true);
   }else{
    var targets=d.other.field.Where(x=>d.AttackTarget(source,x)).ToArray();
    int count=Mathf.Min(5,targets.Length-offset);
    for(int i=0;i<count;i++){
     var unit=targets[offset+i];int x=800+(2*i-count+1)*137;
     Mini(p,unit.id,x,454,210,()=>Commit(unit,false));
     MediaLabel(p,"#"+(1+d.other.field.IndexOf(unit))+"   "+d.other.BP(unit)+" BP",x,644,240,44,Teal);
    }
    if(offset>0)ActionKey(p,"PREVIOUS",368,767,245,()=>AttackPrompt(source,offset-5));
    if(offset+count<targets.Length)ActionKey(p,"NEXT",1225,767,245,()=>AttackPrompt(source,offset+5));
    var origin=Mini(p,source.id,135,142,104);
    origin.gameObject.AddComponent<CanvasGroup>().blocksRaycasts=false;
    var ray=Node(p,"Attack target",U("Battle/Node_Attack_path")).GetComponent<AttackPath>();
    ray.raycastTarget=false;ray.source=new Vector2(135,142);ray.hue=Gold;
    StartCoroutine(TrackTarget(ray,p));
   }
   ActionKey(p,"SKIP",800,767,282,()=>Commit(null,true));
  }
  void Commands(bool control,bool blocking,bool prompt){
   var d=duel;var u=focus;
   Box(root,U("Commands/Box"),new Color(.026f,.03f,.036f,.99f)).raycastTarget=true;
   Box(root,U("Commands/Box__2"),Silver);
   Btn("MENU",U("Commands/Btn_MENU"),Pause);
   if(u!=null){
    Btn("ZOOM",U("Commands/Btn_ZOOM"),()=>ReadPrint(u.id));
    Btn("CLOSE",U("Commands/Btn_CLOSE"),ClearPick);
   }else Btn("SHOW SYMBOLS",U("Commands/Btn_SHOW_SYMBOLS"),()=>{symbols=!symbols;Refresh();},symbols);
   if(prompt){
    var list=Options(blocking);
    Btn(hideTray?"OPTIONS":"VIEW FIELD",U("Commands/Btn_OPTIONS"),()=>{hideTray=!hideTray;ClearPick();});
    if(list.Length>0){
     var choice=u??list[CardRail.Index(candidate,list.Length)];
     if((!hideTray||u!=null)&&list.Contains(choice)){
      Btn(blocking?"CONFIRM BLOCK":"USE FLASH",U("Commands/Btn_CONFIRM_BLOCK"),()=>{
       if(blocking){ResolveInput(()=>d.Defend(choice),()=>{next=Time.unscaledTime+.42f;ClearPick();});}
       else if(d.CanNest(choice))PickOne("FLASH   /   Refresh an Armored Fish",d.NestTargets(choice),target=>{if(d.NestFlash(choice,target))ClearPick();});
       else AskEffect(choice,true);
      },true);
     }
     if(!hideTray)Btn("SWITCH",U("Commands/Btn_SWITCH"),()=>Cycle(list,1));
    }
    if(!blocking||!d.Forced)Btn(blocking?"TAKE HIT":"PASS",U("Commands/Btn_TAKE_HIT"),()=>{
     if(blocking)d.Defend(null);else d.Pass();
     next=Time.unscaledTime+.32f;ClearPick();
    });
    return;
   }
   if(control&&d.window==0&&d.active==d.me){
    if(u!=null&&Payable(u))Btn("PLAY   /   "+(d.me.Quote(u,false).fee+u.card.Minimum),U("Commands/Btn_PLAY"),()=>AskEffect(u,false),true);
    else if(u!=null&&d.CanAttack(u))Btn("ATTACK",U("Commands/Btn_ATTACK"),()=>AttackPrompt(u),true);
    else if(u!=null&&!d.attack&&d.me.field.Contains(u)){
     if(d.ConversionTargets(u).Any())Btn("EX SYMBOL",U("Commands/Btn_RECYCLE"),()=>PickOne("ASTER   /   Convert a purple Spirit in Trash",d.ConversionTargets(u),target=>{if(d.ConvertSymbol(u,target))ClearPick();}),true);
     else if(d.CanRecycle(u))Btn("RECYCLE",U("Commands/Btn_RECYCLE"),()=>PickOne("RECYCLE   /   Send to deck bottom",d.ReefTargets(),target=>{if(d.Recycle(u,target))ClearPick();}),true);
     else if(d.CanChange(u))Btn("F-CHANGE",U("Commands/Btn_RECYCLE"),()=>ResolveInput(()=>d.ChangeForm(u),ClearPick),true);
     if(u.cores<u.card.MaxCores&&d.me.reserve>0)Btn("+ CORE",U("Commands/Btn_CORE"),()=>CoreOptions(u));
     if(u.cores>0)Btn(u.cores==u.card.Minimum?"RECALL":"- CORE",U("Commands/Btn_RECALL"),()=>RemoveCore(u));
    }else if(u!=null&&d.me.hand.Contains(u)){
     Txt(root,d.attack?"Main Step only":d.me.field.Count>=20&&u.card.kind!="Magic"?"Field full":"Need "+(d.me.Quote(u,false).fee+u.card.Minimum)+" cores",U("Commands/Txt_Main_Step_only"),Gold);
    }else if(u==null)Txt(root,d.attack?"Choose a ready Spirit":"Select a card or drag it to your field",U("Commands/Txt_Choose_a_ready_Spirit"));
    Btn(d.turn==1||d.attack?"END TURN":"ATTACK STEP",U("Commands/Btn_END_TURN"),()=>{
     ResolveInput(()=>{if(d.turn==1||d.attack)d.End();else d.attack=true;},()=>{next=Time.unscaledTime+.48f;ClearPick();});
    },true);
   }else Txt(root,u==null?"RESOLVING":"Close card to resume",U("Commands/Txt_RESOLVING"),Teal);
  }
  System.Collections.IEnumerator Blink(UnityEngine.UI.Text warning){
   while(warning){warning.color=Color.Lerp(Red,White,.43f+.43f*Mathf.Sin(Time.unscaledTime*8));yield return null;}
  }
  void RemoveCore(Piece u){
   if(u.cores>1&&duel.me.soulHost==u){
    var panel=Panel();
    MediaLabel(panel,"RETURN A CORE   /   "+u.card.title,800,302,1160,70,Gold);
    ActionKey(panel,"ORDINARY CORE",800,437,456,()=>{duel.Core(u,-1,true);Close();Refresh();});
    ActionKey(panel,"SOUL CORE",800,546,456,()=>{duel.Core(u,-1);Close();Refresh();},true);return;
   }
   if(u.cores!=u.card.Minimum){duel.Core(u,-1);Refresh();return;}
   var p=Panel();var warn=Txt(p,"LAST CORE   /   Send "+u.card.title+" to Trash?",U("RemoveCore/Txt_Deplete"),Red);
   StartCoroutine(Blink(warn));
   Btn("CONFIRM",U("RemoveCore/Btn_CONFIRM"),()=>{if(duel.Core(u,-1))PlayCue(ClubCue.Core,.42f,.8f);ClearPick();},true,p);
  }
 }
}
