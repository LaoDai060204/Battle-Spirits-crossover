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
   int id=page=="Battle"?(duel.me.life<=2||duel.bot.life<=2?2:1):page=="Result"&&won?3:0;
   if(id!=current&&tracks[id]!=null){
    current=id;channel=1-channel;
    var src=output[channel];src.Stop();src.clip=tracks[id];src.volume=0;src.Play();
   }
   for(int i=0;i<2;i++){
    var src=output[i];float target=i==channel?volume*(busy?.042f:.098f):0;
    src.volume=Mathf.MoveTowards(src.volume,target,Time.unscaledDeltaTime*.47f);
    if(src.volume==0&&i!=channel&&src.isPlaying)src.Stop();
   }
  }
  void MusicButton(){
   Btn("MUSIC   /   "+(volume==0?"OFF":volume+" OF 3"),U("MainMenu/Btn_MUSIC"),()=>{volume=(volume+1)%4;Set("volume",volume);Refresh();});
  }
 }
}
