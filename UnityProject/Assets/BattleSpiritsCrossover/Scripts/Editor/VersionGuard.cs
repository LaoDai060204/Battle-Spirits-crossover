using System;
using System.IO;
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
  [MenuItem("Crossover/Motion HD/Render missing backgrounds")]
  public static void BakeAll()=>Render(new[]{0,1,2,3,4,5,6,7,8,9,10,11});
  [MenuItem("Crossover/Motion HD/Render starter set (6.72 GB)")]
  public static void Starter()=>Render(new[]{0,2,5,11});
  static void Render(int[] ids){
   Require();
   var dir=Arena.MediaPath;
   int missing=0;
   foreach(int i in ids)if(!MotionAtlas.Exists(dir,i))missing++;
   if(missing==0){Debug.Log("All selected Motion HD backgrounds are installed.");return;}
   if(!EditorUtility.DisplayDialog("Motion HD",string.Format("Render {0} backgrounds ({1:F2} GB) in {2}? You can cancel between frames.",missing,missing*MotionAtlas.Length/1e9,dir),"Render","Close"))return;
   try{
    for(int index=0;index<ids.Length;index++){
     int i=ids[index];
     int current=i;
     MotionAtlas.Bake(i,dir,frame=>EditorUtility.DisplayCancelableProgressBar(
      "Motion HD",MotionAtlas.Names[current]+"  "+(frame+1)+" / "+MotionAtlas.Frames,
      (index+(float)frame/MotionAtlas.Frames)/ids.Length));
    }
    Debug.Log("Motion HD ready in "+dir);
   }catch(OperationCanceledException){Debug.Log("Render stopped. Finished files retained.");}
   finally{EditorUtility.ClearProgressBar();}
  }
  [MenuItem("Crossover/Motion HD/Open folder")]
  static void OpenFolder(){
   Directory.CreateDirectory(Arena.MediaPath);EditorUtility.RevealInFinder(Arena.MediaPath);
  }
 }
}
