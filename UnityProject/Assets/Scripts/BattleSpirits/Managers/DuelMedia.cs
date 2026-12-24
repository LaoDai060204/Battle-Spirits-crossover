using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;
namespace BattleSpiritsCrossover {
 public sealed partial class Arena {
  AudioSource speaker;
  int serial;
  GameObject subtitle;
  [Serializable] class VoiceLines {
   public string start="",summon="",attack="",guard="",win="",loss="";
   public string Line(string key)=>key=="start"?start:key=="summon"?summon:key=="attack"?attack:key=="guard"?guard:key=="win"?win:loss;
  }
  void Silence(){
   serial++;
   if(speaker){speaker.Stop();if(speaker.clip)Destroy(speaker.clip);speaker.clip=null;}
   if(subtitle)Destroy(subtitle);
  }
  void Speak(int who,string cue,bool playerVoice=true){
   if(smoke||viewing!=null||Get("voice",1)==0)return;
   if(playerVoice&&who==avatar)who=Mathf.Clamp(Look("voicePack",Get("style3")==1?Get("voicePack"):avatar),0,5);
   Silence();StartCoroutine(Say(who,cue,serial));
  }
  IEnumerator Say(int who,string cue,int ticket){
   string name=actorFiles[who];
   string folder="Sound/Voice/"+name+"/";
   string caption=files.Json<VoiceLines>(folder+"lines.json")?.Line(cue);
   string path=files.PathOf("Sound/CustomVoice/"+name+"/"+cue+".ogg");
   if(!File.Exists(path))path=files.PathOf(folder+cue+".ogg");
   float length=1.4f;
   if(File.Exists(path)){
    using(var req=UnityWebRequestMultimedia.GetAudioClip(new Uri(path).AbsoluteUri,AudioType.OGGVORBIS)){
     req.timeout=3;yield return req.SendWebRequest();
     if(serial!=ticket)yield break;
     if(req.result==UnityWebRequest.Result.Success){
      var clip=DownloadHandlerAudioClip.GetContent(req);
      if(clip){
       if(!speaker){speaker=gameObject.AddComponent<AudioSource>();speaker.playOnAwake=false;speaker.volume=.87f;}
       speaker.clip=clip;length=Mathf.Max(length,clip.length);speaker.Play();
      }
     }
    }
   }
   if(!string.IsNullOrWhiteSpace(caption)){
    var bar=Box(fx,U("Modal/Box"),new Color(.012f,.03f,.08f,.92f));
    bar.raycastTarget=false;PlaceUI(bar.rectTransform,800,128,700,46);
    subtitle=bar.gameObject;
    MediaLabel(bar.transform,names[who]+"    /    "+caption,350,23,670,42,who==avatar?Teal:Gold);
   }
   yield return new WaitForSecondsRealtime(length);
   if(serial==ticket)Silence();
  }
 }
}
