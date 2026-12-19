using System;
using System.Linq;
using BattleSpiritsCrossover;
static class CardEffectChecks {
 static int passed;
 static void Check(bool ok,string name){if(!ok)throw new Exception(name);passed++;}
 public static void Run(Catalog db){
  passed=0;
  var extra=db.cards.Where(c=>!string.IsNullOrEmpty(c.clubSkill)).ToArray();
  Check(extra.Length==7 && extra.All(c=>!string.IsNullOrEmpty(c.clubText)), "Club metadata");
  Check(extra.Select(c=>c.clubSkill).Distinct().OrderBy(x=>x).SequenceEqual(
   new[]{"attackBoost","attackDestroy","boostEx","readyGreen","recoverPurple","weaken"}),"Club handlers");
  Duel New(){
   var d=new Duel(db,db.Recipe(0),db.Recipe(1),44);
   foreach(var p in new[]{d.me,d.bot}){p.hand.Clear();p.field.Clear();p.deck.Clear();p.stock=p.reserve=30;}
   return d;
  }
  Piece U(int id,int cores=1)=>new Piece{id=id,card=db.cards[id],cores=cores};
  Piece Add(Player p,int id,int cores=1){var u=U(id,cores);p.field.Add(u);p.reserve-=cores;return u;}
  bool Cast(Duel d,int id,Piece target=null){var u=U(id,0);d.me.hand.Add(u);return d.Play(u,target);}
  var d=New();var a=U(0,0);var b=U(26,0);var c=U(28,0);var z=U(2,0);
  d.me.deck.AddRange(new[]{a,b,c,z});Check(Cast(d,28)&&d.me.hand.Single()==b&&d.me.deck.SequenceEqual(new[]{z,a,c}),"Search and bottom");
  d=New();d.me.deck.AddRange(new[]{a,c});Check(Cast(d,28)&&d.me.hand.Count==0&&d.me.deck.SequenceEqual(new[]{a,c}),"Search miss");
  d=New();var x=Add(d.bot,0);var y=Add(d.bot,7);
  var spell=U(3,0);d.me.hand.Add(spell);int reserve=d.me.reserve;
  Check(!d.Play(spell,spell)&&d.me.reserve==reserve&&d.me.hand.Contains(spell),"Reject invalid target");
  Check(d.Play(spell,y)&&d.bot.trash.Contains(y)&&d.bot.field.Contains(x),"Select destruction target");
  d=New();x=Add(d.bot,0);Check(Cast(d,0)&&d.bot.BP(x)==4000,"Standard");
  d=New();d.clubPlus=true;x=Add(d.bot,0);Check(Cast(d,0,x)&&d.bot.BP(x)==2000,"Club debuff");
  d.bot.deck.Add(z);d.End();Check(d.bot.BP(x)==4000,"Debuff expires");
  d=New();d.clubPlus=true;x=Add(d.me,26);Check(Cast(d,27,x)&&d.me.BP(x)==3000,"Club buff");
  d=New();d.clubPlus=true;y=U(13,0);d.me.trash.Add(y);
  Check(Cast(d,1,y)&&d.me.hand.Contains(y)&&!d.me.trash.Contains(y),"Recover");
  d=New();y=U(13,0);d.me.trash.Add(y);
  Check(Cast(d,2,y)&&d.me.field.Contains(y)&&y.cores==1&&!d.me.trash.Contains(y),"Revive");
  d=New();x=Add(d.bot,16);d.bot.deck.Add(a);
  Check(Cast(d,3)&&d.bot.hand.Contains(a),"On destruction");
  d=New();x=Add(d.bot,16);d.bot.deck.Add(a);
  Check(Cast(d,43)&&d.bot.hand.Count==0&&d.bot.trash.Contains(x),"Depletion is not destruction");
  d=New();x=Add(d.me,48,3);d.me.hand.Add(U(45,0));d.me.deck.Add(a);
  Check(d.Recycle(x)&&!d.Recycle(x)&&d.me.hand.Contains(a),"Once per turn");
  d=New();d.turn=3;d.attack=true;x=Add(d.me,26);var sniper=Add(d.me,33);
  Add(d.bot,0);Add(d.bot,7);
  Check(d.Declare(x)&&d.Power==x.card.high&&sniper.tired&&d.bot.trash.Count==2,"Level up and Snipe");
  d=New();d.turn=3;d.attack=true;x=Add(d.me,38);d.Declare(x);spell=U(43,0);d.bot.hand.Add(spell);
  Check(!d.Choices(spell,true).Contains(x)&&!d.Flash(spell,x),"Magic immunity");
  d=New();d.turn=3;d.attack=true;x=Add(d.me,0);y=Add(d.bot,24,3);
  d.Declare(x);d.Pass();d.Pass();
  Check(d.Defend(y)&&d.window==4&&d.me.trash.Contains(x),"Block depletion");
  d.Resolve();Check(d.bot.life==5&&d.pending==null,"No damage from missing attacker");
  d=New();d.me.deck.AddRange(new[]{a,b,c,z});Check(Cast(d,58)&&d.me.hand.SequenceEqual(new[]{a,b}),"Draw two");
  d=New();d.turn=3;d.attack=true;x=Add(d.me,0);d.Declare(x);d.Pass();d.Pass();y=Add(d.bot,7);
  d.Defend(y);spell=U(58,0);d.bot.hand.Add(spell);
  Check(d.Flash(spell,y)&&d.Defense==4000,"Flash BP changes combat");
  d=New();x=Add(d.bot,0);y=Add(d.bot,7);Add(d.bot,0);
  Check(Cast(d,17,y)&&d.bot.trash.Count==2&&d.bot.field.Count==1,"Combined destruction limit");
  d=New();x=Add(d.bot,0);Check(Cast(d,51,x)&&x.exhaustion==2,"Heavy exhaust");
  d.bot.deck.Add(a);d.End();Check(x.exhaustion==1,"One refresh skipped");
  d=New();d.turn=3;d.attack=d.clubPlus=true;
  var attacker=Add(d.me,30,db.cards[30].level);
  x=Add(d.bot,0);y=Add(d.bot,0);x.exhaustion=1;
  Check(d.AttackOption(attacker)&&!d.Declare(attacker,y,false)&&!attacker.tired,"Reject ready target before paying");
  y.exhaustion=1;
  Check(d.Declare(attacker,y,false)&&d.bot.trash.Contains(y)&&d.bot.field.Contains(x),"Choose exhausted defender");
  d=New();d.turn=3;d.attack=d.clubPlus=true;
  attacker=Add(d.me,30,db.cards[30].level);x=Add(d.bot,0);x.exhaustion=1;
  Check(d.Declare(attacker,null,true)&&d.bot.field.Contains(x),"Skip optional destruction");
  foreach(bool skip in new[]{false,true}){
   d=New();d.turn=3;d.attack=d.clubPlus=true;attacker=Add(d.me,7,db.cards[7].level);
   Check(d.Declare(attacker,null,skip)&&attacker.boost==(skip?0:attacker.card.clubValue),"Attack boost opt-out");
  }
  d=New();x=Add(d.me,0,2);d.me.reserve=1;
  Check(d.me.SpareCores==1,"Only ordinary spare cores");
  d.me.soulHost=x;d.me.soul=false;
  Check(d.me.SpareCores==0,"Do not move a Soul host");
  Check(db.cards.All(v=>!v.HasLv3),"No invented Lv3 in Standard 61");
  Check(db.cards.Select((v,i)=>U(i,0)).Where(v=>v.card.kind=="Magic").All(v=>v.Level==0&&!v.high),"Magic has no levels");
  Check(U(31,3).BaseBP==3000&&U(31,4).BaseBP==6000,"Poppy Lv2");
  Check(U(37,2).BaseBP==8000&&U(37,3).BaseBP==10000,"Para-DX Lv2");
  Check(U(35,0).Level==1&&U(35,2).Level==2&&U(35,2).BaseBP==0,"Nexus levels");
  foreach(int id in new[]{2,24}){
   d=New();y=U(14,0);d.me.trash.Add(y);reserve=d.me.reserve;
   Check(Cast(d,id,y)&&d.me.field.Contains(y)&&reserve-d.me.reserve==db.cards[id].cost+2+(id==2?3:0),"Cost 3 revival payment "+id);
  }
  foreach(int cores in new[]{1,2}){
   d=New();x=Add(d.me,0,2);y=Add(d.bot,41,cores);
   Check(Cast(d,3,y)&&x.cores==3-cores,"Sukurusu destruction Lv"+cores);
  }
  d=New();d.turn=3;Add(d.bot,0);Check(Cast(d,6)&&d.me.depletedEnemy,"Depletion marker");
  x=d.me.field.Single();for(int i=0;i<3;i++)d.Core(x,1);
  d.attack=true;d.Declare(x);d.Pass();d.Pass();d.Defend(null);d.Resolve();
  Check(d.bot.life==3,"Duke Lv2 unblocked damage");
  d.bot.deck.Add(a);d.End();Check(!d.me.depletedEnemy,"Depletion marker expires");
  d=New();x=Add(d.me,11,4);y=Add(d.bot,7);d.turn=3;d.attack=true;
  Check(d.Declare(x)&&!x.tired&&y.exhaustion==2,"Sea Lv2 heavy exhaustion");
  d=New();x=Add(d.me,21,3);d.me.reserve--;d.bot.deck.Add(a);d.End();
  Check(x.cores==4&&d.me.Spent==0,"Ritenia end step");
  d=New();x=Add(d.me,48,0);y=Add(d.bot,4);
  Check(Cast(d,54,y)&&d.me.trash.Contains(x)&&d.bot.trash.Contains(y),"Lance extended target");
  d=New();x=Add(d.me,48,3);d.me.hand.Add(U(49,0));d.me.deck.Add(a);
  Check(d.Recycle(x)&&d.me.hand.Contains(a),"Reef accepts Armored Fish Magic");
  d=New();x=Add(d.me,34);x.exhaustion=1;d.me.hand.Add(U(37,0));y=U(38,0);d.me.hand.Add(y);reserve=d.me.reserve;
  Check(d.ChangeForm(x)&&d.me.field.Contains(y)&&y.cores==1&&d.me.hand.Contains(x)&&d.me.reserve==reserve,"F-Change cost and name");
  x=Add(d.me,34);x.exhaustion=1;d.me.hand.Add(U(38,0));
  Check(!d.ChangeForm(x),"F-Change once per name");
  d=New();d.turn=3;d.attack=true;x=Add(d.me,52,4);y=Add(d.me,45);
  d.Declare(y);Check(y.tired&&!d.NestFlash(x),"No Nest before priority");
  d.Pass();Check(d.NestFlash(x)&&!y.tired&&d.priority==d.bot,"Nest Flash priority and refresh");
  y.exhaustion=1;d.Pass();Check(!d.NestFlash(x),"Nest once per turn");
  d=New();var third=new Piece{card=new Card{kind="Spirit",level=2,bp=1000,high=3000,lv3Cores=4,lv3BP=7000},cores=1};
  d.me.field.Add(third);
  Check(third.Level==1&&third.ToNext==1&&d.Core(third,1)&&third.Level==2&&third.ToNext==2,"Lv1 to Lv2");
  Check(d.Core(third,1)&&d.Core(third,1)&&third.Level==3&&d.me.BP(third)==7000&&!d.Core(third,1),"Optional Lv3 cap");
  Check(d.Core(third,-1)&&third.Level==2&&d.me.BP(third)==3000,"Lv3 downgrade");
  Check(db.cards.Count(v=>v.exSymbol)==23&&db.cards.Count(v=>v.inherit)==14,"EX and Succession are distinct");
  d=New();var red=U(0,0);var flame=U(56,0);var wrong=U(1,0);var normal=U(55,0);
  d.me.trash.AddRange(new[]{red,flame,wrong,normal});
  var rit=U(21,0);d.me.hand.Add(rit);
  Check(d.me.Candidates(rit).SequenceEqual(new[]{red,flame}),"Only same-color EX");
  Check(!d.me.SelectEx(rit,new[]{red,red})&&!d.me.SelectEx(rit,new[]{wrong})&&!d.me.SelectEx(rit,new[]{normal}),"No duplicate or illegal EX");
  var more=U(0,0);d.me.trash.Add(more);
  Check(!d.me.SelectEx(rit,new[]{red,flame,more}),"Printed cap");
  Check(d.me.SelectEx(rit,Array.Empty<Piece>())&&d.me.Fee(rit)==6,"Decline Succession");
  Check(d.me.SelectEx(rit,new[]{red})&&d.me.Fee(rit)==5&&d.me.Quote(rit,false).fee==5,"Payment quote");
  d.me.ClearEx();
  Check(d.me.trash.Count==5&&d.me.removed.Count==0&&d.me.reserve==30,"Cancel is non-destructive");
  Add(d.me,0);Add(d.me,7);
  Check(d.me.SelectEx(rit,new[]{red,flame})&&d.me.Fee(rit)==4&&d.me.RiteniaLimit(rit)==8000,"EX before field reductions");
  x=Add(d.bot,6);y=Add(d.bot,6,4);reserve=d.me.reserve;
  Check(!d.Play(rit,y)&&d.me.reserve==reserve&&d.me.trash.Contains(red),"Illegal BP target pays nothing");
  Check(d.Play(rit,x)&&d.me.removed.SequenceEqual(new[]{red,flame})&&d.bot.trash.Contains(x)&&d.me.reserve==reserve-5,"Ritenia two qualifying EX");
  var restored=Duel.View(db,d.Snapshot());
  Check(restored.me.removed.Count==2&&restored.me.trash.Count==3,"Exile survives replay");
  d=New();rit=U(21,0);d.me.hand.Add(rit);d.me.trash.Add(U(39,0));
  Check(d.me.Fee(rit)==5&&d.me.RiteniaLimit(rit)==4000,"Red EX outside eligible families");
  d=New();var convert=Add(d.me,23,3);x=U(14,0);y=U(15,0);d.me.trash.AddRange(new[]{x,y});
  Check(d.ConvertSymbol(convert,x)&&!d.ConvertSymbol(convert,y)&&!x.card.exSymbol,"Aster once, no catalog mutation");
  var empress=U(24,0);d.me.hand.Add(empress);
  Check(d.me.SelectEx(empress,new[]{x})&&!d.Choices(empress,false).Contains(x)&&!d.Play(empress,x),"Cannot revive same payment");
  Check(d.Play(empress,y)&&d.me.removed.Contains(x)&&d.me.field.Contains(y)&&!d.me.converted.Contains(x),"Affordable revival after EX");
  d=New();convert=Add(d.me,23,3);x=U(14,0);d.me.trash.Add(x);d.ConvertSymbol(convert,x);
  restored=Duel.View(db,d.Snapshot());
  Check(restored.me.HasEx(restored.me.trash[0]),"Temporary EX replay");
  d.attack=true;Check(!d.me.HasEx(x)&&!d.ConvertSymbol(convert,x),"Expires after Main");
  d=New();x=Add(d.me,35,0);Check(d.PlaceSoul(x)&&x.Level==2&&x.cores==1,"Nexus True Release");
  Check(d.Core(x,-1)&&x.Level==1&&d.me.soul,"Soul removed");
  y=Add(d.me,21);Check(d.PlaceSoul(y)&&y.BaseBP==8000&&y.ToNext==0,"Spirit True Release");
  d=New();x=Add(d.me,0);d.me.soulHost=x;d.me.soul=false;Check(!x.high,"No unprinted True Release");
  d=New();d.turn=3;d.attack=true;x=Add(d.me,7);d.Declare(x);
  var quick=U(58,0);d.bot.hand.Add(quick);d.bot.trash.Add(U(10,0));d.bot.reserve=3;
  Check(d.CanFlash(quick)&&d.Flash(quick)&&d.bot.reserve==0&&d.bot.removed.Count==1&&d.bot.trash.Single()==quick,"Flash Succession removes Magic");
  d=New();x=Add(d.bot,7);Check(Cast(d,25)&&d.bot.trash.Contains(x)&&d.me.field.Single().cores==2,"Despair resolves with fewer than three");
  d=New();var duke=U(6,0);d.me.hand.Add(duke);x=Add(d.bot,0);y=Add(d.bot,7);
  Check(!d.Play(duke,group:new[]{x,x})&&d.Play(duke,group:new[]{y})&&d.bot.field.Single()==x,"Optional group targets");
  d=New();var shark=U(59,0);d.me.hand.Add(shark);Check(d.Play(shark,shark)&&shark.cores==2,"Shark places core on itself");
  d=New();var para=U(37,0);d.me.hand.Add(para);Check(!d.ChangeCostMatches(para,5),"Change cost requires low Life");
  d.bot.life=3;Check(d.ChangeCostMatches(para,5)&&d.ChangeCostMatches(para,7)&&para.card.cost==7,"Optional cost only in F-Change");
  d=New();x=Add(d.me,41,1);d.me.soulHost=x;d.me.soul=false;d.me.stock=1;d.me.reserve=0;
  y=Add(d.bot,7);spell=U(43,0);d.me.hand.Add(spell);
  Check(d.me.Quote(spell,false).forced&&d.CanPlay(spell)&&d.Play(spell,y)&&d.me.Spent==1&&d.me.reserve==0&&d.me.trash.Contains(x)&&d.me.soulHost==null,"Soul Magic from field without reserve");
  d=New();x=Add(d.me,41);d.me.soulHost=x;d.me.soul=false;d.me.keepSoul=true;
  Check(Cast(d,43)&&d.me.soulHost==x&&d.me.Spent==5,"Decline field Soul Magic");
  d=New();x=U(14,0);d.me.trash.Add(x);y=U(2,0);d.me.hand.Add(y);
  Check(d.Play(y,null,true)&&d.me.trash.Contains(x),"Decline optional revival");
  d=New();x=Add(d.me,26);sniper=Add(d.me,33);y=Add(d.bot,7);d.turn=3;d.attack=true;
  Check(d.Declare(x)&&sniper.tired&&d.bot.trash.Contains(y),"Snipe with one legal target");
  // One controlled play for every print. Check payment and zone identity separately
  // from the effect-specific assertions above.
  for(int index=0;index<db.cards.Length;index++){
   d=New();var unit=U(index,0);d.me.hand.Add(unit);
   var token=U(new[]{0,43,46,26}[unit.card.side],0);
   d.me.trash.Add(token);
   var quote=d.me.Quote(unit,false);
   d.me.keepSoul=quote.keep;
   int expected=unit.card.cost-(unit.card.inherit?1:0);
   Check(quote.fee==expected&&d.me.Fee(unit)==expected&&d.Play(unit)&&
    !d.me.hand.Contains(unit)&&d.me.removed.Contains(token)==unit.card.inherit&&
    d.me.trash.Contains(token)!=unit.card.inherit&&
    (unit.card.kind=="Magic"?d.me.trash:d.me.field).Contains(unit)&&
    d.me.reserve>=0&&d.me.Spent>=0,"Print payment "+unit.card.code);
  }
  Console.WriteLine(passed+" isolated card effect checks passed");
 }
}
