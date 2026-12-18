using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace BattleSpiritsCrossover.EditorTools {
 public sealed class VersionGuard:IPreprocessBuildWithReport {
  public const string Editor="6000.0.24f1";
  public int callbackOrder=>-100;
  public static void Require(){
   if(Application.unityVersion!=Editor)throw new BuildFailedException("Use Unity "+Editor+" for this project. Found "+Application.unityVersion);
  }
  public void OnPreprocessBuild(BuildReport report){Require();}
  [InitializeOnLoadMethod] static void Verify(){
   if(Application.unityVersion!=Editor)Debug.LogError("This project targets Unity "+Editor+". Reopen it with that editor before building.");
  }
 }
}
