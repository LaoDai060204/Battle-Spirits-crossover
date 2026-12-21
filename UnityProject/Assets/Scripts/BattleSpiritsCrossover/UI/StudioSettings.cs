using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
namespace BattleSpiritsCrossover {
 public sealed partial class Arena {
  readonly string[] channels={"Master","Music","SFX","Voice"};
  float Gain(int i)=>Get("mix"+i,100)*.01f;
  void Fader(Transform p,int i,int y){
   var title=Label(p,channels[i],940,y,200,42,White,17,true);
   var track=Tile(p,1280,y,440,32,Ink);track.raycastTarget=true;
   var bar=Tile(p,1280,y,440,10,Teal).rectTransform;
   void PaintBar(){
    float f=Gain(i);
    bar.sizeDelta=new Vector2(440*f,10);bar.anchoredPosition=new Vector2(1060+220*f,-y);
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
  int trialMat,trialSkin,trialAvatar,trialVoice,trialBanner;
  System.Collections.IEnumerator StyleReceipt(bool global){
   bool editing=page=="Edit";
   var toast=Tile(root,800,editing?829:96,490,36,Footer).rectTransform;
   toast.name="Style receipt";
   var group=toast.gameObject.AddComponent<CanvasGroup>();group.blocksRaycasts=false;
   Tile(toast,2,18,3,36,Teal);
   Label(toast,global?"Style Saved":"Saved to "+Title(side),245,18,460,32,White,17,true);
   for(float t=0;toast&&t<1.4f;t+=Time.unscaledDeltaTime){
    group.alpha=Mathf.Clamp01((1.4f-t)*4);
    yield return null;
   }
   if(toast)Destroy(toast.gameObject);
  }
  void StylePanel(bool fromDeck=false,bool reset=true){
   if(reset){
    trialMat=Mathf.Clamp(Look("mat"),0,ThemeNames.Length-1);
    trialSkin=Mathf.Clamp(Look("skin"),0,11);
    trialAvatar=Mathf.Clamp(Look("avatar",4),0,actors.Length-1);
    trialVoice=Mathf.Clamp(Look("voicePack",trialAvatar),0,5);
    trialBanner=Mathf.Clamp(Look("banner"),0,11);
   }
   if(fromDeck)Close();
   var p=fromDeck?Panel():root;
   void Again(){if(fromDeck)StylePanel(true,false);else Refresh();}
   SetPlaymat(trialMat,true);
   Tile(p,1168,338,744,424,Border);
   Tile(p,1168,121,744,4,ThemeColor(trialBanner));
   Tile(p,1168,338,742,422,backgroundFrame?White:Mat(trialMat),backgroundFrame);
   var back=Tile(p,1320,343,160,230,Get("style1")==1?Gold:White,skins);
   back.uvRect=trialSkin==0?UV(skins,423,286,326,469):UV(skins,873+189*(trialSkin%4),266+187*(trialSkin/4),147,162);
   Tile(p,970,340,176,356,Get("style2")==1?new Color(.86f,1,.98f):White,actors[trialAvatar]);
   Tile(p,1168,519,742,48,Ink);
   Label(p,ThemeNames[trialMat]+"   /   "+names[trialAvatar]+"   /   SLEEVE "+(trialSkin+1)+"   /   VOICE "+names[trialVoice],1168,519,691,42,White,18,true);
   for(int i=0;i<3;i++){
    int k=i;ActionKey(p,new[]{"SLEEVES","PLAYMATS","AVATARS"}[i],156+235*i,166,211,()=>{tab=k;Again();},tab==i);
   }
   for(int i=0;i<(tab==2?6:12);i++){
    int k=i,x=156+235*(i%3),y=263+i/3*109;
    bool active=i==(tab==0?trialSkin:tab==1?trialMat:trialAvatar);
    Tile(p,x,y,212,102,active?Gold:Border,plate);
    Tile(p,x,y,active?208:210,active?98:100,Ink,plate);
    if(tab==0){
     var a=Tile(p,x,y-17,41,60,White,skins);
     a.uvRect=i==0?UV(skins,423,286,326,469):UV(skins,873+189*(i%4),266+187*(i/4),147,162);
    }else if(tab==1)Tile(p,x,y-17,154,60,ThemeColor(i),glow);
    else Tile(p,x,y-17,65,61,White,actors[i]).uvRect=new Rect(.15f,.53f,.7f,.47f);
    string label=tab==1?ThemeNames[i]:tab==2?names[i]:"NO. "+(i+1);
    var option=PlaceUI(Btn(label,U("MainMenu/Btn_HOW_TO_PLAY"),()=>{
     if(tab==0)trialSkin=k;else if(tab==1)trialMat=k;else trialAvatar=k;Again();
    },active,p),x,y+32,209,34);
    var title=option.GetComponentInChildren<Text>();title.resizeTextForBestFit=true;title.resizeTextMinSize=10;
    var touch=Tile(p,x,y-17,209,65,Color.clear);touch.raycastTarget=true;
    touch.gameObject.AddComponent<Button>().onClick.AddListener(()=>option.GetComponent<Button>().onClick.Invoke());
   }
   if(tab==2)ActionKey(p,"VOICE   /   "+names[trialVoice],213,585,340,()=>{trialVoice=(trialVoice+1)%6;Again();Speak(trialVoice,"start",false);});
   if(tab==2)ActionKey(p,"BANNER   /   "+ThemeNames[trialBanner],563,585,345,()=>{trialBanner=(trialBanner+1)%12;Again();});
   for(int i=0;i<4;i++)Fader(p,i,598+i*54);
   ActionKey(p,"SUMMON   /   "+new[]{"FULL","SMART","FAST"}[Mathf.Clamp(Get("pace",1),0,2)],219,710,350,()=>{Set("pace",(Get("pace",1)+1)%3);Again();});
   ActionKey(p,"AI   /   "+(Get("fast")==1?"FAST":"NORMAL"),560,710,300,()=>{Set("fast",1-Get("fast"));Again();});
   ActionKey(p,new[]{"STATIC","LITE","FULL"}[detail]+" BACKGROUND",219,779,350,()=>{Set("backgroundQuality",(detail+1)%3);Again();});
   ActionKey(p,PresentationLabel,560,779,300,()=>{CyclePresentation();Again();});
   void Save(bool global){
    void Assign(string key,int value){
     if(global){Set(key,value);if(!smoke)PlayerPrefs.DeleteKey("club1."+DeckKey(key));}
     else Set(DeckKey(key),value);
    }
    Assign("skin",trialSkin);Assign("mat",trialMat);Assign("avatar",trialAvatar);Assign("voicePack",trialVoice);Assign("banner",trialBanner);
    if(!smoke)PlayerPrefs.Save();Close();Refresh();
    StartCoroutine(StyleReceipt(global));
   }
   if(!fromDeck)ActionKey(p,"SOUND TEST",335,846,445,SoundTest);
   ActionKey(p,"APPLY GLOBAL",818,846,291,()=>Save(true));
   ActionKey(p,"SAVE TO DECK",1130,846,300,()=>Save(false),true);
  }
 }
}
