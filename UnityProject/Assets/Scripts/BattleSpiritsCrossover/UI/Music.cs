using System.Collections;
using System.Threading.Tasks;
using UnityEngine;
namespace BattleSpiritsCrossover {
 public sealed partial class Arena {
  static readonly string[] cueNames={"First Light","Convergence","Last Core","Podium","Club Hours","Qualifier"};
  readonly AudioClip[] tracks=new AudioClip[cueNames.Length];
  readonly AudioSource[] output=new AudioSource[2];
  int current=-1,channel,volume;
  void MusicInit(){
   volume=Mathf.Clamp(Get("volume",2),0,3);
   for(int i=0;i<2;i++){
    output[i]=gameObject.AddComponent<AudioSource>();output[i].loop=true;output[i].volume=0;
   }
   StartCoroutine(Compose());
  }
  IEnumerator Compose(){
   for(int i=0;i<tracks.Length;i++){
    int cue=i;
    var work=Task.Run(()=>ClubScore.Render(cue));
    while(!work.IsCompleted)yield return null;
    if(work.IsFaulted){Debug.LogException(work.Exception);yield break;}
    var data=work.Result;
    tracks[i]=AudioClip.Create(cueNames[i],data.Length/2,2,ClubScore.Rate,false);
    tracks[i].SetData(data,0);
   }
  }
  float duckMix,fadePosition=1,bedGain;
  int ScoreForPage(){
   if(page=="Battle"&&duel!=null)return duel.me.life<=2||duel.bot.life<=2?2:1;
   if(page=="Result")return won?3:4;
   if(page=="Story")return 4;
   return page=="Ranked"?5:0;
  }
  void Crossfade(int id,float dt){
   // Reverse an in-flight blend without restarting playback. If a third
   // track is requested, finish the current blend before reusing its source.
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
    }else duration=.085f;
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
   incoming.volume=level*weight;
   outgoing.volume=level*(1-weight);
   if(fadePosition>=1&&outgoing.isPlaying)outgoing.Stop();
  }
  float VoiceGain(int slot)=>audioOut.volume*(slot==2?1:1-.65f*duckMix);
  float MusicGain()=>Gain(0)*Gain(1)*volume*(busy?.042f:.098f);
  bool MixRecovered(){
   if(duckMix>.001f||Time.unscaledTime<duckUntil)return false;
   float normal=Gain(0)*Gain(2);
   if(Mathf.Abs(audioOut.volume-normal)>.001f)return false;
   foreach(var voice in voices)if(voice&&Mathf.Abs(voice.volume-normal)>.001f)return false;
   return current<0||(fadePosition>=1&&!output[1-channel].isPlaying&&Mathf.Abs(output[channel].volume-MusicGain())<.001f);
  }
  void Mix(){
   bool duck=Time.unscaledTime<duckUntil;
   duckMix=Mathf.MoveTowards(duckMix,duck?1:0,Time.unscaledDeltaTime*(duck?24:4));
   audioOut.volume=Gain(0)*Gain(2);
   for(int v=0;v<voices.Length;v++)if(voices[v])
    voices[v].volume=VoiceGain(v);
   if(speaker){speaker.volume=.87f*Gain(0)*Gain(3);speaker.pitch=Get("style3")==1?1.08f:1;}

   Crossfade(ScoreForPage(),Mathf.Min(Time.unscaledDeltaTime,.05f));
  }
  void MusicButton(){
   void Change(int d){volume=(volume+4+d)%4;Set("volume",volume);Refresh();}
   KeyButton(root,"<",257,882,40,31,()=>Change(-1));
   KeyButton(root,volume==0?"MUTE":volume+" / 3",367,882,142,31,()=>Change(1));
   KeyButton(root,">",473,882,40,31,()=>Change(1));
   Tile(root,320,886,8,6,White);Tile(root,324,881,2,15,White);Tile(root,329,875,10,3,White);
  }
 }
}
