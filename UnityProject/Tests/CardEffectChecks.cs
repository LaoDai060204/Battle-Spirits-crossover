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
  d=New();var third=new Piece{card=new Card{kind="Spirit",level=2,bp=1000,high=3000,lv3Cores=4,lv3BP=7000},cores=1};
  d.me.field.Add(third);
  Check(third.Level==1&&third.ToNext==1&&d.Core(third,1)&&third.Level==2&&third.ToNext==2,"Lv1 to Lv2");
  Check(d.Core(third,1)&&d.Core(third,1)&&third.Level==3&&d.me.BP(third)==7000&&!d.Core(third,1),"Optional Lv3 cap");
  Check(d.Core(third,-1)&&third.Level==2&&d.me.BP(third)==3000,"Lv3 downgrade");
  Console.WriteLine(passed+" isolated card effect checks passed");
 }
}
