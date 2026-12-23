using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

namespace BattleSpiritsCrossover {
 // Each viewer owns at most one request and one display texture, never a deck cache entry.
 [RequireComponent(typeof(RawImage))]
 public sealed class RestoredZoom : MonoBehaviour {
  Texture2D owned;
  Texture preview;
  RawImage image;
  UnityWebRequest request;

  public void Open(string code){
   CancelLoad();
   if(!isActiveAndEnabled||!TryGetComponent(out image)||!image||
      SystemInfo.maxTextureSize<3840||string.IsNullOrEmpty(code)||
      code.IndexOfAny(new[]{'/', '\\', ':'})>=0)return;
   var path=Path.Combine(Application.streamingAssetsPath,"BSC","Restored4K",code+".jpg");
   if(!File.Exists(path))return;
   preview=image.texture;
   StartCoroutine(Load(new Uri(path).AbsoluteUri));
  }

  static Texture2D TakeTexture(UnityWebRequest pending){
   try{return DownloadHandlerTexture.GetContent(pending);}
   catch(Exception ex){Debug.LogWarning("Keeping preview art. "+ex.Message);return null;}
  }
  IEnumerator Load(string url){
   // Leave the mipmapped preview in place for transient inspectors. Cancellation
   // during the opening fade must also stop this wait before a request exists.
   float ready=Time.unscaledTime+.12f;
   while(Time.unscaledTime<ready)yield return null;
   if(!image||image.texture!=preview)yield break;
   var pending=UnityWebRequestTexture.GetTexture(url,true);
   request=pending;
   try{
    yield return pending.SendWebRequest();
    if(request!=pending||pending.result!=UnityWebRequest.Result.Success)yield break;
    // Consume successful downloads even when rebound, so stale native textures are released.
    var result=TakeTexture(pending);
    if(!result)yield break;
    if(!image||image.texture!=preview||result.width!=3840||result.height!=2730){
     Destroy(result);yield break;
    }
    owned=result;
    owned.wrapMode=TextureWrapMode.Clamp;
    owned.filterMode=FilterMode.Trilinear;
    image.texture=owned;
   }finally{
    if(request==pending){request=null;pending.Dispose();}
   }
  }

  public void CancelLoad(){
   var pending=request;
   request=null;
   StopAllCoroutines();
   // Detach ownership before aborting. A completed decode may still be
   // awaiting its coroutine tick, and a second close must be idempotent.
   var current=owned;
   owned=null;
   if(current&&image&&image.texture==current)image.texture=preview;
   preview=null;
   try{
    if(pending==null)return;
    if(!pending.isDone)pending.Abort();
    if(pending.isDone&&pending.result==UnityWebRequest.Result.Success){
     var stale=TakeTexture(pending);
     if(stale&&stale!=current)Destroy(stale);
    }
   }finally{
    ReleaseTexture(current);
    if(pending!=null)pending.Dispose();
   }
  }
  static void ReleaseTexture(Texture2D owned){if(owned)Destroy(owned);}
  void OnDisable()=>CancelLoad();
 }
}
