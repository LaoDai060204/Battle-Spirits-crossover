using UnityEngine;

namespace BattleSpiritsCrossover {
 public sealed partial class Arena {
  readonly AudioClip[] cinemaClips=new AudioClip[4];
  readonly float[] cinemaNext=new float[4];
  // Short, deterministic layers underneath the existing Foley and card motif.
  void Accent(ClashLayer.Mode mode,float gain){
   int slot=(int)mode;
   if(Time.unscaledTime<cinemaNext[slot])return;
   cinemaNext[slot]=Time.unscaledTime+.125f;
   if(!cinemaClips[slot]){
    const int rate=24000;
    var noise=new System.Random(945+slot);
    float[] wave=new float[rate*3/4];
    float low=0,slow=0;
    for(int i=0;i<wave.Length;i++){
     float t=i/(float)rate;
     float n=(float)noise.NextDouble()*2-1;
     low+=.22f*(n-low);slow+=.04f*(low-slow);
     float sweep=Mathf.Sin(6.283185f*t*(64+250*t));
     float hit=Mathf.Sin(6.283185f*(47*t+2.2f*(1-Mathf.Exp(-39*t))));
     float value;
     switch(mode){
      case ClashLayer.Mode.Gate:
       value=(sweep*.36f+slow+.37f*Mathf.Sin(6.283185f*t*(128+500*t)))*Mathf.Sin(4.18879f*t);break;
      case ClashLayer.Mode.Rush:
       value=(low-slow)*2.4f*Mathf.Exp(-100*(t-.135f)*(t-.135f));break;
      case ClashLayer.Mode.Barrier:
       value=hit*.65f*Mathf.Exp(-10*t)+(.22f*Mathf.Sin(3911*t)+.18f*Mathf.Sin(6146*t))*Mathf.Exp(-5*t);break;
      default:
       value=hit*.82f*Mathf.Exp(-9*t)+n*Mathf.Exp(-15*t)*.41f;
       for(int j=0;j<7;j++){
        float dt=t-.047f*j;
        if(dt>0)value+=Mathf.Sin((6100+2377*j)*dt)*Mathf.Exp(-45*dt)*.24f;
       }
       break;
     }
     wave[i]=Mathf.Clamp(value,-1,1)*Mathf.Clamp01(Mathf.Min(i/80f,(wave.Length-i)/600f));
    }
    var clip=AudioClip.Create("Clash "+mode,wave.Length,1,rate,false);
    clip.SetData(wave,0);cinemaClips[slot]=clip;
   }
   audioOut.PlayOneShot(cinemaClips[slot],gain);
  }
 }
}
