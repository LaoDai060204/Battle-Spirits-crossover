using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.ResourceManagement.AsyncOperations;
using Loader = UnityEngine.AddressableAssets.Addressables;

namespace BattleSpiritsCrossover {
 public sealed partial class Arena {
  [Serializable] sealed class OrbitSettings {
   public float menuRadius=296,cardRadius=.62f,menuOpacity=.58f;
  }
  [Serializable] sealed class PrismShape {
   public int points=6;
   public float inner=.33f,stretch=1.45f;
  }
  readonly List<Action> releases=new List<Action>();
  OrbitSettings palette=new OrbitSettings();
  Texture2D prism;
  AudioClip chime;
  Spine.SkeletonData wallpaperRig,cardRig;
  bool disposed,paletteLoaded;
  void Fetch<T>(string address,Action<T> accept) where T:UnityEngine.Object {
   var handle=Loader.LoadAssetAsync<T>(address);
   releases.Add(()=>{if(handle.IsValid())Loader.Release(handle);});
   handle.Completed+=op=>{
    if(disposed||!this)return;
    if(op.Status!=AsyncOperationStatus.Succeeded||!op.Result){
     Debug.LogWarning("Presentation unavailable: "+address);
     return;
    }
    try{accept(op.Result);}catch(Exception e){Debug.LogWarning(address+" / "+e.Message);}
   };
  }
  public static Spine.SkeletonData ReadOrbit(string text){
   using(var input=new StringReader(text)){
    var data=new Spine.SkeletonJson(new Spine.Atlas[0]).ReadSkeletonData(input);
    if(data.FindAnimation("orbit")==null||data.Bones.Count!=9)throw new InvalidDataException("Invalid orbit rig");
    return data;
   }
  }
  void LoadPresentation(){
   Fetch<TextAsset>("bsc/text/presentation",file=>{
    var parsed=JsonUtility.FromJson<OrbitSettings>(file.text);
    if(parsed!=null){palette=parsed;paletteLoaded=true;}
   });
   Fetch<TextAsset>("bsc/icon/prism",file=>{
    var shape=JsonUtility.FromJson<PrismShape>(file.text);
    prism=Paint(96,96,(u,v)=>{
     float x=(2*u-1)*shape.stretch,y=2*v-1;
     float radius=Mathf.Sqrt(x*x+y*y);
     float petal=.5f+.5f*Mathf.Cos(shape.points*Mathf.Atan2(x,y));
     float edge=Mathf.Lerp(shape.inner,.97f,petal*petal*petal);
     return new Color(1,1,1,Mathf.Clamp01((edge-radius)*14));
    });
   });
   Fetch<AudioClip>("bsc/sound/chime",clip=>chime=clip);
   Fetch<TextAsset>("bsc/spine/orbit",file=>cardRig=ReadOrbit(file.text));
   Fetch<TextAsset>("bsc/wallpaper/orbit",file=>wallpaperRig=ReadOrbit(file.text));
  }
  void ReleasePresentation(){
   disposed=true;
   foreach(var release in releases)release();
   releases.Clear();
   if(prism)Destroy(prism);
  }
  // Spine animates eight light anchors. The card image never becomes a skeleton attachment.
  sealed class Orbit {
   readonly Spine.Skeleton skeleton;
   readonly Spine.Animation clip;
   readonly RectTransform[] stars=new RectTransform[8];
   readonly float radius;
   public Orbit(Transform parent,Texture icon,Spine.SkeletonData data,float distance,Color tint){
    radius=distance;
    skeleton=new Spine.Skeleton(data);
    clip=data.FindAnimation("orbit");
    for(int i=0;i<stars.Length;i++){
     var obj=new GameObject("Prism "+i,typeof(RectTransform),typeof(CanvasRenderer),typeof(RawImage));
     var img=obj.GetComponent<RawImage>();
     img.raycastTarget=false;img.texture=icon;img.color=tint;
     var rect=stars[i]=img.rectTransform;
     rect.SetParent(parent,false);
     rect.sizeDelta=Vector2.one*(i%2==0?34:18);
    }
   }
   public void Draw(float phase){
    clip.Apply(skeleton,0,clip.Duration*phase,false,null,1,Spine.MixBlend.Setup,Spine.MixDirection.In);
    skeleton.UpdateWorldTransform(Spine.Skeleton.Physics.None);
    for(int i=0;i<stars.Length;i++){
     var bone=skeleton.Bones.Items[i+1];
     stars[i].anchoredPosition=new Vector2(bone.A,bone.C)*radius;
     stars[i].localRotation=Quaternion.Euler(0,0,Mathf.Atan2(bone.C,bone.A)*Mathf.Rad2Deg);
    }
   }
  }
  Orbit AttachOrbit(RectTransform card,Color tint){
   return cardRig==null||!prism?null:new Orbit(card,prism,cardRig,card.sizeDelta.y*palette.cardRadius,tint);
  }
  IEnumerator Wallpaper(RectTransform parent){
   var holder=new GameObject("Orbit wallpaper",typeof(RectTransform)).GetComponent<RectTransform>();
   holder.SetParent(parent,false);
   holder.anchorMin=holder.anchorMax=new Vector2(.25f,.47f);
   float end=Time.unscaledTime+12;
   while(holder&&(wallpaperRig==null||!prism)&&Time.unscaledTime<end)yield return null;
   if(!holder||wallpaperRig==null||!prism)yield break;
   var hue=Teal;hue.a=palette.menuOpacity;
   var orbit=new Orbit(holder,prism,wallpaperRig,palette.menuRadius,hue);
   while(holder&&holder.gameObject.activeInHierarchy){
    orbit.Draw(Mathf.Repeat(Time.unscaledTime/16,1));
    yield return null;
   }
  }
 }
}
