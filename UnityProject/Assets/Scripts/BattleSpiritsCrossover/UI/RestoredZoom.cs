using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

namespace BattleSpiritsCrossover {
 // Ownership follows the zoom panel. Never put these textures in the deck cache.
 [RequireComponent(typeof(RawImage))]
 public sealed class RestoredZoom : MonoBehaviour {
  Texture2D owned;
  UnityWebRequest request;

  public void Open(string code){
   if(request!=null||owned||SystemInfo.maxTextureSize<3840 || string.IsNullOrEmpty(code) ||
      code.IndexOfAny(new[]{'/', '\\', ':'})>=0)return;
   var path=Path.Combine(Application.streamingAssetsPath,"BSC","Restored4K",code+".jpg");
   if(File.Exists(path))StartCoroutine(Load(new Uri(path).AbsoluteUri));
  }

  IEnumerator Load(string url){
   var image=GetComponent<RawImage>();
   var preview=image.texture;
   request=UnityWebRequestTexture.GetTexture(url,true);
   yield return request.SendWebRequest();
   // The panel may be reused or closed while IO is in flight.
   if(image&&image.texture==preview&&request.result==UnityWebRequest.Result.Success){
    try{owned=DownloadHandlerTexture.GetContent(request);}
    catch(Exception ex){Debug.LogWarning("Keeping preview art. "+ex.Message);}
    if(owned&&owned.width==3840&&owned.height==2730){
     owned.wrapMode=TextureWrapMode.Clamp;
     owned.filterMode=FilterMode.Trilinear;
     image.texture=owned;
    }else if(owned){Destroy(owned);owned=null;}
   }
   request.Dispose();
   request=null;
  }

  public void CancelLoad(){
   if(request==null)return;
   StopAllCoroutines();
   request.Abort();request.Dispose();request=null;
  }

  void OnDestroy(){
   CancelLoad();
   if(owned)Destroy(owned);
  }
 }
}
