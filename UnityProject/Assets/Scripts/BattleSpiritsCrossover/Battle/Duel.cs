using System;
using System.Linq;
using System.Collections.Generic;

namespace BattleSpiritsCrossover {
[Serializable] public class Card {
 public string code,title,skill,kind,effect;
 public int side,cost,reduce,bp,high,level,copies;
 public bool contract; // Optional catalog marker, independent of translated effect text.
 public bool model,releaseLv2,inherit,freeRevival,exSymbol,soulMagic;
 public int changeCost;
 public string families;
 public bool Family(string name){
  if(families==null)return false;
  name=name??string.Empty;
  for(int start=0;start<=families.Length-name.Length;){
   int end=start+name.Length;
   if((end==families.Length||families[end]=='・')&&string.CompareOrdinal(families,start,name,0,name.Length)==0)return true;
   int separator=families.IndexOf('・',start);
   if(separator<0)break;
   start=separator+1;
  }
  return false;
 }
 // Absent in two-level catalogs. Never extrapolate BP from the picture.
 public int lv3Cores,lv3BP;
 public bool HasLv3=>kind=="Spirit"&&lv3Cores>level&&lv3BP>0;
 public int MaxCores=>HasLv3?lv3Cores:level;
 public string clubSkill,clubText;
 public int clubValue;
 public int Minimum=>kind=="Spirit"?1:0;
 public bool SoulMagic=>soulMagic;
 public string Rule=>kind+(exSymbol?" / EX":"")+"   /   COST "+cost+"   /   REDUCE "+reduce+
   (bp>0?"\nLv1 (1 core)   "+bp+" BP     Lv2   "+high+" BP ("+level+" cores)":kind=="Nexus"?"\nLv1 (0 cores)     Lv2 ("+level+" cores)":"")+
   (HasLv3?"\nLv3   "+lv3BP+" BP ("+lv3Cores+" cores)":"")+
   (releaseLv2?"   True Release: Soul Core grants Lv2":"")+
   (inherit?"\nMay banish matching EX symbols from Trash for reduction.":"")+
   (SoulMagic?"\nSoul Magic: with a matching symbol, pay only the Soul Core.":"")+
   "\n"+(effect??"No additional effect.");
}
[Serializable] public class Catalog {
 public Card[] cards;
 public static bool ValidCatalog(Catalog data){
  // Deck slots, replay indices and the four key cards require the full set.
  if(data?.cards==null||data.cards.Length!=61)return false;
  foreach(var c in data.cards)
   if(c==null||string.IsNullOrWhiteSpace(c.code)||!c.code.All(x=>char.IsLetterOrDigit(x)||x=='-')||
      string.IsNullOrWhiteSpace(c.title)||string.IsNullOrWhiteSpace(c.skill)||c.side<0||c.side>3||
      c.cost>30||c.reduce<0||c.reduce>c.cost||c.changeCost<0||c.changeCost>30||
      c.level>60||c.bp>1000000||c.high>1000000||
      (c.kind=="Spirit"?c.bp<=0||c.high<=0||c.level<2:
       c.bp!=0||c.high!=0||(c.kind=="Magic"?c.level!=0:c.kind!="Nexus"||c.level<1))||
      ((c.lv3Cores!=0||c.lv3BP!=0)&&(!c.HasLv3||c.lv3Cores>60||c.lv3BP>1000000))||c.cost<0||c.copies<0||c.copies>3)return false;
  return data.cards.Select(c=>c.code).Distinct(StringComparer.OrdinalIgnoreCase).Count()==data.cards.Length&&
   Enumerable.Range(0,4).All(i=>data.Legal(data.Recipe(i)));
 }

 public int[] Recipe(int side)=>cards.Select(c=>c.side==side?c.copies:0).ToArray();
 public bool Legal(int[] d)=>d!=null && d.Length==cards.Length && d.All(v=>v>=0&&v<=3)
  && d.Sum()>=40&&d.Sum()<=60&&Enumerable.Range(0,d.Length).GroupBy(i=>cards[i].title).All(g=>g.Sum(i=>d[i])<=3);
}
// Offline Tag Battle. Each bit represents a deck which has already won.
public sealed class TagSeries {
 int playerMask,rivalMask;
 public int PlayerWins=>Wins(playerMask);
 public int RivalWins=>Wins(rivalMask);
 static int Wins(int mask)=>(mask&1)+((mask>>1)&1);
 public bool Complete=>playerMask==3||rivalMask==3;
 public int Round=>Math.Min(3,PlayerWins+RivalWins+1);
 public bool Won(bool player,int slot)=>slot>=0&&slot<2&&((player?playerMask:rivalMask)&(1<<slot))!=0;
 public bool Available(bool player,int slot)=>!Complete&&(slot==0||slot==1&&Round>1)&&!Won(player,slot);
 public bool Record(int round,int playerSlot,int rivalSlot,bool playerWon){
  if(round!=Round||!Available(true,playerSlot)||!Available(false,rivalSlot))return false;
  if(playerWon)playerMask|=1<<playerSlot;else rivalMask|=1<<rivalSlot;
  return true;
 }
 // Called only at deck selection and before a match. Alternate prints share a name.
 public static string Invalid(Catalog db,int[] a,int[] b){
  if(db==null||!db.Legal(a)||!db.Legal(b))return "Both decks must be legal";
  var totals=new Dictionary<string,(int count,int sides,bool contract)>(StringComparer.OrdinalIgnoreCase);
  for(int i=0;i<db.cards.Length;i++){
   if(a[i]+b[i]==0)continue;
   var card=db.cards[i];var name=card.title.Trim();
   totals.TryGetValue(name,out var entry);
   entry.count+=a[i]+b[i];
   entry.sides|=(a[i]>0?1:0)|(b[i]>0?2:0);
   entry.contract|=card.contract||card.Family("Contract")||card.Family("契約");
   if(entry.contract&&entry.sides==3)return "Duplicate Contract across decks: "+name;
   if(entry.count>3)return "Maximum 3 across decks: "+name;
   totals[name]=entry;
  }
  return null;
 }
}
public class Piece {
 public int id,cores,exhaustion,boost;
 public bool used,embers,seaTriggered;
 public Card card;
 public bool tired=>exhaustion>0;
 internal bool holdsSoul;
 public bool high=>card.kind!="Magic"&&(cores>=card.level||holdsSoul&&card.releaseLv2);
 public string skill=>card.skill;
 public int Level=>card.kind=="Magic"?0:card.HasLv3&&cores>=card.lv3Cores?3:high?2:1;
 public int BaseBP=>Level==3?card.lv3BP:high?card.high:card.bp;
 public int ToNext=>high&&!card.HasLv3?0:(high?card.MaxCores:card.level)-cores;
 public int NextBP=>high?card.lv3BP:card.high;
}
public partial class Player {
 internal Player(){}
 public int flashPlays;
 public int life=5,stock=4,reserve=4,count;
 public bool keepSoul;
 public bool soul=true,hurt,depletedEnemy,changed,acted,phoenixHit,poppyDraw;
 Piece host;
 public Piece soulHost {
  get=>host;
  set{if(host!=null)host.holdsSoul=false;host=value;if(host!=null)host.holdsSoul=true;}
 }
 public List<Piece> removed=new List<Piece>();
 public readonly HashSet<Piece> converted=new HashSet<Piece>();
 Piece selectedSource;
 Piece[] selectedEx;
 public bool HasEx(Piece x)=>x.card.exSymbol||converted.Contains(x);
 public IEnumerable<Piece> Candidates(Piece source)=>source.card.inherit?
   trash.Where(x=>x.card.side==source.card.side&&HasEx(x)):Enumerable.Empty<Piece>();
 static bool BonusFamily(Piece x)=>x.card.Family("紅雲")||x.card.Family("煉翼");
 int Symbols(Piece source){
  int n=0;
  foreach(var x in field)if(x.card.side==source.card.side)n++;
  return n;
 }
 public Piece[] Suggested(Piece source){
  if(!source.card.inherit)return Array.Empty<Piece>();
  int slots=source.card.reduce;
  int missing=Math.Max(0,slots-Symbols(source));
  var pool=Candidates(source);
  if(source.skill=="ritenia"){
   pool=pool.OrderByDescending(BonusFamily);
   missing=Math.Max(missing,pool.Count(BonusFamily));
  }
  return pool.Take(Math.Min(slots,missing)).ToArray();
 }
 public bool SelectEx(Piece u,IEnumerable<Piece> cards){
  var chosen=cards.ToArray();
  if(!hand.Contains(u)||!u.card.inherit||chosen.Length>u.card.reduce||
     chosen.Distinct().Count()!=chosen.Length||chosen.Except(Candidates(u)).Any())return false;
  selectedSource=u;selectedEx=chosen;return true;
 }
 public void ClearEx(){selectedSource=null;selectedEx=null;}
 Piece[] Payment(Piece u)=>selectedSource==u?selectedEx:Suggested(u);
 public bool ValidEx(Piece u){
  if(selectedSource!=u)return true;
  foreach(var x in selectedEx)
   if(!u.card.inherit||!trash.Contains(x)||x.card.side!=u.card.side||!HasEx(x))return false;
  return true;
 }
 // Count only when quoting a fee. Spend still selects the exact physical cards.
 int ReductionCount(Piece u,int symbols){
  if(selectedSource==u)return selectedEx.Length;
  if(!u.card.inherit||u.card.reduce==0)return 0;
  int required=Math.Max(0,u.card.reduce-symbols),available=0,bonus=0;
  bool ritenia=u.skill=="ritenia";
  if(required==0&&!ritenia)return 0;
  foreach(var x in trash){
   if(x.card.side!=u.card.side||!HasEx(x))continue;
   available++;
   if(ritenia&&BonusFamily(x))bonus++;
  }
  return Math.Min(available,Math.Min(u.card.reduce,Math.Max(required,bonus)));
 }
 public int ExCount(Piece u)=>ReductionCount(u,Symbols(u));
 public bool WillRemove(Piece u,Piece x)=>Payment(u).Contains(x);
 public int RiteniaLimit(Piece u)=>4000+2000*Payment(u).Count(BonusFamily);
 public bool TakeTrash(Piece x){
  if(!trash.Remove(x))return false;
  converted.Remove(x);return true;
 }
 int Normal(Piece u,int symbols)=>Math.Max(0,u.card.cost-Math.Min(u.card.reduce,symbols+ReductionCount(u,symbols)));
 public List<Piece> deck=new List<Piece>(),hand=new List<Piece>(),field=new List<Piece>(),trash=new List<Piece>();
 public int Spent=>stock-Available;
 public Player(Catalog c,int[] list,Random r){
  if(!c.Legal(list))throw new ArgumentException("Illegal deck");
  for(int i=0;i<list.Length;i++)for(int j=0;j<list[i];j++)deck.Add(new Piece{id=i,card=c.cards[i]});
  for(int i=deck.Count-1;i>0;i--){int j=r.Next(i+1);var p=deck[i];deck[i]=deck[j];deck[j]=p;}
  for(int i=0;i<4;i++)Draw();
 }
 public int drawCount {get;private set;}
 // Move only the first turn draw back. Daily bonus draws retain their order.
 internal void UndoOpeningDraw(){
  deck.Insert(0,hand[4]);hand.RemoveAt(4);drawCount--;
 }
 public void Draw(){if(deck.Count>0){drawCount++;hand.Add(deck[0]);deck.RemoveAt(0);}}
 public int BP(Piece u)=>Math.Max(0,u.BaseBP+u.boost);
 // Quote the same default payment in the hand, reaction tray and confirmation.
 public int SpareCores{
  get{
   int total=0;
   foreach(var x in field)if(x!=soulHost)total+=Math.Max(0,x.cores-x.card.Minimum);
   return total;
  }
 }
 public (int fee,int borrow,bool keep,bool forced,bool option) Quote(Piece u,bool quick,bool useSoul=false){
  int symbols=Symbols(u);
  int normal=Normal(u,symbols);
  if(CanPayFromHost(u)){
   bool must=normal>reserve+(quick?0:SpareCores);
   bool pay=must||useSoul;
   return (pay?1:normal,pay?0:Math.Max(0,normal-reserve),!pay,must,!must);
  }
  bool forced=soul&&normal+u.card.Minimum>=reserve+(quick?0:SpareCores);
  bool discount=u.card.SoulMagic&&symbols>0&&normal>0;
  bool option=soul&&!forced&&(discount||u.skill=="lum"&&normal>0||u.skill=="raraia"||u.card.releaseLv2&&u.card.Minimum>0);
  bool keep=soul&&!forced&&!(option&&useSoul);
  int fee=soul&&!keep&&discount?1:normal;
  return (fee,Math.Max(0,fee+u.card.Minimum+(keep?1:0)-reserve),keep,forced,option);
 }
 public bool CanPayFromHost(Piece u)=>soulHost!=null&&u.card.SoulMagic&&Symbols(u)>0;
 public int ReserveFee(Piece u)=>!keepSoul&&CanPayFromHost(u)?0:Fee(u);
 public int Fee(Piece u){
  if(staged==u)return lockedFee;
  int n=Symbols(u);
  if(!keepSoul&&u.card.SoulMagic&&n>0&&(soul||soulHost!=null))return 1;
  return Normal(u,n);
 }
 public int Spend(Piece u){
  int fee=Fee(u);
  var ex=Payment(u);
  foreach(var x in ex){TakeTrash(x);removed.Add(x);}
  ClearEx();
  if(!keepSoul&&CanPayFromHost(u)){
   var previous=soulHost;soulHost=null;previous.cores--;
   if(previous.cores<previous.card.Minimum)Leave(previous);
   return ex.Length;
  }
  if(staged==u){reserve-=fee;if(use==SoulUse.Pay)soul=false;return ex.Length;}
  if((!keepSoul&&u.card.SoulMagic&&Symbols(u)>0)||fee==reserve)soul=false;
  reserve-=fee;return ex.Length;
 }
 public void Leave(Piece u){
  if(!field.Remove(u))return;
  if(soulHost==u){soulHost=null;soul=true;}
  reserve+=u.cores;u.cores=u.boost=u.exhaustion=0;u.seaTriggered=u.used=u.embers=false;trash.Add(u);
 }
 public bool CanAwaken(Piece u)=>!soul&&soulHost!=u&&(soulHost!=null||Spent>0);
 public void Damage(){life--;hurt=true;stock++;reserve++;}
}
public partial class Duel {
 public Player me,bot,active,other,priority;
 public Piece pending,blocker;
 public int turn,window,passes;
 public bool deckOut;
 bool attacking;
 public bool attack{
  get=>attacking;
  set{if(value&&!attacking&&active!=null){active.converted.Clear();active.ClearEx();}attacking=value;}
 }
 public bool over=>deckOut||me.life<=0||bot.life<=0;
 public bool flash=>window==1||window==3;
 public Player Actor=>flash?priority:window==2?other:active;
 // A rolled-back command can need a human answer even during an AI action.
 // Resolution is automatic and must never dispatch another move to Actor.
 public bool PendingChoice=>waiting!=null;
 public bool ResolvingCombat=>!over&&!PendingChoice&&window==4;
 public bool AwaitingPlayer=>!over&&(PendingChoice||window!=4&&Actor==me);
 public bool AwaitingBot=>!over&&!PendingChoice&&window!=4&&Actor==bot;
 public string log="";
 public readonly List<string> history=new List<string>();
 void Report(string msg){log=msg;history.Add(turn+"   "+msg);}
 public Duel(Catalog c,int[] a,int[] b,int seed){
  var r=new Random(seed);me=other=new Player(c,a,r);bot=active=new Player(c,b,r);End();
 }
 public bool CanPlay(Piece u)=>!over&&u!=null&&!attack&&active.hand.Contains(u)&&active.ValidEx(u)
  &&(u.card.kind=="Magic"||active.field.Count<20)&&active.reserve>=active.ReserveFee(u)+active.Placed(u);
 public bool CanFlash(Piece u)=>!over&&flash&&u!=null&&priority.hand.Contains(u)&&priority.ValidEx(u)&&u.card.kind=="Magic"&&priority.reserve>=priority.ReserveFee(u);
 public bool Play(Piece u,Piece pick=null,bool skipOptional=false,Piece[] group=null){
  if(!CanPlay(u)||group!=null&&(pick!=null||!ValidGroup(u,group))||pick!=null&&!Choices(u,false).Contains(pick))return false;
  var p=active;
  bool paySoul=u.skill=="lum"&&p.PayingSoul(u);
  int cap=u.skill=="ritenia"?p.RiteniaLimit(u):4000;
  int exCount=p.Spend(u);
  if(exCount>0)Report("Succession   EX removed x"+exCount);
  if(paySoul)p.soul=false;p.hand.Remove(u);
  Report(u.card.title+"   /   "+u.card.kind);
  if(u.card.kind=="Magic"){p.trash.Add(u);Magic(p,other,u,false,pick);}
  else {
   u.cores=p.Placed(u);p.reserve-=u.cores;p.field.Add(u);
   if(u.cores>0&&p.PlacingSoul(u)){p.soulHost=u;p.soul=false;}
   Summon(p,other,u,pick,paySoul,skipOptional,cap,group);
  }
  p.FinishCost();
  return true;
 }
 Piece Target(Player p,Func<Piece,bool> check=null)=>p.field.Where(x=>x.card.bp>0&&(check==null||check(x))).OrderByDescending(p.BP).FirstOrDefault();
 void Drain(Player p,Piece u,int n,bool self=false,bool ordinaryOnly=false){
  if(u==null)return;
  int take=Math.Min(n,ordinaryOnly?Ordinary(p,u):u.cores);
  if(take<=0)return;
  if(!ordinaryOnly&&p.soulHost==u&&take<u.cores&&Manual(p)&&
     Decide(p,u,"RETURN "+take+" CORE(S)   /   Include your Soul Core?","INCLUDE SOUL","ORDINARY ONLY")){
   p.soulHost=null;p.soul=true;
  }
  p.reserve+=take;u.cores-=take;
  if(take>0)Report(u.card.title+"   Core -"+take);
  if(u.cores==0){if(!self)(p==me?bot:me).depletedEnemy=true;Report("Depleted   "+u.card.title);p.Leave(u);}
 }
 void EffectTap(Player owner,Piece target){
  if(target==null||target.tired)return;
  Tap(target);
  OnEffectExhaust(owner);
 }
 void OnEffectExhaust(Player owner){
  if(owner!=active)return;
  var group=new Timing(this,"EXHAUST");
  foreach(var sea in owner.field.Where(v=>v.skill=="sea"&&!destroying.Contains(v))){
   group.Add(owner,sea,"Heavy exhaust",()=>sea.high&&!sea.seaTriggered&&other.field.Any(v=>Fighter(v)&&v.exhaustion==1),()=>{
    var victim=Aim(owner,other,"SEA   /   Heavy exhaust",v=>v.exhaustion==1,true);
    if(victim==null)return;
    Tap(victim,2);sea.seaTriggered=true;
   });
  }
  group.Resolve();
 }
 void Tap(Piece u,int amount=1){if(u!=null){u.exhaustion=Math.Min(2,u.exhaustion+amount);Report(u.card.title+(u.exhaustion==2?"   Heavy Exhaust":"   Exhaust"));}}
 void Bottom(Player p,int n){
  foreach(var x in Pick(p,"HAND   /   Return to deck in draw order",p.hand.OrderByDescending(z=>z.card.cost),n,n,true)){
   p.hand.Remove(x);p.deck.Add(x);
  }
 }
 void Summon(Player p,Player q,Piece u,Piece pick=null,bool paySoul=false,bool skipOptional=false,int cap=4000,Piece[] selected=null){
  if(!skipOptional)ClubSummon(p,q,u,pick);
  else if(u.skill=="revive"||u.skill=="aster"||u.skill=="rush")return;
  firedClause?.Invoke(p,u,u.card.kind=="Nexus"?"DEPLOY":"ON SUMMON","Play");
  switch(u.skill){
   case "draw":DrawCards(p,1);break;
   case "seek":case "search":case "aster":RevealThree(p,q,u);break;
   case "revive":Revive(p,q,u,pick);break;
   case "drain3":
    foreach(var x in selected??q.field.Where(Fighter).OrderBy(v=>v.cores).Take(3).ToArray())Drain(q,x,1);break;
   case "despair":{
    var chosen=selected??q.field.Where(Fighter).OrderBy(v=>v.cores).Concat(p.field.Where(v=>v!=u&&Fighter(v)).OrderByDescending(v=>v.cores)).Take(3).ToArray();
    bool depleted=chosen.Any(x=>x.cores==1);
    foreach(var x in chosen)Drain(q.field.Contains(x)?q:p,x,1,p.field.Contains(x));
    if(depleted){p.stock++;u.cores++;Report(u.card.title+"   Void > Core +1");}
    break;}
   case "lum":case "ritenia":Kill(q,pick??Target(q,v=>q.BP(v)<=(u.skill=="lum"&&!paySoul?3000:cap)));break;
   case "strip":case "nurse":var t=pick??Aim(p,q,"SUMMON   /   Reduce to one core",x=>u.skill=="nurse"||x.cores<=3);if(t!=null)Drain(q,t,t.cores-1);break;
   case "void":p.stock++;u.cores++;break;
   case "shark":p.stock++;if(pick==u)u.cores++;else p.reserve++;break;
   case "stock":p.stock++;break;
   case "rush":EffectTap(p,pick??Target(q,x=>!x.tired&&x.card.cost<=4));break;
   case "daisy":var daisy=pick??Target(q);if(daisy!=null&&daisy.tired)Tap(daisy,2);else EffectTap(p,daisy);break;
   case "nest":foreach(var x in selected??p.field.Where(Fish).Take(2).ToArray())ChangeBP(x,3000);break;
   case "genm":var group=selected??p.hand.Where(Ex).OrderByDescending(v=>v.card.cost).Take(2).ToArray();
    foreach(var v in group){p.hand.Remove(v);p.deck.Add(v);}DrawCards(p,group.Length);break;
  }
 }
 bool Fish(Piece u)=>Fighter(u)&&u.card.Family("甲魚");
 void Magic(Player p,Player q,Piece u,bool quick,Piece pick){
  firedClause?.Invoke(p,u,quick?"FLASH":"MAIN","Magic");
  Piece Enemy(Func<Piece,bool> filter=null)=>Aim(p,q,u.card.title+"   /   Choose enemy",x=>!Protected(q,x)&&(filter==null||filter(x)));
  var ally=pick??(p==active?pending:blocker);if(ally==null||!p.field.Contains(ally))ally=Target(p);
  switch(u.skill){
   case "feed":case "blaze":case "molt":case "claw":case "embers":
    if(!quick&&u.skill=="feed"){DrawCards(p,3);Bottom(p,2);}
    else if(!quick&&u.skill=="blaze")DrawCards(p,2);
    else if(!quick&&u.skill=="molt"){if(p.hand.Count>0){Bottom(p,p.hand.Count);DrawCards(p,q.hand.Count);}}
    else if(!quick&&u.skill=="claw"){
     Kill(q,pick??q.field.FirstOrDefault(v=>v.card.kind=="Nexus"&&!(v.high&&v.card.releaseLv2)));
     if(p.Spent>(!p.soul&&p.soulHost==null?1:0)&&p.field.Any(v=>Fighter(v)&&v.tired&&v.card.side==0)){p.reserve++;Report("Break Claw   Reserve +1");}
    }else if(u.skill=="embers"){
     if(ally==null||ally.card.side!=0)ally=Aim(p,p,"EMBERS   /   Choose a red Spirit",v=>v.card.side==0);
     if(ally!=null){ally.embers=true;ChangeBP(ally,3000*p.field.Count(v=>Fighter(v)&&v.tired));}
    }else ChangeBP(ally,u.skill=="blaze"||u.skill=="molt"?2000:3000);
    break;
   case "storm":{
    int cap=p.hurt?10000:7000;
    if(Cpu(p)&&pick==null){DestroyAll(q,StormTargets(q,cap));break;}
    var victims=new List<Piece>();
    for(int i=0;i<3;i++){
     var x=i==0&&pick!=null?pick:Aim(p,q,"FLAME STORM   /   Remaining "+cap+" BP   /   "+i+" of 3",
       v=>!victims.Contains(v)&&!Protected(q,v)&&q.BP(v)<=cap,true);
     if(x==null)break;
     cap-=q.BP(x);victims.Add(x);
    }
    DestroyAll(q,victims);
    break;
   }
   case "hurricane":Kill(q,pick??Enemy(v=>q.BP(v)<=(p.hurt?10000:7000)));break;
   case "bite":Drain(q,pick??Enemy(),2);break;
   case "theft":{
    var first=pick??Enemy(v=>v.cores==1);
    var second=p.hurt?Enemy(v=>v!=first&&v.cores==1):null;
    DestroyAll(q,new[]{first,second});break;
   }
   case "vortex":case "bubble":case "heavy":
    if(u.skill=="heavy")Tap(pick??Enemy(),2);else EffectTap(p,pick??Enemy(v=>!v.tired));
    if(u.skill=="bubble"&&p!=active)EffectTap(p,Enemy(v=>!v.tired&&v.card.cost<=3));break;
   case "strike":case "thorn":case "lance":case "mighty":
    if(u.skill=="mighty"&&!p.field.All(Ex)){Report("Mighty Critical Strike   EX-AID field required");break;}
    int lim=u.skill=="strike"?5:u.skill=="mighty"?3+p.field.Count:u.skill=="thorn"&&p.hurt?7:4;
    if(u.skill=="lance"&&pick!=null&&(pick.card.cost>lim||Manual(p))){
     var sacrifice=One(p,"LANCE   /   Destroy your Nexus to increase the limit",p.field.Where(v=>v.card.kind=="Nexus"&&v.card.cost+lim>=pick.card.cost).OrderBy(v=>v.card.cost),pick.card.cost<=lim);
     if(sacrifice==null&&pick.card.cost>lim)break;
     Kill(p,sacrifice);
    }
    Kill(q,pick??Enemy(v=>v.card.cost<=lim));
    if(p.hurt&&u.skill=="strike")Kill(q,Enemy(v=>v.card.cost<=3));break;
  }
 }
 public bool PlaceSoul(Piece u){
  if(over||attack||!active.soul||active.reserve<1||!active.field.Contains(u)||u.cores>=u.card.MaxCores)return false;
  active.soul=false;active.soulHost=u;active.reserve--;u.cores++;Report(u.card.title+"   Soul Core +1");
  return true;
 }
 public bool Core(Piece u,int delta,bool ordinary=false){
  if(delta<0&&ordinary&&Ordinary(active,u)==0)return false;
  if(over||attack||!active.field.Contains(u)||Math.Abs(delta)!=1||active.reserve<delta||u.cores+delta<0||delta>0&&u.cores>=u.card.MaxCores)return false;
  active.reserve-=delta;u.cores+=delta;
  if(delta==1&&active.reserve==0&&active.soul){active.soul=false;active.soulHost=u;}
  if(delta<0&&!ordinary&&active.soulHost==u){active.soulHost=null;active.soul=true;}
  Report(u.card.title+(delta>0?"   Core +1":"   Core -1"));
  if(u.cores<u.card.Minimum)active.Leave(u);
  return true;
 }
 public bool Ready(Piece u)=>u!=null&&!u.tired&&u.card.bp>0;
 public bool CanAttack(Piece u)=>!over&&attack&&turn>1&&pending==null&&active.field.Contains(u)&&Ready(u)&&(u.skill!="raraia"||active.soulHost==u);
 bool firstAttack,firstBlock;
 bool LevelUp(Piece x)=>x.skill=="first"||x.skill=="fantasy"||x.skill=="para";
 int Bonus(Piece x,bool first)=>first&&LevelUp(x)&&!x.high?x.card.high-x.card.bp:0;
 // Project printed and passive BP only. Trigger choices are never simulated here.
 public int PreviewDefense(Piece u)=>other.BP(u)+Bonus(u,!other.acted);
 public int PreviewPower(Piece u)=>PowerOf(u,!active.acted);
 public int Power=>pending==null?0:PowerOf(pending,firstAttack);
 int PowerOf(Piece pending,bool first){
  int power=active.BP(pending)+Bonus(pending,first)+
   (pending.skill=="fang"||pending.high&&(pending.skill=="rush"||pending.skill=="mono")?2000:0);
  foreach(var x in active.field)
   power+=x.skill=="gorge"&&pending.card.side==0?2000:x.skill=="reef"&&Fish(pending)?1000:0;
  return power;
 }
 public int Defense=>blocker==null?0:other.BP(blocker)+Bonus(blocker,firstBlock);
 public bool AttackOption(Piece u){
  if(!clubPlus||!CanAttack(u)||!u.high)return false;
  if(u.card.clubSkill=="attackBoost")return true;
  if(u.card.clubSkill=="attackDestroy")foreach(var x in other.field)if(AttackTarget(u,x))return true;
  return false;
 }
 public bool AttackTarget(Piece u,Piece target)=>u.card.clubSkill=="attackDestroy"&&other.field.Contains(target)
  &&Fighter(target)&&target.tired&&target.card.cost<=u.card.clubValue;
 public bool Declare(Piece u)=>Declare(u,null,false);
 public bool Declare(Piece u,Piece pick,bool skipOptional){
  if(!CanAttack(u)||pick!=null&&(skipOptional||!AttackOption(u)||!AttackTarget(u,pick)))return false;
  bool first=!active.acted;firstAttack=false;active.acted=true;pending=u;Tap(u);
  var group=new Timing(this,"ATTACK");
  if(u.skill=="sea")group.Add(active,u,"Exhaust / refresh",()=>!u.used,()=>{
   if(!Decide(active,u,"SEA   /   Use attack ability?"))return;
   u.used=true;
   var exhausted=Aim(active,other,"SEA   /   Exhaust an opponent",x=>!x.tired,true);
   Tap(exhausted);
   RefreshUnit(Manual(active)?Aim(active,active,"SEA   /   Refresh a friendly Spirit",x=>x.tired,true):u);
   if(exhausted!=null)OnEffectExhaust(active);
  });
  if(u.skill=="phoenix")group.Add(active,u,"Soul refresh",()=>!u.used&&active.CanAwaken(u),()=>{
   if(!Decide(active,u,"PHOENIX   /   Move the Soul Core here to refresh?"))return;
   var host=active.soulHost;
   active.soulHost=u;
   if(host!=null&&--host.cores<host.card.Minimum)active.Leave(host);
   u.cores++;u.exhaustion=0;u.used=true;
  });
  if(clubPlus&&!skipOptional){
   if(u.card.clubSkill=="attackBoost")group.Add(active,u,"BP up",()=>u.high,()=>ChangeBP(u,u.card.clubValue));
   if(u.card.clubSkill=="attackDestroy")group.Add(active,u,"Destroy",()=>u.high,()=>Kill(other,pick??Target(other,x=>AttackTarget(u,x))));
  }
  if(u.card.Family("暗紫"))foreach(var source in active.field.Where(v=>v.skill=="legacy"))
   group.Add(active,source,"Return core",()=>source.high,()=>Drain(other,Aim(active,other,"LEGACY   /   Return a core, leave at least one",x=>x.card.cost<=6&&x.cores>1,drain:1),1));
  // A Lv1 attacker may not choose its Lv2 text before Level Up (9-4-1-3).
  bool unlock=first&&LevelUp(u)&&!u.high;
  if(first&&LevelUp(u))group.Add(active,u,"Level Up",()=>true,()=>{
   firstAttack=true;
   if(unlock&&AttackName(u)!=null&&AttackEnabled(u))AttackSkill(u);
  });
  if(!unlock&&AttackName(u)!=null)group.Add(active,u,AttackName(u),()=>AttackEnabled(u),()=>AttackSkill(u));
  Snipe(group,active,other,u);
  group.Resolve();
  Report(u.card.title+" attacks");
  if(active.field.Contains(u))OpenWindow(1);else window=4;
  return true;
 }
 string AttackName(Piece u){
  switch(u.skill){
   case "seek":return "Revive";
   case "despair":case "nurse":return "Return core";
   case "fang":case "fantasy":return "Draw";
   case "revive":return u.card.freeRevival?null:"Destroy";
   case "max":case "para":return "Destroy";
   case "muteki":return "Refresh";
   default:return null;
  }
 }
 bool AttackEnabled(Piece u){
  if(!u.high&&!(firstAttack&&(u.skill=="para"||u.skill=="fantasy")))return false;
  switch(u.skill){
   case "seek":return active.field.Any(x=>x.skill=="revive"&&!x.card.freeRevival);
   case "fang":return active.hand.Count<=5;
   case "fantasy":case "max":return active.field.Any(x=>x!=u&&Fighter(x)&&Ex(x));
   case "muteki":return active.field.Any(x=>x!=u&&!x.tired&&Fighter(x)&&Ex(x));
   default:return true;
  }
 }
 void AttackSkill(Piece u){
   switch(u.skill){
    case "seek":var handler=active.field.FirstOrDefault(x=>x.skill=="revive"&&!x.card.freeRevival);
     if(handler!=null)Revive(active,other,handler);break;
    case "despair":var victim=Aim(active,other,"DESPERADO   /   Leave one ordinary core",x=>x.card.cost<=5&&Ordinary(other,x)>1);
     if(victim!=null)Drain(other,victim,Ordinary(other,victim)-1,ordinaryOnly:true);break;
    case "fang":if(active.hand.Count<=5)DrawCards(active,1);break;
    case "fantasy":if(active.field.Count(v=>Fighter(v)&&Ex(v))>1){DrawCards(active,2);Bottom(active,2);}break;
    case "para":case "revive":case "max":if(u.skill=="revive"&&u.card.freeRevival||u.skill=="max"&&!active.field.Any(v=>v!=u&&Fighter(v)&&Ex(v)))break;int limit=u.skill=="para"?5:3;Kill(other,Aim(active,other,"ATTACK   /   Destroy a Spirit",v=>v.card.cost<=limit&&(u.skill!="revive"||v.tired)));break;
    case "nurse":var target=Aim(active,other,"ATTACK   /   Remove one ordinary core",v=>Ordinary(other,v)>0,drain:1);if(target!=null){Drain(other,target,1,ordinaryOnly:true);if(target.cores==0)DrawCards(active,1);}break;
    case "muteki":
     var helper=Aim(active,active,"MUTEKI   /   Exhaust an ally to refresh",v=>v!=u&&!v.tired&&Ex(v),true,helper:true);
     if(helper!=null){Tap(helper);RefreshUnit(u);OnEffectExhaust(active);}
     break;
   }
 }
 void OpenWindow(int stage){window=stage;priority=other;passes=0;}
 public void Pass(){
  if(!flash)return;
  if(++passes==2){window++;passes=0;}
  priority=priority==active?other:active;
 }
 public bool Flash(Piece u,Piece pick=null){
  if(!CanFlash(u)||pick!=null&&!Choices(u,true).Contains(pick))return false;
  var p=priority;var q=p==active?other:active;
  int spentEx=p.Spend(u);if(spentEx>0)Report("Succession   EX removed x"+spentEx);p.hand.Remove(u);p.trash.Add(u);p.flashPlays++;Report("Flash / "+u.card.title);Magic(p,q,u,true,pick);
  p.FinishCost();priority=q;passes=0;
  if(!active.field.Contains(pending)||(blocker!=null&&!other.field.Contains(blocker)))window=4;
  return true;
 }
 public bool Forced{
  get{
   if(pending!=null&&pending.skill=="challenge")foreach(var x in other.field)if(Ready(x))return true;
   return false;
  }
 }
 public Piece Block(){
  var legal=other.field.Where(Ready).OrderBy(other.BP);
  return legal.FirstOrDefault(v=>other.BP(v)>=Power)??(other.life<=2||Forced?legal.FirstOrDefault():null);
 }
 public bool Defend(Piece unit){
  if(window!=2||unit==null&&Forced||unit!=null&&(!other.field.Contains(unit)||!Ready(unit)))return false;
  blocker=unit;
  Report(unit==null?"No block":unit.card.title+" blocks");
  if(unit!=null){bool first=!other.acted;firstBlock=false;other.acted=true;Tap(unit);
   var group=new Timing(this,"BLOCK");
   if(first&&LevelUp(unit))group.Add(other,unit,"Level Up",()=>true,()=>firstBlock=true);
   if(pending.skill=="challenge")group.Add(active,pending,"Refresh",()=>pending.high&&other.field.Contains(unit)&&Defense<=5000,()=>pending.exhaustion=0);
   if(unit.skill=="revive"&&unit.card.freeRevival)
    group.Add(other,unit,"Return core",()=>unit.high&&active.field.Contains(pending)&&Ordinary(active,pending)>0,()=>Drain(active,pending,1,ordinaryOnly:true));
   if(unit.skill=="muteki")group.Add(other,unit,"Refresh",()=>unit.high&&other.field.Any(x=>x!=unit&&Fighter(x)&&Ex(x)&&!x.tired),()=>{
    var helper=Aim(other,other,"MUTEKI   /   Exhaust an ally to refresh",x=>x!=unit&&Ex(x)&&!x.tired,true,helper:true);
    if(helper!=null){Tap(helper);RefreshUnit(unit);}
   });
   Snipe(group,other,active,unit);
   group.Resolve();
   if(active.field.Contains(pending)&&other.field.Contains(unit))OpenWindow(3);else window=4;}
  else window=4;
  return true;
 }
 public void Resolve(){
  if(window!=4||pending==null)return;
  var a=pending;var b=blocker;
  if(active.field.Contains(a)){
   if(b==null){
    other.Damage();Report(a.card.title+"   /   LIFE -1");
    if(a.skill=="drain3"&&a.high&&active.depletedEnemy&&other.life>0){other.Damage();Report("Depletion bonus   LIFE -1");}
    var group=new Timing(this,"LIFE HIT");
    if(a.embers)group.Add(active,a,"Destroy Nexus",()=>true,()=>Kill(other,One(active,"EMBERS   /   Destroy an enemy Nexus",other.field.Where(v=>v.card.kind=="Nexus"&&v.card.cost<=4))));
    var pop=active.field.FirstOrDefault(v=>v.skill=="poppy"&&v.card.title!=a.card.title&&!active.poppyDraw);
    if(pop!=null&&Ex(a))group.Add(active,pop,"Draw / bottom",()=>!active.poppyDraw,()=>{active.poppyDraw=true;DrawCards(active,2);Bottom(active,1);});
    group.Resolve();
   }else if(other.field.Contains(b)){
    int x=Power,y=Defense;
    DestroyTogether((active,y>=x?a:null),(other,x>=y?b:null));Report(x+" BP   vs   "+y+" BP");
   }
   if(a.skill=="phoenix"&&a.high&&!active.phoenixHit&&active.field.Contains(a)&&other.life>0){active.phoenixHit=true;other.Damage();Report("Phoenix   LIFE -1");}
  }
  window=0;pending=blocker=null;priority=null;
 }

