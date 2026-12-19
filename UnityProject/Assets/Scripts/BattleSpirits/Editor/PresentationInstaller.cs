using System;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEngine;

namespace BattleSpiritsCrossover.EditorTools {
 public static class PresentationInstaller {
  static readonly (string group,string address,string path)[] Sources={
   ("Icon","bsc/icon/prism","Assets/Addressables/Icon/Prism.txt"),
   ("Text","bsc/text/presentation","Assets/Addressables/Text/Presentation.json"),
   ("Sound","bsc/sound/chime","Assets/Addressables/Sound/Chime.ogg"),
   ("Spine","bsc/spine/orbit","Assets/Spine/Orbit.txt"),
   ("SpineWallpaper","bsc/wallpaper/orbit","Assets/SpineWallpaper/Orbit.txt")
  };
  [InitializeOnLoadMethod]
  static void Schedule(){
   if(!Application.isBatchMode)EditorApplication.delayCall+=Setup;
  }
  [MenuItem("Crossover/Addressables/Prepare local groups")]
  public static void Setup(){
   if(EditorApplication.isCompiling||EditorApplication.isUpdating){
    EditorApplication.delayCall+=Setup;
    return;
   }
   if(EditorApplication.isPlayingOrWillChangePlaymode)return;
   VersionGuard.Require();
   var settings=AddressableAssetSettingsDefaultObject.GetSettings(true);
   if(!settings)throw new InvalidOperationException("Addressable settings unavailable");
   bool dirty=false;
   foreach(var item in Sources){
    var guid=AssetDatabase.AssetPathToGUID(item.path);
    if(string.IsNullOrEmpty(guid))throw new InvalidOperationException("Import "+item.path);
    var group=settings.FindGroup("BSC "+item.group);
    if(!group)group=settings.CreateGroup("BSC "+item.group,false,false,true,settings.DefaultGroup.Schemas);
    var entry=settings.FindAssetEntry(guid);
    if(entry!=null&&entry.parentGroup==group&&entry.address==item.address)continue;
    entry=settings.CreateOrMoveEntry(guid,group);
    entry.address=item.address;
    dirty=true;
   }
   if(settings.BuildAddressablesWithPlayerBuild!=AddressableAssetSettings.PlayerBuildOption.BuildWithPlayer){
    settings.BuildAddressablesWithPlayerBuild=AddressableAssetSettings.PlayerBuildOption.BuildWithPlayer;
    dirty=true;
   }
   if(dirty){
    EditorUtility.SetDirty(settings);
    AssetDatabase.SaveAssets();
   }
  }
  [MenuItem("Crossover/Addressables/Verify and build local content")]
  public static void Verify(){
   VersionGuard.Require();
   Setup();
   DuelChecks.Run();
   var settings=AddressableAssetSettingsDefaultObject.GetSettings(false);
   foreach(var item in Sources){
    var entry=settings.FindAssetEntry(AssetDatabase.AssetPathToGUID(item.path));
    if(entry==null||entry.address!=item.address||entry.parentGroup.Name!="BSC "+item.group)
     throw new InvalidOperationException(item.address);
    if(item.path.EndsWith("/Orbit.txt"))Arena.ReadOrbit(System.IO.File.ReadAllText(item.path));
   }
   AddressableAssetSettings.BuildPlayerContent(out var result);
   if(result==null||!string.IsNullOrEmpty(result.Error))throw new InvalidOperationException(result?.Error??"Addressables build failed");
   Debug.Log("BSC_CONTENT_OK "+Application.unityVersion);
  }
 }
}
