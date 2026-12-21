using System.Collections;
using System.Threading.Tasks;
using UnityEngine;
namespace BattleSpiritsCrossover {
 public sealed partial class Arena {
  readonly AudioClip[] tracks=new AudioClip[4];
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
   for(int i=0;i<4;i++){
    int cue=i;
    var work=Task.Run(()=>ClubScore.Render(cue));
    while(!work.IsCompleted)yield return null;
    if(work.IsFaulted){Debug.LogException(work.Exception);yield break;}
    var data=work.Result;
    tracks[i]=AudioClip.Create(new[]{"First Light","Convergence","Last Core","Podium"}[i],data.Length/2,2,ClubScore.Rate,false);
    tracks[i].SetData(data,0);
   }
  }
  float duckMix;
  float VoiceGain(int slot)=>audioOut.volume*(slot==2?1:1-.65f*duckMix);
  void Mix(){
   bool duck=Time.unscaledTime<duckUntil;
   duckMix=Mathf.MoveTowards(duckMix,duck?1:0,Time.unscaledDeltaTime*(duck?24:4));
   audioOut.volume=Gain(0)*Gain(2);
   for(int v=0;v<voices.Length;v++)if(voices[v])
    voices[v].volume=VoiceGain(v);
   if(speaker){speaker.volume=.87f*Gain(0)*Gain(3);speaker.pitch=Get("style3")==1?1.08f:1;}

   int id=page=="Battle"?(duel.me.life<=2||duel.bot.life<=2?2:1):page=="Result"&&won?3:0;
   if(id!=current&&tracks[id]!=null){
    current=id;channel=1-channel;
    var src=output[channel];src.Stop();src.pitch=1;src.clip=tracks[id];src.volume=0;src.Play();
   }
   for(int i=0;i<2;i++){
    var src=output[i];float target=i==channel?Gain(0)*Gain(1)*volume*(busy?.042f:.098f):0;
    if(i==channel){
     float pitch=page=="Battle"&&league?1+.007f*Mathf.Clamp(enemy,0,5):1;
     src.pitch=Mathf.MoveTowards(src.pitch,pitch,.14f*Time.unscaledDeltaTime);
    }
    target*=1-.8f*duckMix;
    src.volume=Mathf.MoveTowards(src.volume,target,Time.unscaledDeltaTime*(duck?3.2f:duckMix>0?1:.47f));
    if(src.volume==0&&i!=channel&&src.isPlaying)src.Stop();
   }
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
