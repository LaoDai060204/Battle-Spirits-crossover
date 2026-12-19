using System.Linq;
using UnityEngine;
using UnityEngine.UI;
namespace BattleSpiritsCrossover {
 public sealed partial class Arena {
  // Opt-in standalone test. Use starter decks and suppress progression writes.
  bool smoke;
  int phase,frames;
  float deadline;
  Duel previousMatch;
  void BeginSmoke(){
   smoke=!Application.isEditor && System.Environment.GetCommandLineArgs().Contains("-clubSmoke");
   if(!smoke)return;
   Application.runInBackground=true;
   deadline=Time.realtimeSinceStartup+240;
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
     if(page!="Main"||!surface.enabled){Debug.LogError("Main or live shader unavailable");return;}
     ClickTest("FREE BATTLE");break;
    case 1: ClickTest("START BATTLE");break;
    case 2:
     if(page=="Result"){
      previousMatch=duel;
      Debug.Log(won?"SMOKE victory":"SMOKE defeat");
      ClickTest("REMATCH");break;
     }
     if(page!="Battle"){Debug.LogError("Unexpected page "+page);return;}
     if(duel.over||duel.window==4||duel.Actor==duel.bot){BotTick();return;}
     ClubBot.Act(duel);Refresh();break;
    case 3:
     if(page!="Battle"||duel==previousMatch||duel.over){Debug.LogError("Rematch failed");return;}
     Canvas.ForceUpdateCanvases();
     Debug.Log("CLUB_SMOKE_PASS");phase++;Application.Quit(0);break;
   }
  }
 }
}
