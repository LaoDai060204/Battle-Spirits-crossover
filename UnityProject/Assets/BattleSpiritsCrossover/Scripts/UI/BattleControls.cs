using UnityEngine;
using System.Linq;
namespace BattleSpiritsCrossover {
 public sealed partial class Arena {
  void InPlayPrint(Piece u){
   int id=u.id;
   var tex=CardImage(id);
   float width=748f*tex.width/tex.height;
   var panel=Node(root,"Inspection",25,50,width,778);
   Box(panel,-4,-4,width+8,756,Gold).raycastTarget=true;
   if(flipped)Sleeve(panel,duel.bot.field.Contains(u)||duel.bot.trash.Contains(u)?0:Get("skin"),0,0,width,748);
   else Img(panel,tex,0,0,width,748);
   Btn("ZOOM ART",0,741,176,42,()=>{
    var m=Panel();Art(m,id,55,21,1490,770);
   },false,panel);
   Btn(flipped?"FRONT":"FLIP",175,741,125,42,()=>{flipped=!flipped;Refresh();},false,panel);
   Btn("GLOSSARY",299,741,213,42,()=>{showTerms=!showTerms;Refresh();},showTerms,panel);
   Btn("×",width-45,0,45,41,ClearPick,false,panel);
   if(showTerms){
    Box(panel,6,395,width-12,337,Ink);
    Txt(panel,u.card.title,18,406,width-36,45,23,Gold);
    Txt(panel,Ability(u.card),25,451,width-50,117,20);
    Txt(panel,"BP   /   Battle power. Tied units both fall.\nLV   /   Level depends on cores assigned.\nREST   /   Cannot attack or block while exhausted.\nFLASH   /   Respond before or after a block.",19,576,width-38,144,19,Teal);
   }
  }
  string SkillLine(Piece u){
   switch(u.skill){
    case "challenge":return "A ready defender must block.";
    case "sea":return "First attack can exhaust a rival and ready this Spirit.";
    case "phoenix":return "At Lv2, can deal an extra Life hit after combat.";
    case "fang":return "Attack bonus +2000 BP. At Lv2, draw if holding 5 or fewer.";
    case "rush":case "mono":return u.high?"Lv2 attack bonus +2000 BP.":"Lv2 grants +2000 BP when attacking.";
    case "para":return "Lv2 attack can destroy a Spirit costing 5 or less.";
    case "max":return "Lv2 attack can destroy a Spirit costing 3 or less.";
    case "nurse":return "Lv2 drains a core. Draw if the target is depleted.";
    case "assassin":return "Lv2 can destroy a blocker costing up to 6 when defeated.";
    case "legacy":return "Draw a card when destroyed.";
    default:return "After a block, compare BP. Equal BP destroys both.";
   }
  }
  void EffectPanel(){
   var d=duel;var u=d.pending;
   bool stop=d.blocker!=null;
   var hue=d.active==d.me?Teal:Red;
   var p=Node(root,"Current effect",10,258,338,290);
   Box(p,0,0,338,290,Silver);
   Box(p,3,3,332,284,new Color(.04f,.05f,.065f,.94f));
   Img(p,plate,7,6,324,35,hue);
   Txt(p,stop?"EFFECT   /   BLOCK":"EFFECT   /   ATTACK",12,5,314,35,21,Ink);
   Txt(p,u.card.title,14,46,310,48,21,Gold);
   Txt(p,d.Power+" BP",15,95,308,38,29);
   Box(p,18,135,302,1,Silver);
   string result=stop?d.blocker.card.title+"\n"+d.Defense+" BP\n"+(d.Power>d.Defense?"Attacker leads":d.Power==d.Defense?"Equal power":"Defender leads"):
    d.window==2?(d.Forced?"Block required":"Block or lose 1 Life"):SkillLine(u);
   Txt(p,result,15,138,308,103,21);
   Txt(p,d.flash?"FLASH    /    "+(d.priority==d.me?"YOUR MOVE":"CPU"):d.window==2?"DEFENSE":"RESOLVING",14,244,310,38,19,hue);
  }
  Piece[] Options(bool blocking)=>blocking?duel.me.field.Where(duel.Ready).ToArray():duel.me.hand.Where(duel.CanFlash).ToArray();
  void Reactions(bool blocking){
   var list=Options(blocking);if(list.Length==0)return;
   candidate=CardRail.Index(candidate,list.Length);
   int at=System.Array.IndexOf(list,focus);
   if(at>=0)candidate=at;
   Box(root,0,623,1600,216,new Color(.025f,.028f,.034f,.94f)).raycastTarget=true;
   Box(root,0,621,1600,3,Teal);
   Txt(root,blocking?"CHOOSE A BLOCKER":"FLASH RESPONSE",558,626,561,32,21,Teal);
   int start=Mathf.Clamp(candidate-2,0,Mathf.Max(0,list.Length-5));
   int count=Mathf.Min(5,list.Length);
   for(int j=0;j<count;j++){
    int k=j+start;
    var u=list[k];float x=1030+(j-(count-1)*.5f)*144-52;
    if(candidate==k&&(focus==null||focus==u))Box(root,x-5,656,115,181,Gold);
    Face(root,u.id,x,661,105,false,()=>{candidate=k;Choose(u);});
    Img(root,plate,x,794,105,35,Ink);
    Txt(root,blocking?duel.me.BP(u)+" BP":"COST "+duel.me.Fee(u),x,794,105,35,18,White);
   }
   if(list.Length>1){
    Btn("<",565,694,75,85,()=>Cycle(list,-1));
    Btn(">",1453,694,75,85,()=>Cycle(list,1));
   }
  }
  void Cycle(Piece[] list,int amount){
   candidate=CardRail.Index(candidate+amount,list.Length);
   focus=list[candidate];flipped=showTerms=false;Refresh();
  }
  void Commands(bool control,bool blocking,bool prompt){
   var d=duel;var u=focus;
   Box(root,0,835,1600,65,new Color(.026f,.03f,.036f,.99f)).raycastTarget=true;
   Box(root,0,834,1600,2,Silver);
   Btn("MENU",8,843,153,49,Pause);
   if(u!=null){
    Btn("ZOOM",164,843,161,49,()=>ReadPrint(u.id));
    Btn("CLOSE",328,843,163,49,ClearPick);
   }else Btn("SHOW SYMBOLS",166,843,319,49,()=>{symbols=!symbols;Refresh();},symbols);
   if(prompt){
    var list=Options(blocking);
    Btn(hideTray?"OPTIONS":"VIEW FIELD",498,843,222,49,()=>{hideTray=!hideTray;ClearPick();});
    if(list.Length>0){
     var choice=u??list[CardRail.Index(candidate,list.Length)];
     if((!hideTray||u!=null)&&list.Contains(choice)){
      Btn(blocking?"CONFIRM BLOCK":"USE FLASH",723,843,296,49,()=>{
       if(blocking){if(d.Defend(choice)){next=Time.unscaledTime+.42f;ClearPick();}}
       else AskEffect(choice,true);
      },true);
     }
     if(!hideTray)Btn("SWITCH",1024,843,217,49,()=>Cycle(list,1));
    }
    if(!blocking||!d.Forced)Btn(blocking?"TAKE HIT":"PASS",1245,843,344,49,()=>{
     if(blocking)d.Defend(null);else d.Pass();
     next=Time.unscaledTime+.32f;ClearPick();
    });
    return;
   }
   if(control&&d.window==0&&d.active==d.me){
    if(u!=null&&d.CanPlay(u))Btn("PLAY   /   "+(d.me.Fee(u)+u.card.Minimum),511,843,310,49,()=>AskEffect(u,false),true);
    else if(u!=null&&d.CanAttack(u))Btn("ATTACK",511,843,310,49,()=>{
     if(d.Declare(u)){next=Time.unscaledTime+.6f;ClearPick();}
    },true);
    else if(u!=null&&!d.attack&&d.me.field.Contains(u)){
     if(d.CanRecycle(u))Btn("RECYCLE",920,843,250,49,()=>{if(d.Recycle(u))ClearPick();},true);
     if(u.cores<u.card.level&&d.me.reserve>0)Btn("+ CORE",500,843,197,49,()=>{d.Core(u,1);Refresh();});
     if(u.cores>0)Btn(u.cores==u.card.Minimum?"RECALL":"- CORE",704,843,205,49,()=>RemoveCore(u));
    }else if(u!=null&&d.me.hand.Contains(u)){
     Txt(root,d.attack?"Main Step only":d.me.field.Count>=20&&u.card.kind!="Magic"?"Field full":"Need "+(d.me.Fee(u)+u.card.Minimum)+" cores",507,843,405,49,20,Gold);
    }else if(u==null)Txt(root,d.attack?"Choose a ready Spirit":"Select a card or drag it to your field",503,842,649,49,20);
    Btn(d.turn==1||d.attack?"END TURN":"ATTACK STEP",1214,843,374,49,()=>{
     if(d.turn==1||d.attack)d.End();else d.attack=true;
     next=Time.unscaledTime+.48f;ClearPick();
    },true);
   }else Txt(root,u==null?"RESOLVING":"Close card to resume",572,843,724,49,22,Teal);
  }
  void RemoveCore(Piece u){
   if(u.cores!=u.card.Minimum){duel.Core(u,-1);Refresh();return;}
   var p=Panel();Txt(p,"Deplete "+u.card.title+" and send it to Trash?",230,280,1140,130,34);
   Btn("CONFIRM",548,493,503,74,()=>{duel.Core(u,-1);ClearPick();},true,p);
  }
 }
}
