using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
namespace BattleSpiritsCrossover {
 public sealed partial class Arena {
  Vector2 Pointer(){
#if ENABLE_INPUT_SYSTEM
   var mouse=UnityEngine.InputSystem.Mouse.current;
   return mouse==null?new Vector2(Screen.width*.5f,Screen.height*.5f):mouse.position.ReadValue();
#else
   return Input.mousePosition;
#endif
  }
  bool LeftPressed(){
#if ENABLE_INPUT_SYSTEM
   return UnityEngine.InputSystem.Mouse.current?.leftButton.wasPressedThisFrame==true;
#else
   return Input.GetMouseButtonDown(0);
#endif
  }
  bool skipScene;
  Vector2 StagePointer(){
   RectTransformUtility.ScreenPointToLocalPointInRectangle(stage,Pointer(),null,out var at);
   return new Vector2(800+at.x,450-at.y);
  }
  void FitScreen(){
   var size=((RectTransform)stage.parent).rect.size;
   if(size.x<=0||size.y<=0)return;
   float scale=Mathf.Min(size.x/1600,size.y/900);
   if(!Mathf.Approximately(stage.localScale.x,scale))stage.localScale=Vector3.one*scale;
   var fit=new Vector2(size.x/scale+4,size.y/scale+4);
   if(surface&&surface.rectTransform.sizeDelta!=fit)surface.rectTransform.sizeDelta=fit;
   if(fallback&&fallback.rectTransform.sizeDelta!=fit)fallback.rectTransform.sizeDelta=fit;
   if(busy&&LeftPressed())SkipAt(StagePointer());
  }
  void SkipAt(Vector2 pt){
   if(busy&&page=="Battle"&&pt.x>240&&pt.x<1360&&pt.y>112&&pt.y<748)skipScene=true;
  }
  void Emblem(int x,int y,string glyph,string info,Color tint){
   var ring=Tile(root,x,y,30,30,tint,Gate());
   Label(root,glyph,x,y,25,25,tint,15,true);
   var tip=Tile(root,Mathf.Min(x,1494),y+55,198,37,Footer).rectTransform;
   Label(tip,info,99,18,190,34,White,16);
   tip.gameObject.SetActive(false);
   ring.raycastTarget=true;
   var events=ring.gameObject.AddComponent<EventTrigger>();
   foreach(var type in new[]{EventTriggerType.PointerEnter,EventTriggerType.PointerExit}){
    var ev=new EventTrigger.Entry{eventID=type};
    ev.callback.AddListener(e=>{tip.transform.SetAsLastSibling();tip.gameObject.SetActive(type==EventTriggerType.PointerEnter);});
    events.triggers.Add(ev);
   }
  }
  void MouseLegend(int x,bool left){
   Tile(root,x,862,18,24,White);Tile(root,x,862,16,22,Footer);
   Tile(root,x,861,16,1,Border);Tile(root,x,856,1,11,Border);
   Tile(root,x+(left?-4:4),856,7,10,Teal);
   Label(root,left?"Left Click   Select":"Right Click   Back",x+93,862,155,38,White,17,true);
  }
 }
}