 // Presentation observers buffer identities only. They never decide an effect.
 internal Action<Player,Piece> revealedCard=null,triggeredCard=null;
 internal Action<Piece> onDestroying=null,onTrigger=null;
 internal Action<Player,Piece,string,string> firedClause=null;
 bool orderChosen;
 public bool ChooseOpener(bool playerFirst){
  if(orderChosen||turn!=1||active!=me||attack||window!=0||PendingChoice||
     me.hand.Count<5||me.drawCount!=me.hand.Count||bot.drawCount!=bot.hand.Count||
     me.field.Count!=0||bot.field.Count!=0||me.trash.Count!=0||bot.trash.Count!=0)return false;
  orderChosen=true;
  if(!playerFirst){
   me.UndoOpeningDraw();
   bot.Draw();
   active=bot;other=me;
  }
  return true;
 }
 public void End(){
  if(over||pending!=null)return;
  if(turn>0){
   var group=new Timing(this,"END STEP");
   foreach(var u in active.field){
    if(u.skill=="ritenia")group.Add(active,u,"Recover core",()=>u.high&&active.Spent>(!active.soul&&active.soulHost==null?1:0),()=>{
     if(Decide(active,u,"RITENIA   /   Recover an ordinary core here?"))u.cores++;
    });
    if(u.skill=="genm")group.Add(active,u,"Refresh",()=>u.high&&active.field.Any(x=>Fighter(x)&&x.tired&&Ex(x)),()=>{
     var v=Aim(active,active,"GENM   /   Refresh EX-AID",x=>x.tired&&Ex(x),true);if(v!=null)v.exhaustion=0;
    });
    if(u.skill=="daisy")group.Add(active,u,"Heavy exhaust",()=>u.high&&other.field.Count(Ready)<=1,()=>{
     var v=One(other,"DAISY   /   Choose your Spirit to heavily exhaust",other.field.Where(x=>Fighter(x)&&x.exhaustion<2).OrderBy(other.BP));if(v!=null)Tap(v,2);
    });
   }
   group.Resolve();
  }
  active.converted.Clear();active.ClearEx();
  var tmp=other;other=active;active=tmp;turn++;attack=false;
  foreach(var s in new[]{me,bot}){s.changed=s.depletedEnemy=s.hurt=s.acted=s.phoenixHit=s.poppyDraw=false;foreach(var v in s.field){v.seaTriggered=v.used=v.embers=false;v.boost=0;}}
  if(active.deck.Count==0){deckOut=true;Report("Deck empty at Start");return;}
  if(turn>1)active.stock++;
  active.Draw();active.reserve=active.stock-active.field.Sum(v=>v.cores);
  active.soul=active.soulHost==null;
  foreach(var u in active.field)u.exhaustion=Math.Max(0,u.exhaustion-1);
  Report("Turn "+turn+"   /   Draw and refresh");
 }
 public void Step(){
  if(over)return;
  if(window==4){Resolve();return;}
  if(window==2){Defend(Block());return;}
  if(flash){var nest=priority.field.FirstOrDefault(CanNest);if(nest!=null){NestFlash(nest);return;}var magic=priority.hand.FirstOrDefault(CanFlash);if(magic!=null)Flash(magic);else Pass();return;}
  if(!attack){
   if(AutoConvert())return;
   var reef=active.field.FirstOrDefault(CanRecycle);
   if(reef!=null&&Recycle(reef))return;
   var p=active.hand.Where(CanPlay).OrderByDescending(u=>u.card.bp>0?20+u.card.cost:u.card.kind=="Nexus"?10:0).FirstOrDefault();
   if(p!=null){Play(p);return;}
   var boost=active.field.Where(u=>u.card.bp>0&&!u.high).OrderByDescending(active.BP).FirstOrDefault();
   if(boost!=null&&Core(boost,1))return;
   attack=true;
  }
  var a=active.field.Where(CanAttack).OrderByDescending(active.BP).FirstOrDefault();
  if(a==null||!Declare(a))End();
 }
}
}
