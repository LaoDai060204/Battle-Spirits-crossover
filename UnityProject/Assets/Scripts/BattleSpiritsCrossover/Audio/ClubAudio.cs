using UnityEngine;
using UnityEngine.UI;

namespace BattleSpiritsCrossover {
 public enum ClubCue { Hover, Click, Draw, Place, Core, Flash, Clash, SpiritBreak, LifeBreak }

 public sealed partial class Arena {
  readonly AudioSource[] voices=new AudioSource[12];
  readonly AudioClip[] bank=new AudioClip[System.Enum.GetValues(typeof(ClubCue)).Length];
  readonly float[] readyAt=new float[System.Enum.GetValues(typeof(ClubCue)).Length];
  int nextVoice=3;
  // Relative to Draw at -19 dB RMS, in ClubCue order. Keep LifeBreak
  // slightly in front while its sidechain reduces the other buses.
  static readonly float[] cueTrim={.74f,.92f,1,.88f,.76f,.85f,.98f,.90f,.86f};
  readonly AudioClip[] overrides=new AudioClip[System.Enum.GetValues(typeof(ClubCue)).Length];
  readonly AudioClip[] bells=new AudioClip[6];
  readonly System.Random inflection=new System.Random(8204);
  static float Stereo(float x)=>Mathf.Clamp((x-800f)*(.35f/800f),-.35f,.35f);
  partial void MatchFanfare(int cardId,float screenX,bool special,bool strike){
   if(!strike&&special)RingSeal(cardId,screenX,.48f);
  }
  void RingSeal(int cardId,float x,float level){
   int slot=Mathf.Clamp(db.cards[cardId].side,0,5);
   if(!bells[slot]){
    const int hz=24000;
    int[] notes={0,3,7,12,9,5};
    float frequency=440*Mathf.Pow(2f,notes[slot]/12f);
    var wave=new float[hz];
    for(int i=0;i<hz;i++){
     float t=i/(float)hz,dt=t-.083f;
     float a=Mathf.Sin(t*6.283185f*frequency)*Mathf.Exp(-6*t);
     if(dt>0)a+=Mathf.Sin(dt*6.283185f*frequency*(slot%2==0?1.5f:1.25f))*Mathf.Exp(-7*dt);
     wave[i]=a*.45f*Mathf.Clamp01(i/60f)*Mathf.Clamp01((hz-i)/600f);
    }
    bells[slot]=AudioClip.Create("Seal "+slot,hz,1,hz,false);
    bells[slot].SetData(wave,0);
    looseSounds.Add(bells[slot]);
   }
   var voice=VoiceSlot(nextVoice);
   if(!voice.isPlaying){voice.panStereo=Stereo(x);voice.pitch=1;}
   voice.PlayOneShot(bells[slot],level);
  }
  AudioSource VoiceSlot(int slot){
   // Never hard-stop a sample at an arbitrary phase. When the pool
   // saturates, layer on the existing voice without retuning its tail.
   if(slot>=3){
    for(int i=3;i<voices.Length;i++){
     slot=nextVoice;
     nextVoice=slot==voices.Length-1?3:slot+1;
     if(!voices[slot].isPlaying)break;
    }
   }
   var source=voices[slot];
   source.volume=VoiceGain(slot);
   return source;
  }

  float nextRibbonSound;
  void RhythmCue(bool chime){
   if(Time.unscaledTime<nextRibbonSound)return;
   nextRibbonSound=Time.unscaledTime+.16f;
   PlayCue(chime?ClubCue.Flash:ClubCue.Click,chime?.20f:.15f,chime?1.12f:.90f);
  }
  // Movement events own their sound, never poll the thinking badge.
  void TableCue(ClubCue cue,float x){
   if(smoke||page!="Battle"||viewing!=null||skipScene)return;
   float gain=cue==ClubCue.Core?.37f:cue==ClubCue.Draw?.43f:
    cue==ClubCue.Place?.46f:cue==ClubCue.Flash?.32f:.51f;
   PlayCue(cue,gain,1,false,x);
  }
  void EnemyCardCue(bool special){
   PlayCue(ClubCue.Place,.42f,1.02f,false,350);
   if(special)RhythmCue(true);
  }
  void LoadBank(){
   for(int i=0;i<voices.Length;i++){
    voices[i]=gameObject.AddComponent<AudioSource>();
    voices[i].playOnAwake=false;
   }
   for(int i=0;i<bank.Length;i++)
    bank[i]=Resources.Load<AudioClip>("BSC/Sfx/Club/"+(ClubCue)i);
  }