namespace BattleSpiritsCrossover {
 public sealed partial class Arena {
  // Display changes are tentative until confirmed. The saved profile is never
  // overwritten during the countdown, even on an unexpected shutdown.
  static readonly int[] widths={1280,1600,1920,2560,3840},caps={30,60,120,-1};
  static readonly string[] modes={"WINDOWED","BORDERLESS","EXCLUSIVE"},tiers={"LITE","BALANCED","FULL"};
  struct DisplayProfile {
   public int width,height,sync,cap,quality;
   public FullScreenMode mode;
  }
  static FullScreenMode DisplayMode(int index)=>index==2?FullScreenMode.ExclusiveFullScreen:
   index==1?FullScreenMode.FullScreenWindow:FullScreenMode.Windowed;
  static int ModeIndex(FullScreenMode mode)=>mode==FullScreenMode.Windowed?0:
   mode==FullScreenMode.ExclusiveFullScreen?2:1;
  static bool Supported(int w,int h,FullScreenMode mode,Resolution[] options){
   foreach(var r in options){
    if(mode==FullScreenMode.ExclusiveFullScreen?(r.width==w&&r.height==h):(r.width>=w&&r.height>=h))return true;
   }
   return options.Length==0&&w<=Screen.currentResolution.width&&h<=Screen.currentResolution.height;
  }
  static void ApplyScreen(DisplayProfile value,bool forceResolution=false){
   QualitySettings.vSyncCount=value.sync;
   Application.targetFrameRate=value.cap;
   if(!Application.isEditor&&(forceResolution||Screen.width!=value.width||Screen.height!=value.height||Screen.fullScreenMode!=value.mode))
    Screen.SetResolution(value.width,value.height,value.mode);
  }
  void RestoreDisplay(){
   if(smoke||Get("display.enabled")!=1)return;
   int w=Get("display.width");
   var mode=DisplayMode(Get("display.mode"));
   if(System.Array.IndexOf(widths,w)<0||!Supported(w,w*9/16,mode,Screen.resolutions))return;
   int cap=Get("display.cap",60);
   ApplyScreen(new DisplayProfile{width=w,height=w*9/16,mode=mode,
    sync=Mathf.Clamp(Get("display.sync"),0,1),cap=System.Array.IndexOf(caps,cap)<0?60:cap});
  }
  DisplayProfile baseline,trialDisplay;
  RectTransform displayPanel,resolutionList;
  bool displayPending;
  float revertAt;
  Text secondsLeft;
  int lastSecond;
  void TickDisplay(){
   if(!displayPending)return;
   int remaining=Mathf.CeilToInt(revertAt-Time.realtimeSinceStartup);
   if(remaining<=0||!displayPanel||displayPanel!=modal||!displayPanel.gameObject.activeInHierarchy){
    RevertDisplay();
    if(displayPanel&&displayPanel==modal)Back();
    return;
   }
   if(remaining!=lastSecond&&secondsLeft)secondsLeft.text="Reverting in "+remaining+" seconds";
   lastSecond=remaining;
  }
  void RevertDisplay(){
   if(!displayPending)return;
   displayPending=false;revertAt=0;
   // Resolution changes are deferred until frame end. Supersede a same-frame preview.
   bool resized=baseline.width!=trialDisplay.width||baseline.height!=trialDisplay.height||baseline.mode!=trialDisplay.mode;
   if(!smoke)ApplyScreen(baseline,resized);
   trialDisplay=baseline;
  }
  bool CloseDisplayLayer(){
   if(!displayPanel||displayPanel!=modal)return false;
   if(resolutionList){ClearUiSelection();resolutionList.gameObject.SetActive(false);Destroy(resolutionList.gameObject);resolutionList=null;return true;}
   if(displayPending)RevertDisplay();
   return false;
  }
  void DisplaySettings(){
   var p=displayPanel=Panel();
   if(page=="Battle")returnToPause=p;
   baseline=new DisplayProfile{width=Screen.width,height=Screen.height,mode=Screen.fullScreenMode,
    sync=QualitySettings.vSyncCount,cap=Application.targetFrameRate,
    quality=effects.light?0:Mathf.Clamp(detail,1,2)};
   trialDisplay=baseline;
   trialDisplay.mode=DisplayMode(ModeIndex(baseline.mode));
   trialDisplay.sync=Mathf.Clamp(baseline.sync,0,1);
   if(System.Array.IndexOf(caps,baseline.cap)<0)trialDisplay.cap=60;
   var resolutions=smoke?new[]{new Resolution{width=1280,height=720}}:Screen.resolutions;
   Heading(p,"DISPLAY   /   GRAPHICS",800,104,596);
   Glass(p,800,425,1064,518);
   var labels=new Text[5];
   var note=Label(p,"",800,633,986,62,Teal,17);
   var apply=KeyButton(p,"APPLY",800,747,375,56,Preview,true);
   void UpdateLabels(){
    int w=trialDisplay.width;
    bool available=System.Array.IndexOf(widths,w)>=0&&Supported(w,w*9/16,trialDisplay.mode,resolutions);
    if(!available){
     int closest=int.MaxValue;
     foreach(int size in widths){
      if(!Supported(size,size*9/16,trialDisplay.mode,resolutions)||Mathf.Abs(size-w)>=closest)continue;
      closest=Mathf.Abs(size-w);trialDisplay.width=size;available=true;
     }
    }
    trialDisplay.height=trialDisplay.width*9/16;
    labels[0].text=available?trialDisplay.width+" x "+trialDisplay.height+"    +":"NO COMPATIBLE MODE";
    labels[1].text=modes[ModeIndex(trialDisplay.mode)];
    labels[2].text=trialDisplay.sync==0?"OFF":"ON";
    labels[3].text=trialDisplay.cap<0?"UNLIMITED":trialDisplay.cap+" FPS";
    labels[4].text=tiers[trialDisplay.quality];
    apply.gameObject.SetActive(available);
    note.text=(Application.isEditor?"Resolution applies to the Windows player. ":"")+
     (trialDisplay.sync==1?"VSync overrides the frame cap.":"Changes revert after 12 seconds unless kept.");
   }
   void Row(int i,string title,System.Action step){
    int y=232+80*i;
    Label(p,title,553,y,430,46,White,22,true);
    var b=KeyButton(p,title,1015,y,506,52,()=>{step();UpdateLabels();});
    b.Find("Caption").TryGetComponent<Text>(out labels[i]);
   }
   void Dropdown(){
    ClearUiSelection();
    var cover=Tile(p,800,450,1600,900,new Color(0,0,0,.4f));cover.raycastTarget=true;
    resolutionList=cover.rectTransform;
    EnsureUI<Button>(cover).onClick.AddListener(()=>CloseDisplayLayer());
    int y=231;
    foreach(int w in widths){
     if(!Supported(w,w*9/16,trialDisplay.mode,resolutions))continue;
     KeyButton(resolutionList,w+" x "+(w*9/16),1015,y,506,55,()=>{
      trialDisplay.width=w;CloseDisplayLayer();UpdateLabels();
     },w==trialDisplay.width);
     y+=59;
    }
    KeyButton(resolutionList,"CANCEL",1015,y,506,55,()=>CloseDisplayLayer());
   }
   Row(0,"RESOLUTION",Dropdown);
   Row(1,"DISPLAY MODE",()=>trialDisplay.mode=DisplayMode((ModeIndex(trialDisplay.mode)+1)%3));
   Row(2,"VSYNC",()=>trialDisplay.sync=1-trialDisplay.sync);
   Row(3,"FRAME CAP",()=>trialDisplay.cap=caps[(System.Array.IndexOf(caps,trialDisplay.cap)+1)%caps.Length]);
   Row(4,"VFX QUALITY",()=>trialDisplay.quality=(trialDisplay.quality+1)%3);
   UpdateLabels();
   void Preview(){
    if(displayPending||!p||modal!=p)return;
    displayPending=true;revertAt=Time.realtimeSinceStartup+12;lastSecond=-1;
    if(!smoke)ApplyScreen(trialDisplay);
    var shade=Tile(p,800,450,1600,900,new Color(.01f,.03f,.06f,.97f));
    shade.raycastTarget=true;
    Heading(p,"KEEP THESE SETTINGS?",800,324,560);
    secondsLeft=Label(p,"",800,415,735,55,White,22);
    KeyButton(p,"REVERT",624,530,310,54,Back);
    KeyButton(p,"KEEP",976,530,310,54,()=>{
     if(!displayPending||!p||modal!=p)return;
     if(Time.realtimeSinceStartup>=revertAt){Back();return;}
     displayPending=false;
     if(!smoke){
      Set("display.width",trialDisplay.width);Set("display.mode",ModeIndex(trialDisplay.mode));
      Set("display.sync",trialDisplay.sync);Set("display.cap",trialDisplay.cap);
      Set("backgroundQuality",trialDisplay.quality);
      effects.light=trialDisplay.quality==0;Set("liteFx",effects.light?1:0);
      Set("display.enabled",1);
     }
     bool pause=page=="Battle";
     Close();Refresh();if(pause)Pause();
    },true);
   }
  }
 }
}
