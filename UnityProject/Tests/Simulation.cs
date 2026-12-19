using System;
using System.Linq;
using System.IO;
using System.Text.Json;
using BattleSpiritsCrossover;
static class Simulation {
 static void Assert(bool b,string m){if(!b)throw new Exception(m);}
 static void Main(string[] args){
  var db=JsonSerializer.Deserialize<Catalog>(File.ReadAllText(args[0]),new JsonSerializerOptions{IncludeFields=true});
  Assert(Catalog.ValidCatalog(db),"valid shipped catalog");
  Assert(!Catalog.ValidCatalog(null)&&!Catalog.ValidCatalog(new Catalog()),"missing catalog");
  var broken=new Catalog{cards=db.cards.Take(60).ToArray()};
  Assert(!Catalog.ValidCatalog(broken),"partial catalog");
  broken.cards=db.cards.ToArray();
  broken.cards[0]=null;
  Assert(!Catalog.ValidCatalog(broken),"null card");
  broken.cards[0]=broken.cards[1];
  Assert(!Catalog.ValidCatalog(broken),"duplicate code");
  broken.cards[0]=new Card{code="../outside",title="Test",kind="Spirit",copies=db.cards[0].copies};
  Assert(!Catalog.ValidCatalog(broken),"invalid card path");
  Console.WriteLine("Catalog guards passed");
  StudioChecks.Run(db,Path.GetFullPath(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(args[0])),"../../..")));
  CardEffectChecks.Run(db);
  ReplayChecks.Run(db,args.Length==3&&args[1]=="--write-demo"?args[2]:null);
  DeckFiles.Verify(db,Path.GetFullPath(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(args[0])),"../../..")));
  var recipe=db.Recipe(0);
  Assert(db.cards.Length==61&&db.cards.Count(x=>x.model)==42,"art mapping");
  var large=Enumerable.Repeat(1,61).ToArray();
  Assert(!db.Legal(large),"61 cards rejected");large[0]=0;
  Assert(db.Legal(large),"60 cards allowed");
  var sample=new Duel(db,large,large,61);
  Assert(sample.me.deck.Count==55,"60-card shuffle");
  var shortDeck=(int[])recipe.Clone();shortDeck[0]--;Assert(!db.Legal(shortDeck),"39 cards");
  var duplicates=(int[])recipe.Clone();duplicates[0]=4;Assert(!db.Legal(duplicates),"four copies");
  var d=new Duel(db,recipe,db.Recipe(1),42);
  Assert(d.turn==1&&d.me.reserve==4&&d.me.hand.Count==5&&d.bot.hand.Count==4,"setup");
  while(d.me.deck.Count>0)d.me.Draw();
  Assert(!d.over,"last draw");d.End();Assert(!d.over,"enemy turn");d.End();Assert(d.deckOut&&d.active==d.me,"start");
  var battle=new Duel(db,recipe,recipe,42);
  battle.End();
  Piece Spawn(Player player){
   var u=player.deck.First(x=>x.id==0);player.deck.Remove(u);player.field.Add(u);player.reserve--;u.cores=1;return u;
  }
  var attacker=Spawn(battle.active);var defender=Spawn(battle.other);
  battle.attack=true;Assert(battle.Declare(attacker)&&battle.priority==battle.other,"first priority");
  battle.Pass();battle.Pass();Assert(battle.Defend(defender)&&battle.window==3&&battle.priority==battle.other,"block priority");
  battle.Pass();battle.Pass();battle.Resolve();
  Assert(battle.active.trash.Contains(attacker)&&battle.other.trash.Contains(defender),"equal BP");
  for(int scene=0;scene<4;scene++){
   var pcm=ClubScore.Render(scene);
   Assert(pcm.Length>800000&&pcm.All(v=>v>=-1&&v<=1)&&pcm.Max()>.1f,"music "+scene);
  }
  int[] wins=new int[4],gone=new int[4];int turns=0,blocks=0,flash=0;
  for(int i=0;i<9600;i++){
   int a=i%4,b=i/4%4;
   d=new Duel(db,db.Recipe(a),db.Recipe(b),i);
   for(int j=0;j<3000&&!d.over;j++){
    var before=d.priority;int count=before?.hand.Count??0;
    if(d.window==3&&d.passes==0)blocks++;
    if(i<3200 || (i<6400 && (i<4800 ? d.Actor==d.bot : d.Actor==d.me)))d.Step();else ClubBot.Act(d);
    if(before!=null&&before.hand.Count<count)flash++;
    foreach(var s in new[]{d.me,d.bot}){
     var all=s.hand.Concat(s.field).Concat(s.trash).Concat(s.removed).Concat(s.deck).ToArray();
     Assert(all.Length==40&&all.Distinct().Count()==40&&s.field.Count<=20,"Card count "+i);
     Assert(s.Spent>=0&&s.reserve>=0&&s.field.All(p=>p.cores>=p.card.Minimum),"Core "+i);
     Assert(s.soulHost==null||s.field.Contains(s.soulHost)&&s.soulHost.cores>0&&!s.soul,"Soul "+i);
    }
   }
   Assert(d.over,"Timeout "+i);turns+=d.turn;
   bool first=d.deckOut?d.active==d.bot:d.me.life>0;
   wins[first?a:b]++;if(d.deckOut)gone[first?b:a]++;
  }
  Console.WriteLine("9600 matches, wins "+string.Join("/",wins)+", turns "+turns/9600.0+", second windows "+blocks+", flash plays "+flash+", deckouts "+gone.Sum());
 }
}
