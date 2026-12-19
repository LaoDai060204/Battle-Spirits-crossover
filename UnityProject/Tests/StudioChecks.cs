using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using BattleSpiritsCrossover;

static class StudioChecks {
 static void Check(bool ok,string msg){if(!ok)throw new Exception(msg);}
 public static void Run(Catalog db,string project){
  for(int side=0;side<4;side++){
   int pity=0;
   for(int batch=0;batch<2;batch++){
    var pulls=PackRules.Draw(db.cards,side,5,ref pity,n=>n-1);
    Check(pulls.Length==25&&pulls.All(i=>db.cards[i].side==side),"pack theme");
    Check(pulls.Count(i=>PackRules.Rare(db.cards[i]))==batch&&pity==(batch==0?5:0),"pack guarantee");
   }
   pity=9;
   var lucky=PackRules.Draw(db.cards,side,1,ref pity,n=>0);
   Check(lucky.Length==5&&lucky.All(i=>PackRules.Rare(db.cards[i]))&&pity==0,"natural rare reset");
  }
  var profiles=JsonDocument.Parse(File.ReadAllText(Path.Combine(project,"Data/Windbot/Profiles.json"))).RootElement.GetProperty("profiles");
  Check(profiles.GetArrayLength()==6,"rival count");
  int total=0;
  foreach(var row in profiles.EnumerateArray()){
   var style=JsonSerializer.Deserialize<BotProfile>(row.GetRawText(),new JsonSerializerOptions{IncludeFields=true});
   for(int i=0;i<64;i++){
    var d=new Duel(db,db.Recipe(i%4),db.Recipe(i/4%4),48000+i);
    for(int step=0;step<3000&&!d.over;step++){
     ClubBot.Act(d,d.Actor==d.bot?style:null);
     Check(d.me.Spent>=0&&d.bot.Spent>=0&&d.me.reserve>=0&&d.bot.reserve>=0,"bot payment");
    }
    Check(d.over,"bot timeout "+style.name);total++;
   }
  }
  var puzzles=JsonDocument.Parse(File.ReadAllText(Path.Combine(project,"Puzzle/CardEffect/Challenges.json"))).RootElement.GetProperty("challenges");
  Check(puzzles.GetArrayLength()==3,"quiz count");
  foreach(var item in puzzles.EnumerateArray()){
   var d=new Duel(db,db.Recipe(0),db.Recipe(1),937);
   d.turn=3;d.attack=true;d.bot.life=item.GetProperty("life").GetInt32();
   d.me.hand.Clear();d.bot.hand.Clear();
   void Put(Player p,string id){
    int index=Array.FindIndex(db.cards,c=>c.code==id);
    p.field.Add(new Piece{card=db.cards[index],id=index,cores=1});p.reserve--;
   }
   foreach(var id in item.GetProperty("allies").EnumerateArray())Put(d.me,id.GetString());
   if(item.TryGetProperty("guard",out var guard))Put(d.bot,guard.GetString());
   for(int i=0;i<80&&!d.over&&d.turn==3;i++)ClubBot.Act(d);
   Check(d.bot.life==0&&d.turn==3,"quiz not solvable");
  }
  var player=new Player(db,db.Recipe(0),new Random(1));
  var magic=new Piece{card=db.cards.First(c=>c.SoulMagic&&c.cost>=2)};
  player.field.Add(new Piece{card=db.cards.First(c=>c.side==magic.card.side&&c.bp>0),cores=1});
  player.stock=player.reserve=30;player.keepSoul=true;
  int fee=player.Fee(magic);
  Check(player.Quote(magic,false).fee==fee&&player.Quote(magic,false).keep,"default estimate");
  Check(player.Quote(magic,false,true).fee==1&&!player.Quote(magic,false,true).keep,"opt in estimate");
  player.reserve=1;
  Check(player.Quote(magic,true).forced&&player.Quote(magic,true).borrow==0,"Flash reserve only");
  player.reserve=30;player.Spend(magic);
  Check(player.soul&&player.reserve==30-fee,"keep soul");
  player.keepSoul=false;Check(player.Fee(magic)==1,"soul discount");
  player.Spend(magic);Check(!player.soul,"pay soul");
  Console.WriteLine(total+" profile matches, 3 quizzes, 4 pack pools and Soul Core checks passed");
 }
}
