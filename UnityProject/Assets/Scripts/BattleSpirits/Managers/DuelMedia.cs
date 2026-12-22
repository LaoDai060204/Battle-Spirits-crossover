using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.Video;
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
  sealed class FilmState {public bool complete;}
  IEnumerator Film(Transform parent,int id,Vector2 center,FilmState state){
   var movie=PlayFilm(parent,id,center,state);
   try{
    while(true){
     bool next;
     try{next=movie.MoveNext();}
     catch(Exception e){Debug.LogWarning("Summon video skipped: "+e.Message);next=false;}
     if(!next)yield break;
     yield return movie.Current;
    }
   }finally{(movie as IDisposable)?.Dispose();}
  }
  IEnumerator PlayFilm(Transform parent,int id,Vector2 center,FilmState state){
   string path=files.PathOf("Video/Art/"+db.cards[id].code+".mp4");
   if(!File.Exists(path)||new FileInfo(path).Length<16||!SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGB32))yield break;
   var screen=Img(parent,null,U("FieldSpirit/Img_art__3",w:480,h:480));
   if(screen.TryGetComponent<SpiritRelief>(out var relief)&&relief)relief.enabled=false;
   screen.raycastTarget=false;screen.enabled=false;
   var rect=screen.rectTransform;rect.anchoredPosition=new Vector2(center.x,-center.y);
   VideoPlayer player=null;
   RenderTexture surface=null;
   try{
   player=screen.gameObject.AddComponent<VideoPlayer>();
   player.playOnAwake=false;player.isLooping=false;player.audioOutputMode=VideoAudioOutputMode.None;
   player.renderMode=VideoRenderMode.RenderTexture;player.source=VideoSource.Url;
   // Windows Media Foundation accepts local paths directly. Keep literal spaces.
   player.url=Path.GetFullPath(path).Replace('\\','/');
   surface=new RenderTexture(480,480,0,RenderTextureFormat.ARGB32);
   if(!surface.Create())yield break;
   player.targetTexture=surface;screen.texture=surface;
   bool failed=false,done=false;
   player.errorReceived+=(v,error)=>{failed=true;Debug.LogWarning("Summon film: "+error);};
   player.loopPointReached+=v=>done=true;
    Accent(ClashLayer.Mode.Gate,.26f);
    player.Prepare();float deadline=Time.unscaledTime+1.4f;
    while(!skipScene&&player&&!failed&&!player.isPrepared&&Time.unscaledTime<deadline)yield return null;
    if(skipScene||!player||failed||!player.isPrepared)yield break;
    player.Play();float started=Time.unscaledTime;
    while(!skipScene&&player&&!failed&&!done&&Time.unscaledTime-started<4){
     if(player.frame>=0){
      screen.enabled=true;
      float t=(float)player.time;
      float alpha=Mathf.Clamp01(Mathf.Min(t*8,((float)player.length-t)*7));
      screen.color=new Color(1,1,1,alpha);
      rect.localScale=Vector3.one*(.9f+.1f*alpha);
     }
     yield return null;
    }
    state.complete=done&&!failed&&screen&&screen.enabled;
   }finally{
    if(player){player.Stop();player.targetTexture=null;}
    if(screen)Destroy(screen.gameObject);
    if(surface){surface.Release();Destroy(surface);}
   }
  }
 }
}
