using UnityEngine;
using UnityEngine.UI;

namespace BattleSpiritsCrossover {
 public enum ClubCue { Hover, Click, Draw, Place, Core, Flash, Clash, SpiritBreak, LifeBreak }

 public sealed partial class Arena {
  readonly AudioSource[] voices=new AudioSource[8];
  readonly AudioClip[] bank=new AudioClip[System.Enum.GetValues(typeof(ClubCue)).Length];
  readonly float[] readyAt=new float[System.Enum.GetValues(typeof(ClubCue)).Length];
  int nextVoice=3;

  void LoadBank(){
   for(int i=0;i<bank.Length;i++)
    bank[i]=Resources.Load<AudioClip>("BSC/Sfx/Club/"+(ClubCue)i);
  }

  // Hover, confirmation and life loss have dedicated voices. Other cues share five.
  void PlayCue(ClubCue cue,float gain,float pitch=1,bool preview=false){
   int id=(int)cue;
   float now=Time.unscaledTime;
   if(!preview&&now<readyAt[id])return;
   bool repeating=readyAt[id]>0&&now<readyAt[id]+.12f;
   readyAt[id]=now+(cue==ClubCue.Hover?.05f:cue==ClubCue.Core?.06f:.035f);
   // The two shortest recurring cues measure ~2 dB hotter than Draw/Clash.
   if(cue==ClubCue.Hover||cue==ClubCue.Core)gain*=repeating&&!preview?.56f:.8f;
   var clip=bank[id];
   if(!clip){
    switch(cue){
     case ClubCue.Hover:case ClubCue.Click:clip=clickSample;break;
     case ClubCue.Draw:clip=drawSample;break;
     case ClubCue.Place:clip=placement;break;
     case ClubCue.Core:case ClubCue.LifeBreak:clip=lifeSample;break;
     case ClubCue.Flash:clip=summonSample;break;
     default:clip=impactSample;break;
    }
    if(!clip)clip=tick;
   }
   int slot=cue==ClubCue.Hover?0:cue==ClubCue.Click?1:cue==ClubCue.LifeBreak?2:nextVoice;
   if(slot>=3)nextVoice=slot==voices.Length-1?3:slot+1;
   var source=voices[slot];
   if(!source){
    source=voices[slot]=gameObject.AddComponent<AudioSource>();
    source.playOnAwake=false;
   }
   source.Stop();
   source.pitch=Mathf.Clamp(pitch,.65f,1.8f);
   source.volume=VoiceGain(slot);
   source.PlayOneShot(clip,Mathf.Clamp01(gain));
  }

  void SoundTest(){
   var p=Panel();
   MediaLabel(p,"SOUND TEST    /    MASTER "+Mathf.RoundToInt(Gain(0)*100)+"    SFX "+Mathf.RoundToInt(Gain(2)*100),800,159,1100,70,Teal);
   string[] labels={"HOVER","CLICK","DRAW","PLACE","CORE","FLASH","BP CLASH","SPIRIT BREAK","LIFE BREAK"};
   int step=0;
   for(int i=0;i<bank.Length;i++){
    var cue=(ClubCue)i;
    var button=PlaceUI(Btn(labels[i],U("MainMenu/Btn_HOW_TO_PLAY"),()=>{},false,p),
                        410+i%3*390,315+i/3*125,355,80);
    button.GetComponent<Pulse>().onHover=null;
    var events=button.GetComponent<Button>().onClick;
    events.RemoveAllListeners();
    events.AddListener(()=>{
     if(!busy&&!transitioning)PlayCue(cue,.54f,cue==ClubCue.Core?1+.12f*(step++%5):1,true);
    });
   }
   Label(p,"Click CORE repeatedly to hear the rising pitch.",800,700,1050,58,White);
  }
 }
}
