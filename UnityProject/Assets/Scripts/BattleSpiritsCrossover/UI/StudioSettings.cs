using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
namespace BattleSpiritsCrossover {
 public sealed partial class Arena {
  readonly string[] channels={"Master","Music","SFX","Voice"};
  readonly AudioSource[] poolAudio=new AudioSource[8];
  int poolCursor;
  readonly System.Collections.Generic.Dictionary<string,AudioClip> samples=new System.Collections.Generic.Dictionary<string,AudioClip>();
  float Gain(int i)=>Get("mix"+i,100)*.01f;
  void PlaySample(string name,float pitch,float gain){
   if(!samples.TryGetValue(name,out var clip))samples[name]=clip=Resources.Load<AudioClip>("BSC/Sfx/"+name);
   if(!clip)return;
   int n=poolCursor++%poolAudio.Length;
   var src=poolAudio[n];
   if(!src)src=poolAudio[n]=gameObject.AddComponent<AudioSource>();
   src.Stop();src.pitch=pitch;src.volume=Gain(2)*Gain(0);src.PlayOneShot(clip,gain);
  }
  void Fader(Transform p,int i,int y){
   var title=MediaLabel(p,channels[i],940,y,200,46,Teal);
   var track=Tile(p,1280,y,440,32,new Color(.11f,.16f,.25f));track.raycastTarget=true;
   var bar=Tile(p,1280,y,440,14,Gold).rectTransform;
   void PaintBar(){
    float f=Gain(i);
    bar.sizeDelta=new Vector2(440*f,14);bar.anchoredPosition=new Vector2(1060+220*f,-y);
    title.text=channels[i]+"    "+Mathf.RoundToInt(f*100);
   }
   PaintBar();
   var events=track.gameObject.AddComponent<EventTrigger>();
   foreach(var kind in new[]{EventTriggerType.PointerDown,EventTriggerType.Drag}){
    var entry=new EventTrigger.Entry{eventID=kind};
    entry.callback.AddListener(data=>{
     var e=(PointerEventData)data;
     if(e.button!=PointerEventData.InputButton.Left)return;
     if(RectTransformUtility.ScreenPointToLocalPointInRectangle(track.rectTransform,e.position,e.pressEventCamera,out var local)){
      Set("mix"+i,Mathf.RoundToInt(Mathf.Clamp01(local.x/440+.5f)*100));PaintBar();
     }
    });
    events.triggers.Add(entry);
   }
  }
  string DeckKey(string key)=>"look."+side+"."+key;
  int Look(string key,int def=0)=>Get(DeckKey(key),Get(key,def));
  int trialMat,trialSkin,trialAvatar;
  void StylePanel(bool fromDeck=false,bool reset=true){
   if(reset){trialMat=Look("mat");trialSkin=Look("skin");trialAvatar=Look("avatar",4);}
   if(fromDeck)Close();
   var p=fromDeck?Panel():root;
   void Again(){if(fromDeck)StylePanel(true,false);else Refresh();}
   SetPlaymat(trialMat,true);
   Tile(p,1168,338,748,428,Teal);
   Tile(p,1168,338,742,422,backgroundFrame?White:Mat(trialMat),backgroundFrame);
   var back=Tile(p,1320,343,160,230,White,skins);
   back.uvRect=trialSkin==0?UV(skins,423,286,326,469):UV(skins,873+189*(trialSkin%4),266+187*(trialSkin/4),147,162);
   Tile(p,970,340,176,356,White,actors[trialAvatar]);
   MediaLabel(p,ThemeNames[trialMat]+"   /   "+names[trialAvatar],1168,514,691,47,White);
   for(int i=0;i<3;i++){
    int k=i;ActionKey(p,new[]{"SLEEVES","PLAYMATS","AVATARS"}[i],159+241*i,166,231,()=>{tab=k;Again();},tab==i);
   }
   for(int i=0;i<(tab==2?6:12);i++){
    int k=i,x=128+176*(i%4),y=284+i/4*152;
    bool active=i==(tab==0?trialSkin:tab==1?trialMat:trialAvatar);
    Tile(p,x,y,161,144,active?Gold:Ink);
    if(tab==0){
     var a=Tile(p,x,y-18,69,99,White,skins);
     a.uvRect=i==0?UV(skins,423,286,326,469):UV(skins,873+189*(i%4),266+187*(i/4),147,162);
    }else if(tab==1)Tile(p,x,y-19,147,92,ThemeColor(i),glow);
    else Tile(p,x,y-18,92,98,White,actors[i]).uvRect=new Rect(.15f,.53f,.7f,.47f);
    string label=tab==1?ThemeNames[i]:tab==2?names[i]:"NO. "+(i+1);
    var option=PlaceUI(Btn(label,U("MainMenu/Btn_HOW_TO_PLAY"),()=>{
     if(tab==0)trialSkin=k;else if(tab==1)trialMat=k;else trialAvatar=k;Again();
    },active,p),x,y+48,159,42);
    var title=option.GetComponentInChildren<Text>();title.resizeTextForBestFit=true;title.resizeTextMinSize=10;
    var touch=Tile(p,x,y-20,159,92,Color.clear);touch.raycastTarget=true;
    touch.gameObject.AddComponent<Button>().onClick.AddListener(()=>option.GetComponent<Button>().onClick.Invoke());
   }
   for(int i=0;i<4;i++)Fader(p,i,598+i*54);
   ActionKey(p,"SUMMON   /   "+new[]{"FULL","SMART","FAST"}[Get("pace",1)],219,710,350,()=>{Set("pace",(Get("pace",1)+1)%3);Again();});
   ActionKey(p,"AI   /   "+(Get("fast")==1?"FAST":"NORMAL"),560,710,300,()=>{Set("fast",1-Get("fast"));Again();});
   ActionKey(p,new[]{"STATIC","LITE","FULL"}[detail]+" BACKGROUND",219,779,350,()=>{Set("backgroundQuality",(detail+1)%3);Again();});
   ActionKey(p,PresentationLabel,560,779,300,()=>{CyclePresentation();Again();});
   void Save(bool global){
    void Assign(string key,int value){
     if(global){Set(key,value);if(!smoke)PlayerPrefs.DeleteKey("club1."+DeckKey(key));}
     else Set(DeckKey(key),value);
    }
    Assign("skin",trialSkin);Assign("mat",trialMat);Assign("avatar",trialAvatar);
    if(!smoke)PlayerPrefs.Save();Close();Refresh();
   }
   ActionKey(p,"APPLY GLOBAL",818,846,291,()=>Save(true));
   ActionKey(p,"SAVE TO DECK",1130,846,300,()=>Save(false),true);
  }
 }
}
