using UnityEditor;
using UnityEngine;

namespace BattleSpiritsCrossover.EditorTools {
 public sealed class CardTexturePolicy : AssetPostprocessor {
  const string Root="Assets/BattleSpiritsCrossover/Resources/BSC/";
  public override uint GetVersion()=>2;
  void OnPreprocessTexture(){
   bool face=assetPath.StartsWith(Root+"Cards/");
   bool model=assetPath.StartsWith(Root+"Models/");
   if(!face&&!model)return;
   var t=(TextureImporter)assetImporter;
   t.textureType=TextureImporterType.Default;
   t.npotScale=TextureImporterNPOTScale.None;
   t.sRGBTexture=true;
   t.isReadable=false;
   t.alphaSource=model?TextureImporterAlphaSource.FromInput:TextureImporterAlphaSource.None;
   t.alphaIsTransparency=model;
   t.wrapMode=TextureWrapMode.Clamp;
   t.mipmapEnabled=model;
   t.streamingMipmaps=false;
   if(face){
    var defaults=t.GetDefaultPlatformTextureSettings();
    defaults.format=TextureImporterFormat.RGBA32;
    defaults.maxTextureSize=4096;
    defaults.textureCompression=TextureImporterCompression.Uncompressed;
    t.SetPlatformTextureSettings(defaults);
    t.swizzleR=TextureImporterSwizzle.R;
    t.swizzleG=TextureImporterSwizzle.G;
    t.swizzleB=TextureImporterSwizzle.B;
    t.swizzleA=TextureImporterSwizzle.One;
   }
   t.filterMode=model?FilterMode.Trilinear:FilterMode.Bilinear;
   t.anisoLevel=4;
   t.mipMapBias=-.25f;
   t.maxTextureSize=4096;
   t.textureCompression=face?TextureImporterCompression.Uncompressed:TextureImporterCompression.CompressedHQ;
   t.crunchedCompression=false;
  }
  [MenuItem("Crossover/Art/Reimport cards and models")]
  static void Reimport(){
   foreach(string folder in new[]{"Cards","Models"})
    foreach(var guid in AssetDatabase.FindAssets("t:Texture2D",new[]{Root+folder}))
     AssetDatabase.ImportAsset(AssetDatabase.GUIDToAssetPath(guid),ImportAssetOptions.ForceUpdate);
  }
 }
}
