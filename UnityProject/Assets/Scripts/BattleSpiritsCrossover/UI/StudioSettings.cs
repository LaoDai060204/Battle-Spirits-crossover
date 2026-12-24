using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
namespace BattleSpiritsCrossover {
 public sealed partial class Arena {
  readonly string[] channels={"Master","Music","SFX","Voice"};
  float Gain(int i)=>MixerLevel(i);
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
   var group=EnsureUI<CanvasGroup>(toast);
   if(!group){Destroy(toast.gameObject);yield break;}
   group.blocksRaycasts=false;
   Tile(toast,2,18,3,36,Teal);
   Label(toast,global?"Style Saved":"Saved to "+Title(side),245,18,460,32,White,17,true);
   for(float t=0;toast&&group&&t<1.4f;t+=Time.unscaledDeltaTime){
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
   Tile(p,800,434,1600,752,new Color(.01f,.14f,.18f,.84f));
   GlassRim(p,800,434,1598,752);
   GlassTab(p,1270,83,506);
   Label(p,"CUSTOMIZATION",1270,83,450,36,White,26,true).fontStyle=FontStyle.BoldAndItalic;
   Tile(p,232,435,615,709,Teal,glow);
   bool hero=trialAvatar==4&&toya;
   var lead=Tile(p,178,410,337,505,Get("style2")==1?new Color(.86f,1,.98f):White,hero?toya:actors[trialAvatar]);
   if(!hero)lead.uvRect=new Rect(.17f,.34f,.66f,.66f);
   Color dye=ThemeColor(trialBanner);
   Color light=MatColor(trialMat);
   Tile(p,557,396,536,609,new Color(light.r,light.g,light.b,.62f),glow);
   Tile(p,557,389,384,389,dye);
   GlassRim(p,557,389,388,393);
   Tile(p,557,389,378,383,Footer);
   bool mat=tab==1;
   Tile(p,557,389,374,mat?210:378,backgroundFrame?White:Mat(trialMat),backgroundFrame);
   // Keep the live 16:9 surface visible on the playmat tab.
   int floor=mat?479:568;
   Tile(p,557,floor,368,68,light,glow);
   Tile(p,557,floor,274,13,White,glow);

   var back=Tile(p,557,389,mat?82:240,mat?119:349,Get("style1")==1?Gold:White,skins);
   back.uvRect=trialSkin==0?UV(skins,423,286,326,469):UV(skins,873+189*(trialSkin%4),266+187*(trialSkin/4),147,162);
   var frame=EnsureUI<Shadow>(back);
   if(frame){frame.effectDistance=new Vector2(2,-3);frame.effectColor=new Color(0,.02f,.04f,.84f);}
   if(!smoke&&detail>0)StartCoroutine(PreviewIn(back.rectTransform));
   GlassPane(p,557,618,390,58);
   Tile(p,557,590,390,3,dye);
   Label(p,ThemeNames[trialMat]+"   /   "+names[trialAvatar]+"   /   SLEEVE "+(trialSkin+1)+"   /   VOICE "+names[trialVoice],557,618,380,54,White,16,true);
   for(int i=0;i<3;i++){
    int k=i;
    var category=Btn(new[]{"SLEEVES","PLAYMATS","AVATARS"}[i],U("Customization/Btn_CARD_SLEEVES",x:i*416),()=>{tab=k;Again();},tab==i,p);
    var underline=category.anchoredPosition;
    Tile(p,Mathf.RoundToInt(underline.x),Mathf.RoundToInt(-underline.y)+24,331,tab==i?3:1,tab==i?Gold:Border);
    var caption=category.Find("Caption");
    if(caption&&caption.TryGetComponent<Text>(out var text))text.fontStyle=FontStyle.BoldAndItalic;
   }
   Glass(p,1167,411,772,457);
   for(int i=0;i<(tab==2?6:12);i++){
    int cols=tab==2?3:4;
    int k=i,x=tab==2?924+242*(i%cols):888+186*(i%cols),y=265+i/cols*146;
    bool active=i==(tab==0?trialSkin:tab==1?trialMat:trialAvatar);
    Tile(p,x,y,162,139,active?Gold:Border);
    Tile(p,x,y,active?154:160,active?131:137,Ink);
    if(active&&tab==0){
     Tile(p,x+63,y-50,24,24,Gold,plate);
     Tile(p,x+59,y-48,9,3,Ink).rectTransform.localRotation=Quaternion.Euler(0,0,-40);
     Tile(p,x+65,y-51,14,3,Ink).rectTransform.localRotation=Quaternion.Euler(0,0,48);
    }
    if(tab==0){
     var a=Tile(p,x,y-17,88,98,White,skins);
     a.uvRect=i==0?UV(skins,423,286,326,469):UV(skins,873+189*(i%4),266+187*(i/4),147,162);
    }else if(tab==1)Tile(p,x,y-17,146,88,MatColor(i),glow);
    else Tile(p,x,y-17,110,94,White,actors[i]).uvRect=new Rect(.15f,.53f,.7f,.47f);
    string label=tab==1?ThemeNames[i]:tab==2?names[i]:"NO. "+(i+1);
    var option=PlaceUI(Btn(label,U("MainMenu/Btn_HOW_TO_PLAY"),()=>{
     if(tab==0)trialSkin=k;else if(tab==1)trialMat=k;else trialAvatar=k;Again();
    },active,p),x,y+50,152,30);
    var caption=option.Find("Caption");
    if(caption&&caption.TryGetComponent<Text>(out var title)){title.resizeTextForBestFit=true;title.resizeTextMinSize=10;}
    var touch=Tile(p,x,y-17,154,100,Color.clear);touch.raycastTarget=true;
    if(option.TryGetComponent<Button>(out var target))
     EnsureUI<Button>(touch).onClick.AddListener(()=>{if(target)target.onClick.Invoke();});
   }
   if(tab==2)ActionKey(p,"VOICE   /   "+names[trialVoice],989,566,320,()=>{trialVoice=(trialVoice+1)%6;Again();Speak(trialVoice,"start",false);});
   if(tab==2)ActionKey(p,"BANNER   /   "+ThemeNames[trialBanner],1340,566,330,()=>{trialBanner=(trialBanner+1)%12;Again();});
   for(int i=0;i<4;i++)Fader(p,i,669+i*41);
   KeyButton(p,EffectPaceCaption,203,678,346,42,()=>{NextEffectPace();Again();});
   KeyButton(p,AiCaption,573,678,346,42,()=>{NextAiSpeed();Again();});
   KeyButton(p,new[]{"STATIC","LITE","FULL"}[detail]+" BACKGROUND",203,726,346,42,()=>{Set("backgroundQuality",(detail+1)%3);Again();});
   KeyButton(p,PresentationLabel,573,726,346,42,()=>{CyclePresentation();Again();});
   int confirm=Get("confirmFlash",1),skip=Get("skipRps");
   KeyButton(p,"CONFIRM PASS FLASH   /   "+(confirm==1?"ON":"OFF"),203,774,346,42,()=>{
    Set("confirmFlash",1-confirm);Again();
   },confirm==1);
   KeyButton(p,"SKIP RPS MINI-GAME   /   "+(skip==1?"ON":"OFF"),573,774,346,42,()=>{
    Set("skipRps",1-skip);Again();
   },skip==1);
   void Save(bool global){
    void Assign(string key,int value){
     if(global){Set(key,value);if(!smoke)PlayerPrefs.DeleteKey("club1."+DeckKey(key));}
     else Set(DeckKey(key),value);
    }
    Assign("skin",trialSkin);Assign("mat",trialMat);Assign("avatar",trialAvatar);Assign("voicePack",trialVoice);Assign("banner",trialBanner);
    if(!smoke)PlayerPrefs.Save();Close();Refresh();
    StartCoroutine(StyleReceipt(global));
   }
   KeyButton(p,"CARD & CORE MOTION   /   "+(ReducedMotion?"REDUCED":"FULL"),205,838,364,52,()=>{
    Set("reducedMotion",ReducedMotion?0:1);Again();
   },!ReducedMotion);
   if(!fromDeck){GlassBack(p,Back);ActionKey(p,"SOUND TEST",528,838,246,SoundTest);}
   ActionKey(p,"APPLY GLOBAL",818,838,291,()=>Save(true));
   ActionKey(p,"SAVE TO DECK",1130,838,300,()=>Save(false),true);
  }
 }
}
