using System;
using System.Linq;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Compilation;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace BattleSpiritsCrossover.EditorTools {
public static class DuelChecks {
 [InitializeOnLoadMethod]
 static void ObservePlayCheck(){
  if(!Application.isBatchMode||!Environment.GetCommandLineArgs().Contains("-clubSmoke"))return;
  Application.logMessageReceived+=OnSmokeLog;
 }
 static void OnSmokeLog(string message,string trace,LogType type){
  if(type==LogType.Exception||type==LogType.Assert||type==LogType.Error)
   EditorApplication.delayCall+=()=>EditorApplication.Exit(2);
  else if(message=="CLUB_SMOKE_PASS")EditorApplication.delayCall+=()=>EditorApplication.Exit(0);
 }
 public static void SmokePlay(){
  VersionGuard.Require();
  if(!Application.isBatchMode||!Environment.GetCommandLineArgs().Contains("-clubSmoke"))
   throw new InvalidOperationException("Use PlayCheck.ps1");
  PresentationInstaller.Setup();
  EditorSceneManager.OpenScene(Boot);
  EditorApplication.isPlaying=true;
 }
 const string Boot="Assets/Scenes/Boot.unity";
 [Serializable] sealed class PaceProfiles { public BotProfile[] profiles=null; }
 static void TabletopChecks(Catalog db){
  var d=new Duel(db,db.Recipe(0),db.Recipe(1),1731);
  // Constructor already ran turn one's draw. The four-card deal excludes it.
  Check(d.me.hand.Count==5&&d.bot.hand.Count==4&&d.me.deck.Count==35&&d.bot.deck.Count==36,"Opening count");
  var start=d.me.hand.Take(4).ToArray();
  var top=d.me.hand[4];
  Check(d.ChooseOpener(false)&&d.me.hand.SequenceEqual(start)&&d.me.deck[0]==top&&d.bot.hand.Count==5,"Opening order");
  var p=d.me;
  var deck=p.deck.Take(3).ToArray();
  p.Draw();
  Check(p.drawCount==5&&p.hand[4]==top&&p.deck.Count==35,"Single draw");
  p.Draw();p.Draw();
  Check(p.hand.Skip(4).SequenceEqual(deck)&&p.drawCount==7&&p.deck.Count==33,"Multiple draws");
  var unit=p.hand[0];p.hand.RemoveAt(0);p.field.Add(unit);
  unit.cores=1;unit.exhaustion=1;p.reserve=1;p.soul=false;
  Check(p.Spent==2,"Setup spent cores");
  d.End();
  Check(p.stock==5&&p.reserve==4&&p.Spent==0&&p.soul&&!unit.tired,"Refresh and soul return");
  p.soul=false;p.soulHost=unit;unit.exhaustion=2;
  d.End();d.End();
  Check(!p.soul&&p.soulHost==unit&&unit.exhaustion==1&&p.Spent==0,"Host and heavy exhaust");
  var mock=new Catalog{cards=Enumerable.Range(0,29).Select(i=>new Card{title="Card "+i}).ToArray()};
  int[] a=new int[29],b=new int[29];
  for(int i=0;i<13;i++){a[i]=3;b[13+i]=3;}
  a[26]=1;b[27]=1;mock.cards[27].title=mock.cards[26].title;
  b[28]=1;mock.cards[28].title=mock.cards[26].title;
  Check(TagSeries.Invalid(mock,a,b)==null,"Three across print variants");
  a[26]=2;
  Check(TagSeries.Invalid(mock,a,b)!=null,"Fourth combined copy");
  a[26]=1;mock.cards[27].contract=true;
  Check(TagSeries.Invalid(mock,a,b)!=null,"Duplicate Contract");
  for(int flags=0;flags<16;flags++){
   var match=new TagSeries();
   bool first=(flags&1)!=0,second=(flags&2)!=0,third=(flags&4)!=0;
   int choice=(flags>>3)&1;
   Check(!match.Record(1,1,0,first)&&match.Record(1,0,0,first)&&!match.Record(1,0,0,first),"Open A once");
   Check(!match.Available(first,0)&&match.Available(first,1)&&match.Available(!first,0)&&match.Available(!first,1),"Game two locks");
   Check(match.Record(2,first?1:choice,first?choice:1,second),"Game two");
   if(first!=second){
    Check(!match.Complete&&match.Round==3&&!match.Available(!first,choice),"Game three locks");
    Check(match.Record(3,first?1:1-choice,first?1-choice:1,third),"Game three");
   }
   Check(match.Complete&&match.PlayerWins==((first?1:0)+(second?1:0)+(first!=second&&third?1:0)),"Score");
   Check(!match.Record(3,0,0,true),"Finality");
  }
 }
 static void Check(bool ok,string msg){if(!ok)throw new InvalidOperationException(msg);}
 static readonly string[] SourceRoots={"Assets/Scripts/BattleSpiritsCrossover","Assets/Scripts/BattleSpirits"};
 static string[] Sources()=>SourceRoots.SelectMany(dir=>Directory.GetFiles(dir,"*.cs",SearchOption.AllDirectories))
  .Select(path=>path.Replace('\\','/')).ToArray();

 // Query Unity's resolved assemblies, including asmref folders, instead of inferring
 // references solely from directory names or a standalone C# compilation.
 [MenuItem("Crossover/Check script assemblies")]
 public static void CheckCompilation(){
  VersionGuard.Require();
  foreach(ClubCue cue in Enum.GetValues(typeof(ClubCue))){
   string path="Assets/Resources/BSC/Sfx/Club/"+cue+".ogg";
   var clip=Resources.Load<AudioClip>("BSC/Sfx/Club/"+cue);
   if(!clip||clip.channels!=1||clip.length<.08f)throw new InvalidOperationException("Missing or invalid SFX "+path);
  }
  var paths=Sources();
  foreach(var target in new[]{AssembliesType.Editor,AssembliesType.Player}){
   var assemblies=CompilationPipeline.GetAssemblies(target);
   foreach(var name in new[]{"BSC.Runtime","BSC.Editor"}){
    var assembly=assemblies.SingleOrDefault(item=>item.name==name);
    bool editorOnly=name=="BSC.Editor";
    if(editorOnly&&target==AssembliesType.Player){
     Check(assembly==null,"BSC.Editor must not be compiled into the player");
     continue;
    }
    Check(assembly!=null,"Missing "+name+" for "+target);
    var files=new System.Collections.Generic.HashSet<string>(
     assembly.sourceFiles.Select(path=>Path.GetFullPath(path)),StringComparer.OrdinalIgnoreCase);
    foreach(var path in paths){
     bool expected=path.Contains("/Editor/")==editorOnly;
     Check(files.Contains(Path.GetFullPath(path))==expected,target+" / "+name+" / "+path);
    }
   }
  }
  Debug.Log("BSC_ASSEMBLIES_OK "+paths.Length+" scripts / Unity "+Application.unityVersion);
 }

 [MenuItem("Crossover/Validate UI prefabs")]
 public static void CheckLayouts(){
  var layouts=Resources.LoadAll<GameObject>("BSC/UI").ToDictionary(x=>x.name);
  foreach(var name in new[]{"MainMenu","CardView","DeckCardTile","InspectorCardView"}){
   var asset=Resources.Load<GameObject>("BSC/"+name);
   Check(asset!=null,name);
   layouts.Add(name,asset);
  }
  foreach(var id in new[]{"Canvas","Modal","Story","FreeBattle","Ranked","DeckEditor","Edit","Shop","Battle","Result","Customization"})
   Check(layouts.ContainsKey(id),"Missing screen "+id);
  // Check the components consumed directly by the UI before entering Play Mode.
  // Optional components such as the detail CanvasGroup are installed at runtime.
  void Require<T>(string layout,string path="") where T:Component{
   Check(layouts.TryGetValue(layout,out var prefab),"Missing layout "+layout);
   var node=path.Length==0?prefab.transform:prefab.transform.Find(path);
   Check(node&&node.TryGetComponent<T>(out _),layout+"/"+path+" requires "+typeof(T).Name);
  }
  Require<UnityEngine.UI.RawImage>("Modal","Box");
  Require<UnityEngine.UI.Button>("Modal","Btn_BACK");
  Require<UnityEngine.UI.RawImage>("DeckCardTile","KeyStar");
  Require<UnityEngine.UI.Text>("Result","Txt_VICTORY");
  Require<UnityEngine.UI.Text>("Benchmark","Txt");
  Require<UnityEngine.UI.RawImage>("Benchmark","Box");
  Require<UnityEngine.UI.RawImage>("Benchmark","Box__2");
  Require<FieldSigil>("Battle","Node_Playmat");
  Require<AttackPath>("Battle","Node_Attack_path");
  Require<CardRail>("Rail","Node_Card_carousel");
  Require<UnityEngine.UI.RectMask2D>("Rail","Node_Card_carousel");
  Require<PrintReader>("CardReader","Node_Print_viewport");
  Require<UnityEngine.UI.RectMask2D>("CardReader","Node_Print_viewport");
  Require<RectTransform>("FieldSpirit","Face");
  Require<RectTransform>("SetupEffects","Projection");
  Require<SpiritStand>("FieldSpirit","Node_Spirit");
  Require<SpiritRelief>("FieldSpirit","Img_art__3");
  Require<FacetBackdrop>("LiveBackdrop","Node_Facets");
  Require<PlaymatDust>("LiveBackdrop","Node_Stardust");
  Require<CardSignatureLayer>("LoadSignatures","Node_Card_signatures");
  Require<DuelEffectLayer>("SetupEffects","Node_Duel_effects");
  Require<ClashLayer>("SetupEffects","Clash");
  foreach(var name in new[]{"CardView","DeckCardTile"}){
   Require<Pulse>(name);
   Require<HandDrag>(name);
   Require<UnityEngine.UI.Button>(name);
  }
  var canvas=layouts["Canvas"];
  Check(canvas.GetComponent<UnityEngine.UI.CanvasScaler>()!=null&&canvas.GetComponent<UnityEngine.UI.GraphicRaycaster>()!=null,"Canvas components");
  Check(canvas.transform.Find("Viewport")&&canvas.transform.Find("EventSystem"),"Canvas hierarchy");
  foreach(var name in new[]{"DeckCardTile","InspectorCardView"}){
   Require<Prism>(name,"Prism");
   Require<UnityEngine.UI.RawImage>(name,"ArtMask");
   Require<UnityEngine.UI.RawImage>(name,"FrameBorder");
   var layer=layouts[name].transform;
   foreach(var part in new[]{"FrameBorder","ArtMask","Cost","Rarity","Prism"})
    Check(layer.Find(part)&&layer.Find(part).GetComponent<CanvasRenderer>(),name+" / "+part);
  }
  var card=layouts["CardView"];
  Check(card.transform.Find("Print")&&card.transform.Find("Border")&&card.GetComponentInChildren<Prism>(true),"CardView layers");
  foreach(var asset in layouts.Values){
   foreach(var component in asset.GetComponentsInChildren<Component>(true))
    Check(component&&component.GetType().FullName!="UnityEngine.Video.VideoPlayer",asset.name+" missing component or obsolete movie player");
   foreach(var part in asset.GetComponentsInChildren<Transform>(true)){
    Check(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(part.gameObject)==0,asset.name+"/"+part.name+" missing script");
    if(part.GetComponent<UnityEngine.UI.Graphic>())Check(part.GetComponent<CanvasRenderer>()!=null,asset.name+"/"+part.name+" renderer");
    if(part.name.StartsWith("Btn_",StringComparison.Ordinal)||part.name=="Btn")
     Check(part.GetComponent<UnityEngine.UI.RawImage>()&&part.GetComponent<MetalButton>()&&part.GetComponent<Pulse>()&&part.GetComponent<UnityEngine.UI.Button>()&&part.Find("Caption")&&part.Find("Caption").GetComponent<UnityEngine.UI.Text>(),asset.name+"/"+part.name+" button");
   }
  }
  void CheckArt(string layout,string slot,StageLines.Surface kind){
   var layer=layouts[layout].transform.Find(slot);
   Check(layer&&layer.GetComponent<StageLines>()&&layer.GetComponent<StageLines>().surface==kind,layout+"/"+slot+" geometry");
  }
  CheckArt("MainMenu","Lights",StageLines.Surface.Menu);
  CheckArt("DeckEditor","Lights",StageLines.Surface.Deck);
  CheckArt("Edit","Lights",StageLines.Surface.Editor);
  CheckArt("Battle","Lights",StageLines.Surface.Field);
  CheckArt("Overlay","Curtain",StageLines.Surface.Curtain);
  CheckArt("Chrome","Insignia",StageLines.Surface.Account);
  Check(layouts["Hero"].GetComponentInChildren<PortraitBlend>(true)!=null,"Hero edge blend");
  int count=0;
  var binding=new System.Text.RegularExpressions.Regex(@"\bU\(""([A-Za-z0-9_]+)/([A-Za-z0-9_]+)""");
  foreach(string path in Sources()){
   foreach(System.Text.RegularExpressions.Match match in binding.Matches(File.ReadAllText(path))){
    string id=match.Groups[1].Value,part=match.Groups[2].Value;
    Check(layouts.TryGetValue(id,out var asset)&&asset.transform.Find(part)!=null,"Missing "+id+"/"+part);
    count++;
   }
  }
  Check(count>0,"No layout references");
  Debug.Log("Checked "+layouts.Count+" prefabs and "+count+" UI references.");
 }
 [MenuItem("Crossover/Open start scene")]
 public static void Open(){
  if(EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())EditorSceneManager.OpenScene(Boot);
 }
 [MenuItem("Crossover/Validate assets and simulate 320 matches")]
 public static void Run(){
  string stage="startup";
  void Stage(string name){
   stage=name;
   Debug.Log("BSC_STAGE "+name);
  }
  try{
   ValidateProject(Stage);
  }catch(Exception error){
   Debug.LogError("BSC_VALIDATION_FAILED ["+stage+"] "+error);
   throw;
  }
 }
 static void ValidateProject(Action<string> stage){
  stage("Unity version, audio cues and script assemblies");
  CheckCompilation();
  stage("Card effects");
  EffectValidation.Validate();
  stage("LivePlaymat shader");
  var shader=Resources.Load<Shader>("BSC/LivePlaymat");
  Check(shader!=null&&!ShaderUtil.ShaderHasError(shader),"LivePlaymat shader");
  stage("UI prefabs and bindings");
  CheckLayouts();
  stage("Audio samples");
  foreach(string sound in new[]{"cardFan1","cardSlide1","cardPlace1","chipLay1","chipsCollide1","chipsHandle2"}){
   var clip=Resources.Load<AudioClip>("BSC/Sfx/"+sound);
   Check(clip!=null&&clip.samples>0,sound);
  }
  stage("Card catalog and portraits");
  var c=Resources.Load<TextAsset>("BSC/Catalog");
  Check(c!=null,"Missing card catalog");
  var db=JsonUtility.FromJson<Catalog>(c.text);
  Check(db.cards.Length==61&&db.cards.Select(u=>u.code).Distinct().Count()==61,"Card database");
  Check(db.cards.Count(x=>x.exSymbol)==23&&db.cards.Count(x=>x.inherit)==14&&db.cards.Count(x=>x.SoulMagic)==10,"EX / Succession / Soul Magic flags");
  foreach(string id in new[]{"Actors/Hime","Actors/Rei","Actors/Toya","Actors/Miyabi","Actors/Akuto","Actors/Shion","Skins","Hero"})
   Check(Resources.Load<Texture2D>("BSC/"+id)!=null,id);
  stage("Spirit and support artwork");
  foreach(var card in db.cards){
   string path="BSC/"+(card.model?"Models/":"Artwork/")+card.code;
   var art=Resources.Load<Texture2D>(path);
   Check(art&&art.width>=512&&art.height>=512&&art.filterMode==FilterMode.Trilinear,path);
  }
  stage("Layered frames and restored illustrations");
  foreach(string part in new[]{"Inlay","Filigree","Jewel"})
   Check(Resources.Load<Texture2D>("BSC/PrintFace/"+part)!=null,"Missing card frame "+part);
  foreach(var row in db.cards)
   Check(Resources.Load<Texture2D>("BSC/Restored/"+row.code)!=null,"Missing card illustration "+row.code);
  stage("Print and model shaders");
  var clarity=Resources.Load<Shader>("BSC/PrintClarity");
  Check(clarity&&!ShaderUtil.ShaderHasError(clarity),"Print clarity shader");
  var paint=Resources.Load<Shader>("BSC/Enamel");
  Check(paint&&!ShaderUtil.ShaderHasError(paint),"Figure shader");
  stage("Spirit rigs");
  var rigs=FigureLibrary.Read().rigs.ToDictionary(x=>x.code);
  Check(rigs.Count==db.cards.Count(x=>x.model),"Figure count");
  foreach(var spirit in db.cards.Where(x=>x.model)){
   var rig=rigs[spirit.code];
   Check(rig.parts.Length%12==0&&rig.bpm>0,rig.code+" anatomy");
   for(int j=0;j<rig.bones.Length;j++){
    var joint=rig.bones[j];
    Check((j==0?joint.parent==-1:joint.parent>=0&&joint.parent<j)&&joint.keys.Length==156,rig.code+" bone "+j);
   }
   var body=rig.Build();
   Check(rig.artwork&&body.uv.Length==body.vertexCount,rig.code+" painted sculpt");
   Check(body.vertexCount>0&&body.bindposes.Length==rig.bones.Length&&body.boneWeights.Length==body.vertexCount,rig.code+" skin");
   UnityEngine.Object.DestroyImmediate(body);
  }
  stage("Reliefs and field prefabs");
  var samples=Resources.Load<TextAsset>("BSC/Reliefs");
  Check(samples!=null,"Missing Spirit reliefs");
  var heights=JsonUtility.FromJson<ReliefBook>(samples.text).Decode();
  Check(heights.Count==db.cards.Count(x=>x.model),"Unexpected relief count");
  Check(Resources.Load<GameObject>("BSC/UI/FieldSpirit").GetComponentInChildren<SpiritRelief>(true)!=null,"Missing SpiritRelief");
  Check(Resources.Load<GameObject>("BSC/UI/SetupEffects").GetComponentInChildren<ClashLayer>(true)!=null,"Missing ClashLayer");
  stage("Original print imports");
  foreach(var card in db.cards){
   if(card.model)Check(heights.ContainsKey(card.code),card.code+" height field");
   Check(File.Exists("Assets/Texture/Resources/BSC/Cards/"+card.code+".png"),card.code);
   var printed=Resources.Load<Texture2D>("BSC/Cards/"+card.code);
   Check(printed!=null,"Missing original print "+card.code);
   Check(printed.mipmapCount>1&&printed.filterMode==FilterMode.Trilinear,
    card.code+" expected mipmaps and Trilinear, got mipmapCount="+printed.mipmapCount+" filter="+printed.filterMode);
   if(card.model)Check(File.Exists("Assets/Texture/Resources/BSC/Models/"+card.code+".png"),card.code+" model");
  }
  var styles=JsonUtility.FromJson<PaceProfiles>(File.ReadAllText("Data/Windbot/Profiles.json")).profiles;
  Check(styles!=null&&styles.Length==6,"Six pace profiles required");
  var seconds=new double[styles.Length];
  int polls=0;
  TabletopChecks(db);
  stage("320 CPU matches");
  for(int i=0;i<320;i++){
   var d=new Duel(db,db.Recipe(i%4),db.Recipe(i/4%4),i);
   for(int j=0;j<3000&&!d.over;j++){
    if(d.AwaitingBot){
     polls++;
     for(int k=0;k<styles.Length;k++){
      float normal=ClubBot.DecisionDelay(d,styles[k],AISpeedMode.NORMAL,0);
      float test=ClubBot.DecisionDelay(d,styles[k],AISpeedMode.SMOKE_FAST,0);
      Check(test>=normal*.05f&&test<=normal*.10f&&test>0,"Smoke delay");
      seconds[k]+=normal;
     }
    }
    if(i%2==0)ClubBot.Act(d);else d.Step();
    foreach(var s in new[]{d.me,d.bot}){
     Check(s.field.Count<=20&&s.Spent>=0&&s.reserve>=0,"State "+i);
     Check(s.hand.Concat(s.deck).Concat(s.field).Concat(s.trash).Concat(s.removed).Distinct().Count()==40,"Cards "+i);
    }
   }
   Check(d.over,"Stalled match "+i);
  }
  Check(polls>0,"Missing bot decisions");
  for(int k=0;k<styles.Length;k++){
   double mean=1000*seconds[k]/polls;
   Check(mean>=950&&mean<=1450,styles[k].name+" AI delay "+mean);
   Debug.Log("BSC_AI_NORMAL "+styles[k].name+" "+mean+" ms");
  }
  Debug.Log("Crossover validated 61 cards, six actors and 320 CPU matches.");
 }
 [MenuItem("Crossover/Build Windows x64")]
 public static void BuildWindows(){
  PresentationInstaller.Setup();
  VersionGuard.Require();
  Run();
  Check(BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone,BuildTarget.StandaloneWindows64),"Install Windows Build Support");
  var dest="Builds/Windows-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss");
  Directory.CreateDirectory(dest);
  var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{Boot},locationPathName=dest+"/Crossover.exe",target=BuildTarget.StandaloneWindows64,options=BuildOptions.None});
  Check(report.summary.result==BuildResult.Succeeded,"Build failed. Inspect the Unity Console.");
  Debug.Log("Built "+dest);
 }
}
}
