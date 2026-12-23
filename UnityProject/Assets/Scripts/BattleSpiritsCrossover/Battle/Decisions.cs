using System;
using System.Linq;
using System.Collections.Generic;

namespace BattleSpiritsCrossover {
 public partial class Player {
  // Keep stable Piece references for UI bindings and for duplicate card prints.
  internal Action SaveForChoice(){
   var old=(Player)MemberwiseClone();
   var zones=new[]{field,hand,deck,trash,removed};
   var lists=zones.Select(z=>z.ToArray()).ToArray();
   var temp=converted.ToArray();
   var states=lists.SelectMany(z=>z).Select(x=>(x,x.cores,x.exhaustion,x.boost,x.used,x.embers,x.seaTriggered,x.holdsSoul)).ToArray();
   return ()=>{
    for(int i=0;i<zones.Length;i++){zones[i].Clear();zones[i].AddRange(lists[i]);}
    converted.Clear();converted.UnionWith(temp);
    foreach(var v in states){
     v.x.cores=v.cores;v.x.exhaustion=v.exhaustion;v.x.boost=v.boost;v.x.used=v.used;
     v.x.embers=v.embers;v.x.seaTriggered=v.seaTriggered;v.x.holdsSoul=v.holdsSoul;
    }
    flashPlays=old.flashPlays;life=old.life;stock=old.stock;reserve=old.reserve;count=old.count;drawCount=old.drawCount;
    keepSoul=old.keepSoul;soul=old.soul;hurt=old.hurt;depletedEnemy=old.depletedEnemy;
    changed=old.changed;acted=old.acted;phoenixHit=old.phoenixHit;poppyDraw=old.poppyDraw;
    staged=old.staged;lockedFee=old.lockedFee;placement=old.placement;use=old.use;
    host=old.host;selectedSource=old.selectedSource;selectedEx=old.selectedEx;
   };
  }
 }
 public partial class Duel {
  public sealed class Decision {
   public string title,yes,no;
   public Piece[] cards,display;
   public string[] labels;
   public int min,max;
   public bool ordered,trigger;
  }
  sealed class NeedChoice:Exception { public Decision prompt; }
  public sealed class Command {
   readonly Duel duel;
   readonly Action operation,restore;
   readonly List<Piece[]> answers=new List<Piece[]>();
   readonly List<int> indexes=new List<int>();
   internal int AskIndex(Decision request){
    if(cursor<answers.Count)return indexes[cursor++];
    throw new NeedChoice{prompt=request};
   }
   int cursor;
   public Decision Prompt {get;private set;}
   public bool Done {get;private set;}
   internal Command(Duel d,Action action){
    duel=d;operation=action;
    var old=(Duel)d.MemberwiseClone();
    int records=d.history.Count;
    var left=d.me.SaveForChoice();var right=d.bot.SaveForChoice();
    restore=()=>{
     left();right();d.active=old.active;d.other=old.other;d.priority=old.priority;
     d.pending=old.pending;d.blocker=old.blocker;d.firstAttack=old.firstAttack;d.firstBlock=old.firstBlock;
     d.turn=old.turn;d.window=old.window;d.passes=old.passes;d.deckOut=old.deckOut;d.attacking=old.attacking;
     d.history.RemoveRange(records,d.history.Count-records);d.log=old.log;
    };
    Run();
   }
   // Execute only deterministic game logic here. Animation, recording and audio run once after commit.
   void Run(){
    cursor=0;duel.waiting=null;duel.command=this;
    try{operation();Done=true;Prompt=null;}
    catch(NeedChoice pause){restore();Prompt=pause.prompt;duel.waiting=this;}
    catch{restore();throw;}
    finally{duel.command=null;}
   }
   internal Piece[] Ask(Decision request){
    if(cursor<answers.Count)return answers[cursor++];
    throw new NeedChoice{prompt=request};
   }
   public bool Answer(params Piece[] selection){
    if(duel.waiting!=this||Done||selection==null||selection.Length<Prompt.min||selection.Length>Prompt.max||
       selection.Distinct().Count()!=selection.Length||selection.Except(Prompt.cards).Any())return false;
    indexes.Add(selection.Length==0?-1:Array.IndexOf(Prompt.cards,selection[0]));
    answers.Add(selection.ToArray());Run();return true;
   }
  }
  Command command,waiting;
  public Command Interactive(Action action){
   if(command!=null||waiting!=null)throw new InvalidOperationException("Another duel command is pending");
   return new Command(this,action);
  }
  bool Manual(Player p)=>command!=null&&p==me;
  string Location(Piece x){
   foreach(var p in new[]{me,bot}){
    if(p.field.Contains(x))return (p==me?"ALLY":"FOE")+" #"+(1+p.field.IndexOf(x))+"  "+p.BP(x)+" BP  "+x.cores+"C"+(p.soulHost==x?" (S)":"");
    if(p.trash.Contains(x))return "TRASH #"+(1+p.trash.IndexOf(x));
    if(p.hand.Contains(x))return "HAND #"+(1+p.hand.IndexOf(x));
   }
   return x.cores>0?"ON CARD "+x.cores+"C":"RESERVE";
  }
  Piece[] Pick(Player p,string title,IEnumerable<Piece> pool,int min,int max,bool ordered=false){
   var all=pool.ToArray();
   max=Math.Min(max,all.Length);min=Math.Min(min,max);
   if(!Manual(p)||max==0||min==all.Length&&(!ordered||min<2))return all.Take(max).ToArray();
   return command.Ask(new Decision{title=title,cards=all,min=min,max=max,ordered=ordered,labels=all.Select(Location).ToArray()});
  }
  Piece RevealPick(Player p,string title,List<Piece> shown,IEnumerable<Piece> eligible){
   if(revealedCard!=null)foreach(var shownCard in shown)revealedCard(p,shownCard);
   var legal=eligible.ToArray();
   if(!Manual(p)||shown.Count==0)return legal.FirstOrDefault();
   int count=Math.Min(1,legal.Length);
   return command.Ask(new Decision{title=count==0?"REVEAL   /   No eligible card":title,
    cards=legal,display=shown.ToArray(),labels=shown.Select((x,i)=>"REVEALED #"+(1+i)).ToArray(),min=count,max=count}).FirstOrDefault();
  }
  Piece One(Player p,string title,IEnumerable<Piece> pool,bool optional=false)=>
   Pick(p,title,pool,optional?0:1,1).FirstOrDefault();
  bool Decide(Player p,Piece source,string title,string yes="USE",string no="SKIP"){
   return !Manual(p)||command.Ask(new Decision{title=title,cards=new[]{source},min=0,max=1,
      yes=yes,no=no,labels=new[]{Location(source)}}).Length!=0;
  }
  Piece Aim(Player who,Player board,string title,Func<Piece,bool> test=null,bool optional=false,int drain=0,bool helper=false){
   var pool=board.field.Where(v=>Fighter(v)&&(test==null||test(v)));
   if(!Cpu(who))return One(who,title,pool.OrderByDescending(board.BP),optional);
   int Score(Piece v){
    if(helper)return -Threat(board,v)-(v.skill=="snipe"?300:0);
    if(drain>0)return DrainValue(board,v,drain)+(destroying.Contains(v)&&v.cores<=drain?500:0);
    return board==who?Threat(board,v):DestroyValue(board,v);
   }
   return pool.OrderByDescending(Score).FirstOrDefault();
  }
 }
}

