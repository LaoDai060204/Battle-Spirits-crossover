using UnityEditor;
using UnityEngine;

namespace BattleSpiritsCrossover.EditorTools {
 public sealed class CardTexturePolicy : AssetPostprocessor {
  const string Root="Assets/Texture/Resources/BSC/";
  public override uint GetVersion()=>6;
  // Clear only the light neutral backdrop connected to the outside border.
  // Internal highlights on hair, eyes and armour are preserved.
  void OnPostprocessTexture(Texture2D texture){
   if(!assetPath.StartsWith(Root+"Actors/"))return;
   var pixels=texture.GetPixels32();
   if(pixels.Length==0||pixels[0].a<250)return;
   int w=texture.width,h=texture.height,tail=0;
   var queue=new int[pixels.Length];
   void Visit(int i){
    var c=pixels[i];
    int min=Mathf.Min(Mathf.Min(c.r,c.g),c.b),max=Mathf.Max(Mathf.Max(c.r,c.g),c.b);
    if(c.a==0||min<204||max-min>23)return;
    pixels[i].a=0;queue[tail++]=i;
   }
   for(int x=0;x<w;x++){Visit(x);Visit(x+(h-1)*w);}
   for(int y=0;y<h;y++){Visit(y*w);Visit(y*w+w-1);}
   for(int head=0;head<tail;head++){
    int i=queue[head];
    if(i%w!=0)Visit(i-1);
    if(i%w!=w-1)Visit(i+1);
    if(i>=w)Visit(i-w);
    if(i<pixels.Length-w)Visit(i+w);
   }
   if(tail==0||tail>=pixels.Length*.88f)return;
   // Soften light matte pixels touching the removed background only.
   // Do not expand the flood into the artwork or erase enclosed highlights.
   void Feather(int i){
    var c=pixels[i];if(c.a!=255)return;
    int lo=Mathf.Min(c.r,Mathf.Min(c.g,c.b)),hi=Mathf.Max(c.r,Mathf.Max(c.g,c.b));
    if(lo<154||hi-lo>40)return;
    float a=Mathf.Clamp((237-lo)/83f,.32f,.99f);
    byte Recover(byte channel)=>(byte)Mathf.Clamp(Mathf.RoundToInt(237+(channel-237)/a),0,255);
    pixels[i]=new Color32(Recover(c.r),Recover(c.g),Recover(c.b),(byte)(255*a));
   }
   for(int head=0;head<tail;head++){
    int i=queue[head];
    if(i%w!=0)Feather(i-1);
    if(i%w!=w-1)Feather(i+1);
    if(i>=w)Feather(i-w);
    if(i<pixels.Length-w)Feather(i+w);
   }
   texture.SetPixels32(pixels);
  }
  void OnPreprocessTexture(){
   bool face=assetPath.StartsWith(Root+"Cards/");
   bool artwork=assetPath.StartsWith(Root+"Artwork/");
   bool model=artwork||assetPath.StartsWith(Root+"Models/");
   if(assetPath.StartsWith(Root+"Actors/")){
    var actor=(TextureImporter)assetImporter;
    actor.alphaSource=TextureImporterAlphaSource.FromInput;
    actor.alphaIsTransparency=true;
    actor.textureCompression=TextureImporterCompression.Uncompressed;
    var settings=actor.GetDefaultPlatformTextureSettings();
    settings.format=TextureImporterFormat.RGBA32;
    actor.SetPlatformTextureSettings(settings);
    return;
   }
   if(!face&&!model)return;
   var t=(TextureImporter)assetImporter;
   t.textureType=TextureImporterType.Default;
   t.npotScale=TextureImporterNPOTScale.None;
   t.sRGBTexture=true;
   t.isReadable=false;
   t.alphaSource=model?TextureImporterAlphaSource.FromInput:TextureImporterAlphaSource.None;
   t.alphaIsTransparency=model;
   t.wrapMode=TextureWrapMode.Clamp;
   t.mipmapEnabled=true;
   t.streamingMipmaps=false;
   if(face||artwork){
    var defaults=t.GetDefaultPlatformTextureSettings();
    defaults.format=TextureImporterFormat.RGBA32;
    defaults.maxTextureSize=4096;
    defaults.textureCompression=TextureImporterCompression.Uncompressed;
    t.SetPlatformTextureSettings(defaults);
    t.swizzleR=TextureImporterSwizzle.R;
    t.swizzleG=TextureImporterSwizzle.G;
    t.swizzleB=TextureImporterSwizzle.B;
    if(face)t.swizzleA=TextureImporterSwizzle.One;
   }
   t.filterMode=FilterMode.Trilinear;
   t.anisoLevel=4;
   t.mipMapBias=face?-.35f:-.25f;
   t.maxTextureSize=4096;
   t.textureCompression=(face||artwork)?TextureImporterCompression.Uncompressed:TextureImporterCompression.CompressedHQ;
   t.crunchedCompression=false;
  }
  [MenuItem("Crossover/Art/Reimport cards and models")]
  static void Reimport(){
   foreach(string folder in new[]{"Cards","Models","Artwork"})
    foreach(var guid in AssetDatabase.FindAssets("t:Texture2D",new[]{Root+folder}))
     AssetDatabase.ImportAsset(AssetDatabase.GUIDToAssetPath(guid),ImportAssetOptions.ForceUpdate);
  }
 }
}
