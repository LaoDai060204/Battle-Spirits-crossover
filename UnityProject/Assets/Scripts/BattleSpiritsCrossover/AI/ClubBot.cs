using System;
using System.Linq;
using System.Collections.Generic;
namespace BattleSpiritsCrossover {
 // Plans from visible pieces, own hand and public counts. No deck-order queries.
 [Serializable] public sealed class BotProfile {
  public string name="Standard";
  public int stars=1,rush,guard,removal,bank,ramp,tempo,adaptive;
 }
 public enum AISpeedMode { NORMAL=0,SLOW=1,FAST=2,SMOKE_FAST=3 }
 public static class ClubBot {
  public static float SpeedScale(AISpeedMode mode){
   switch(mode){
    case AISpeedMode.SLOW:return 1.4f;
    case AISpeedMode.FAST:return .45f;
    case AISpeedMode.SMOKE_FAST:return .075f;
    default:return 1f;
   }
  }
  static int Removal(Piece u,Player p,Player q){
   int cap=u.skill=="strike"?5:u.skill=="mighty"?3+p.field.Count(v=>v.card.code.StartsWith("26RCB")):u.skill=="thorn"&&p.hurt?7:4;
   return q.field.Where(x=>x.card.bp>0).Where(x=>{
    switch(u.skill){
     case "storm":case "hurricane":return q.BP(x)<=(p.hurt?10000:7000);
     case "bite":return x.cores<=2;
     case "theft":return x.cores==1;
     case "bubble":case "heavy":case "vortex":return !x.tired;
     case "strike":case "thorn":case "lance":case "mighty":return x.card.cost<=cap;
     default:return false;
    }
   }).Select(x=>55+q.BP(x)/180).DefaultIfEmpty(0).Max();
  }
  static int Value(Piece u,Player p,Player q){
   if(u.card.bp>0)return 75+u.card.bp/160+(u.skill=="sea"||u.skill=="phoenix"?32:0);
   if(u.card.kind=="Nexus")return 43;
   if(u.skill=="blaze"||u.skill=="feed")return p.deck.Count>3?70:0;
   if(u.skill=="molt")return q.hand.Count>=p.hand.Count?48:0;
   if(u.skill=="claw")return q.field.Any(x=>x.card.kind=="Nexus")?65:0;
   return Removal(u,p,q);
  }
  static int Plan(Piece first,Player p,Player q){
   int value=Value(first,p,q);
   if(value==0)return 0;
   int left=p.reserve-p.ReserveFee(first)-first.card.Minimum;
   int best=0;
   foreach(var v in p.hand){
    if(v==first)continue;
    int symbols=p.field.Count(x=>x.card.side==v.card.side);
    if(first.card.kind!="Magic"&&first.card.side==v.card.side)symbols++;
    if(v.card.inherit){
     symbols+=p.Candidates(v).Count(x=>!p.WillRemove(first,x));
     if(first.card.kind=="Magic"&&first.card.exSymbol&&first.card.side==v.card.side)symbols++;
    }
    int fee=Math.Max(0,v.card.cost-Math.Min(symbols,v.card.reduce));
    if(v.card.SoulMagic&&symbols>0&&p.soul&&!first.card.SoulMagic)fee=1;
    if(fee+v.card.Minimum<=left)best=Math.Max(best,Value(v,p,q));
   }
   return value+best*9/10+left;
  }
  // Borrow ordinary cores only above the current level threshold.
  static int Spare(Player p,Piece x){
   int floor=x.Level==3?x.card.lv3Cores:x.high?x.card.level:x.card.Minimum;
   if(x==p.soulHost)floor=Math.Max(1,floor);
   return Math.Max(0,x.cores-floor);
  }
  static bool Budget(Player p,Player q,Piece u,out SoulUse mode,out int borrow){
   mode=SoulUse.Keep;borrow=0;
   if(!p.ValidEx(u)||u.card.kind!="Magic"&&p.field.Count>=20)return false;
   int place=u.card.Minimum;
   int fee=p.Price(u,SoulUse.Keep);
   int ordinary=p.reserve-(p.soul?1:0);
   bool canMove=p.soul||p.soulHost!=null&&!p.soulHost.card.releaseLv2&&Spare(p,p.soulHost)>0;
   if(canMove&&u.card.SoulMagic&&p.Price(u,SoulUse.Pay)<fee)mode=SoulUse.Pay;
   else if(p.soul&&u.skill=="lum"&&fee>0&&q.field.Any(x=>x.card.bp>0&&q.BP(x)>3000&&q.BP(x)<=4000))mode=SoulUse.Pay;
   else if(p.soul&&place>0&&(u.skill=="raraia"||u.card.releaseLv2))mode=SoulUse.Place;
   else if(p.soul&&fee+place>ordinary)mode=place>0?SoulUse.Place:SoulUse.Pay;
   int need=p.Price(u,mode)+place-(mode==SoulUse.Keep?0:1);
   borrow=Math.Max(0,need-ordinary);
   int available=0;
   foreach(var x in p.field)available+=Spare(p,x);
   if(mode!=SoulUse.Keep&&p.soulHost!=null)available--;
   return borrow<=available;
  }
  static bool Prepare(Player p,Player q,Piece u,out Action cancel){
   cancel=null;
   if(!Budget(p,q,u,out var mode,out int need))return false;
   var payments=new int[p.field.Count];
   for(int i=0;i<p.field.Count&&need>0;i++){
    var x=p.field[i];
    int spare=Spare(p,x)-(mode!=SoulUse.Keep&&x==p.soulHost?1:0);
    payments[i]=Math.Min(need,spare);need-=payments[i];
   }
   return p.StageCost(u,payments,u.card.Minimum,mode,out cancel);
  }
  internal static bool PlayPlanned(Duel d,Piece card){
   if(d.over||d.attack||!d.active.hand.Contains(card)||!Prepare(d.active,d.other,card,out var cancel))return false;
   var group=d.BestGroup(card);
   if(d.Play(card,group==null?d.BestTarget(card,false):null,false,group))return true;
   cancel();
   return false;
  }
  static int Upgrade(Player p,Player q,Piece x){
   int score=x.NextBP-x.BaseBP;
   if(x.card.bp>0&&q.field.Any(y=>!y.tired&&y.card.bp>0&&q.BP(y)>=p.BP(x)&&q.BP(y)<x.NextBP+x.boost))score+=4500;
   if(!x.high)switch(x.skill){
    case "phoenix":case "max":case "para":case "despair":case "muteki":case "nurse":score+=5000;break;
    case "genm":case "ritenia":case "daisy":case "sea":case "legacy":case "reef":score+=3000;break;
   }
   return score/Math.Max(1,x.ToNext);
  }
  static int Boost(Player p,Piece magic,Piece unit){
   if(unit==null||magic.card.kind!="Magic")return 0;
   switch(magic.skill){
    case "embers":return unit.card.side==0?3000*p.field.Count(x=>x.card.bp>0&&x.tired):0;
    case "feed":case "claw":return 3000;
    case "blaze":case "molt":return 2000;
    default:return 0;
   }
  }
  // Reserve-only lower bound. Never assume a second Soul payment or reuse an EX card.
  static bool CanBridge(Player p,Piece unit,int gap,Piece first=null){
   if(unit==null||gap<0)return false;
   int cost=first==null?0:p.Price(first,SoulUse.Keep);
   foreach(var spell in p.hand){
    if(spell==first||spell.card.inherit||!p.ValidEx(spell)||Boost(p,spell,unit)<=gap)continue;
    if(cost+p.Price(spell,SoulUse.Keep)<=p.reserve)return true;
   }
   return false;
  }
  static bool SafeRefresh(Player p,Piece x){
   if(x.used)return false;
   if(x.skill=="sea")return true;
   var host=p.soulHost;
   return x.skill=="phoenix"&&p.CanAwaken(x)&&(host==null||host.cores>host.card.Minimum);
  }
  // Sample once per handoff. No speculative commands, random draws or clock
  // state in the rules engine. Only the current hand and public board matter.
  public static float DecisionDelay(Duel d,BotProfile style,bool fast,int key,bool tagFinal=false)=>
   DecisionDelay(d,style,fast?AISpeedMode.FAST:AISpeedMode.NORMAL,key,tagFinal);
  public static float DecisionDelay(Duel d,BotProfile style,AISpeedMode mode,int key,bool tagFinal=false){
   if(!d.AwaitingBot)return 0;
   var p=d.bot;
   int baseline=style?.rush>0?880:style?.tempo>0?1025:style?.ramp>0?1175:
    style?.guard>0?1270:style?.removal>0?1365:1125;
   int beat=Math.Max(d.flash?1000:900,baseline+d.ResponseBeat());
   if(d.flash)beat=Math.Min(1400,beat);
   if(d.flash||d.window==0&&!d.attack){
    foreach(var card in p.hand){
     if(d.flash?card.card.kind!="Magic":card.id!=key&&!PackRules.Rare(card.card))continue;
     if(style==null?d.flash?d.CanFlash(card):d.CanPlay(card):Budget(p,d.me,card,out _,out _)){
      beat+=300;
      break;
     }
    }
   }
   return (beat+(tagFinal?200:0))*.001f*SpeedScale(mode);
  }
  public static void Act(Duel d,BotProfile style=null){
   bool old=d.simulatingBot;
   try{d.simulatingBot=true;Think(d,style);}
   finally{d.simulatingBot=old;}
  }
  static void Think(Duel d,BotProfile style){
   if(d.over||d.PendingChoice)return;
   if(d.window==4){d.Resolve();return;}
   var p=d.Actor;var q=p==d.me?d.bot:d.me;
   if(d.window==2){
    // Stable one-pass ranking. Save expensive defenders when several can win.
    Piece guard=null;
    int bestRank=0,bestCost=int.MaxValue,power=d.Power;
    bool mustBlock=style?.guard==1||d.Forced||p.life<=1+q.field.Count(d.Ready);
    bool bridge=style?.adaptive==1||style?.guard==1;
    foreach(var unit in p.field){
     if(!d.Ready(unit))continue;
     int defense=d.PreviewDefense(unit);
     int rank=defense>power?4:bridge&&CanBridge(p,unit,power-defense)?3:
      defense==power?2:mustBlock?1:0;
     if(rank==0||rank<bestRank)continue;
     int cost=rank==3?-defense:defense;
     if(rank==1||rank==2)cost+=unit.card.cost*120+(p.soulHost==unit?900:0);
     if(rank==bestRank&&cost>=bestCost)continue;
     guard=unit;bestRank=rank;bestCost=cost;
    }
    d.Defend(guard);return;
   }
   if(d.flash){
    var nest=p.field.FirstOrDefault(d.CanNest);
    if(nest!=null&&d.NestFlash(nest))return;
    int gap=p==d.active?d.Defense-d.Power:d.Power-d.Defense;
    Piece choice=null,target=null;int best=0;
    // StageCost/rollback may rebuild hand storage, so iterate by seat instead of enumerator.
    for(int i=0;i<p.hand.Count;i++){
     var u=p.hand[i];
     if(u.card.kind!="Magic"||!Prepare(p,q,u,out var rollback))continue;
     List<Piece> choices;
     Piece preferred;
     try{
      choices=d.Choices(u,true);
      preferred=d.BestTarget(u,true,choices);
     }finally{rollback();}
     if(choices.Count==0)continue;
     var threat=p==d.active?d.blocker:d.pending;
     var own=p==d.active?d.pending:d.blocker;
     int v=Removal(u,p,q);
     Piece pick=preferred;
     if(threat!=null&&choices.Contains(threat)&&u.skill!="bite"&&u.skill!="heavy"&&u.skill!="bubble"&&u.skill!="vortex")pick=threat;
     if(u.skill=="bite"&&choices.Contains(threat)&&threat.cores<=2)pick=threat;
     if(u.skill=="storm")pick=null;
     if(v>0&&pick!=null)v+=style?.removal??0;
     if(d.window==3&&gap>=0){
      int bonus=Boost(p,u,own);
      if(bonus>0&&bonus<gap&&choices.Contains(own)&&!u.card.inherit&&CanBridge(p,own,gap-bonus,u)){
       pick=own;v=86;
      }
      if(bonus>0&&bonus>=gap&&choices.Contains(own)){
       pick=own;v=(bonus>gap?124:72)+(style?.tempo??0);
      }
     }
     // A Flash removing the current attacker prevents a life loss even if
     // a larger unrelated target is also available. Prefer that to a BP tie.
     if(p!=d.active&&threat!=null&&pick==threat&&v>0&&
        (u.skill!="bite"||threat.cores<=2)&&u.skill!="heavy"&&u.skill!="bubble"&&u.skill!="vortex")
      v+=p.life==1?500:95;
     if(v>best){best=v;choice=u;target=pick;}
    }
    if(choice!=null&&Prepare(p,q,choice,out var undo)){
     if(d.Flash(choice,target))return;
     undo();
    }
    d.Pass();
    return;
   }
   if(!d.attack){
    if(d.AutoConvert())return;
    var form=p.field.FirstOrDefault(d.CanChange);
    if(form!=null&&d.ChangeForm(form))return;
    var reef=p.field.FirstOrDefault(d.CanRecycle);
    if(reef!=null&&d.Recycle(reef))return;
    int defenders=q.field.Count(d.Ready),strikers=p.field.Count(d.Ready);
    int Score(Piece x){
     int value=Plan(x,p,q);
     if(style==null||value<=0)return value;
     bool disrupt=x.skill=="snipe"||x.skill=="rush"||x.skill=="daisy"||x.skill=="strip"||x.skill=="nurse";
     bool remove=Removal(x,p,q)>0||disrupt&&q.field.Any(d.Ready);
     bool closeGame=strikers+(x.card.bp>0?1:0)>=defenders+q.life;
     bool clear=style.adaptive==1&&!closeGame&&(defenders>=strikers||p.life<=2);
     if(style.adaptive==1&&closeGame&&x.card.bp>0)value+=130;
     if(style.ramp>0){
      // Prefer a cheap symbol that discounts a high-cost card already in hand.
      int symbols=p.field.Count(t=>t.card.side==x.card.side);
      if(x.card.kind!="Magic"&&p.hand.Any(t=>t!=x&&t.card.side==x.card.side&&t.card.reduce>symbols&&t.card.cost>=6))
       value+=style.ramp*5;
      if(x.skill=="stock"||x.skill=="phoenix"&&p.CanAwaken(x))value+=style.ramp*4;
      if(x.card.SoulMagic&&p.soul&&p.hand.Any(t=>t.skill=="phoenix")&&p.life>1)value-=style.ramp*3;
     }
     if(style.tempo>0){
      if(x.skill=="nest"||x.skill=="muteki"||x.skill=="phoenix"&&p.CanAwaken(x))value+=style.tempo;
      if(x.card.bp>0&&closeGame)value+=style.tempo*3;
     }
     if(remove)value+=style.removal+(clear?95:0);
     if(x.card.bp>0)value+=style.rush*Math.Max(0,6-x.card.cost)+style.ramp*(x.card.cost-p.Fee(x)+x.card.reduce)+(style.adaptive==1&&!clear?60:0);
     if(x.skill=="sea"||x.card.clubSkill=="readyGreen"||x.card.clubSkill=="boostEx")value+=style.tempo;
     if(style.bank>0&&p.reserve<=p.Fee(x)+x.card.Minimum&&p.field.Count>0&&p.hand.Any(v=>v!=x&&v.card.kind=="Magic"))return 0;
     return value;
    }
    int bank=0;
    if(p.hand.Any(x=>x.card.kind=="Magic")){
     bank=style?.bank??0;
     if(p.soul&&p.hand.Any(x=>x.card.SoulMagic&&p.field.Any(y=>y.card.side==x.card.side)))bank=Math.Max(bank,1);
    }
    var release=p.field.Where(x=>x.card.releaseLv2&&!x.high||x.skill=="raraia"&&x!=p.soulHost)
     .OrderByDescending(x=>x.skill=="raraia"?20000:Upgrade(p,q,x)).FirstOrDefault();
    var upgrade=p.field.Where(x=>x.ToNext>0&&x.ToNext<=p.reserve-bank&&Upgrade(p,q,x)>0)
     .OrderByDescending(x=>Upgrade(p,q,x)).FirstOrDefault();
    // Avoid spending the last Core on upgrades if it buys a lethal attacker.
    bool lethalBody=d.turn>1&&strikers+1>=q.life+defenders;
    if(!lethalBody&&upgrade!=null&&release==null&&
       (style?.guard==1||style?.adaptive==1&&Upgrade(p,q,upgrade)>=6000)&&d.Core(upgrade,1))return;
    if(release!=null&&p.soul&&p.reserve>bank&&release!=p.soulHost&&
       (style?.ramp>0||style?.adaptive==1)&&!lethalBody&&d.PlaceSoul(release))return;
    Piece plan=null;
    int bestPlan=0;
    foreach(var card in p.hand){
     if(!Budget(p,q,card,out _,out _))continue;
     int score=Score(card);
     if(score>bestPlan){plan=card;bestPlan=score;}
    }
    if(plan!=null&&PlayPlanned(d,plan))return;
    if(release!=null&&p.reserve>bank&&d.PlaceSoul(release))return;
    if(upgrade!=null&&d.Core(upgrade,1))return;
    d.attack=true;
   }
   var fighters=p.field.Where(d.CanAttack).ToArray();
   int guards=q.field.Count(d.Ready);
   bool tempo=(style?.tempo??0)>0||style?.adaptive==1;
   int strongest=guards>0?q.field.Where(d.Ready).Max(q.BP):0;
   int repeats=0;
   foreach(var x in fighters){
    if(!SafeRefresh(p,x))continue;
    int gap=strongest-d.PreviewPower(x);
    // Sea taps the lone blocker before the response window.
    if(gap<0||x.skill=="sea"&&guards<=1||CanBridge(p,x,gap)){repeats=1;break;}
   }
   bool lethal=fighters.Length+repeats>=guards+q.life;
   int Sequence(Piece x){
    int power=d.PreviewPower(x);
    int score=power;
    if(SafeRefresh(p,x)&&(power>strongest||CanBridge(p,x,strongest-power)))score+=60000;
    if(x.skill=="sea"&&!x.used)score+=50000;
    if(x.skill=="phoenix"&&x.high&&!p.phoenixHit)score+=30000;
    if(tempo&&x.skill=="nest"&&x.high&&p.field.Any(y=>y.tired&&y.card.side==2))score+=60000;
    if(tempo&&x.skill=="drain3"&&x.high&&p.depletedEnemy&&guards==0)score+=45000;
    return score;
   }
   var a=fighters.OrderByDescending(Sequence).FirstOrDefault();
   bool hold=!lethal&&fighters.Length==1&&p.life<=guards&&guards>0&&a!=null&&d.PreviewPower(a)<=strongest&&!CanBridge(p,a,strongest-d.PreviewPower(a))&&d.turn<16;
   var victim=a!=null&&d.AttackOption(a)?q.field.Where(x=>d.AttackTarget(a,x)).OrderByDescending(q.BP).FirstOrDefault():null;
   if((hold&&(style?.rush??0)==0)||a==null||!d.Declare(a,victim,false))d.End();
  }
 }
}
