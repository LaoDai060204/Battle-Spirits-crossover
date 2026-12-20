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
   if(SystemInfo.maxTextureSize<3840 || string.IsNullOrEmpty(code) ||
      code.IndexOfAny(new[]{'/', '\\', ':'})>=0)return;
   var path=Path.Combine(Application.streamingAssetsPath,"BSC","Restored4K",code+".jpg");
   if(File.Exists(path))StartCoroutine(Load(new Uri(path).AbsoluteUri));
  }

  IEnumerator Load(string url){
   request=UnityWebRequestTexture.GetTexture(url,true);
   yield return request.SendWebRequest();
   if(request.result==UnityWebRequest.Result.Success){
    owned=DownloadHandlerTexture.GetContent(request);
    if(owned&&owned.width==3840&&owned.height==2730){
     owned.wrapMode=TextureWrapMode.Clamp;
     owned.filterMode=FilterMode.Trilinear;
     GetComponent<RawImage>().texture=owned;
    }else if(owned)Destroy(owned);
   }
   request.Dispose();
   request=null;
  }

  void OnDestroy(){
   if(request!=null){request.Abort();request.Dispose();request=null;}
   if(owned)Destroy(owned);
  }
 }
}
