using System.IO;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEngine;

namespace BattleSpiritsCrossover.EditorTools {
 public static class PublishContent {
  // Ship editable game content. Personal decks, logs and local overrides stay private.
  [PostProcessBuild(200)]
  public static void Publish(BuildTarget target,string executable){
   if(target!=BuildTarget.StandaloneWindows64)return;
   string root=Path.GetDirectoryName(Application.dataPath);
   string dest=Path.GetDirectoryName(Path.GetFullPath(executable));
   if(dest==root)return;
   foreach(var folder in new[]{"Deck","Picture/Artwork/Preview","Picture/DIY","Picture/Art","Picture/Closeup","Picture/CardGenerated","Platforms/StandaloneWindows64/MonsterCutin",
     "Video/Art","Sound/Voice","replay","expansions","Puzzle/CardEffect"})
    Directory.CreateDirectory(Path.Combine(dest,folder));
   void Copy(string file){
    var path=Path.Combine(dest,file);
    Directory.CreateDirectory(Path.GetDirectoryName(path));
    File.Copy(Path.Combine(root,file),path,true);
   }
   foreach(string file in new[]{"Data/Windbot/Profiles.json","Puzzle/CardEffect/Challenges.json","replay/Demo.json","Data/config.conf","Data/cards_Alt.json","Data/DuelLinks_NPC_NAME.json","Data/DuelLinks_Profile.json","Data/pack/Catalog.json","Data/locales/en-US/cards.json",
     "specials/CardSignatures.json","Platforms/StandaloneWindows64/MonsterCutin/index.json"})Copy(file);
   foreach(string name in DeckFile.Names){
    Copy("Deck/Starter/"+name+".bscdeck");
    Copy("Data/Windbot/Decks/"+name+".bscdeck");
   }
   foreach(string actor in new[]{"Akuto","Hime","Miyabi","Rei","Shion","Toya"})
    foreach(string clip in new[]{"start.ogg","summon.ogg","attack.ogg","guard.ogg","win.ogg","loss.ogg","lines.json"}){
     string file="Sound/Voice/"+actor+"/"+clip;
     if(File.Exists(Path.Combine(root,file)))Copy(file);
    }
   var catalog=JsonUtility.FromJson<Catalog>(Resources.Load<TextAsset>("BSC/Catalog").text);
   var files=new ContentFiles();
   foreach(var card in catalog.cards){
    foreach(var folder in new[]{"Picture/Artwork/","Picture/Artwork/Preview/"}){
     foreach(var code in new[]{card.code,files.Alternate(card.code)}){
      if(string.IsNullOrEmpty(code))continue;
      var image=folder+code+".png";
      if(File.Exists(Path.Combine(root,image)))Copy(image);
     }
    }
    string movie="Video/Art/"+card.code+".mp4";
    if(card.model&&File.Exists(Path.Combine(root,movie)))Copy(movie);
    // Card and model PNGs ship in Resources. Local overrides stay private.
   }
   foreach(var cue in new[]{"cardSlide1","cardPlace1","cardFan1","chipLay1","chipsCollide1","chipsHandle2"})
    Copy("Sound/SFX/"+cue+".ogg");
  }
 }
}
