using System;
using System.Linq;
using System.Collections.Generic;

namespace BattleSpiritsCrossover {
 public partial class Duel {
  // Club additions are opt-in. Standard decks retain their printed vanilla cards.
  public bool clubPlus;
  static bool Ex(Piece v)=>v.card.code.StartsWith("26RCB",StringComparison.Ordinal);
  static bool Fighter(Piece v)=>v.card.bp>0;
  static bool Purple(Piece v)=>v.card.side==1&&Fighter(v);
  static int Ordinary(Player p,Piece v)=>v.cores-(p.soulHost==v?1:0);
  public bool Protected(Player p,Piece v)=>attack&&v.skill=="muteki"&&p.field.Where(Fighter).All(Ex);
  void ChangeBP(Piece v,int delta){
   if(v==null||delta==0)return;
   v.boost+=delta;
   Report(v.card.title+"   BP "+(delta>0?"+":"")+delta+" until turn end");
  }
  void DrawCards(Player p,int n){
   int count=Math.Min(n,p.deck.Count);
   for(int i=0;i<count;i++)p.Draw();
   Report((p==me?"You drew ":"CPU drew ")+count+" card(s)");
  }
  void Retrieve(Player p,Piece v){
   if(v==null||!p.trash.Remove(v))return;
   p.hand.Add(v);Report(v.card.title+"   Trash > Hand");
  }
  void RefreshUnit(Piece v){
   if(v==null||!v.tired)return;
   v.exhaustion=0;Report(v.card.title+" refreshed");
  }
  void RevealThree(Player p,Player q,Piece source){
   var shown=p.deck.Take(3).ToList();
   p.deck.RemoveRange(0,shown.Count);
   bool add=source.skill=="search";
   var pick=shown.FirstOrDefault(x=>add?Ex(x)&&Fighter(x)&&x.card.title!=source.card.title:
    source.skill=="seek"?x.card.side==1:Fighter(x));
   if(pick!=null){
    shown.Remove(pick);
    (add?p.hand:p.trash).Add(pick);
    Report(source.card.title+"   "+(add?"add to hand: ":"discard: ")+pick.card.title);
   }
   p.deck.AddRange(shown);
   Report("Reveal   "+shown.Count+" returned to deck bottom");
   if(source.skill=="aster"&&pick!=null&&pick.card.Family("暗紫"))Drain(q,Target(q),1);
  }
  static bool RevivalTarget(Piece x)=>Fighter(x)&&x.card.Family("暗紫")&&x.card.cost<=3;
  static int RevivalFee(Player p,Piece source,Piece x,int extraSymbols=0)=>source.card.freeRevival?0:
   Math.Max(0,x.card.cost-Math.Min(x.card.reduce,extraSymbols+p.field.Count(v=>v.card.side==x.card.side)));
  void Revive(Player p,Player q,Piece source,Piece choice=null){
   if(p.reserve<=0||p.field.Count>=20)return;
   var v=choice??p.trash.Where(x=>RevivalTarget(x)&&p.reserve>RevivalFee(p,source,x)).OrderByDescending(x=>x.card.cost).FirstOrDefault();
   if(v==null||!RevivalTarget(v)||p.reserve<=RevivalFee(p,source,v)||!p.trash.Remove(v))return;
   p.reserve-=RevivalFee(p,source,v);
   p.field.Add(v);v.cores=1;p.reserve--;
   if(p.reserve==0&&p.soul){p.soul=false;p.soulHost=v;}
   Report(v.card.title+"   Trash > Field");
   Summon(p,q,v);
  }
  void Snipe(Player p,Player q,Piece triggering){
   if(!Ex(triggering))return;
   foreach(var sniper in p.field.Where(x=>x.skill=="snipe"&&x!=triggering&&Ready(x)).ToArray()){
    var targets=q.field.Where(x=>Fighter(x)&&x.card.cost<=4).OrderByDescending(q.BP).Take(2).ToArray();
    if(targets.Length<2||!p.field.Contains(sniper))break;
    EffectTap(p,sniper);Report(sniper.card.title+"   double shot");
    foreach(var target in targets)Kill(q,target);
   }
  }
  void ClubSummon(Player p,Player q,Piece u,Piece pick){
   if(!clubPlus)return;
   switch(u.card.clubSkill){
    case "weaken":ChangeBP(pick??Target(q),-u.card.clubValue);break;
    case "recoverPurple":Retrieve(p,pick??p.trash.FirstOrDefault(x=>Purple(x)&&x.card.cost<=u.card.clubValue));break;
    case "boostEx":ChangeBP(pick??Target(p,x=>x!=u&&Ex(x)),u.card.clubValue);break;
    case "readyGreen":RefreshUnit(pick??Target(p,x=>x!=u&&x.tired&&x.card.side==2));break;
   }
  }
  Piece ChangeTarget(Piece source)=>active.hand.FirstOrDefault(x=>Fighter(x)&&x.card.cost==7&&
   x.card.title!=source.card.title&&x.card.title.Contains("Ex-Aid"));
  public bool CanChange(Piece source)=>!over&&!attack&&window==0&&!active.changed&&active.field.Contains(source)&&
   source.skill=="max"&&source.tired&&ChangeTarget(source)!=null;
  public bool ChangeForm(Piece source){
   if(!CanChange(source))return false;
   var next=ChangeTarget(source);
   active.changed=true;
   active.Leave(source);
   active.trash.Remove(source);
   active.hand.Add(source);
   active.hand.Remove(next);
   active.field.Add(next);
   active.reserve--;next.cores=1;
   if(active.soul&&active.reserve==0){active.soulHost=next;active.soul=false;}
   Report("F-Change   "+next.card.title);
   Summon(active,other,next);
   return true;
  }
  Piece NestTarget(Piece source)=>Target(active,v=>v!=source&&v.tired&&Fish(v));
  public bool CanNest(Piece source)=>!over&&flash&&priority==active&&active.field.Contains(source)&&
   source.skill=="nest"&&source.high&&!source.used&&NestTarget(source)!=null;
  public bool NestFlash(Piece source){
   if(!CanNest(source))return false;
   RefreshUnit(NestTarget(source));
   source.used=true;priority=other;passes=0;
   return true;
  }
  public bool CanRecycle(Piece nexus)=>!over&&!attack&&window==0&&active.field.Contains(nexus)&&
    nexus.skill=="reef"&&nexus.high&&!nexus.used&&active.hand.Any(v=>v.card.Family("甲魚")&&v.card.cost<=4);
  public bool Recycle(Piece nexus){
   if(!CanRecycle(nexus))return false;
   var v=active.hand.First(x=>x.card.Family("甲魚")&&x.card.cost<=4);
   active.hand.Remove(v);active.deck.Add(v);nexus.used=true;
   Report(v.card.title+"   Hand > Deck bottom");DrawCards(active,1);return true;
  }
  public List<Piece> Choices(Piece u,bool quick){
   if(u==null||!(quick?CanFlash(u):CanPlay(u)))return new List<Piece>();
   Player p=quick?priority:active,q=p==me?bot:me;
   var foes=q.field.Where(x=>Fighter(x)&&(u.card.kind!="Magic"||!Protected(q,x)));
   var allies=p.field.Where(Fighter);
   IEnumerable<Piece> Eligible(){
    if(clubPlus)switch(u.card.clubSkill){
     case "weaken":return foes;
     case "recoverPurple":return p.trash.Where(x=>Purple(x)&&x.card.cost<=u.card.clubValue);
     case "boostEx":return allies.Where(Ex);
     case "readyGreen":return allies.Where(x=>x.card.side==2&&x.tired);
    }
    switch(u.skill){
     case "revive":return p.reserve>p.Fee(u)+1&&p.field.Count<19?p.trash.Where(x=>RevivalTarget(x)&&p.reserve-p.Fee(u)-1>RevivalFee(p,u,x,1)):Enumerable.Empty<Piece>();
     case "lum":return foes.Where(x=>q.BP(x)<=(p.soul&&p.Fee(u)>0?4000:3000));
     case "ritenia":return foes.Where(x=>q.BP(x)<=4000);
     case "strip":return foes.Where(x=>x.cores>1&&x.cores<=3);
     case "nurse":return foes.Where(x=>x.cores>1);
     case "rush":return foes.Where(x=>!x.tired&&x.card.cost<=4);
     case "daisy":case "bite":case "heavy":return foes;
     case "vortex":case "bubble":return foes.Where(x=>!x.tired);
     case "theft":return foes.Where(x=>x.cores==1);
     case "hurricane":case "storm":return foes.Where(x=>q.BP(x)<=(p.hurt?10000:7000));
     case "strike":return foes.Where(x=>x.card.cost<=5);
     case "thorn":return foes.Where(x=>x.card.cost<=(p.hurt?7:4));
     case "mighty":return foes.Where(x=>p.field.All(Ex)&&x.card.cost<=3+p.field.Count);
     case "lance":return foes.Where(x=>x.card.cost<=4||p.field.Any(n=>n.card.kind=="Nexus"&&4+n.card.cost>=x.card.cost));
     case "embers":return allies.Where(x=>x.card.side==0);
     case "claw":return quick?allies:q.field.Where(x=>x.card.kind=="Nexus"&&!(x.high&&x.card.releaseLv2));
     case "feed":case "blaze":case "molt":if(quick)return allies;break;
    }
    return Enumerable.Empty<Piece>();
   }
   return Eligible().ToList();
  }

 }
}
