using System;
using System.Linq;
namespace BattleSpiritsCrossover {
 // Plans from visible pieces, own hand and public counts. No deck-order queries.
 [Serializable] public sealed class BotProfile {
  public string name="Standard";
  public int stars=1,rush,guard,removal,bank,ramp,tempo,adaptive;
 }
 public static class ClubBot {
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
   int left=p.reserve-p.Fee(first)-first.card.Minimum;
   int best=0;
   foreach(var v in p.hand){
    if(v==first)continue;
    int symbols=p.field.Count(x=>x.card.side==v.card.side);
    if(first.card.kind!="Magic"&&first.card.side==v.card.side)symbols++;
    int fee=Math.Max(0,v.card.cost-Math.Min(symbols,v.card.reduce));
    if(v.card.SoulMagic&&symbols>0&&p.soul&&!first.card.SoulMagic)fee=1;
    if(fee+v.card.Minimum<=left)best=Math.Max(best,Value(v,p,q));
   }
   return value+best*9/10+left;
  }
  public static void Act(Duel d,BotProfile style=null){
   if(d.over)return;
   if(d.window==4){d.Resolve();return;}
   var p=d.Actor;var q=p==d.me?d.bot:d.me;
   if(d.window==2){
    var legal=p.field.Where(d.Ready).OrderBy(p.BP).ToArray();
    var guard=legal.FirstOrDefault(x=>p.BP(x)>d.Power)??legal.FirstOrDefault(x=>p.BP(x)==d.Power);
    if(guard==null&&(style?.guard==1||d.Forced||p.life<=1+q.field.Count(d.Ready)))guard=legal.FirstOrDefault();
    d.Defend(guard);return;
   }
   if(d.flash){
    int gap=p==d.active?d.Defense-d.Power:d.Power-d.Defense;
    Piece choice=null;int best=0;
    foreach(var u in p.hand.Where(d.CanFlash)){
     int v=Removal(u,p,q);
     if(d.window==3&&gap>=0){
      int bonus=u.skill=="embers"?3000*p.field.Count(x=>x.tired):u.skill=="feed"||u.skill=="claw"?3000:u.skill=="blaze"||u.skill=="molt"?2000:0;
      if(bonus>0&&bonus>=gap)v=bonus>gap?124:72;
     }
     if(v>best){best=v;choice=u;}
    }
    if(choice!=null)d.Flash(choice);else d.Pass();
    return;
   }
   if(!d.attack){
    var reef=p.field.FirstOrDefault(d.CanRecycle);
    if(reef!=null&&d.Recycle(reef))return;
    int Score(Piece x){
     int value=Plan(x,p,q);
     if(style==null||value<=0)return value;
     bool remove=Removal(x,p,q)>0;
     bool clear=style.adaptive==1&&q.field.Count>=p.field.Count&&q.life>1;
     if(remove)value+=style.removal+(clear?95:0);
     if(x.card.bp>0)value+=style.rush*Math.Max(0,6-x.card.cost)+style.ramp*(x.card.cost-p.Fee(x)+x.card.reduce)+(style.adaptive==1&&!clear?60:0);
     if(x.skill=="sea"||x.card.clubSkill=="readyGreen"||x.card.clubSkill=="boostEx")value+=style.tempo;
     if(style.bank>0&&p.reserve<=p.Fee(x)+x.card.Minimum&&p.field.Count>0&&p.hand.Any(v=>v!=x&&v.card.kind=="Magic"))return 0;
     return value;
    }
    if(style?.guard==1&&p.reserve>0){
     var ready=p.field.FirstOrDefault(x=>x.card.bp>0&&!x.high&&x.card.level-x.cores<=p.reserve);
     if(ready!=null&&d.Core(ready,1))return;
    }
    var plan=p.hand.Where(d.CanPlay).Select(x=>(x,v:Score(x))).OrderByDescending(t=>t.v).FirstOrDefault();
    if(plan.v>0&&d.Play(plan.x))return;
    var upgrade=p.field.Where(x=>!x.high&&x.card.bp>0&&x.card.level-x.cores<=p.reserve)
     .OrderByDescending(x=>(x.card.high-x.card.bp)/(x.card.level-x.cores)).FirstOrDefault();
    if(upgrade!=null&&p.reserve>(style?.bank??0)&&d.Core(upgrade,1))return;
    d.attack=true;
   }
   var fighters=p.field.Where(d.CanAttack).ToArray();
   int guards=q.field.Count(d.Ready);
   bool lethal=fighters.Length>=guards+q.life;
   var a=fighters.OrderByDescending(x=>(x.skill=="sea"&&!x.used?50000:0)+(x.skill=="phoenix"&&x.high?30000:0)+p.BP(x)).FirstOrDefault();
   bool hold=!lethal&&fighters.Length==1&&p.life<=guards&&guards>0&&a!=null&&p.BP(a)<=q.field.Where(d.Ready).Max(q.BP)&&d.turn<16;
   if((hold&&(style?.rush??0)==0)||a==null||!d.Declare(a))d.End();
  }
 }
}
