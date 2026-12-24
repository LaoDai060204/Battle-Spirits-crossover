using System.Collections;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;
namespace BattleSpiritsCrossover {
 public sealed partial class Arena {
  static readonly string[] cueNames={"First Light","Convergence","Last Core","Podium","Club Hours","Qualifier","Regroup","Card Shop"};
  static readonly string[] album={"menu","battle_normal","battle_climax","victory","story","league_boss","defeat","shop"};
  static readonly int[] defaults={0,1,2,3,4,5,4,0};
  readonly bool[] customTrack=new bool[album.Length];
  RectTransform soundRoom;
  int selection,previewActor;
  bool suspended;
  bool InRoom=>soundRoom&&soundRoom==modal;
  bool ExternalAudio=>!smoke&&files.Enabled("externalSound");

  readonly AudioClip[] tracks=new AudioClip[cueNames.Length];
  readonly AudioSource[] output=new AudioSource[2];
  int current=-1,channel,volume;
  void MusicInit(){
   volume=Mathf.Clamp(Get("volume",2),0,3);
   for(int i=0;i<2;i++){
    output[i]=gameObject.AddComponent<AudioSource>();output[i].playOnAwake=false;output[i].loop=true;output[i].volume=0;
   }
   StartCoroutine(Compose());StartCoroutine(LoadExtraCues());
  }
  static bool AudioFile(string path,int megabytes){
   try{
    var file=new System.IO.FileInfo(path);
    return file.Exists&&file.Length>44&&file.Length<=megabytes*1048576L;
   }catch(System.IO.IOException){return false;}
    catch(System.UnauthorizedAccessException){return false;}
  }
  // Ownership transfers only after successful decoding. Short sounds are retained by looseSounds.
  readonly System.Collections.Generic.HashSet<UnityWebRequest> audioRequests=new System.Collections.Generic.HashSet<UnityWebRequest>();
  IEnumerator ReadTrack(string stem,bool music,float maxSeconds,System.Action<AudioClip> receive){
   for(int i=0;i<2;i++){
    string path=files.PathOf(stem+(i==0?".wav":".ogg"));
    if(!AudioFile(path,music?96:6))continue;
    UnityWebRequest request;
    try{request=UnityWebRequestMultimedia.GetAudioClip(new System.Uri(path).AbsoluteUri,i==0?AudioType.WAV:AudioType.OGGVORBIS);}
    catch(System.Exception e){Debug.LogWarning(e.Message);continue;}
    audioRequests.Add(request);
    try{
     request.timeout=8;
     if(music)((DownloadHandlerAudioClip)request.downloadHandler).streamAudio=true;
     yield return request.SendWebRequest();
     if(request.result!=UnityWebRequest.Result.Success)continue;
     AudioClip clip;
     try{clip=DownloadHandlerAudioClip.GetContent(request);}
     catch(System.Exception e){Debug.LogWarning(e.Message);continue;}
     if(!clip)continue;
     if(clip.loadState==AudioDataLoadState.Failed||!(clip.length>=(music?1:.04f)&&clip.length<=maxSeconds)){
      Destroy(clip);continue;
     }
     receive(clip);yield break;
    }finally{
     if(audioRequests.Remove(request))request.Dispose();
    }
   }
  }
  void ReleaseAudio(){
   Silence();
   foreach(var request in audioRequests){request.Abort();request.Dispose();}
   audioRequests.Clear();
   if(audioOut)audioOut.Stop();
   foreach(var voice in voices)if(voice)voice.Stop();
   foreach(var src in output)if(src){src.Stop();src.clip=null;}
  }
  IEnumerator Compose(){
   for(int i=0;i<tracks.Length;i++){
    int index=i;
    if(ExternalAudio)yield return ReadTrack("Sound/BGM/"+album[index],true,600,clip=>{
     tracks[index]=clip;customTrack[index]=true;
    });
    if(tracks[index])continue;
    int cue=defaults[index];
    if(index!=cue&&!customTrack[cue])continue; // shared synth, one owner
    var work=Task.Run(()=>ClubScore.Render(cue));
    while(!work.IsCompleted)yield return null;
    if(work.IsFaulted){Debug.LogException(work.Exception);continue;}
    var data=work.Result;
    tracks[index]=AudioClip.Create(cueNames[index],data.Length/2,2,ClubScore.Rate,false);
    tracks[index].SetData(data,0);
   }
  }
  IEnumerator LoadExtraCues(){
   // Legacy Sound/SFX/Club/*.ogg is handled by ExternalContent. Keep the new root pack independent.
   if(!ExternalAudio)yield break;
   for(int i=0;i<bank.Length;i++){
    int slot=i;
    yield return ReadTrack("Sound/SFX/"+(ClubCue)slot,false,5,clip=>{
     looseSounds.Add(clip);overrides[slot]=clip;
    });
   }
  }
  void SpeakPack(int who,string cue,bool playerVoice=true,bool preview=false){
   if(smoke||viewing!=null||(!preview&&Get("voice",1)==0))return;
   if(playerVoice&&who==avatar)who=Mathf.Clamp(Look("voicePack",Get("style3")==1?Get("voicePack"):avatar),0,5);
   Silence();
   StartCoroutine(PlayLine(who,cue,serial));
  }
  IEnumerator PlayLine(int who,string cue,int ticket){
   string file=actorFiles[who]+"/"+cue;
   string folder="Sound/Voice/"+actorFiles[who]+"/";
   AudioClip line=null;
   void Take(AudioClip c){
    if(ticket!=serial){Destroy(c);return;}
    if(!speaker){speaker=gameObject.AddComponent<AudioSource>();speaker.playOnAwake=false;}
    speaker.clip=line=c; // Silence owns it immediately, even while the parent iterator is suspended.
   }
   if(ExternalAudio)yield return ReadTrack("Sound/CustomVoice/"+file,false,30,Take);
   if(ticket!=serial)yield break;
   if(!line)yield return ReadTrack("Sound/Voice/"+file,false,30,Take);
   if(ticket!=serial)yield break;
   if(!line){yield return Say(who,cue,ticket);yield break;}
   speaker.volume=.87f*MixerLevel(0)*MixerLevel(3);
   speaker.Play();
   var caption=files.Json<VoiceLines>(folder+"lines.json")?.Line(cue);
   if(!string.IsNullOrWhiteSpace(caption)&&!InRoom){
    var bar=Tile(fx,800,128,700,46,Footer);
    subtitle=bar.gameObject;
    MediaLabel(bar.transform,names[who]+"    /    "+caption,350,23,670,42,who==avatar?Teal:Gold);
   }
   yield return new WaitForSecondsRealtime(Mathf.Max(1.4f,line.length));
   if(ticket==serial)Silence();
  }
  float duckMix,fadePosition=1,bedGain;
  int ScoreForPage(){
   if(InRoom)return selection;
   if(page=="Shop")return 7;
   if(page=="Battle"&&duel!=null)return duel.me.life<=2||duel.bot.life<=2?2:league&&enemy==5?5:1;
   if(page=="Result")return won?3:6;
   if(page=="Story")return 4;
   return page=="Ranked"?5:0;
  }
  void Crossfade(int id,float dt){
   if(!tracks[id])id=defaults[id];
   // Preserve playback position on reversals. On a third request,
   // retire the quieter source first without a discontinuity in gain.
   int other=1-channel;
   float duration=.45f;
   if(id!=current&&tracks[id]){
    var standby=output[other];
    if(standby.isPlaying&&standby.clip==tracks[id]){
     fadePosition=1-fadePosition;
     channel=other;current=id;
    }else if(fadePosition>=1||!standby.isPlaying){
     standby.Stop();standby.volume=0;standby.pitch=1;
     standby.clip=tracks[id];standby.Play();
     fadePosition=0;channel=other;current=id;
    }else{
     if(fadePosition<.5f){
      fadePosition=1-fadePosition;
      channel=other;
      current=System.Array.IndexOf(tracks,standby.clip);
     }
     duration=.155f;
    }
   }
   fadePosition=Mathf.Clamp01(fadePosition+dt/duration);
   float weight=Mathf.SmoothStep(0,1,fadePosition);
   float gain=MusicGain();
   bedGain=gain<=0?0:Mathf.MoveTowards(bedGain,gain,dt*1.8f);
   float level=bedGain*(1-.8f*duckMix);
   var incoming=output[channel];
   var outgoing=output[1-channel];
   float round=Mathf.Clamp(enemy,0,5)/5f;
   float pitch=page=="Battle"&&league?1+.04f*Mathf.SmoothStep(0,1,round):1;
   incoming.pitch=Mathf.MoveTowards(incoming.pitch,pitch,.14f*dt);
   // Equal power across unrelated arrangements, with eased endpoints.
   float angle=weight*(Mathf.PI*.5f);
   incoming.volume=level*Mathf.Sin(angle);
   outgoing.volume=fadePosition>=1?0:level*Mathf.Cos(angle);
   if(fadePosition>=1&&outgoing.clip){outgoing.Stop();outgoing.clip=null;}
  }
  float VoiceGain(int slot)=>audioOut.volume*(slot==2?1:1-.65f*duckMix);
  float duckEnvelope,masterGain=1;
  static readonly string[] mixerKeys={"club1.mix0","club1.mix1","club1.mix2","club1.mix3"};
  float MixerLevel(int bus)=>smoke?(bus==0&&smokeMuted?0:1):Mathf.Clamp01(PlayerPrefs.GetInt(mixerKeys[bus],100)*.01f);
  float MusicGain()=>masterGain*MixerLevel(1)*volume*(busy?.042f:.098f);
  bool MixRecovered(){
   if(duckMix>.001f||Time.unscaledTime<duckUntil)return false;
   float normal=MixerLevel(0)*MixerLevel(2);
   if(Mathf.Abs(audioOut.volume-normal)>.001f)return false;
   foreach(var voice in voices)if(voice&&Mathf.Abs(voice.volume-normal)>.001f)return false;
   if(suspended||output[1-channel].clip||output[1-channel].isPlaying)return false;
   if(current<0)return !tracks[ScoreForPage()]&&!tracks[defaults[ScoreForPage()]];
   return output[channel].clip==tracks[current]&&fadePosition>=1&&Mathf.Abs(output[channel].volume-MusicGain())<.001f;
  }
  void Mix(){
   bool duck=Time.unscaledTime<duckUntil;
   float dt=Mathf.Min(Time.unscaledDeltaTime,.05f);
   duckEnvelope=Mathf.MoveTowards(duckEnvelope,duck?1:0,dt*(duck?22:4));
   duckMix=Mathf.SmoothStep(0,1,duckEnvelope);
   float master=MixerLevel(0);
   masterGain=master<=0?0:Mathf.MoveTowards(masterGain,master,dt*15);
   audioOut.volume=masterGain*MixerLevel(2);
   for(int v=0;v<voices.Length;v++)if(voices[v])
    voices[v].volume=VoiceGain(v);
   if(speaker){speaker.volume=.87f*masterGain*MixerLevel(3);speaker.pitch=!smoke&&PlayerPrefs.GetInt("club1.style3",0)==1?1.08f:1;}

   if(!InRoom&&soundRoomOpen)ExitSoundRoom();
   if(!suspended)Crossfade(ScoreForPage(),dt);
   else if(masterGain<=0){
    bedGain=0;
    foreach(var src in output)if(src)src.volume=0;
   }
  }
  bool soundRoomOpen;
  void ExitSoundRoom(){
   soundRoomOpen=false;soundRoom=null;Silence();
   if(suspended)PauseAlbum(false);
  }
  void PauseAlbum(bool pause){
   suspended=pause;
   foreach(var src in output){
    if(!src)continue;
    if(pause)src.Pause();else src.UnPause();
   }
  }
  void MusicButton(){
   void Change(int d){volume=(volume+4+d)%4;Set("volume",volume);Refresh();}
   KeyButton(root,"<",257,882,40,31,()=>Change(-1));
   KeyButton(root,volume==0?"MUTED":"JUKEBOX",367,882,142,31,SoundTest);
   KeyButton(root,">",473,882,40,31,()=>Change(1));
   Tile(root,320,886,8,6,White);Tile(root,324,881,2,15,White);Tile(root,329,875,10,3,White);
  }
 }
}
