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
  // Human decisions suspend deterministic rules without paying twice or exposing a cancel route.
  d=New();var searcher=U(28,0);d.me.hand.Add(searcher);
  var copyA=U(26,0);var copyB=U(26,0);var miss=U(0,0);var nextCard=U(22,0);
  d.me.deck.AddRange(new[]{copyA,miss,copyB,nextCard});
  int records=d.history.Count;
  var cmd=d.Interactive(()=>d.Play(searcher));
  Check(!cmd.Done&&cmd.Prompt.display.Length==3&&cmd.Prompt.cards.Length==2&&!cmd.Answer(miss),"Show three, reject illegal pick");
  Check(cmd.Answer(copyB)&&cmd.Prompt.ordered&&d.me.reserve==30&&d.history.Count==records,"No cost or log duplication while choosing");
  Check(!cmd.Answer(miss,miss)&&!cmd.Answer(miss)&&!cmd.Answer(copyB,miss),"Reject repeated, missing and stale cards");
  Check(cmd.Answer(miss,copyA)&&cmd.Done&&!cmd.Answer(copyB)&&d.me.hand.Single()==copyB&&d.me.deck.SequenceEqual(new[]{nextCard,miss,copyA}),"Exact physical copy and deck order");
  Check(d.me.reserve==26&&d.me.field.Single()==searcher,"Single committed summon");
  d=New();var ast=U(23,0);d.me.hand.Add(ast);var dark=U(14,0);var alt=U(41,0);d.me.deck.AddRange(new[]{dark,alt,miss});
  x=Add(d.bot,7,2);y=Add(d.bot,0,2);
  cmd=d.Interactive(()=>d.Play(ast));
  Check(cmd.Answer(dark)&&cmd.Answer(alt,miss)&&cmd.Answer(x)&&cmd.Done&&x.cores==1&&y.cores==2&&d.me.trash.Single()==dark,"Discard, order, then choose drain target");
  d=New();var feed=U(53,0);d.me.hand.Add(feed);d.me.deck.AddRange(new[]{copyA,copyB,miss});
  cmd=d.Interactive(()=>d.Play(feed));
  Check(cmd.Prompt.min==2&&cmd.Answer(copyB,copyA)&&cmd.Done&&d.me.deck.SequenceEqual(new[]{copyB,copyA})&&d.me.hand.Single()==miss,"Draw then bottom chosen pair");
  d=New();x=Add(d.me,23,3);d.me.soul=false;d.me.soulHost=x;d.active=d.bot;d.other=d.me;
  var bite=U(43,0);d.bot.hand.Add(bite);
  cmd=d.Interactive(()=>d.Play(bite,x));
  Check(!cmd.Done&&cmd.Answer(x)&&cmd.Done&&d.me.soul&&d.me.soulHost==null&&x.cores==1&&x.Level==1,"Core owner chooses Soul on opponent turn");
  d=New();x=Add(d.me,23,3);d.me.soul=false;d.me.soulHost=x;d.active=d.bot;d.other=d.me;
  bite=U(43,0);d.bot.hand.Add(bite);
  cmd=d.Interactive(()=>d.Play(bite,x));
  Check(cmd.Answer()&&cmd.Done&&d.me.soulHost==x&&x.Level==2&&x.cores==1,"Return ordinary cores only");
  d=New();x=Add(d.me,23,3);d.me.soul=false;d.me.soulHost=x;
  Check(d.Core(x,-1,true)&&x.cores==2&&d.me.soulHost==x,"Move ordinary core manually");
  d=New();var storm=U(17,0);d.me.hand.Add(storm);x=Add(d.bot,0);y=Add(d.bot,0);var tiny=Add(d.bot,7);
  cmd=d.Interactive(()=>d.Play(storm));
  Check(cmd.Answer(x)&&!cmd.Answer(y)&&cmd.Answer()&&cmd.Done&&d.bot.trash.Single()==x&&d.bot.field.Contains(tiny),"Stop early within BP budget");
  d=New();d.turn=3;d.attack=true;var hero=Add(d.me,37);x=Add(d.bot,7);y=Add(d.bot,0);
  cmd=d.Interactive(()=>d.Declare(hero));
  Check(cmd.Answer(x)&&cmd.Done&&d.bot.trash.Single()==x&&d.window==1&&hero.tired,"Manual attack trigger");
  d=New();d.turn=3;d.attack=true;hero=Add(d.me,38,6);x=Add(d.me,26);
  cmd=d.Interactive(()=>d.Declare(hero));
  Check(cmd.Answer()&&cmd.Done&&!x.tired&&hero.tired,"Decline optional refresh");
  d=New();var source=Add(d.me,0,1);var paid=U(21,0);d.me.hand.Add(paid);
  Check(!d.me.StageCost(paid,new[]{2},1,SoulUse.Keep,out _)&&source.cores==1,"Reject excessive core withdrawal");
  Check(d.me.StageCost(paid,new[]{1},2,SoulUse.Place,out var undo)&&d.me.Fee(paid)==5&&d.me.ExCount(paid)==0&&d.me.trash.Contains(source),"Lock reductions before depletion");
  undo();Check(source.cores==1&&d.me.field.Single()==source&&d.me.reserve==29&&d.me.soul,"Rollback source on cancel");
  Check(d.me.StageCost(paid,new[]{1},2,SoulUse.Place,out _)&&d.Play(paid)&&paid.cores==2&&d.me.soulHost==paid&&d.me.Spent==5&&d.me.removed.Count==0,"Pay from field and place Soul on summon");
  d=New();x=Add(d.me,0,4);d.me.reserve=0;d.me.stock=4;d.me.soul=false;d.me.soulHost=x;
  d.turn=3;d.attack=true;d.window=1;d.priority=d.me;d.pending=x;
  var flashCard=U(58,0);d.me.hand.Add(flashCard);
  Check(d.me.Affordable(flashCard)&&d.me.StageCost(flashCard,new[]{3},0,SoulUse.Keep,out _)&&d.Flash(flashCard,x)&&d.me.Spent==3&&x.cores==1&&x.boost==2000,"Flash paid entirely from field");
  d=New();var rider=Add(d.me,34,2);rider.exhaustion=1;var muteki=U(38,0);d.me.hand.Add(muteki);
  cmd=d.Interactive(()=>d.ChangeForm(rider));
  Check(cmd.Answer(muteki)&&cmd.Answer()&&cmd.Done&&d.me.soulHost==muteki&&d.me.hand.Contains(rider),"F-Change Soul placement");
  d=New();var free=U(24,0);d.me.hand.Add(free);d.me.keepSoul=true;var returning=U(15,0);d.me.trash.Add(returning);
  x=Add(d.bot,0,2);y=Add(d.bot,1,2);
  cmd=d.Interactive(()=>d.Play(free,returning));
  Check(cmd.Answer(returning)&&cmd.Answer()&&cmd.Answer()&&cmd.Answer(y)&&cmd.Done&&y.cores==1&&x.cores==2,"Revived summon chooses placement and target");
  d=New();x=Add(d.me,7);d.me.reserve=0;d.me.soul=false;d.me.soulHost=x;d.me.stock=1;
  var saved=Duel.View(db,d.Snapshot());Check(saved.me.field.Single().holdsSoul,"Soul restored on replay");
  for(int index=0;index<db.cards.Length;index++){
   var trial=New();var unit=U(index,0);trial.me.hand.Add(unit);
   trial.me.deck.AddRange(new[]{U(26,0),U(0,0),U(1,0)});
   Add(trial.bot,7,2);Add(trial.bot,0,2);
   bool stagedPayment=trial.me.StageCost(unit,Array.Empty<int>(),unit.card.Minimum,SoulUse.Keep,out _);
   bool played=false;
   var move=trial.Interactive(()=>played=trial.Play(unit));
   int answers=0;
   while(!move.Done){
    var options=move.Prompt;
    if(++answers>20||!move.Answer(options.cards.Reverse().Take(options.max).ToArray()))
     throw new Exception("Print prompt "+unit.card.code);
   }
   Check(stagedPayment&&played&&!trial.me.Prepared(unit)&&trial.me.Spent==unit.card.cost+(unit.skill=="stock"?1:0),"Interactive payment "+unit.card.code);
  }
  // Standard 9-4. Order, optional activation and target choice are separate decisions.
  d=New();d.turn=3;d.attack=true;hero=Add(d.me,38,6);sniper=Add(d.me,33);x=Add(d.bot,7);
  cmd=d.Interactive(()=>d.Declare(hero));
  Check(cmd.Prompt.trigger&&!cmd.Answer()&&!cmd.Answer(x)&&!cmd.Answer(hero,sniper)&&!hero.tired,"Order requires one pending source");
  Check(cmd.Answer(hero)&&cmd.Answer(sniper)&&cmd.Done&&sniper.tired&&!hero.tired&&d.bot.field.Contains(x),"Refresh first exhausts Snipe source");
  d=New();d.turn=3;d.attack=true;hero=Add(d.me,38,6);sniper=Add(d.me,33);x=Add(d.bot,7);
  cmd=d.Interactive(()=>d.Declare(hero));
  Check(cmd.Answer(sniper)&&cmd.Prompt.yes!=null&&cmd.Answer(sniper)&&cmd.Done&&hero.tired&&sniper.tired&&d.bot.trash.Single()==x,"Snipe first leaves no refresh helper");

  d=New();d.turn=3;d.attack=true;hero=Add(d.me,37);sniper=Add(d.me,33);x=Add(d.bot,7);y=Add(d.bot,0);
  cmd=d.Interactive(()=>d.Declare(hero));
  Check(cmd.Prompt.trigger&&cmd.Prompt.labels[0].Contains("Level Up")&&cmd.Prompt.cards.Length==2,"Lv2 text initially unavailable");
  Check(cmd.Answer(hero)&&cmd.Prompt.title.Contains("Destroy")&&cmd.Answer(x)&&cmd.Answer()&&cmd.Done&&d.Power==hero.card.high,"Newly enabled Lv2 precedes old Snipe");
  d=New();d.turn=3;d.attack=true;hero=Add(d.me,37,3);sniper=Add(d.me,33);x=Add(d.bot,7);y=Add(d.bot,0);
  cmd=d.Interactive(()=>d.Declare(hero));
  Check(cmd.Prompt.cards.Distinct().Count()==3&&cmd.Answer(cmd.Prompt.cards[1])&&cmd.Answer(x)&&cmd.Prompt.trigger&&cmd.Answer(hero)&&cmd.Answer()&&cmd.Done&&d.bot.trash.Single()==x,"Two different texts on one physical card survive rollback");

  d=New();d.turn=3;d.attack=true;hero=Add(d.me,34,4);sniper=Add(d.me,33,2);var secondShot=Add(d.me,33,2);
  x=Add(d.bot,16);y=Add(d.bot,41,2);z=Add(d.bot,7);d.bot.deck.Add(U(0,0));
  cmd=d.Interactive(()=>d.Declare(hero));
  Check(cmd.Answer(secondShot)&&cmd.Answer(secondShot)&&cmd.Answer(x,y)&&cmd.Answer(y)&&cmd.Prompt.yes!=null&&cmd.Answer()&&cmd.Done&&hero.Level==1&&d.bot.field.Single()==z,"Lv2 attack lost after nested core removal");
  d=New();hero=Add(d.me,11,4);var sea2=Add(d.me,11,4);x=Add(d.bot,0);
  var vortex=U(50,0);d.me.hand.Add(vortex);
  cmd=d.Interactive(()=>d.Play(vortex,x));
  Check(cmd.Prompt.trigger&&cmd.Answer(sea2)&&cmd.Answer(x)&&cmd.Done&&sea2.seaTriggered&&!hero.seaTriggered&&x.exhaustion==2,"Second Sea resolves first and consumes only eligible target");

  d=New();d.turn=3;d.attack=true;hero=Add(d.me,34,5);sniper=Add(d.me,33,2);var sniper2=Add(d.me,33,2);
  x=Add(d.bot,16);y=Add(d.bot,41,2);z=Add(d.bot,7);d.bot.deck.Add(U(0,0));
  cmd=d.Interactive(()=>d.Declare(hero));
  Check(cmd.Answer(sniper2)&&cmd.Answer(sniper2)&&cmd.Answer(x,y)&&cmd.Prompt.trigger&&cmd.Prompt.title.StartsWith("DESTRUCTION"),"Destruction before remaining attacker triggers");
  Check(cmd.Answer(y)&&cmd.Prompt.trigger&&cmd.Prompt.title.StartsWith("ATTACK")&&!cmd.Prompt.cards.Contains(sniper2)&&d.bot.trash.Count==0,"Resume parent frame with original state uncommitted");
  Check(cmd.Answer(hero)&&cmd.Answer()&&cmd.Done&&d.bot.hand.Count==1&&d.bot.trash.Count==3&&d.history.Count(t=>t.Contains("double shot"))==1,"Nested resolution commits exactly once");

  d=New();x=Add(d.me,21,3);y=Add(d.me,21,3);d.me.reserve--;d.bot.deck.Add(U(0,0));
  cmd=d.Interactive(d.End);
  Check(cmd.Prompt.trigger&&cmd.Prompt.labels.Distinct().Count()==2&&cmd.Answer(y)&&cmd.Answer(y)&&cmd.Done&&x.cores==3&&y.cores==4&&d.me.Spent==0,"Last ordinary core assigned to chosen copy");
  d=New();x=Add(d.me,21,3);y=Add(d.me,21,3);d.me.reserve--;d.bot.deck.Add(U(0,0));
  cmd=d.Interactive(d.End);
  Check(cmd.Answer(y)&&cmd.Answer()&&cmd.Answer(x)&&cmd.Done&&x.cores==4&&y.cores==3,"Decline first optional without skipping second");

  d=New();d.turn=3;d.attack=true;d.pending=Add(d.me,16);d.blocker=Add(d.bot,41,2);d.blocker.boost=1000;d.window=4;d.me.deck.Add(U(0,0));
  cmd=d.Interactive(d.Resolve);
  Check(cmd.Prompt.trigger&&cmd.Prompt.labels[1].StartsWith("FOE")&&cmd.Answer(d.blocker)&&cmd.Done&&d.me.hand.Count==0&&d.me.trash.Count==1&&d.bot.trash.Count==1,"Depletion cancels unresolved destruction in a BP tie");
  d=New();d.turn=3;d.attack=true;d.pending=Add(d.me,16);d.blocker=Add(d.bot,41,2);d.blocker.boost=1000;d.window=4;d.me.deck.Add(U(0,0));
  cmd=d.Interactive(d.Resolve);
  Check(cmd.Answer(d.pending)&&cmd.Done&&d.me.hand.Count==1&&d.me.reserve==30,"Active player may draw before foe depletes waiting Spirit");

  d=New();d.active=d.bot;d.other=d.me;d.turn=2;d.attack=true;d.pending=Add(d.bot,7);d.window=2;
  hero=Add(d.me,38,6);sniper=Add(d.me,33);
  cmd=d.Interactive(()=>d.Defend(hero));
  Check(!cmd.Prompt.trigger&&cmd.Prompt.cards.Single()==sniper&&cmd.Answer()&&cmd.Answer(sniper)&&cmd.Done&&d.window==4,"Bot orders block, human controls optional effects");
  d=New();d.turn=3;d.attack=true;d.pending=Add(d.me,7);d.window=2;hero=Add(d.bot,38,6);sniper=Add(d.bot,33);
  cmd=d.Interactive(()=>d.Defend(hero));
  Check(cmd.Prompt.trigger&&cmd.Answer(sniper)&&cmd.Done&&d.window==4,"Human orders enemy block triggers");
  // WindBot decisions on visible board states. Check both effect order and outcomes.
  d=New();d.active=d.bot;d.other=d.me;d.turn=2;d.attack=true;
  hero=Add(d.bot,38,6);sniper=Add(d.bot,33);x=Add(d.me,7);y=Add(d.me,0);
  cmd=d.Interactive(()=>d.Declare(hero));
  Check(cmd.Done&&sniper.tired&&d.me.trash.Count==2&&hero.tired,"Bot fires Snipe before Muteki spends its helper");
  d=New();d.active=d.bot;d.other=d.me;d.turn=2;d.attack=true;hero=Add(d.bot,38,6);
  x=Add(d.bot,34,4);y=Add(d.bot,26);
  Check(d.Declare(hero)&&!hero.tired&&y.tired&&!x.tired,"Bot preserves strongest ready helper");
  d=New();d.active=d.bot;d.other=d.me;d.turn=2;d.attack=true;d.pending=Add(d.bot,41,2);
  d.pending.boost=1000;d.blocker=Add(d.me,16);d.me.deck.Add(U(0,0));d.window=4;
  cmd=d.Interactive(d.Resolve);
  Check(cmd.Done&&d.me.hand.Count==0&&d.me.trash.Count==1,"Bot depletes waiting opposing draw source");
  d=New();d.turn=3;d.attack=true;d.pending=Add(d.me,16);d.blocker=Add(d.bot,41,2);d.blocker.boost=1000;d.window=4;
  cmd=d.Interactive(()=>ClubBot.Act(d));
  Check(cmd.Prompt.trigger&&cmd.Answer(d.pending)&&cmd.Done,"Simulated bot never overrides human order");
  d=New();x=Add(d.bot,4,4);y=Add(d.bot,7);d.me.hand.Add(U(43,0));
  ClubBot.Act(d);
  Check(d.bot.trash.Single()==y&&x.cores==4,"Bite prefers guaranteed depletion to high BP");
  d=New();x=Add(d.bot,4);y=Add(d.bot,0);z=Add(d.bot,7);d.me.hand.Add(U(17,0));
  ClubBot.Act(d);
  Check(d.bot.field.Single()==x&&d.bot.trash.Count==2,"Storm optimizes combined targets under 7000 BP");
  d=New();x=Add(d.me,4,3);d.me.reserve=2;d.me.stock=5;d.me.hand.Add(U(1,0));
  ClubBot.Act(d);
  Check(x.cores==1&&x.Level==1&&d.me.field.Count==2&&d.me.reserve==0&&d.me.Spent==3,"Bot borrows only excess Lv1 cores");
  d=New();x=Add(d.me,4,4);d.me.reserve=2;d.me.stock=6;d.me.hand.Add(U(1,0));
  ClubBot.Act(d);
  Check(x.cores==4&&x.high&&d.me.hand.Count==1,"Bot keeps Lv2 threshold intact");
  d=New();x=Add(d.me,0);y=Add(d.me,4,3);Add(d.bot,21,1);d.me.reserve=1;d.me.stock=5;d.me.soul=false;
  ClubBot.Act(d);
  Check(x.cores==1&&y.high&&d.me.reserve==0,"Invest in winning BP breakpoint");
  d=New();x=Add(d.me,0);d.me.reserve=1;d.me.stock=2;d.me.hand.Add(U(10,0));
  ClubBot.Act(d);
  Check(d.me.soul&&d.me.reserve==1&&!x.high,"Preserve one Soul Core for Flash");
  d=New();x=Add(d.me,1);d.me.soul=false;d.me.soulHost=x;d.me.stock=1;d.me.reserve=0;
  y=Add(d.bot,7);d.me.hand.Add(U(43,0));ClubBot.Act(d);
  Check(d.me.field.Contains(x)&&d.me.soulHost==x&&d.me.hand.Count==1,"Never drain last hosted Soul for a discount");
  d=New();d.turn=3;d.attack=true;d.window=1;d.priority=d.bot;d.pending=Add(d.me,7);
  x=Add(d.bot,1);d.bot.reserve=1;d.bot.stock=2;d.bot.hand.Add(U(43,0));d.bot.hand.Add(U(43,0));
  ClubBot.Act(d);
  Check(d.window==4&&d.bot.hand.Count==1&&d.bot.Spent==1&&d.bot.trash.Count==1&&d.me.trash.Count==1,"Flash candidate rollback commits one Soul payment only");
  // Drive each print through the same payment and target path as the scored plan.
  for(int index=0;index<db.cards.Length;index++){
   var trial=New();trial.active=trial.bot;trial.other=trial.me;trial.turn=2;
   var card=U(index,0);trial.bot.hand.Add(card);
   trial.bot.deck.AddRange(new[]{U(0,0),U(26,0),U(1,0),U(7,0)});
   Add(trial.bot,26,1);Add(trial.me,7,1);Add(trial.me,0,2);Add(trial.me,1,3);
   bool committed=false;
   var move=trial.Interactive(()=>committed=ClubBot.PlayPlanned(trial,card));
   Check(move.Done&&committed&&!trial.bot.Prepared(card)&&trial.bot.reserve>=0&&trial.bot.Spent>=0&&
    !trial.bot.hand.Contains(card)&&trial.bot.field.Concat(trial.bot.trash).Count(v=>v==card)==1&&
    (trial.bot.soulHost==null||!trial.bot.soul&&trial.bot.field.Contains(trial.bot.soulHost)),"WindBot print "+card.card.code);
  }
  int prompts=0;
  for(int i=0;i<128;i++){
   var game=new Duel(db,db.Recipe(i%4),db.Recipe(i/4%4),451+i);
   for(int j=0;j<1000&&!game.over;j++){
    var move=game.Interactive(()=>ClubBot.Act(game));
    int guard=0;
    while(!move.Done){
     var request=move.Prompt;
     int amount=request.min==0&&prompts%3==0?0:request.max;
     var response=request.cards.Reverse().Take(amount).ToArray();
     if(!move.Answer(response)||++guard>120)throw new Exception("Decision stall "+request.title);
     prompts++;
    }
    foreach(var actor in new[]{game.me,game.bot}){
     var physical=actor.hand.Concat(actor.deck).Concat(actor.field).Concat(actor.trash).Concat(actor.removed).ToArray();
     if(physical.Length!=40||physical.Distinct().Count()!=40||actor.Spent<0||actor.reserve<0||
        actor.field.Any(v=>v.cores<v.card.Minimum||v.holdsSoul!=(actor.soulHost==v))||
        actor.soulHost!=null&&(actor.soul||!actor.field.Contains(actor.soulHost)))throw new Exception("Interactive state "+i);
    }
   }
   if(!game.over)throw new Exception("Interactive timeout "+i);
  }
  Check(prompts>0,"Interactive matches exercised choices");
  Console.WriteLine("128 interactive matches, "+prompts+" answered prompts");
  Console.WriteLine(passed+" isolated card effect checks passed");
 }
}
