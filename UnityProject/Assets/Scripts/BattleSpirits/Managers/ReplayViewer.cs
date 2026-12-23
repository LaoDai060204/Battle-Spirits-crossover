using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
namespace BattleSpiritsCrossover {
 public sealed partial class Arena {
  MatchLog viewing;
  int frameIndex,replaySpeed=1,lastEnemy;
  float advanceAt;
  bool playing;
  string lastFrame;
  void RecordBoard(){
   if(viewing!=null||matchLog==null||smoke||!files.Enabled("recordMatches"))return;
   var snap=duel.Snapshot();
   var json=JsonUtility.ToJson(snap);
   if(lastFrame==json)return;
   matchLog.frames.Add(snap);lastFrame=json;
  }
  RectTransform PlaceUI(RectTransform box,int x,int y,int w,int h){
   box.anchorMin=box.anchorMax=new Vector2(0,1);
   box.pivot=new Vector2(.5f,.5f);box.anchoredPosition=new Vector2(x,-y);box.sizeDelta=new Vector2(w,h);
   return box;
  }
  void ActionKey(Transform parent,string label,int x,int y,int width,Action action,bool accent=false){
   var box=PlaceUI(Btn(label,U("MainMenu/Btn_HOW_TO_PLAY"),action,accent,parent),x,y,width,52);
   var text=box.GetComponentInChildren<Text>();
   text.resizeTextForBestFit=true;text.resizeTextMinSize=12;text.resizeTextMaxSize=23;
  }
  Text MediaLabel(Transform parent,string label,int x,int y,int width,int height,Color color){
   var t=Txt(parent,label,U("Pause/Txt_MATCH_LOG"),color);
   // Only the actual Pause title uses the heading style.
   t.fontStyle=FontStyle.Normal;
   PlaceUI(t.rectTransform,x,y,width,height);t.fontSize=25;
   t.resizeTextForBestFit=true;t.resizeTextMinSize=14;t.resizeTextMaxSize=25;
   t.supportRichText=false;t.raycastTarget=false;
   return t;
  }
  void ReplayLibrary(int start=0){
   Close();var p=Panel();
   MediaLabel(p,"REPLAYS    /    LOCAL ARCHIVE",800,90,1000,60,Gold);
   var status=MediaLabel(p,"",800,714,1320,54,Teal);
   string[] paths;
   try{
    string dir=files.PathOf("replay");
    paths=Directory.Exists(dir)?Directory.GetFiles(dir,"*.json").OrderByDescending(x=>x).ToArray():Array.Empty<string>();
   }catch(Exception e){status.text=e.Message;return;}
   if(paths.Length==0)status.text="Finish a duel to record your first replay.";
   for(int i=start;i<Math.Min(start+7,paths.Length);i++){
    string path=paths[i],stamp=Path.GetFileNameWithoutExtension(path);
    if(stamp.Length>19)stamp=stamp.Substring(0,19);
    ActionKey(p,"MATCH   "+(paths.Length-i)+"     /     "+stamp+"     /     WATCH",800,180+73*(i-start),955,()=>{
     try{
      if(new FileInfo(path).Length>32*1024*1024)throw new InvalidDataException("Replay too large");
      var log=JsonUtility.FromJson<MatchLog>(File.ReadAllText(path));
      if(log==null)throw new InvalidDataException();
      if(log.version!=2||log.frames==null||log.frames.Count==0){
       status.text="Legacy log only   /   "+log.result+"   /   "+log.turn+" turns   /   "+log.events?.LastOrDefault();return;
      }
      if(log.frames.Count>10000||log.hero<0||log.hero>=6||log.rival<0||log.rival>=6)throw new InvalidDataException();
      foreach(var f in log.frames)Duel.View(db,f);
      lastEnemy=enemy;enemy=log.rival;
      Close();ClearEffects();viewing=log;frameIndex=0;playing=true;replaySpeed=1;
      page="Battle";born=Time.unscaledTime-1;offset=0;Jump(0);
     }catch(Exception e){
      if(viewing!=null){ExitReplay();return;}
      status.text="Cannot read this recording. Check the card set.";Debug.LogWarning(e.Message);
     }
    });
   }
   if(start>0)ActionKey(p,"NEWER",440,785,250,()=>ReplayLibrary(start-7));
   if(start+7<paths.Length)ActionKey(p,"OLDER",1160,785,250,()=>ReplayLibrary(start+7));
  }
  void Jump(int index){
   StopCinema();
   bool forward=index==frameIndex+1&&index<viewing.frames.Count;
   var previous=viewing.frames[frameIndex];
   frameIndex=Mathf.Clamp(index,0,viewing.frames.Count-1);
   if(frameIndex==viewing.frames.Count-1)playing=false;
   arrivals.Clear();focus=null;duel=Duel.View(db,viewing.frames[frameIndex]);
   advanceAt=Time.unscaledTime+1.55f/replaySpeed;Refresh();
   if(!forward)return;
   if(duel.pending!=null&&duel.window==4&&locations.TryGetValue(duel.pending,out var origin)){
    var target=TargetPoint(duel.blocker,duel.active==duel.me);
    StartCoroutine(Charge(duel.pending.id,origin,target,.58f/replaySpeed,duel.blocker!=null));
   }
   if(duel.blocker!=null&&previous.guard==-1&&locations.TryGetValue(duel.blocker,out var block))
    StartCoroutine(Deflect(duel.blocker.id,block,.8f/replaySpeed));
   ReplayArrival(duel.me,previous.mine);
   ReplayArrival(duel.bot,previous.rival);
  }
  void ReplayArrival(Player side,ReplaySide before){
   if(side.field.Count<=before.field.Length)return;
   var last=side.field.Last();
   if(locations.TryGetValue(last,out var at)){
    Signature(last.id,at,side==duel.bot,.7f);
    if(replaySpeed<4){StampAt(DuelEffectLayer.Stamp.Arrival,at,last.card.side,74);PulseArrival(last);}
   }
  }
  void ExitReplay(){
   viewing=null;playing=false;enemy=lastEnemy;duel=null;
   arrivals.Clear();Open("Main");
  }
  void ReplayControls(){
   // Block clicks on the board. Only the transport controls above this sheet receive input.
   var sheet=Box(root,U("Modal/Box"),Color.clear);
   PlaceUI(sheet.rectTransform,800,450,1600,900);sheet.raycastTarget=true;
   bool end=frameIndex==viewing.frames.Count-1;
   MediaLabel(root,"REPLAY   "+(frameIndex+1)+" / "+viewing.frames.Count+"     "+(end?(viewing.result??"END").ToUpperInvariant():viewing.mode),344,860,520,56,Gold);
   ActionKey(root,"PREV",720,860,164,()=>{playing=false;Jump(frameIndex-1);});
   ActionKey(root,end?"RESTART":playing?"PAUSE":"PLAY",905,860,206,()=>{playing=!playing;Jump(end?0:frameIndex);},true);
   ActionKey(root,"NEXT",1090,860,164,()=>{playing=false;Jump(frameIndex+1);});
   ActionKey(root,replaySpeed+"x",1250,860,140,()=>{replaySpeed=replaySpeed==4?1:replaySpeed*2;Jump(frameIndex);});
   ActionKey(root,"EXIT",1440,860,194,ExitReplay);
  }
 }
}