  // Hover, confirmation and life loss have dedicated voices. Other cues share five.
  void PlayCue(ClubCue cue,float gain,float pitch=1,bool preview=false,float screenX=800){
   int id=(int)cue;
   float now=Time.unscaledTime;
   if(!preview&&now<readyAt[id])return;
   bool repeating=readyAt[id]>0&&now<readyAt[id]+.12f;
   readyAt[id]=now+(cue==ClubCue.Hover?.05f:cue==ClubCue.Core?.04f:.035f);
   gain*=cueTrim[id];
   if(repeating&&!preview)gain*=cue==ClubCue.Hover||cue==ClubCue.Core?.64f:.86f;
   var clip=overrides[id]?overrides[id]:bank[id];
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
   var source=VoiceSlot(slot);
   if(!preview&&cue!=ClubCue.Hover&&cue!=ClubCue.Click){
    pitch*=cue==ClubCue.Core?.96f+.08f*(float)inflection.NextDouble():.981f+.038f*(float)inflection.NextDouble();
    gain*=.955f+.075f*(float)inflection.NextDouble();
    if(screenX==800&&cue==ClubCue.Core&&focus!=null&&locations.TryGetValue(focus,out var pos))screenX=pos.x;
   }
   if(!source.isPlaying){
    source.panStereo=Stereo(screenX);
    source.pitch=Mathf.Clamp(pitch,.65f,1.8f);
   }
   source.PlayOneShot(clip,Mathf.Clamp01(gain));
  }

  void SoundTest(){
   var p=Panel();
   soundRoom=p;soundRoomOpen=true;
   selection=page=="Main"?0:Mathf.Max(0,current);
   Heading(p,"SOUND ROOM",800,84,550);
   Glass(p,433,428,710,560);
   Glass(p,1174,428,726,560);
   var now=Label(p,"",433,187,650,46,Gold,20,true);
   for(int i=0;i<4;i++)Fader(p,i,195+i*49);
   void Choose(int index){
    selection=(index+album.Length)%album.Length;
    if(suspended)PauseAlbum(false);
    now.color=Gold;now.text=(selection+1)+"   /   "+cueNames[selection]+"     ·     "+album[selection].ToUpperInvariant();
   }
   for(int i=0;i<album.Length;i++){
    int index=i;
    KeyButton(p,(i+1)+"   "+cueNames[i],433,242+i*47,592,40,()=>Choose(index));
   }
   Choose(selection);
   KeyButton(p,"PREV",234,643,166,48,()=>Choose(selection-1));
   KeyButton(p,"PLAY / PAUSE",433,643,209,48,()=>{PauseAlbum(!suspended);now.color=suspended?Silver:Gold;});
   KeyButton(p,"NEXT",632,643,166,48,()=>Choose(selection+1));
   string[] labels={"HOVER","CLICK","DRAW","PLACE","CORE","FLASH","BP CLASH","SPIRIT BREAK","LIFE BREAK"};
   int step=0;
   for(int i=0;i<bank.Length;i++){
    var cue=(ClubCue)i;
    var button=PlaceUI(Btn(labels[i],U("MainMenu/Btn_HOW_TO_PLAY"),()=>{},false,p),
                        954+i%3*220,426+i/3*60,211,50);
    if(button.TryGetComponent<Pulse>(out var pulse))pulse.onHover=null;
    if(!button.TryGetComponent<Button>(out var testButton))continue;
    var events=testButton.onClick;
    events.RemoveAllListeners();
    events.AddListener(()=>{
     if(!busy&&!transitioning)PlayCue(cue,.54f,cue==ClubCue.Core?1+.12f*(step++%5):1,true);
    });
   }
   var actor=Label(p,"",1174,603,308,36,Teal,19,true);
   void Cycle(int stepBy){
    previewActor=(previewActor+stepBy+names.Length)%names.Length;
    actor.text=names[previewActor];
   }
   Cycle(0);
   KeyButton(p,"<",937,603,90,39,()=>Cycle(-1));
   KeyButton(p,">",1411,603,90,39,()=>Cycle(1));
   string[] lines={"start","summon","attack","guard","win","loss"};
   for(int i=0;i<lines.Length;i++){
    string line=lines[i];
    KeyButton(p,line.ToUpperInvariant(),894+i*112,663,108,38,()=>SpeakPack(previewActor,line,false,true));
   }
   Label(p,"Music level   /   "+volume+" of 3    ·    Adjust with the arrows on the main menu",800,755,1100,40,White,16);
  }
 }
}
