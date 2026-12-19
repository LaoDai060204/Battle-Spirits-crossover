using System;
using System.IO;
using System.Collections.Generic;
using System.Text.Json;
using BattleSpiritsCrossover;
static class ReplayChecks {
 public static void Run(Catalog db,string output){
  var options=new JsonSerializerOptions{IncludeFields=true};
  int checkedFrames=0,blocked=0;
  for(int i=0;i<32;i++){
   int[] a=db.Recipe(i%4),b=db.Recipe((i+1)%4);
   var d=new Duel(db,a,b,101+i);
   var frames=new List<ReplayFrame>();
   for(int k=0;k<3000;k++){
    var snapshot=d.Snapshot();
    var raw=JsonSerializer.Serialize(snapshot,options);
    var view=Duel.View(db,JsonSerializer.Deserialize<ReplayFrame>(raw,options));
    if(view.Power!=d.Power||view.Defense!=d.Defense||view.over!=d.over||
       JsonSerializer.Serialize(view.Snapshot(),options)!=raw)
      throw new Exception($"Replay mismatch {i} {k} {d.log} {d.Power} {view.Power} {d.Defense} {view.Defense} {snapshot.attacker} {snapshot.guard} {d.active.trash.IndexOf(d.pending)} {d.other.trash.IndexOf(d.blocker)}");
    frames.Add(snapshot);checkedFrames++;
    if(view.blocker!=null)blocked++;
    if(d.over)break;
    ClubBot.Act(d);
   }
   if(!d.over)throw new Exception("Replay timeout");
   if(i==0&&output!=null){
    var demo=new{version=2,hero=4,rival=1,seed=101,turn=d.turn,mode="demo",
      result=(d.deckOut?d.active==d.bot:d.me.life>0)?"win":"loss",
      player=DeckFile.Encode(db,a),opponent=DeckFile.Encode(db,b),events=d.history,frames};
    File.WriteAllText(output,JsonSerializer.Serialize(demo,options));
   }
  }
  if(blocked==0)throw new Exception("Missing guard coverage");
  Console.WriteLine(checkedFrames+" replay frames OK including "+blocked+" guards");
 }
}
