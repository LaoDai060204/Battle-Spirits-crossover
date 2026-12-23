using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using BattleSpiritsCrossover;

// Standalone .NET 8 entry point. No Unity objects or save files.
static class LivePriority {
 static void Require(bool valid,string context){
  if(!valid)throw new InvalidOperationException(context);
 }
 static void Main(string[] args){
  var options=new JsonSerializerOptions{IncludeFields=true};
  string Read(string path)=>File.ReadAllText(Path.Combine(args[0],path));
  var db=JsonSerializer.Deserialize<Catalog>(Read("Assets/Resources/BSC/Catalog.json"),options);
  using var doc=JsonDocument.Parse(Read("Data/Windbot/Profiles.json"));
  var profiles=doc.RootElement.GetProperty("profiles");
  Require(profiles.GetArrayLength()==6,"Expected six profiles");
  foreach(var row in profiles.EnumerateArray()){
   var style=JsonSerializer.Deserialize<BotProfile>(row.GetRawText(),options);
   int wins=0,max=0;
   for(int i=0;i<96;i++){
    // Mirror each rival across both seats and all 16 starter deck pairings.
    var d=new Duel(db,db.Recipe(i/2%4),db.Recipe(i/8%4),82100+i/2);
    var rival=i%2==0?d.bot:d.me;
    int step=0;
    while(!d.over){
     Require(++step<=3000,style.name+" timeout "+i);
     Require(new[]{d.ResolvingCombat,d.AwaitingBot,d.AwaitingPlayer}.Count(flag=>flag)==1,"Ambiguous priority");
     ClubBot.Act(d,d.Actor==rival?style:null);
     foreach(var p in new[]{d.me,d.bot})
      Require(p.Spent>=0&&p.reserve>=0&&p.field.Count<=20&&p.field.All(c=>c.cores>=c.card.Minimum),"Invalid payment");
    }
    Require(!d.AwaitingBot&&!d.AwaitingPlayer&&!d.ResolvingCombat&&!d.PendingChoice,"Terminal priority");
    if(d.deckOut?d.active!=rival:rival.life>0)wins++;
    max=Math.Max(max,step);
   }
   Console.WriteLine($"{style.name} {wins}/96 wins, max {max} actions");
  }
 }
}
