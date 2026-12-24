using UnityEngine.UI;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace BattleSpiritsCrossover {
 public sealed partial class Arena {
  readonly Dictionary<Piece,Vector2> locations=new Dictionary<Piece,Vector2>();
  bool flipped,showTerms,symbols,hideTray;
  int candidate;
  static readonly Color Silver=new Color(.8f,.86f,.9f,.32f);
  readonly List<System.Action> hudPass=new List<System.Action>();
  readonly List<RectTransform> raisedLayer=new List<RectTransform>();
  readonly List<RectTransform> combatOverlays=new List<RectTransform>();
  // Recomputed on entry and after every board rebuild. No mutation or
  // prediction of hidden Flash cards, optional targets or once-only effects.
  RectTransform battleMath;
  Text mathCaption;
  Pulse mathOwner;
  void HideBattleHover(){
   if(battleMath)battleMath.gameObject.SetActive(false);
   mathOwner=null;
  }
  void BindMath(Pulse pulse,Piece defender){
   var d=duel;
   if(!pulse||viewing!=null||(!d.Ready(defender)&&d.blocker!=defender)||!d.other.field.Contains(defender))return;
   bool choosingAttack=d.active==d.me&&focus!=null&&d.CanAttack(focus);
   if(!choosingAttack&&!(d.pending!=null&&(d.window==2||d.blocker==defender)))return;
   var attacker=choosingAttack?focus:d.pending;
   var board=root;
   pulse.onHover+=()=>{
    if(!board||board!=root||busy||modal||transitioning||!locations.TryGetValue(attacker,out var a)||
       !locations.TryGetValue(defender,out var b))return;
    if(!battleMath||battleMath.parent!=board){
     battleMath=Tile(board,800,414,435,37,Footer,plate).rectTransform;
     battleMath.name="Combat projection";
     Tile(battleMath,217,18,427,33,new Color32(7,21,35,255),plate);
     Tile(battleMath,217,1,394,2,Gold);
     Tile(battleMath,217,36,394,1,Teal);
     mathCaption=Label(battleMath,"",217,18,424,34,White,17,true);
    }
    int power=choosingAttack?d.PreviewPower(attacker):d.Power;
    int defense=d.blocker==defender?d.Defense:d.PreviewDefense(defender);
    int mine=d.active==d.me?power:defense,other=d.active==d.me?defense:power;
    mathCaption.color=mine==other?Gold:mine>other?Teal:Red;
    string outcome=mine==other?"TIE / BOTH DESTROYED":mine>other?"WIN":d.active==d.me?"LOSE / BLOCKED":"LOSE / GUARD FALLS";
    string margin=mine==other?"":mine>other?"  +"+(mine-other):"  -"+(other-mine);
    mathCaption.text="YOUR BP "+mine+" vs "+other+"   /   "+outcome+margin;
    var center=(a+b)*.5f;
    center.y=414;
    battleMath.anchoredPosition=new Vector2(Mathf.Clamp(center.x,focus!=null?750:688,timelineOpen?964:1350),-center.y);
    mathOwner=pulse;
    battleMath.SetAsLastSibling();battleMath.gameObject.SetActive(true);
   };
   pulse.leave+=()=>{if(mathOwner==pulse)HideBattleHover();};
  }
  void BindFieldHint(Pulse pulse,Piece unit,float x,float y){
   if(pulse)TrackPreviewHover(pulse);
   if(!pulse||unit.card.bp<=0||viewing!=null)return;
   BindMath(pulse,unit);
   bool attack=duel.Actor==duel.me&&duel.CanAttack(unit);
   bool guard=duel.Actor==duel.me&&duel.window==2&&duel.me.field.Contains(unit)&&duel.Ready(unit);
   string posture=attack?"CAN ATTACK":guard?"CAN BLOCK":unit.tired?"EXHAUSTED":"ACTIVE";
   string nextLevel=unit.ToNext>0?"+"+unit.ToNext+" CORE  >  Lv"+(unit.Level+1)+"   "+Mathf.Max(0,unit.NextBP+unit.boost)+" BP":"MAX LEVEL";
   int cx=Mathf.Clamp((int)x,193,1248);
   var tip=Tile(root,cx,(int)y-91,369,34,Footer);
   // Preview the route only during the attack decision, never while a block is resolving.
   AttackPath preview=null;
   if(attack){
    preview=Node(root,"Attack preview",U("Battle/Node_Attack_path")).GetComponent<AttackPath>();
    preview.raycastTarget=false;preview.tracking=true;preview.hue=AttackPath.BeamColor(true);
    preview.source=new Vector2(x,y);preview.destination=TargetPoint(null,true);
    preview.gameObject.SetActive(false);
   }
   Tile(tip.transform,3,17,3,26,unit.tired?Border:Teal);
   Label(tip.transform,posture,66,17,114,30,unit.tired?White:Teal,15,true);
   Label(tip.transform,nextLevel,246,17,237,30,White,16,true);
   tip.gameObject.SetActive(false);
   pulse.onHover+=()=>{
    if(!tip||busy||modal||transitioning)return;
    if(mathOwner==pulse&&battleMath&&battleMath.gameObject.activeSelf)return;
    if(preview)preview.gameObject.SetActive(true);
    tip.transform.SetAsLastSibling();tip.gameObject.SetActive(true);
   };
   pulse.leave+=()=>{if(tip)tip.gameObject.SetActive(false);if(preview)preview.gameObject.SetActive(false);};
  }
  System.Collections.IEnumerator DriftDelta(RectTransform item,CanvasGroup group){
   Vector2 origin=item.anchoredPosition;
   for(float t=0;item&&group&&item.gameObject.activeSelf&&t<1;t+=Time.unscaledDeltaTime/(.9f*AIScale)){
    item.anchoredPosition=origin+Vector2.up*(12*t*(2-t));
    group.alpha=Mathf.Clamp01((1-t)*3);
    yield return null;
   }
   combatOverlays.Remove(item);
   if(item)Destroy(item.gameObject);
  }
  void CombatDelta(int x,int y,string text,Color tint,int width=136){
   if(smoke||viewing!=null||skipScene)return;
   var tag=Tile(fx,x,y,width,24,new Color(.014f,.046f,.079f,.96f),plate).rectTransform;
   tag.name="Combat delta";
   var group=tag.gameObject.AddComponent<CanvasGroup>();
   group.interactable=group.blocksRaycasts=false;
   Tile(tag,width/2,23,width-12,1,tint);
   Label(tag,text,width/2,12,width-6,24,tint,15,true);
   combatOverlays.Add(tag);
   StartCoroutine(DriftDelta(tag,group));
  }
  // Compare against the same immutable snapshot that ObserveBoard updates once per draw.
  void FieldDelta(Piece u,int bp,float x,float y,float gap){
   if(smoke||viewing!=null)return;
   int width=Mathf.Min(150,(int)gap-4);
   int top=(int)y-26;
   if(fieldTriggers.Contains(u)){
    CombatDelta((int)x,top,"EFFECT ACTIVE",Teal,width);
    top-=25;
   }
   if(!marks.TryGetValue(u,out var old))return;
   int cores=u.cores-old.cores,delta=bp-old.bp;
   if(cores!=0){
    CombatDelta((int)x,top,"CORE "+(cores>0?"+":"")+cores,cores>0?Gold:Sky,width);
    top-=25;
   }
   if(delta!=0&&u.card.bp>0)CombatDelta((int)x,top,"BP "+(delta>0?"+":"")+delta,delta>0?Teal:Red,width);
   else if((old.rotation!=0)!=u.tired)CombatDelta((int)x,top,u.tired?"EXHAUSTED":"REFRESHED",u.tired?White:Sky,width);
  }
  // Follow the player who can respond, even when Flash passes across the table.
  void PriorityRim(int y,bool owns){
   if(!owns)return;
   Tile(root,787,y,1230,12,new Color(.05f,.92f,.78f,.09f));
   Tile(root,787,y,1230,2,new Color(.16f,.89f,.79f,.79f));
   foreach(int x in new[]{170,800,1400}){
    Tile(root,x,y,150,23,new Color(.21f,1f,.94f,.47f),glow);
    Tile(root,x,y,7,7,new Color(.74f,1f,.98f)).rectTransform.localRotation=Quaternion.Euler(0,0,45);
   }
  }
  Duel pulseDuel;
  int pulseTurn,pulseWindow,pulseLog,beatSerial,ribbonIndex;
  bool pulseAttack;
  Player pulsePriority;
  float FieldBeatRemaining {get;set;}
  readonly HashSet<Piece> fieldTriggers=new HashSet<Piece>(),fieldVictims=new HashSet<Piece>();
  readonly List<RectTransform> pendingTags=new List<RectTransform>();
  void ResetFieldEvents(){
   foreach(var tag in pendingTags)if(tag){tag.gameObject.SetActive(false);Destroy(tag.gameObject);}
   pendingTags.Clear();fieldTriggers.Clear();fieldVictims.Clear();
  }
  // An interrupted command restores the field until its choices commit.
  void PendingStamps(){
   if(smoke||viewing!=null)return;
   foreach(var unit in fieldVictims){
    if(!locations.TryGetValue(unit,out var at))continue;
    int x=(int)at.x,y=(int)at.y,w=156;
    foreach(var pt in locations.Values)if(pt.y==at.y&&pt.x!=at.x)w=Mathf.Min(w,(int)Mathf.Abs(pt.x-at.x)-4);
    pendingTags.Add(Tile(root,x,y-20,Mathf.Min(w,84),50,new Color(.17f,.02f,.04f,.57f)).rectTransform);
    var tag=Tile(root,x,y-32,w,32,new Color(.55f,.035f,.08f,.95f),plate);
    pendingTags.Add(tag.rectTransform);
    Label(tag.transform,w<138?"PENDING\nDESTROY":"PENDING DESTROY",w/2,16,w-6,32,White,13,true);
   }
  }
  void FieldFeedback(){
   var d=duel;
   if(viewing!=null||smoke||d==null)return;
   bool fresh=d!=pulseDuel;
   if(fresh){
    ResetFieldEvents();
    d.onTrigger=u=>fieldTriggers.Add(u);
    d.onDestroying=u=>fieldVictims.Add(u);
   }
   if(fieldTriggers.Count!=0)RhythmCue(true);
   ResetFieldEvents();
   bool turn=fresh||pulseTurn!=d.turn;
   bool flash=d.flash&&(turn||pulseWindow!=d.window||pulsePriority!=d.priority);
   bool attack=d.attack&&(turn||!pulseAttack);
   bool declaration=flash&&d.window==1&&pulseWindow!=1;
   bool changed=turn||pulseWindow!=d.window||pulseAttack!=d.attack||pulseLog!=d.history.Count||flash;
   pulseDuel=d;pulseWindow=d.window;pulsePriority=d.priority;
   pulseAttack=d.attack;pulseTurn=d.turn;pulseLog=d.history.Count;
   if(!changed&&!d.over)return;
   beatSerial++;FieldBeatRemaining=0;
   if(d.over||quiz!=null||(!turn&&!flash&&!attack))return;
   var titles=new List<string>(7);
   bool player=(flash?d.priority:d.active)==d.me;
   if(flash)titles.Add(player?"PLAYER FLASH TIMING":"ENEMY FLASH TIMING");
   else if(attack)titles.Add("ATTACK STEP");
   else{
    if(!fresh)titles.Add("END STEP");
    titles.Add(player?"PLAYER TURN":"ENEMY TURN");
    titles.Add("START STEP");
    if(d.turn>1)titles.Add("CORE STEP");
    titles.Add("DRAW STEP");titles.Add("REFRESH STEP");titles.Add("MAIN STEP");
   }
   StartCoroutine(StepSequence(d,titles,player,flash,declaration,beatSerial));
  }
  System.Collections.IEnumerator StepSequence(Duel owner,List<string> titles,bool player,bool flash,bool declaration,int serial){
   bool Live()=>serial==beatSerial&&page=="Battle"&&duel==owner&&viewing==null&&!owner.over;
   const float duration=1.04f;
   float delay=declaration?.82f:0;
   FieldBeatRemaining=(titles.Count*duration+delay)*AIScale;
   yield return null;
   while(Live()&&(gatePlaying||busy||transitioning))yield return null;
   while(Live()&&delay>0){
    delay-=Time.unscaledDeltaTime/AIScale;
    FieldBeatRemaining=(titles.Count*duration+delay)*AIScale;
    yield return null;
   }
   for(int i=0;i<titles.Count&&Live();i++){
    string title=titles[i];
    bool ally=title=="END STEP"?!player:player;
    Color accent=ally?Teal:Red,trim=flash&&!ally?Sky:Gold;
    RectTransform band=null;
    CanvasGroup fade=null;
    BeginCardStep(title);BeginCoreStep(title);
    RhythmCue(flash);
    for(float t=0;Live()&&t<duration;t+=Time.unscaledDeltaTime/AIScale){
     FieldBeatRemaining=((titles.Count-i)*duration-t)*AIScale;
     if(!band||band.parent!=root){
      // The center gutter is clear of both front rows, including exhausted BP badges.
      band=Tile(root,978,414,828,40,Color.clear).rectTransform;
      band.name=title;
      band.SetSiblingIndex(ribbonIndex);
      fade=EnsureUI<CanvasGroup>(band);
      fade.blocksRaycasts=fade.interactable=false;
      var mesh=Node(band,"Step gradient",U("Battle/Node_Attack_path")).GetComponent<AttackPath>();
      mesh.rectTransform.anchoredPosition=new Vector2(414,-20);
      mesh.rectTransform.localScale=new Vector3(.48f,1,1);
      mesh.raycastTarget=false;mesh.ribbon=true;mesh.hue=new Color(.015f,.041f,.073f);
      Tile(band,414,20,652,40,ally?new Color(.01f,.32f,.27f,.94f):new Color(.46f,.045f,.105f,.94f),plate);
      Tile(band,414,20,598,37,new Color(.025f,.055f,.10f,.72f),plate);
      Tile(band,414,1,658,2,accent);
      Tile(band,414,39,658,2,trim);
      for(int side=-1;side<=1;side+=2){
       Tile(band,414+side*315,20,5,36,trim).rectTransform.localRotation=Quaternion.Euler(0,0,-19);
       Tile(band,414+side*269,20,8,8,accent).rectTransform.localRotation=Quaternion.Euler(0,0,45);
      }
      var caption=Label(band,title,414,20,518,36,White,28,true);
      caption.fontStyle=FontStyle.BoldAndItalic;
     }
     float entry=Mathf.SmoothStep(0,1,t/.16f),exit=Mathf.SmoothStep(0,1,(t-.86f)/.18f);
     fade.alpha=owner.window==4?0:entry*(1-exit);
     band.anchoredPosition=new Vector2(978+(ally?1:-1)*58*(entry-1+exit),-414);
     yield return null;
    }
    if(band){band.gameObject.SetActive(false);Destroy(band.gameObject);}
   }
   if(serial==beatSerial)FieldBeatRemaining=0;
  }
  // Index recorded events once per recording. Duplicate prints are counted
  // separately, so a second copy arriving on the board is still a marker.
  MatchLog markerLog;
  readonly List<int> lifeFrames=new List<int>(),rareFrames=new List<int>();
  void ReplayMarkers(){
   if(markerLog!=viewing){
    markerLog=viewing;lifeFrames.Clear();rareFrames.Clear();
    var rareCodes=new HashSet<string>();
    foreach(var card in db.cards)if(Rare(card))rareCodes.Add(card.code);
    bool Arrival(ReplaySide now,ReplaySide before){
     foreach(string code in now.field){
      if(!rareCodes.Contains(code))continue;
      int count=0;
      foreach(string c in now.field)if(c==code)count++;
      foreach(string c in before.field)if(c==code)count--;
      if(count>0)return true;
     }
     return false;
    }
    for(int i=1;i<viewing.frames.Count;i++){
     var a=viewing.frames[i-1];var b=viewing.frames[i];
     if(a.mine.life>b.mine.life||a.rival.life>b.rival.life)lifeFrames.Add(i);
     if(Arrival(b.mine,a.mine)||Arrival(b.rival,a.rival))rareFrames.Add(i);
    }
   }
   void Marker(List<int> indices,int x,string name){
    int at=indices.BinarySearch(frameIndex);
    at=at<0?~at:at+1;
    if(at>=indices.Count)at=0;
    if(indices.Count==0){
     Label(root,name+"   /   NONE",x,23,213,33,Silver,15);
     return;
    }
    int to=indices[at];
    KeyButton(root,name+"   >   "+(to+1),x,23,213,35,()=>{
     if(viewing!=markerLog||viewing==null)return;
     playing=false;Jump(to);
    });
   }
   Marker(lifeFrames,1032,"LIFE BREAK");
   Marker(rareFrames,1263,"X-RARE");
  }
  Duel timelineDuel;
  RectTransform timelinePanel;
  bool timelineOpen;
  int timelineOffset,logHistoryCount;
  RectTransform logShield;
  bool CloseTimeline(){
   if(page!="Battle"||viewing!=null||!timelineOpen)return false;
   timelineOpen=false;
   if(logShield){logShield.gameObject.SetActive(false);Destroy(logShield.gameObject);logShield=null;}
   if(timelinePanel){timelinePanel.gameObject.SetActive(false);Destroy(timelinePanel.gameObject);}
   timelinePanel=null;
   if(!ReadingCard)ResumeReaderDecision();
   return true;
  }
  void ToggleTimeline(){
   if(CloseTimeline())return;
   timelineOpen=true;timelineOffset=0;DrawTimeline(true);
  }
  System.Collections.IEnumerator SlideTimeline(RectTransform panel){
   Vector2 target=panel.anchoredPosition;
   for(float t=0;t<1&&panel&&panel==timelinePanel;t+=Time.unscaledDeltaTime/.16f){
    panel.anchoredPosition=target+Vector2.right*(410*(1-Mathf.SmoothStep(0,1,t)));
    yield return null;
   }
   if(panel)panel.anchoredPosition=target;
  }
  int LoggedPrint(string message){
   // Titles can contain other titles. Resolve the longest exact match.
   int found=-1,len=0;
   for(int i=0;i<db.cards.Length;i++){
    string title=db.cards[i].title;
    if(title.Length<=len||message.IndexOf(title,System.StringComparison.Ordinal)<0)continue;
    found=i;len=title.Length;
   }
   return found;
  }
  void DrawTimeline(bool animate){
   if(timelinePanel){timelinePanel.gameObject.SetActive(false);Destroy(timelinePanel.gameObject);}
   var bg=Tile(root,1390,362,402,504,Footer);
   bg.raycastTarget=true;
   var pane=timelinePanel=bg.rectTransform;pane.name="Action timeline";
   Tile(pane,201,252,400,502,new Color32(11,23,39,233));
   Tile(pane,201,24,398,45,new Color32(26,61,76,213));
   Tile(pane,201,1,402,1,Silver);
   Tile(pane,201,449,380,1,Silver);
   Tile(pane,2,252,3,504,Teal);
   var history=duel.history;
   const int rows=7;
   // New entries follow the live edge, but never shift a scrolled page.
   if(timelineOffset>0)timelineOffset+=Mathf.Max(0,history.Count-logHistoryCount);
   logHistoryCount=history.Count;
   int limit=Mathf.Max(0,history.Count-rows);
   timelineOffset=Mathf.Clamp(timelineOffset,0,limit);
   Label(pane,(timelineOffset==0?"LIVE":"HISTORY")+"   /   "+history.Count+" ACTIONS",140,25,248,37,timelineOffset==0?Teal:Gold,18,true);
   if(limit>0){
    int height=Mathf.Max(22,rows*398/history.Count);
    Tile(pane,397,250,4,398,Ink);
    Tile(pane,397,51+height/2+timelineOffset*(398-height)/limit,4,height,timelineOffset==0?Teal:Gold);
   }
   KeyButton(pane,"CLOSE",336,25,110,33,()=>CloseTimeline());
   void Scroll(int amount){
    if(!pane||pane!=timelinePanel||modal||busy)return;
    int index=Mathf.Clamp(timelineOffset+amount,0,limit);
    if(index==timelineOffset)return;
    timelineOffset=index;DrawTimeline(false);
   }
   EnsureUI<Pulse>(pane).wheel=n=>Scroll(-n);
   if(history.Count==0)Label(pane,"No actions yet",201,99,342,43,White,18);
   for(int i=0;i<rows&&timelineOffset+i<history.Count;i++){
    string message=history[history.Count-1-timelineOffset-i];
    int id=LoggedPrint(message);
    int y=76+i*58;
    var row=Tile(pane,202,y,378,55,i==0&&timelineOffset==0?new Color32(18,57,66,255):i%2==0?new Color32(17,33,50,255):Ink);
    if(id>=0){
     var button=Bind(row.rectTransform,row,()=>{
      if(pane&&pane==timelinePanel&&!modal)ReadPrint(id);
     });
     button.wheel=n=>Scroll(-n);row.name="Log "+db.cards[id].code;
    }
    Tile(pane,15,y,4,46,id>=0?Suit(db.cards[id]):message.Contains("LIFE")?Red:Border);
    var line=MediaLabel(pane,message,205,y,355,51,White);
    line.alignment=TextAnchor.MiddleLeft;line.resizeTextMinSize=11;line.resizeTextMaxSize=16;
   }
   KeyButton(pane,"NEWER",83,476,135,34,()=>Scroll(-rows));
   Label(pane,history.Count==0?"0":(timelineOffset+1)+" - "+Mathf.Min(history.Count,timelineOffset+rows),201,476,98,30,White,14);
   KeyButton(pane,"OLDER",320,476,135,34,()=>Scroll(rows));
   if(animate)StartCoroutine(SlideTimeline(pane));
  }
  void Board(){
   hudPass.Clear();raisedLayer.Clear();
   battleMath=null;mathOwner=null;mathCaption=null;
   var d=duel;
   bool mine=d.active==d.me,control=d.AwaitingPlayer&&!d.PendingChoice,blocking=control&&d.window==2;
   string step=d.flash?"FLASH "+(d.window==1?"I":"II"):d.window==2?"BLOCK":d.attack?"ATTACK":"MAIN";
   Box(root,U("Battle/Box"),new Color(.105f,.105f,.112f,.48f));
   Img(root,glow,U("Battle/Img_glow"),new Color(.62f,.61f,.58f,.32f));
   var seal=Node(root,"Playmat",U("Battle/Node_Playmat")).gameObject.GetComponent<FieldSigil>();
   seal.raycastTarget=false;seal.style=Look("mat");seal.tint=Silver;seal.quality=detail;
   seal.danger=d.me.life<=2?1:d.bot.life<=2?0:-1;
   var edges=Node(root,"Duel perimeter",U("Battle/Lights")).GetComponent<StageLines>();
   edges.frozen=Get("backgroundQuality",1)==0;edges.enemyTurn=!mine;edges.attacking=d.attack;
   for(int k=0;k<3;k++){
    int y=129+285*k;
    bool owns=k==(control?2:0);
    Color edge=k==1?Silver:owns?Teal:new Color(.48f,.62f,.73f,.21f);
    Box(root,U("Battle/Box__2",y:y),edge);
    foreach(int x in new[]{170,800,1400})Box(root,U("Battle/Box__3",x:x-4,y:y-4),edge).rectTransform.localRotation=Quaternion.Euler(0,0,45);
    PriorityRim(y,owns);
   }
   int hidden=Mathf.Min(8,d.bot.hand.Count);
   for(int i=0;i<hidden;i++){
    float pos=i-(hidden-1)*.5f;
    int x=445+Mathf.RoundToInt(pos*Mathf.Min(74f,310f/Mathf.Max(1,hidden-1)));
    var back=Tile(root,x,45-Mathf.RoundToInt(pos*pos*.75f),96,137,Footer).rectTransform;
    back.localRotation=Quaternion.Euler(0,0,pos*2.4f);
    SleeveIcon(back,48,68,94,RivalSkin);
    RegisterHand(d.bot.hand[i],back);
   }
   Label(root,d.bot.hand.Count.ToString(),218,105,58,34,White,22,true);
   Color turnTone=mine?Teal:Red;
   Tile(root,211,18,500,35,mine?new Color(.02f,.28f,.25f,.94f):new Color(.40f,.065f,.09f,.94f),plate);
   Tile(root,112,20,315,45,turnTone,plate);
   Tile(root,108,17,310,39,Footer,plate);
   Label(root,(mine?"PLAYER":"ENEMY")+" TURN   "+d.turn,120,18,225,35,White,25);
   Label(root,step+(d.window==0?" STEP":""),357,18,180,35,d.flash?Gold:White,22);
   Tile(root,800,1,1600,2,turnTone);
   Label(root,(d.clubPlus?"CLUB+   /   ":"")+d.log,1150,72,478,58,White,16);
   EnsureHudGems();
   Tile(root,1508,375,184,356,White,deckDock);
   Tile(root,1516,375,168,1,Silver);
   Tile(root,1460,375,90,23,Footer,plate);
   Label(root,"COUNT",1460,375,78,22,White,15,true);
   locations.Clear();
   StartCoreBoard();
   // Mirror the response tray and CONFIRM BLOCK, including the default choice
   // before a click and the fallback when inspecting an unrelated card.
   var responses=blocking&&viewing==null?Options(true):null;
   Piece guardPick=null;
   if(responses!=null&&responses.Length>0){
    int at=System.Array.IndexOf(responses,focus);
    if(at>=0||!hideTray)guardPick=responses[at>=0?at:CardRail.Index(candidate,responses.Length)];
   }
   for(int i=0;i<2;i++){
    var p=i==0?d.bot:d.me;
    SideHud(p,i==0);
    for(int lane=0;lane<2;lane++){
     bool rear=lane==1;
     var row=p.field.Where(v=>(v.card.bp==0)==rear).ToArray();
     // Keep small formations centred on the portraits. Larger ones
     // expand toward the deck, leaving room for the open inspector.
     float gap=Mathf.Min(row.Length<3?205:168,836f/Mathf.Max(1,row.Length));
     float firstX=Mathf.Max(562+Mathf.Min(70,gap*.5f),800-(row.Length-1)*gap*.5f);
     for(int j=0;j<row.Length;j++){
      Piece u=row[j];
      float x=Mathf.Round(firstX+j*gap);
      float y=i==0?(rear?195:324):(rear?626:504);
      locations[u]=new Vector2(x,y);
      int bp=u==d.pending?d.Power:u==d.blocker?d.Defense:p.BP(u);
      bool eligible=responses!=null&&p==d.me&&d.Ready(u);
      float w=Mathf.Floor(Mathf.Min(rear?66:86,(gap-13)/(u.exhaustion==1?1.46f:1f)));
      FieldUnit(u,x,y,w,Mathf.Min(188,gap-4),bp,eligible,u==guardPick);
      coreRows.Add(CoreField(p,u));
      FieldDelta(u,bp,x,y,gap);
     }
    }
   }
   if(d.pending!=null&&locations.TryGetValue(d.pending,out var from)&&(d.blocker==null||locations.ContainsKey(d.blocker))){
    var target=TargetPoint(d.blocker,mine);
    var ray=Node(root,"Attack path",U("Battle/Node_Attack_path")).gameObject.GetComponent<AttackPath>();
    ray.raycastTarget=false;ray.source=from;ray.destination=target;ray.hue=AttackPath.BeamColor(mine);ray.guarded=d.blocker!=null;
    ray.Fire(viewing==null&&(aimed!=d.pending||guarding!=d.blocker),ReducedMotion,AIScale,TargetPoint(null,mine));
   }
   // Field input remains below presentation. Restore stat labels last.
   foreach(var model in raisedLayer){
    var pass=model.GetComponent<CanvasGroup>();
    if(pass)pass.blocksRaycasts=pass.interactable=false;
    model.SetAsLastSibling();
   }
   raisedLayer.Clear();
   for(int i=0;i<hudPass.Count;i++){
    int first=root.childCount;
    hudPass[i]();
    BindCorePill(coreRows[i],first);
   }
   hudPass.Clear();
   if(viewing!=null){HandFan();ReplayControls();ReplayMarkers();return;}
   markerLog=null;
   if(myLife>d.me.life)CombatDelta(92,675,"-"+(myLife-d.me.life)+" LIFE",Red);
   if(theirLife>d.bot.life)CombatDelta(92,210,"-"+(theirLife-d.bot.life)+" LIFE",Red);
   RecordBoard();ObserveBoard();
   bool prompt=control&&(blocking||d.flash);
   if(!prompt)hideTray=false;
   // The card inspector and current effect occupy the left HUD column.
   bool inspecting=focus!=null;
   if(d.flash&&!hideTray){
    Tile(root,800,450,1600,900,new Color(0,0,.04f,.45f));
    string action=control?"YOUR FLASH    /    Select a highlighted card or pass":"OPPONENT FLASH    /    Waiting for a response";
    int bannerX=inspecting?920:800;
    Tile(root,bannerX,131,746,35,Ink);
    Label(root,action,bannerX,131,725,33,Gold,17,true);
   }
   ribbonIndex=root.childCount;
   // Board rebuilds on every decision. Share one snapshot with the tray, commands and idle tick.
   if(prompt&&!blocking)responses=Options(false);
   hasResponse=responses!=null&&responses.Length>0;
   if(prompt&&!hideTray)Reactions(blocking,responses);
   else HandFan();
   if(focus!=null)InPlayPrint(focus);
   else if(d.pending!=null)EffectPanel();
   else PhaseRail(d);
   Commands(control,blocking,responses);
   if(timelineDuel!=d){timelineDuel=d;timelineOpen=false;timelineOffset=0;}
   KeyButton(root,"ACTION LOG",1284,23,195,35,ToggleTimeline);
   if(timelineOpen)DrawTimeline(false);

   if(quiz!=null){
    MediaLabel(root,LessonHint(),inspecting?905:800,d.flash?175:141,inspecting?718:860,42,Gold);
    ActionKey(root,"RESET",1377,140,200,()=>StartQuiz(quiz));
   }
  }
  Vector2 TargetPoint(Piece block,bool mine){
   if(block!=null&&locations.TryGetValue(block,out var pt))return pt;
   // Aim at the defending portrait. LifeBreak independently shatters the
   // actual lost socket after the hit, not while a block is still possible.
   var head=heads[mine?1:0];
   if(!head)return new Vector2(800,mine?80:772);
   var at=head.rectTransform.anchoredPosition;
   return new Vector2(at.x,-at.y);
  }
  readonly RawImage[] lowLifeEdge=new RawImage[2];
  static Vector2 Crystal(bool top,int j){
   int row=j<3?0:1;
   return new Vector2(row==0?60+j*24:72+(j-3)*24,top?106+row*17:776-row*17);
  }
  Texture2D portraitHex,coreFacet,lifeSocket,deckDock,lifeBevel,reserveWing;
  void EnsureHudGems(){
   if(coreFacet)return;
   portraitHex=Paint(396,196,(u,v)=>{
    float bevel=1-Mathf.Abs(u*2-1)-.34f*Mathf.Abs(v*2-1);
    return new Color(1,1,1,Mathf.Clamp01(160*bevel));
   });
   // The same six-sided facet is used for the opening animation and its landing points.
   coreFacet=Paint(96,96,(u,v)=>{
    float x=2*u-1,y=2*v-1;
    float d=Mathf.Max(Mathf.Abs(y)*1.13f,Mathf.Abs(x)+.57735f*Mathf.Abs(y));
    float facet=Mathf.Cos(6*Mathf.Atan2(y,x));
    float glint=Mathf.Clamp01(1-5*(Mathf.Abs(x+.32f)+Mathf.Abs(y-.43f)));
    float seam=Mathf.Pow(Mathf.Abs(facet),10)*Mathf.Clamp01((d-.57f)*12);
    float shine=.46f+.28f*y-.19f*x+.18f*facet;
    var c=Color.Lerp(new Color(.014f,.057f,.24f),new Color(.06f,.78f,1),shine);
    if(d>.91f)c=Color.Lerp(Ink,Border,shine);
    else if(d>.8f)c=Color.Lerp(c,White,shine*.78f);
    else if(d<.62f)c=Color.Lerp(new Color(.02f,.1f,.48f),new Color(.05f,.46f,.86f),.38f-y);
    c=Color.Lerp(c,White,glint+seam*.32f+(d>.77f&&d<.81f?.48f:0));
    c.a=Mathf.Clamp01((1-d)*44);
    return c;
   });
   // Neutral bevels are tinted by the side. Keep the centre dark for the Life digit.
   lifeBevel=Paint(240,240,(u,v)=>{
    float x=2*u-1,y=2*v-1;
    float d=Mathf.Abs(x)+Mathf.Abs(y);
    float light=d>.96f?.48f:d>.89f?1:d>.77f?.46f+.2f*(y-x):.13f+.30f*d*d;
    light+=.36f*Mathf.Clamp01(1-8*Mathf.Abs(x-.4f*y+.39f));
    return new Color(light,light,light,Mathf.Clamp01((1-d)*78));
   });
   reserveWing=Paint(384,88,(u,v)=>{
    float end=(1-u)*192-(1-v)*41;
    float rim=Mathf.Min(Mathf.Min(v,1-v)*44,end*.71f);
    float tone=rim<1.3f?.68f:rim<4?1:end<14?.52f:.14f+.18f*v;
    tone+=.23f*Mathf.Clamp01(1-11*Mathf.Abs(u-.15f*v-.61f));
    return new Color(tone,tone,tone,Mathf.Clamp01(rim*2));
   });
   decodedPrints.Add(lifeBevel);decodedPrints.Add(reserveWing);
   lifeSocket=Paint(280,112,(u,v)=>{
    float rim=v-Mathf.Abs(u*2-1);
    var c=rim<.064f?new Color(.77f,.87f,.94f):new Color(.16f,.21f,.26f);
    c.a=.84f*Mathf.Clamp01(rim*64);
    return c;
   });
   // Render only the visible half of the shared deck cradle. Cache it across board refreshes.
   deckDock=Paint(368,712,(u,v)=>{
    float y=2*v-1,x=1-u;
    float d=Mathf.Sqrt(x*x+y*y);
    if(d>=1)return Color.clear;
    float gleam=Mathf.Clamp01(.38f-.3f*y+.21f*Mathf.Cos(9*y));
    var face=Color.Lerp(new Color(.065f,.09f,.14f,.88f),new Color(.28f,.36f,.43f,.9f),gleam);
    if(d>.97f)face=Color.Lerp(Border,White,gleam);
    else if(d>.94f)face=Footer;
    else if(d>.92f)face=Silver;
    face.a*=Mathf.Clamp01((1-d)*220);
    return face;
   });
   decodedPrints.Add(deckDock);
   decodedPrints.Add(portraitHex);decodedPrints.Add(coreFacet);decodedPrints.Add(lifeSocket);
  }
  void SideHud(Player p,bool top){
   int slot=top?1:0,y=top?80:772;
   Color hue=top?new Color(1,.32f,.24f):Teal;
   if(duel.Actor==p){
    Tile(root,800,y,213,top?94:107,new Color32(32,235,158,255),portraitHex);
    Tile(root,800,y,206,top?92:102,Gold,portraitHex);
   }
   var edge=Tile(root,800,y,198,top?90:98,hue,portraitHex);lowLifeEdge[slot]=edge;
   Tile(root,800,y,188,top?86:90,Footer,portraitHex);
   Tile(root,800,y,171,86,new Color(hue.r,hue.g,hue.b,.2f),portraitHex);
   Tile(root,800,y-46,103,1,Silver);
   for(int sign=-1;sign<=1;sign+=2)
    Tile(root,800+sign*96,y+sign*8,5,42,hue).rectTransform.localRotation=Quaternion.Euler(0,0,-33);
   heads[slot]=Tile(root,800,y,120,top?84:88,White,actors[top?enemy:(viewing?.hero??avatar)]);
   heads[slot].uvRect=new Rect(.285f,.67f,.43f,.29f);
   int life=top?157:728,reserve=top?70:810;
   var socket=Tile(root,84,top?120:762,126,60,White,lifeSocket);
   if(!top)socket.uvRect=new Rect(0,1,1,-1);
   Tile(root,41,life,144,144,hue,glow);
   Tile(root,41,life,108,108,hue,lifeBevel);
   Tile(root,41,life,70,70,Silver).rectTransform.localRotation=Quaternion.Euler(0,0,45);
   Tile(root,41,life,67,67,new Color(.018f,.038f,.07f,.83f)).rectTransform.localRotation=Quaternion.Euler(0,0,45);
   Label(root,p.life.ToString(),41,life,58,48,p.life<=2?Red:White,35,true);
   Tile(root,32,life+(top?34:-34),94,20,hue,plate);
   Label(root,"LIFE",34,life+(top?34:-34),63,20,Ink,16,true);
   for(int j=0;j<5;j++){
    var pos=Crystal(top,j);bool live=j<p.life;
    var gem=Tile(root,(int)pos.x,(int)pos.y,19,19,live?White:Border,coreFacet);
    if(live)RegisterLifeGem(top,j,gem,Tile(root,(int)pos.x-3,(int)pos.y-3,9,9,White,glow));
   }
   var wing=Tile(root,96,reserve,192,42,hue,reserveWing);
   if(!top)wing.uvRect=new Rect(0,1,1,-1);
   Tile(root,87,reserve+(top?-16:16),166,1,Silver);
   Label(root,"RESERVE",50,reserve,95,26,hue,17,true);
   Tile(root,111,reserve,46,46,White,coreFacet);
   var bank=CoreBank(p);
   Tile(root,135,life,76,33,Footer,plate);
   Tile(root,135,life,66,29,new Color(.24f,.17f,.46f,.82f),plate);
   Label(root,"VOID",135,life,60,24,White,15,true);
   bank.reserve.label=Label(root,p.reserve.ToString(),111,reserve,38,32,White,21,true);
   SoulBadge(p,top);
   if(p.soul||p.soulHost!=null){
    Tile(root,148,reserve-4,8,2,White).rectTransform.localRotation=Quaternion.Euler(0,0,45);
    Tile(root,148,reserve-5,16,16,White,glow);
   }
   int pileY=top?289:462,trashY=top?109:609;
   int gemY=top?340:410;
   Tile(root,1454,gemY,65,65,hue,glow);
   Tile(root,1454,gemY,32,32,hue).rectTransform.localRotation=Quaternion.Euler(0,0,45);
   Tile(root,1454,gemY,41,41,White,coreFacet);
   Label(root,p.count.ToString(),1454,gemY,33,30,White,20,true);
   var stackViews=RegisterStack(p);
   if(p.deck.Count>0){
    int depth=Mathf.Clamp((p.deck.Count+6)/7,1,9);
    var stack=Tile(root,1542,pileY+depth,92,132,Ink).rectTransform;
    stack.localRotation=Quaternion.Euler(0,0,-42);
    var pile=Tile(root,1542,pileY,92,132,Border).rectTransform;
    pile.localRotation=Quaternion.Euler(0,0,-42);
    SleeveIcon(pile,46,65,88,top?RivalSkin:Look("skin"));
    stackViews.stack=stack;stackViews.pile=pile;
   }
   int amountY=top?256:494;
   Tile(root,1465,amountY,56,37,Footer,plate);
   stackViews.deckCount=Label(root,p.deck.Count.ToString(),1465,amountY,47,33,p.deck.Count==0?Red:White,22,true);
   Tile(root,1513,trashY,174,126,new Color(0,0,0,.24f));
   if(p.trash.Count>0){
    var last=p.trash.Last();
    (stackViews.last=Mini(root,last.id,1467,trashY,63,()=>Choose(last))).localRotation=Quaternion.Euler(0,0,-19);
   }
   Tile(root,1548,trashY-29,107,27,hue,plate);
   stackViews.trashCount=Label(root,"TRASH "+p.trash.Count,1548,trashY-29,92,24,Ink,16,true);
   bank.spent.label=Label(root,"SPENT "+p.Spent,1548,trashY+1,92,24,White,15);
   if(p.removed.Count>0)Label(root,"OUT "+p.removed.Count,1548,trashY+26,92,24,White,15);
  }
  void PhaseRail(Duel d){
   int current=d.over?6:d.attack?5:4;
   string[] sequence={"START","CORE","DRAW","REFRESH","MAIN","ATTACK","END"};
   for(int i=0;i<sequence.Length;i++){
    int y=282+36*i;
    var tint=i==current?Gold:i<current?new Color(1,1,1,.45f):White;
    Tile(root,65,y,134,32,i==current?new Color(.34f,.26f,.04f,.88f):new Color(0,0,0,.24f),plate);
    Label(root,sequence[i],65,y,102,30,tint,15,i==current);
    if(i==current)Tile(root,8,y,4,26,Gold);
   }
  }
  System.Collections.IEnumerator DealIntoFan(RectTransform card,HandDrag drag,HandDrag.Fan fan,int seat,bool interactive){
   yield return Deal(card,seat*.12f);
   if(!card||!drag||!interactive||card.parent!=root)yield break;
   drag.enabled=true;
   if(card.TryGetComponent<Pulse>(out var pulse))drag.Arrange(fan,seat,pulse);
  }
  void HandFan(){
   const int capacity=10;
   var d=duel;int n=d.me.hand.Count,limit=Mathf.Min(n,capacity);
   int turn=d.turn;
   offset=n>capacity?CardRail.Index(offset,n):0;
   if(n>capacity){
    Btn("<",U("HandFan/Btn"),()=>{offset--;Refresh();});
    Btn(">",U("HandFan/Btn__2"),()=>{offset++;Refresh();});
   }
   Txt(root,"HAND   "+n,U("HandFan/Txt_HAND"));
   float span=382;
   float inc=Mathf.Min(110,span/Mathf.Max(1,limit-1));
   var fan=new HandDrag.Fan{canHover=()=>page=="Battle"&&d==duel&&turn==d.turn&&!busy&&!modal&&!transitioning&&!choosing};
   if(viewing==null&&!smoke&&limit>0&&!ReducedMotion){
    fan.cursor=Tile(root,0,0,106,152,Gold,tileHighlight);
    fan.cursor.name="Hand focus";
    fan.cursor.enabled=false;
   }
   int haloLayer=root.childCount;
   RectTransform picked=null;
   for(int i=0;i<limit;i++){
    var u=d.me.hand[(offset+i)%n];
    float a=i-(limit-1)*.5f;
    float x=Mathf.Round(1203+a*inc);
    // Face takes a top-left origin. Lift clear of the command strip and right trash pile.
    float y=680+Mathf.Min(2,Mathf.Round(a*a*.5f));
    if(u==focus){
     y=x>1315?676:644;
     foreach(var pt in locations.Values)
      if(pt.y>600&&Mathf.Abs(pt.x-x-50)<110){y=680;break;}
    }
    bool playable=viewing==null&&d.Actor==d.me&&(d.flash?FlashPayable(u):Payable(u));
    bool highlighted=viewing==null&&(u.id==Key()||u==focus||playable&&d.flash);
    if(playable||highlighted){
     Color aura=highlighted?Gold:Teal;
     var halo=Img(root,glow,U("HandFan/Img_glow",x:x-68,y:y-37),new Color(aura.r,aura.g,aura.b,.52f));
     halo.transform.SetSiblingIndex(haloLayer++);
    }
    var card=Face(root,u.id,U("HandFan/Face",x:x,y:y,w:-20),false,()=>Choose(u));
    card.TryGetComponent<Pulse>(out var pulse);
    if(playable&&!highlighted){
     // The left shoulder stays visible even in a tightly overlapped ten-card hand.
     Tile(card,18,1,36,3,Teal);
     Tile(card,1,10,3,20,Teal);
    }
    if(highlighted){
     var edge=Layer(card,"FrameBorder");edge.color=Gold;
     if(pulse)pulse.idle=Gold;
     Tile(card,card.rect.width>0?(int)card.rect.width/2:50,3,(int)card.rect.width,5,Gold);
    }
    if(viewing==null&&!smoke&&pulse){
     var quote=d.me.Quote(u,d.flash);
     int fee=quote.fee;
     string cost="COST "+u.card.cost+"  >  "+fee+(u.card.Minimum>0?"   + "+u.card.Minimum+" CORE":"");
     string payment=quote.borrow>0?"BORROW "+quote.borrow+" FROM FIELD":
       quote.forced?"SOUL CORE REQUIRED":quote.option?"SOUL CORE OPTIONAL":"";
     bool extra=playable&&payment.Length!=0;
     var hint=Tile(root,Mathf.Min(1477,(int)x+50),(int)y-(extra?62:52),230,extra?53:33,Footer);
     if(extra)Label(hint.transform,payment,115,39,224,21,quote.borrow>0?Sky:Gold,14,true);
     Tile(hint.transform,115,32,184,1,Teal);
     Label(hint.transform,cost,115,16,224,31,White,16,true);
     hint.gameObject.SetActive(false);
     pulse.onHover+=()=>{if(!hint||fan.dragging||!fan.canHover())return;hint.gameObject.SetActive(true);hint.transform.SetAsLastSibling();};
     pulse.leave+=()=>{if(hint)hint.gameObject.SetActive(false);};

     pulse.right=()=>{if(!modal&&!busy&&!transitioning)Inspect(u.id);};
     pulse.wheel=step=>{if(!fan.dragging&&fan.canHover()&&n>capacity){offset+=step;Refresh();}};
    }
    if(focus==u)picked=card;
    card.localRotation=Quaternion.Euler(0,0,u==focus?0:Mathf.Clamp(-a*2.6f,-8,8));
    RegisterHand(u,card);
    bool dealing=false;

    card.TryGetComponent<HandDrag>(out var drag);
    if(drag)drag.enabled=viewing==null&&!dealing;
    if(dealing)StartCoroutine(DealIntoFan(card,drag,fan,i,viewing==null));
    else if(drag&&viewing==null)drag.Arrange(fan,i,pulse);
    if(viewing!=null||!drag)continue;
    drag.zone=root;drag.allowed=()=>drag.isActiveAndEnabled&&fan.canHover()&&d.AwaitingPlayer&&!d.PendingChoice&&d.me.hand.Contains(u);
    drag.drop=direction=>{
     if(direction!=0){if(n>capacity){offset+=direction;Refresh();}return;}
     AskEffect(u,d.flash);
    };
   }
   if(picked!=null)picked.SetAsLastSibling();
   if(fan.cursor)fan.cursor.transform.SetAsLastSibling();
  }
 }
}
