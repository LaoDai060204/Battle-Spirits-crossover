using System.IO;
using UnityEngine;
using UnityEditor;

namespace BattleSpiritsCrossover.EditorTools {
 public static class ExportFigures {
  [MenuItem("Crossover/Export 42 editable Spirit rigs")]
  static void Export(){
   var library=FigureLibrary.Read();
   var shader=Resources.Load<Shader>("BSC/Enamel");
   if(!shader||ShaderUtil.ShaderHasError(shader)||library==null||library.rigs.Length!=42)
    throw new System.InvalidOperationException("Check Enamel shader and Figurines library");
   string root=AssetDatabase.GUIDToAssetPath(AssetDatabase.CreateFolder("Assets","SpiritExports"));
   var material=new Material(shader);
   AssetDatabase.CreateAsset(material,root+"/Enamel.mat");
   foreach(var r in library.rigs){
    AssetDatabase.CreateFolder(root,r.code);
    var folder=root+"/"+r.code+"/";
    var model=new GameObject(r.code);
    try{
     var mesh=r.Build();
     AssetDatabase.CreateAsset(mesh,folder+"Body.asset");
     var finish=r.Painted(material);
     if(finish!=material)AssetDatabase.CreateAsset(finish,folder+"CardPaint.mat");
     var bones=r.Assemble(model,finish,mesh).bones;
     var player=model.AddComponent<Animation>();
     foreach(FigureMove mode in System.Enum.GetValues(typeof(FigureMove))){
      string label=mode.ToString();
      bool idle=mode==FigureMove.Idle;
      var clip=new AnimationClip{name=label,legacy=true,wrapMode=idle?WrapMode.Loop:WrapMode.Once};
      float length=idle?60f/r.bpm:mode==FigureMove.Summon?1.46f:mode==FigureMove.Attack?.72f:1.05f;
      for(int i=0;i<bones.Length;i++){
       string path=AnimationUtility.CalculateTransformPath(bones[i],model.transform);
       for(int axis=0;axis<3;axis++){
        var curve=new AnimationCurve();
        for(int frame=0;frame<=12;frame++){
         float t=frame/12f;
         curve.AddKey(t*length,r.bones[i].Sample(mode,t)[axis]);
        }
        for(int k=0;k<curve.length;k++){
         AnimationUtility.SetKeyLeftTangentMode(curve,k,AnimationUtility.TangentMode.Linear);
         AnimationUtility.SetKeyRightTangentMode(curve,k,AnimationUtility.TangentMode.Linear);
        }
        clip.SetCurve(path,typeof(Transform),"localEulerAnglesRaw."+"xyz"[axis],curve);
       }
      }
      AssetDatabase.CreateAsset(clip,folder+label+".anim");
      player.AddClip(clip,label);
      if(idle)player.clip=clip;
     }
     if(!PrefabUtility.SaveAsPrefabAsset(model,folder+r.code+".prefab"))
      throw new IOException("Could not save "+r.code);
    }finally{Object.DestroyImmediate(model);}
   }
   AssetDatabase.SaveAssets();
   Debug.Log("Exported 42 rigged prefabs and 168 clips to "+root);
  }
 }
}