namespace BattleSpiritsCrossover {
 public enum SoulUse { Keep, Pay, Place }
 public partial class Player {
  // Price is locked before moving cores. Removing the last core may remove a symbol.
  Piece staged;
  int lockedFee,placement;
  SoulUse use;
  public int Available{
   get{int total=reserve;foreach(var x in field)total+=x.cores;return total;}
  }
  public int Price(Piece card,SoulUse mode){
   int symbols=Symbols(card);
   return mode==SoulUse.Pay&&card.card.SoulMagic&&symbols>0?1:Normal(card,symbols);
  }
  public bool Affordable(Piece card)=>hand.Contains(card)&&ValidEx(card)&&
    Available>=Price(card,soul||host!=null?SoulUse.Pay:SoulUse.Keep)+card.card.Minimum;
  public bool Prepared(Piece card)=>staged==card;
  public int Placed(Piece card)=>staged==card?placement:card.card.Minimum;
  public bool PayingSoul(Piece card)=>staged==card?use==SoulUse.Pay:!keepSoul&&soul&&Fee(card)>0;
  public bool PlacingSoul(Piece card)=>staged==card?use==SoulUse.Place:
    soul&&(reserve==0||!keepSoul&&(card.skill=="raraia"||card.card.releaseLv2));
  public bool StageCost(Piece card,int[] fieldCores,int place,SoulUse mode,out Action cancel){
   cancel=null;
   if(staged!=null||!hand.Contains(card)||!ValidEx(card)||fieldCores==null||fieldCores.Length!=field.Count||
      place<card.card.Minimum||place>Available||card.card.kind=="Magic"&&place!=0||
      mode!=SoulUse.Keep&&mode!=SoulUse.Pay&&mode!=SoulUse.Place)return false;
   int fee=Price(card,mode);
   if(mode!=SoulUse.Keep&&(!soul&&host==null||mode==SoulUse.Pay&&fee==0||mode==SoulUse.Place&&place==0))return false;
   int need=fee+place-(mode==SoulUse.Keep?0:1);
   for(int i=0;i<field.Count;i++){
    if(fieldCores[i]<0||fieldCores[i]>field[i].cores-(host==field[i]?1:0))return false;
    need-=fieldCores[i];
   }
   if(need<0||need>reserve-(soul?1:0))return false;
   var restore=SaveForChoice();
   cancel=()=>{if(staged==card)restore();};
   if(card.card.inherit&&selectedSource!=card)SelectEx(card,Suggested(card));
   staged=card;lockedFee=fee;placement=place;use=mode;keepSoul=mode!=SoulUse.Pay;
   for(int i=field.Count-1;i>=0;i--){
    var unit=field[i];
    int n=fieldCores[i];
    if(mode!=SoulUse.Keep&&host==unit){soulHost=null;soul=true;n++;}
    unit.cores-=n;reserve+=n;
    if(unit.cores<unit.card.Minimum)Leave(unit);
   }
   return true;
  }
  internal void FinishCost(){staged=null;keepSoul=false;}
 }
}
