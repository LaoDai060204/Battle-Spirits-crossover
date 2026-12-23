using System;
using System.Linq;
using System.Collections.Generic;

namespace BattleSpiritsCrossover {
 public partial class Duel {
  // Club additions are opt-in. Standard decks retain their printed vanilla cards.
  public bool clubPlus;
  static bool Ex(Piece v)=>v.card.Family("EX-AID");
  static bool Fighter(Piece v)=>v.card.bp>0;
  static bool Purple(Piece v)=>v.card.side==1&&Fighter(v);
  static int Ordinary(Player p,Piece v)=>v.cores-(p.soulHost==v?1:0);
  public bool Protected(Player p,Piece v){
   if(!attack||v.skill!="muteki")return false;
   foreach(var x in p.field)if(Fighter(x)&&!Ex(x))return false;
   return true;
  }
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
   if(v==null||!p.TakeTrash(v))return;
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
   var legal=shown.Where(x=>add?Ex(x)&&Fighter(x)&&x.card.title!=source.card.title:
    source.skill=="seek"?x.card.side==1:Fighter(x));
   if(Cpu(p))legal=legal.OrderByDescending(x=>add?
    (x.card.cost<=p.reserve+1?100:0)+x.card.bp/100+(x.skill=="snipe"?35:0):
    (source.skill=="aster"&&x.card.Family("暗紫")?180:0)+(RevivalTarget(x)?60:0)+(x.card.exSymbol?30:0)-x.card.cost).ToList();
   var pick=RevealPick(p,add?"REVEAL   /   Add a differently named EX-AID Spirit":"REVEAL   /   Choose one card to discard",shown,legal);
   if(pick!=null){
    shown.Remove(pick);
    (add?p.hand:p.trash).Add(pick);
    Report(source.card.title+"   "+(add?"add to hand: ":"discard: ")+pick.card.title);
   }
   p.deck.AddRange(Pick(p,"REVEAL   /   Order remaining cards from first drawn to bottom",shown,shown.Count,shown.Count,true));
   Report("Reveal   "+shown.Count+" returned to deck bottom");
   if(source.skill=="aster"&&pick!=null&&pick.card.Family("暗紫"))Drain(q,Aim(p,q,"ASTER   /   Return a core",drain:1),1);
  }
  static bool RevivalTarget(Piece x)=>Fighter(x)&&x.card.Family("暗紫")&&x.card.cost<=3;
  static int RevivalFee(Player p,Piece source,Piece x,int extraSymbols=0)=>source.card.freeRevival?0:
   Math.Max(0,x.card.cost-Math.Min(x.card.reduce,extraSymbols+p.field.Count(v=>v.card.side==x.card.side)));
  // During a secondary summon the summoned card represents the reserve in the source picker.
  void SecondarySummon(Player p,Player q,Piece unit,int fee){
   if(Manual(p)){
    void Transfer(bool place,int number){
     string action=place?"PLACE CORE":"PAY "+number+" / "+fee;
     var sources=p.field.Where(x=>x.cores>0).ToList();
     if(p.reserve>0)sources.Insert(0,unit);
     var from=sources.Count==1?sources[0]:command.Ask(new Decision{
      title=action+"   /   Choose a source for "+unit.card.title,cards=sources.ToArray(),min=1,max=1,
      labels=sources.Select(v=>v==unit?"RESERVE "+p.reserve+(p.soul?" (S)":""):Location(v)).ToArray()
     })[0];
     bool reserve=from==unit;
     bool hasSoul=reserve?p.soul:p.soulHost==from;
     bool soul=hasSoul&&((reserve?p.reserve:from.cores)==1||
       Decide(p,from,"USE SOUL CORE?","SOUL CORE","ORDINARY CORE"));
     if(soul){p.soul=false;p.soulHost=place?unit:null;}
     if(reserve)p.reserve--;
     else if(--from.cores<from.card.Minimum)p.Leave(from);
     if(place)unit.cores++;
    }
    for(int i=1;i<=fee;i++)Transfer(false,i);
    Transfer(true,1);
    while(p.Available>0&&Decide(p,unit,"ON CARD: "+unit.cores+"   /   Place another core?","ADD CORE","FINISH"))
     Transfer(true,unit.cores+1);
   }else{
    p.reserve-=fee+1;unit.cores=1;
    if(p.reserve==0&&p.soul){p.soul=false;p.soulHost=unit;}
   }
   p.field.Add(unit);
   Summon(p,q,unit);
  }
  void Revive(Player p,Player q,Piece source,Piece choice=null){
   int budget=Manual(p)?p.Available:p.reserve;
   if(budget<=0||p.field.Count>=20)return;
   var v=choice??One(p,"REVIVAL   /   Summon from Trash",p.trash.Where(x=>RevivalTarget(x)&&budget>RevivalFee(p,source,x)).OrderByDescending(x=>x.card.cost),true);
   if(v==null||!RevivalTarget(v)||budget<=RevivalFee(p,source,v)||!p.TakeTrash(v))return;
   Report(v.card.title+"   Trash > Field");
   SecondarySummon(p,q,v,RevivalFee(p,source,v));
  }
  void Snipe(Timing group,Player p,Player q,Piece triggering){
   if(!Ex(triggering))return;
   bool Eligible(Piece v)=>Fighter(v)&&v.card.cost<=4;
   foreach(var sniper in p.field.Where(x=>x.skill=="snipe"&&x!=triggering)){
    group.Add(p,sniper,"Snipe",()=>Ready(sniper)&&(Manual(p)||q.field.Any(Eligible)),()=>{
     var eligible=q.field.Where(Eligible).OrderByDescending(x=>Cpu(p)?DestroyValue(q,x):q.BP(x)).ToArray();
     if(!Decide(p,sniper,"SNIPE   /   Exhaust to destroy two if possible?   Eligible: "+eligible.Length))return;
     var targets=Pick(p,"SNIPE   /   Destroy enemy Spirits",eligible,2,2);
     EffectTap(p,sniper);Report(sniper.card.title+"   double shot");
     DestroyAll(q,targets);
    });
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
  public IEnumerable<Piece> ConversionTargets(Piece u){
   if(over||attack||window!=0||!active.field.Contains(u)||u.skill!="aster"||!u.high||u.used)
    return Enumerable.Empty<Piece>();
   return active.trash.Where(x=>Purple(x)&&!active.HasEx(x));
  }
  public bool ConvertSymbol(Piece u,Piece target){
   if(!ConversionTargets(u).Contains(target))return false;
   active.converted.Add(target);u.used=true;
   Report(target.card.title+"   EX purple until Main ends");return true;
  }
  public bool AutoConvert(){
   if(!active.hand.Any(x=>x.card.side==1&&x.card.inherit))return false;
   foreach(var u in active.field){
    var target=ConversionTargets(u).OrderByDescending(x=>x.card.cost).FirstOrDefault();
    if(target!=null)return ConvertSymbol(u,target);
   }
   return false;
  }
  public bool ChangeCostMatches(Piece u,int required)=>u.card.cost==required||
   (u.card.changeCost>0&&u.card.changeCost==required&&Math.Min(active.life,other.life)<=3&&active.hand.Contains(u));
  Piece ChangeTarget(Piece source){
   foreach(var x in active.hand)if(Fighter(x)&&ChangeCostMatches(x,7)&&
    x.card.title!=source.card.title&&x.card.title.Contains("Ex-Aid"))return x;
   return null;
  }
  public bool CanChange(Piece source)=>!over&&!attack&&window==0&&!active.changed&&active.field.Contains(source)&&
   source.skill=="max"&&source.tired&&ChangeTarget(source)!=null;
  public bool ChangeForm(Piece source){
   if(!CanChange(source))return false;
   var next=One(active,"F-CHANGE   /   Choose replacement",active.hand.Where(x=>Fighter(x)&&ChangeCostMatches(x,7)&&
     x.card.title!=source.card.title&&x.card.title.Contains("Ex-Aid")));
   active.changed=true;
   active.Leave(source);
   active.trash.Remove(source);
   active.hand.Add(source);
   active.hand.Remove(next);
   Report("F-Change   "+next.card.title);
   SecondarySummon(active,other,next,0);
   return true;
  }
  public IEnumerable<Piece> NestTargets(Piece source)=>active.field.Where(v=>v!=source&&v.tired&&Fish(v)).OrderByDescending(active.BP);
  public bool CanNest(Piece source){
   if(over||!flash||priority!=active||!active.field.Contains(source)||source.skill!="nest"||!source.high||source.used)return false;
   foreach(var v in active.field)if(v!=source&&v.tired&&Fish(v))return true;
   return false;
  }
  public bool NestFlash(Piece source,Piece target=null){
   if(!CanNest(source)||target!=null&&!NestTargets(source).Contains(target))return false;
   RefreshUnit(target??NestTargets(source).First());
   source.used=true;priority=other;passes=0;
   return true;
  }
  public IEnumerable<Piece> ReefTargets()=>active.hand.Where(x=>x.card.Family("甲魚")&&x.card.cost<=4);
  public bool CanRecycle(Piece nexus){
   if(over||attack||window!=0||!active.field.Contains(nexus)||nexus.skill!="reef"||!nexus.high||nexus.used)return false;
   foreach(var x in active.hand)if(x.card.Family("甲魚")&&x.card.cost<=4)return true;
   return false;
  }
  public bool Recycle(Piece nexus,Piece target=null){
   if(!CanRecycle(nexus)||target!=null&&!ReefTargets().Contains(target))return false;
   var v=target??ReefTargets().First();
   active.hand.Remove(v);active.deck.Add(v);nexus.used=true;
   Report(v.card.title+"   Hand > Deck bottom");DrawCards(active,1);return true;
  }
  // Group choices use object identity. The two decks may contain identical prints.
  public List<Piece> GroupPool(Piece u){
   switch(u.skill){
    case "genm":return active.hand.Where(v=>v!=u&&Ex(v)).ToList();
    case "drain3":return other.field.Where(Fighter).ToList();
    case "despair":return other.field.Concat(active.field).Where(Fighter).ToList();
    case "nest":return active.field.Where(Fish).Concat(new[]{u}).ToList();
    default:return null;
   }
  }
  bool ValidGroup(Piece source,Piece[] group){
   var pool=GroupPool(source);
   if(pool==null||group.Distinct().Count()!=group.Length||group.Except(pool).Any())return false;
   if(source.skill=="despair")return group.Length==Math.Min(3,pool.Count);
   return group.Length<=(source.skill=="drain3"?3:2);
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
     case "shark":return new[]{u};
     case "revive":
      int budget=(p.Prepared(u)?p.Available:p.reserve)-p.Fee(u);
      return p.field.Count<19?p.trash.Where(x=>!p.WillRemove(u,x)&&RevivalTarget(x)&&budget-(p.Prepared(u)?0:p.Placed(u))>RevivalFee(p,u,x,1)):Enumerable.Empty<Piece>();
     case "lum":return foes.Where(x=>q.BP(x)<=(p.PayingSoul(u)?4000:3000));
     case "ritenia":return foes.Where(x=>q.BP(x)<=p.RiteniaLimit(u));
     case "strip":return foes.Where(x=>x.cores<=3);
     case "nurse":return foes;
     case "rush":return foes.Where(x=>!x.tired&&x.card.cost<=4);
     case "daisy":case "bite":case "heavy":return foes;
     case "vortex":case "bubble":return foes.Where(x=>!x.tired);
     case "theft":return foes.Where(x=>x.cores==1);
     case "hurricane":case "storm":return foes.Where(x=>q.BP(x)<=(p.hurt?10000:7000));
     case "strike":return foes.Where(x=>x.card.cost<=5);
     case "thorn":return foes.Where(x=>x.card.cost<=(p.hurt?7:4));
     case "mighty":return foes.Where(x=>p.field.All(Ex)&&x.card.cost<=3+p.field.Count);
     case "lance":return foes.Where(x=>x.card.cost<=4||p.field.Any(n=>n.card.kind=="Nexus"&&4+n.card.cost>=x.card.cost));
     case "embers":return allies.Where(x=>x.card.side==0&&(p.keepSoul||!p.CanPayFromHost(u)||x!=p.soulHost||x.cores>1));
     case "claw":return quick?allies:q.field.Where(x=>x.card.kind=="Nexus"&&!(x.high&&x.card.releaseLv2));
     case "feed":case "blaze":case "molt":if(quick)return allies;break;
    }
    return Enumerable.Empty<Piece>();
   }
   return Eligible().ToList();
  }

 }
}
