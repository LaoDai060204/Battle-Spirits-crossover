using System.Linq;
using System.Collections.Generic;
using UnityEngine;
namespace BattleSpiritsCrossover {
 public sealed partial class Arena {
  bool skipClub;
  int Surplus()=>duel.me.SpareCores;
  bool Payable(Piece u){
   var d=duel;
   return d.CanPlay(u)||!d.over&&!d.attack&&d.active==d.me&&d.me.hand.Contains(u)&&
    (u.card.kind=="Magic"||d.me.field.Count<20)&&d.me.reserve+Surplus()>=d.me.Fee(u)+u.card.Minimum;
  }
  void AskEffect(Piece source,bool quick){
   if(quiz!=null)return;
   if(duel.Actor!=duel.me||!(quick?duel.CanFlash(source):Payable(source))){Choose(source);return;}
   var pool=duel.me.Candidates(source).ToList();
   if(pool.Count>0){
    var chosen=duel.me.Suggested(source).ToList();
    SelectCards("SUCCESSION    /    Choose EX cards to remove",pool,chosen,source.card.reduce,0,0,()=>{
     if(duel.me.SelectEx(source,chosen))ConfirmCost(source,quick,false);
    });
   }else ConfirmCost(source,quick,false);
  }
  // Keep physical copies separate even when two cards have the same code.
  void SelectCards(string title,List<Piece> pool,List<Piece> chosen,int max,int min,int offset,System.Action done){
   Close();var p=Panel();
   MediaLabel(p,title,800,122,1250,60,Gold);
   MediaLabel(p,"SELECTED    "+chosen.Count+" / "+max+"      PAGE    "+(1+offset/6)+" / "+((pool.Count+5)/6),800,196,920,54,Teal);
   void Redraw(int first)=>SelectCards(title,pool,chosen,max,min,first,done);
   for(int i=offset;i<Mathf.Min(offset+6,pool.Count);i++){
    int x=800+(i-offset)*232-(Mathf.Min(6,pool.Count-offset)-1)*116;
    var unit=pool[i];
    bool on=chosen.Contains(unit);
    void Toggle(){
     if(!chosen.Remove(unit)){
      if(max==1)chosen.Clear();
      if(chosen.Count<max)chosen.Add(unit);
     }
     Redraw(offset);
    }
    var face=Face(p,unit.id,U("TargetPicker/Face"),false,Toggle);
    PlaceUI(face,x,391,196,282);
    string side=duel.bot.field.Contains(unit)?"FOE":duel.me.field.Contains(unit)?"ALLY":duel.me.hand.Contains(unit)?"HAND":"TRASH";
    MediaLabel(p,side+"   "+unit.card.title,x,574,211,70,White);
    ActionKey(p,on?"SELECTED":"CHOOSE",x,655,200,Toggle,on);
   }
   if(offset>0)ActionKey(p,"PREVIOUS",320,759,260,()=>Redraw(offset-6));
   if(offset+6<pool.Count)ActionKey(p,"NEXT",1280,759,260,()=>Redraw(offset+6));
   if(chosen.Count>=min)ActionKey(p,chosen.Count==0?"CONTINUE WITHOUT":"CONTINUE",800,759,382,done,true);
  }
  void PickOne(string title,IEnumerable<Piece> pool,System.Action<Piece> done){
   var chosen=new List<Piece>();
   SelectCards(title,pool.ToList(),chosen,1,1,0,()=>{Close();done(chosen[0]);});
  }
  void CoreOptions(Piece unit){
   if(!duel.me.soul){duel.Core(unit,1);Refresh();return;}
   var p=Panel();
   MediaLabel(p,"PLACE CORE    /    "+unit.card.title,800,300,1100,62,Gold);
   if(duel.me.reserve>1)ActionKey(p,"NORMAL CORE",800,426,460,()=>{Close();duel.Core(unit,1);Refresh();});
   ActionKey(p,unit.card.releaseLv2?"SOUL CORE    /    LV2":"SOUL CORE",800,538,460,()=>{Close();duel.PlaceSoul(unit);Refresh();},true);
  }
  void ConfirmCost(Piece u,bool quick,bool useSoul){
   Close();var p=Panel();var me=duel.me;
   var (fee,borrow,keepSoul,forced,option)=me.Quote(u,quick,useSoul);
   bool fromHost=me.CanPayFromHost(u)&&!keepSoul;
   int need=(fromHost?0:fee)+u.card.Minimum;
   MediaLabel(p,u.card.title,800,199,1200,84,Gold);
   MediaLabel(p,"COST "+u.card.cost+"  >  "+fee+"     /     PLACE "+u.card.Minimum+" CORE",800,317,1110,64,White);
   MediaLabel(p,fromHost?"SOUL CORE FROM FIELD   /   "+me.soulHost.card.title+(me.soulHost.cores==me.soulHost.card.Minimum?"   [DEPLETES]":""):"RESERVE "+(need-borrow)+"    +    SPARE FIELD CORES "+borrow,800,396,1060,50,Teal);
   if(option)ActionKey(p,(useSoul?"[X]":"[ ]")+" USE SOUL CORE",800,495,454,()=>ConfirmCost(u,quick,!useSoul),useSoul);
   else MediaLabel(p,forced?"SOUL CORE REQUIRED":"STANDARD CORES",800,494,747,56,forced?Gold:White);
   if(u.card.inherit)MediaLabel(p,"SUCCESSION   /   "+me.ExCount(u)+" EX"+(u.skill=="ritenia"?"    TARGET UP TO "+me.RiteniaLimit(u)+" BP":""),800,254,1100,42,Teal);
   if(need>me.reserve+(quick?0:Surplus())){
    ActionKey(p,"INSUFFICIENT CORES   /   RESELECT",800,610,568,()=>{CancelPayment();Close();AskEffect(u,quick);});
    return;
   }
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
    var pool=quick?null:duel.GroupPool(u);
    if(pool!=null&&pool.Count>0){
     var chosen=new List<Piece>();
     int limit=u.skill=="genm"||u.skill=="nest"?2:3;
     int required=u.skill=="despair"?Mathf.Min(3,pool.Count):0;
     string purpose=u.skill=="genm"?"Return to deck bottom in selection order":u.skill=="nest"?"+3000 BP this turn":"Return one core per Spirit";
     SelectCards(purpose,pool,chosen,limit,required,0,()=>ApplyEffect(u,false,null,chosen.ToArray()));return;
    }
    if(u.skill=="shark"){
     Close();var panel=Panel();
     MediaLabel(panel,"PLACE THE CORE FROM THE VOID",800,315,1100,62,Gold);
     ActionKey(panel,"ON THIS SPIRIT",800,435,450,()=>ApplyEffect(u,false,u),true);
     ActionKey(panel,"IN RESERVE",800,545,450,()=>ApplyEffect(u,false,null));return;
    }
    var choices=duel.Choices(u,quick);
    if(keepSoul&&u.skill=="lum")choices.RemoveAll(x=>duel.bot.BP(x)>3000);
    if(u.skill=="aster"){
     Close();var panel=Panel();
     ActionKey(panel,"REVEAL THREE",800,403,452,()=>ApplyEffect(u,false,null),true);
     ActionKey(panel,"SKIP REVEAL",800,503,452,()=>{skipClub=true;ApplyEffect(u,false,null);});return;
    }
    bool optional=!quick&&(u.skill=="revive"||u.skill=="rush"||duel.clubPlus&&!string.IsNullOrEmpty(u.card.clubSkill))&&choices.Count>0;
    if(choices.Count>1||optional){TargetPage(u,quick,choices,0);return;}
    ApplyEffect(u,quick,choices.Count==1?choices[0]:null);
   },true);
  }
  List<Piece> payment;
  void CancelPayment(){
   duel?.me?.ClearEx();
   if(payment==null)return;
   duel.me.keepSoul=false;
   foreach(var unit in payment)duel.Core(unit,1);
   payment=null;
  }
 }
}
