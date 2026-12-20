using System.IO;
using UnityEditor;
using UnityEngine;

namespace BattleSpiritsCrossover.EditorTools {
 internal static class CardTypography {
  [InitializeOnLoadMethod]
  static void Start(){EditorApplication.delayCall+=Install;}
  [MenuItem("Crossover/Art/Set up card typography")]
  static void Install(){
   if(Resources.Load("TMP Settings")||AssetDatabase.FindAssets("t:TMP_Settings",new[]{"Assets"}).Length>0)return;
   var package=UnityEditor.PackageManager.PackageInfo.FindForAssetPath("Packages/com.unity.ugui/package.json");
   if(package==null||!Directory.Exists(package.resolvedPath))return;
   var archives=Directory.GetFiles(package.resolvedPath,"TMP Essential Resources.unitypackage",SearchOption.AllDirectories);
   if(archives.Length==0)return;
   AssetDatabase.ImportPackage(archives[0],false);
  }
 }
}
