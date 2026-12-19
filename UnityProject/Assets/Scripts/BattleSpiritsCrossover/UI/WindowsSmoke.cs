using System.Linq;
using UnityEngine;
using UnityEngine.UI;
namespace BattleSpiritsCrossover {
 public sealed partial class Arena {
  // Opt-in Play Mode or standalone test. Use starter decks and suppress progression writes.
  bool smoke;
  int phase,frames;
  float deadline,startedSmoke;
  int startFrame;
  Duel previousMatch;
  void BeginSmoke(){
   smoke=System.Environment.GetCommandLineArgs().Contains("-clubSmoke");
   if(!smoke)return;
   Application.runInBackground=true;
   startedSmoke=Time.realtimeSinceStartup;startFrame=Time.frameCount;deadline=startedSmoke+240;
   Application.logMessageReceived+=WatchErrors;
  }
  void WatchErrors(string message,string trace,LogType type){
   if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)Application.Quit(2);
  }
  void ClickTest(string label){
   var button=root.GetComponentsInChildren<Button>().Single(b=>b.name==label);
   if(!button.IsInteractable())throw new System.InvalidOperationException(label);
   Debug.Log("SMOKE click "+label);
   button.onClick.Invoke();frames=0;phase++;
  }
  void SmokeStep(){
   if(Time.realtimeSinceStartup>deadline){Debug.LogError("Smoke timeout "+page);return;}
   if(busy||++frames<10)return;
   switch(phase){
    case 0:
     if(!prism||!chime||cardRig==null||wallpaperRig==null||!paletteLoaded){
      if(Time.realtimeSinceStartup-startedSmoke>40)Debug.LogError("Addressables or Spine failed to initialize");
      return;
     }
     if(!Catalog.ValidCatalog(files.Json<Catalog>("Data/pack/Catalog.json"))){
      Debug.LogError("Catalog backup invalid");return;
     }
     if(System.Array.Exists(db.cards,c=>c.model&&!SpiritFigure.Ready(c.code))){
      Debug.LogError("A shipping Spirit failed validation");return;
     }
     ClickTest("DECK BUILDER");break;
    case 1: ClickTest("EDIT DECK");break;
    case 2:
     if(page!="Edit"||!CardImage(pick)||CardImage(pick)==Texture2D.whiteTexture){
      Debug.LogError("Deck art missing");return;
     }
     Open("Main");phase++;frames=0;break;
    case 3:
     if(page!="Main"||!surface.enabled){Debug.LogError("Main or live shader unavailable");return;}
     ClickTest("FREE BATTLE");break;
    case 4: ClickTest("START BATTLE");break;
    case 5:
     if(page=="Result"){
      previousMatch=duel;
      Debug.Log(won?"SMOKE victory":"SMOKE defeat");
      ClickTest("REMATCH");break;
     }
     if(page!="Battle"){Debug.LogError("Unexpected page "+page);return;}
     if(duel.over||duel.window==4||duel.Actor==duel.bot){BotTick();return;}
     ClubBot.Act(duel);Refresh();break;
    case 6:
     if(page!="Battle"||duel==previousMatch||duel.over){Debug.LogError("Rematch failed");return;}
     var demo=files.Json<MatchLog>("replay/Demo.json");
     if(demo?.frames==null||demo.version!=2||demo.frames.Count<2){Debug.LogError("Invalid demo");return;}
     lastEnemy=enemy;enemy=demo.rival;ClearEffects();viewing=demo;
     frameIndex=0;playing=false;replaySpeed=1;offset=0;Jump(0);
     phase++;frames=0;break;
    case 7: Jump(1);phase++;frames=0;break;
    case 8:
     if(frameIndex!=1||viewing==null){Debug.LogError("Replay failed");return;}
     ExitReplay();phase++;frames=0;break;
    case 9: ClickTest("CUSTOMIZATION");break;
    case 10:
     if(page!="Customization"){Debug.LogError("Customization failed");return;}
     Canvas.ForceUpdateCanvases();
     var elapsed=Time.realtimeSinceStartup-startedSmoke;
     Debug.Log("CLUB_SMOKE_AVG_FPS "+((Time.frameCount-startFrame)/elapsed).ToString("F2",System.Globalization.CultureInfo.InvariantCulture));
     Debug.Log("CLUB_SMOKE_PASS");phase++;Application.Quit(0);break;
   }
  }
 }
}
