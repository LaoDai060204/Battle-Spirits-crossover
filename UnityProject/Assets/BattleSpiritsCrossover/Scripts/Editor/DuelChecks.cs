using System;
using System.Linq;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace BattleSpiritsCrossover.EditorTools {
public static class DuelChecks {
 const string Boot="Assets/Scenes/Boot.unity";
 static void Check(bool ok,string msg){if(!ok)throw new InvalidOperationException(msg);}
 [MenuItem("Crossover/Open start scene")]
 public static void Open(){
  if(EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())EditorSceneManager.OpenScene(Boot);
 }
 [MenuItem("Crossover/Validate assets and simulate 320 matches")]
 public static void Run(){
  var c=Resources.Load<TextAsset>("BSC/Catalog");
  Check(c!=null,"Missing card catalog");
  var db=JsonUtility.FromJson<Catalog>(c.text);
  Check(db.cards.Length==61&&db.cards.Select(u=>u.code).Distinct().Count()==61,"Card database");
  foreach(string id in new[]{"Actors/Hime","Actors/Rei","Actors/Toya","Actors/Miyabi","Actors/Akuto","Actors/Shion","Skins","Hero"})
   Check(Resources.Load<Texture2D>("BSC/"+id)!=null,id);
  foreach(var card in db.cards){
   Check(File.Exists("Assets/BattleSpiritsCrossover/Resources/BSC/Cards/"+card.code+".png"),card.code);
   if(card.model)Check(File.Exists("Assets/BattleSpiritsCrossover/Resources/BSC/Models/"+card.code+".png"),card.code+" model");
  }
  for(int i=0;i<320;i++){
   var d=new Duel(db,db.Recipe(i%4),db.Recipe(i/4%4),i);
   for(int j=0;j<3000&&!d.over;j++){
    if(i%2==0)ClubBot.Act(d);else d.Step();
    foreach(var s in new[]{d.me,d.bot}){
     Check(s.field.Count<=20&&s.Spent>=0&&s.reserve>=0,"State "+i);
     Check(s.hand.Concat(s.deck).Concat(s.field).Concat(s.trash).Distinct().Count()==40,"Cards "+i);
    }
   }
   Check(d.over,"Stalled match "+i);
  }
  Debug.Log("Crossover validated 61 cards, six actors and 320 CPU matches.");
 }
 [MenuItem("Crossover/Build Windows x64")]
 public static void BuildWindows(){
  VersionGuard.Require();
  Run();
  var dest="Builds/Windows-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss");
  Directory.CreateDirectory(dest);
  var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{Boot},locationPathName=dest+"/Crossover.exe",target=BuildTarget.StandaloneWindows64,options=BuildOptions.None});
  Check(report.summary.result==BuildResult.Succeeded,"Build failed. Inspect the Unity Console.");
  Debug.Log("Built "+dest);
 }
}
}
