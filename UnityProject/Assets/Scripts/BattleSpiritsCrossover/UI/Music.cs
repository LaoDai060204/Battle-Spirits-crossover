using System.Collections;
using System.Threading.Tasks;
using UnityEngine;
namespace BattleSpiritsCrossover {
 public sealed partial class Arena {
  readonly AudioClip[] tracks=new AudioClip[4];
  readonly AudioSource[] output=new AudioSource[2];
  int current=-1,channel,volume;
  void MusicInit(){
   volume=Get("volume",2);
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
  void Mix(){
   audioOut.volume=Gain(0)*Gain(2);
   for(int v=0;v<voices.Length;v++)if(voices[v])
    voices[v].volume=audioOut.volume*(v!=2&&Time.unscaledTime<duckUntil?.35f:1);
   if(speaker){speaker.volume=.87f*Gain(0)*Gain(3);speaker.pitch=Get("style3")==1?1.08f:1;}

   int id=page=="Battle"?(duel.me.life<=2||duel.bot.life<=2?2:1):page=="Result"&&won?3:0;
   if(id!=current&&tracks[id]!=null){
    current=id;channel=1-channel;
    var src=output[channel];src.Stop();src.pitch=page=="Battle"&&league?1+.012f*enemy:1;src.clip=tracks[id];src.volume=0;src.Play();
   }
   for(int i=0;i<2;i++){
    var src=output[i];float target=i==channel?Gain(0)*Gain(1)*volume*(busy?.042f:.098f):0;
    if(Time.unscaledTime<duckUntil)target*=.2f;
    src.volume=Mathf.MoveTowards(src.volume,target,Time.unscaledDeltaTime*(Time.unscaledTime<duckUntil?2.6f:.47f));
    if(src.volume==0&&i!=channel&&src.isPlaying)src.Stop();
   }
  }
  void MusicButton(){
   void Change(int d){volume=(volume+4+d)%4;Set("volume",volume);Refresh();}
   ActionKey(root,"<",409,860,65,()=>Change(-1));
   ActionKey(root,volume==0?"MUTE":volume+" / 3",535,860,137,()=>Change(1));
   ActionKey(root,">",652,860,65,()=>Change(1));
   Tile(root,460,866,13,10,Teal);Tile(root,465,855,3,22,Teal);Tile(root,471,845,15,4,Teal);
  }
 }
}
