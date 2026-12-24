#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
#endif
using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

using UnityEngine.EventSystems;
namespace BattleSpiritsCrossover {
public sealed partial class Arena:MonoBehaviour {
 static readonly Color Teal=new Color32(45,212,191,255),Gold=new Color32(255,212,59,255),
  Ink=new Color32(15,26,43,230),White=Color.white,Red=new Color32(244,63,94,255),
  Border=new Color32(65,90,111,255),Sky=new Color32(56,189,248,255),Footer=new Color32(5,8,15,255);
 RectTransform runtimeCanvas,stage,root,fx,cardTemplate;
 Font font,reading;
 Texture2D plate,glow,skins,toya;
 AudioSource audioOut;
 AudioClip tick,boom,clickSample;
 Catalog db;
 Texture2D[] actors=new Texture2D[6];
 string page;
 float born;
 bool busy;
 readonly string[] actorFiles={"Hime","Rei","Shion","Akuto","Toya","Miyabi"};
 readonly int[] rivalDecks={2,3,0,1,0,1};
 string[] names={"HIME","REI","SHION","AKUTO","TOYA","MIYABI"};
 // Isolate reward/pack assertions from real saves and keep other smoke defaults fixed.
 int smokeGold=300000;
 int Get(string key,int def=0)=>smoke?(key=="gold"?smokeGold:def):PlayerPrefs.GetInt("club1."+key,def);
 void Set(string key,int v){
  if(smoke){if(key=="gold")smokeGold=v;return;}
  PlayerPrefs.SetInt("club1."+key,v);PlayerPrefs.Save();
 }
 int avatar=>Mathf.Clamp(Look("avatar",4),0,actors.Length-1);
 int bc=>Get("bc",3000);
 int gold=>Get("gold",300000);
 Pulse Bind(RectTransform t,RawImage g,Action action,bool card=false){
  g.raycastTarget=true;
  var b=EnsureUI<Button>(t);b.targetGraphic=g;b.transition=Selectable.Transition.None;
  b.navigation=new Navigation{mode=Navigation.Mode.None};
  var pulse=EnsureUI<Pulse>(t);pulse.enabled=true;pulse.rim=g;pulse.idle=g.color;pulse.card=card;
  pulse.onHover=()=>PlayCue(ClubCue.Hover,.16f);
  b.onClick.AddListener(()=>{if(!b||!b.isActiveAndEnabled||busy||Time.unscaledTime<freezeUntil&&!LiveReader)return;PlayCue(ClubCue.Click,.43f);Burst(t.position,false);action();});return pulse;
 }
 Texture2D Paint(int w,int h,Func<float,float,Color> fn){
  var t=new Texture2D(w,h,TextureFormat.RGBA32,false);t.wrapMode=TextureWrapMode.Clamp;
  Color[] pixels=new Color[w*h];
  for(int i=0;i<w*h;i++)pixels[i]=fn((i%w)/(float)w,(i/w)/(float)h);
  t.SetPixels(pixels);t.Apply(false,true);return t;
 }
 AudioClip Sound(float hz,float duration){
  var a=new float[(int)(44100*duration)];
  for(int i=0;i<a.Length;i++){float t=i/44100f; a[i]=Mathf.Sin(6.283f*hz*t*(1-.42f*t/duration))*Mathf.Exp(-5*t/duration)*.45f;}
  var clip=AudioClip.Create("Pulse",a.Length,1,44100,false);clip.SetData(a,0);return clip;
 }
 bool bootFailed;
 void OnGUI(){
  if(!bootFailed&&page=="Edit"&&!busy&&!modal)DeckShortcuts();
  if(bootFailed)GUI.Box(new Rect(20,20,Mathf.Min(580,Screen.width-40),88),
   "Cannot load the card set. Restore Data/pack/Catalog.json and restart.");
 }
 AISpeedMode aiSpeed;
 public AISpeedMode GetAISpeed()=>aiSpeed;
 bool ReducedMotion=>Get("reducedMotion")==1;
 public float AIScale=>ClubBot.SpeedScale(aiSpeed);
 public void SetAISpeed(AISpeedMode mode){
  if(mode!=AISpeedMode.NORMAL&&mode!=AISpeedMode.SLOW&&mode!=AISpeedMode.FAST&&
     !(smoke&&mode==AISpeedMode.SMOKE_FAST))return;
  float oldScale=AIScale;
  aiSpeed=mode;
  if(!smoke)Set("aiSpeed",(int)mode);
  // Preserve the elapsed fraction rather than replaying a pending decision.
  float now=Time.unscaledTime;
  if(page=="Battle"&&next>now)next=now+(next-now)*AIScale/oldScale;
 }
 void Awake(){
  BeginSmoke();files=new ContentFiles();
  if(!smoke){
   int saved=Get("aiSpeed");
   aiSpeed=saved==1?AISpeedMode.SLOW:saved==2?AISpeedMode.FAST:AISpeedMode.NORMAL;
  }else SetAISpeed(AISpeedMode.SMOKE_FAST);
  var cam=gameObject.AddComponent<Camera>();cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Color.black;
  gameObject.AddComponent<AudioListener>();audioOut=gameObject.AddComponent<AudioSource>();
  clickSample=Resources.Load<AudioClip>("BSC/Sfx/chipLay1");
  tick=Sound(970,.11f);boom=Sound(185,.47f);
  RestoreDisplay();MusicInit();
  var canvas=runtimeCanvas=views.Spawn("Canvas",null);
  stage=(RectTransform)canvas.Find("Viewport");
  var input=canvas.Find("EventSystem").gameObject;
#if ENABLE_INPUT_SYSTEM
  input.AddComponent<InputSystemUIInputModule>();
#else
  input.AddComponent<StandaloneInputModule>();
#endif
  font=Resources.Load<Font>("BSC/InterfaceFont");
  reading=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
  if(!font)font=reading;
  // Use the same packaged face in the Editor and Windows player.
  if(font)reading=font;
  var bundled=Resources.Load<TextAsset>("BSC/Catalog");
  try{if(bundled)db=JsonUtility.FromJson<Catalog>(bundled.text);}
  catch(ArgumentException e){Debug.LogWarning(e.Message);}
  if(!Catalog.ValidCatalog(db)){
   Debug.LogWarning("Invalid bundled catalog. Trying Data/pack/Catalog.json");
   db=files.Json<Catalog>("Data/pack/Catalog.json");
   if(!Catalog.ValidCatalog(db)){
    bootFailed=true;Debug.LogError("No valid full BSC catalog available");return;
   }
  }
  LoadExpansions();
  if(!smoke)files.ApplyLanguage(db);
  Texture2D Load(string n)=>Resources.Load<Texture2D>("BSC/"+n);
  skins=Load("Skins");toya=Load("Hero");
  if(!smoke)files.ApplyRoster(actorFiles,names,rivalDecks);
  for(int i=0;i<6;i++)actors[i]=Load("Actors/"+actorFiles[i]);
  // Shared strips use clipped corners. Only major MetalButton tabs are skewed.
  plate=Paint(512,128,(x,y)=>{
   float corner=Mathf.Min(x,1-x)*512+Mathf.Min(y,1-y)*128;
   return new Color(1,1,1,Mathf.Clamp01(corner-10));
  });
  glow=Paint(384,384,(x,y)=>new Color(1,1,1,Mathf.Pow(Mathf.Max(0,1-2*Vector2.Distance(new Vector2(x,y),Vector2.one*.5f)),3)));
  InitCardLayers();

  InitPlaymat();FitScreen();
  fx=Node(stage,"FX",U("Overlay/Node_FX"));SetupEffects();StartCoroutine(LoadSounds());
  decks=new[]{Read(0),Read(1),Read(2),Read(3)};side=Mathf.Clamp(Get("side"),0,3);Inventory();
 }
 void OnDestroy(){
  if(smoke)Application.logMessageReceived-=WatchErrors;
  RevertDisplay();views.Release();
  StopCinema();
  StopAllCoroutines();
  ReleaseAudio();
  if(runtimeCanvas){
   // The screen-space Canvas is a scene root, not a child of the Arena.
   runtimeCanvas.gameObject.SetActive(false);
   Destroy(runtimeCanvas.gameObject);
  }
  ReleasePresentation();ReleasePlaymat();SpiritFigure.Release();
  foreach(var sound in looseSounds)if(sound)Destroy(sound);
  foreach(var texture in decodedPrints)if(texture)Destroy(texture);
  foreach(var clip in cinemaClips)if(clip)Destroy(clip);
  foreach(var sting in stingers.Values)if(sting)Destroy(sting);
  foreach(var audio in effectSounds.Values)if(audio)Destroy(audio);
  foreach(var clip in tracks)if(clip)Destroy(clip);
  foreach(var resource in new UnityEngine.Object[]{
   gate,artSky,rankEnamel,searchPill,glassSky,starBadge,plate,glow,tick,boom,tileHighlight,printClarity,numerals,cardFont
  })if(resource)Destroy(resource);
 }
 void Start(){if(bootFailed)return;Open("Main");LoadPresentation();}
 void Update(){
  if(bootFailed)return;
  TickCardMotion();TickCoreMotion();
  TickPageMotion();TickDisplay();
  if(hoverTip&&(!tipOwner||!tipOwner.isActiveAndEnabled||!tipOwner.hover))ClearHint();
  FitScreen();TickPlaymat();Mix();PerformanceTick();
  if(Time.unscaledTime<freezeUntil&&!LiveReader)return;
  if(smoke){SmokeStep();return;}


#if ENABLE_INPUT_SYSTEM
  if(!busy && ((Mouse.current!=null && Mouse.current.rightButton.wasPressedThisFrame&&CanBackAt(Pointer()))||(Keyboard.current!=null && Keyboard.current.escapeKey.wasPressedThisFrame))){Back();return;}
#else
  if(!busy&&((Input.GetMouseButtonDown(1)&&CanBackAt(Pointer()))||Input.GetKeyDown(KeyCode.Escape))){Back();return;}
#endif
  if(viewing!=null){if(!modal&&playing&&Time.unscaledTime>=advanceAt)Jump(frameIndex+1);return;}
  if(page=="Battle")TickDuel();
 }
 Action deferredReaderChoice;
 RectTransform responseBadge;
 CanvasGroup badgeGlow;
 string badgeText;
 bool LiveReader=>page=="Battle"&&viewing==null&&(ReadingCard||timelineOpen);
 bool DeferForReader(Action resume){
  if(!LiveReader)return false;
  deferredReaderChoice=resume;
  // A partially committed command must not be interrupted by board controls.
  // Keep log pagination, reading, and the response shortcut above this shield.
  if(timelineOpen&&timelinePanel){
   var shield=Tile(root,800,450,1600,900,Color.clear);
   shield.raycastTarget=true;
   shield.transform.SetSiblingIndex(timelinePanel.GetSiblingIndex());
   logShield=shield.rectTransform;
  }
  UpdateResponse();
  return true;
 }
 void ResumeReaderDecision(){
  if(ReadingCard)return;
  if(deferredReaderChoice!=null){
   var resume=deferredReaderChoice;
   deferredReaderChoice=null;
   CloseTimeline();
   HideResponse();
   resume();
  }else UpdateResponse();
 }
 void HideResponse(){
  if(responseBadge){responseBadge.gameObject.SetActive(false);Destroy(responseBadge.gameObject);}
  responseBadge=null;badgeGlow=null;badgeText=null;
 }
 void RespondNow(){
  if(!LiveReader)return;
  CloseTimeline();
  if(ReadingCard){
   detailParentId=-1;
   var terms=detailView.Find("Battle glossary");
   if(terms)terms.gameObject.SetActive(false);
   DismissDetail();
  }else ResumeReaderDecision();
  if(!modal&&focus!=null)ClearPick();
 }
 void UpdateResponse(){
  if(!LiveReader||duel==null||modal&&!ReadingCard){if(responseBadge)HideResponse();return;}
  string text=deferredReaderChoice!=null?"ACTION NEEDED   /   CHOOSE":
   duel.over?"MATCH RESULT":!duel.AwaitingPlayer?null:
   duel.flash?(hasResponse?"ACTION NEEDED   /   FLASH":null):
   duel.window==2?(hasResponse?"ACTION NEEDED   /   BLOCK":null):"YOUR TURN";
  if(text==null){if(responseBadge)HideResponse();return;}
  var parent=ReadingCard?detailView:root;
  if(!responseBadge||responseBadge.parent!=parent||badgeText!=text){
   HideResponse();
   responseBadge=KeyButton(parent,text,1055,26,358,42,RespondNow,true);
   badgeText=text;badgeGlow=EnsureUI<CanvasGroup>(responseBadge);
  }
  if(badgeGlow)badgeGlow.alpha=.84f+.16f*Mathf.Cos(Time.unscaledTime*6);
 }
 CanvasGroup thinkingBadge;
 float thinkingFade;
 void TickThinking(){
  bool active=duel!=null&&duel.AwaitingBot&&viewing==null&&!busy&&!choosing;
  thinkingFade=Mathf.MoveTowards(thinkingFade,active?1f:0f,Time.unscaledDeltaTime/.14f);
  if(thinkingFade<=0f){if(thinkingBadge)thinkingBadge.alpha=0;return;}
  if(!thinkingBadge||thinkingBadge.transform.parent!=root){
   var rim=Tile(root,800,18,156,32,new Color32(255,124,140,255),plate);
   rim.name="Enemy thinking";
   thinkingBadge=EnsureUI<CanvasGroup>(rim);
   thinkingBadge.blocksRaycasts=thinkingBadge.interactable=false;
   Tile(rim.transform,78,16,152,29,new Color32(159,12,44,255),plate).raycastTarget=false;
   Label(rim.transform,"THINKING...",78,16,146,28,White,18,true).raycastTarget=false;
   rim.raycastTarget=false;
  }
  thinkingBadge.alpha=thinkingFade*(.86f+.14f*Mathf.Cos(Time.unscaledTime*2f*Mathf.PI/1.1f));
 }
 void TickDuel(){
  TickEnemyPreview();
  TickThinking();
  if(duel==null||viewing!=null||busy||choosing||modal&&!ReadingCard||detailDismissFrame==Time.frameCount)return;
  if(!duel.PendingChoice&&!HandDrag.DragActive)BotTick();
  UpdateResponse();
 }
 bool CanBackAt(Vector2 position){
  if(modal||!EventSystem.current)return true;
  var hits=new System.Collections.Generic.List<RaycastResult>();
  EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current){position=position},hits);
  if(hits.Count==0)return true;
  var pulse=hits[0].gameObject.GetComponentInParent<Pulse>();
  return !pulse||pulse.right==null;
 }
 RectTransform returnToPause,returnToEffects;
 void Back(){
  if(HandDrag.CancelActive())return;
  if(page=="Battle")SettleCards();
  // Never discard a mandatory choice that is still awaiting a rules-engine answer.
  if(CloseStoryLog()||CloseDisplayLayer())return;
  if(modal&&DismissDetail())return;
  if(choosing)return;
  if(modal){
   bool gallery=modal==returnToEffects&&page=="Battle";
   bool pause=modal==returnToPause&&page=="Battle";
   CancelPayment();Close();
   if(gallery)PreviewEffects();
   else if(pause)Pause();
   else if(quiz!=null&&(duel.over||duel.turn!=3))Open("Story");
   return;
  }
  if(CloseTimeline()||CloseDeskControl())return;
  if(viewing!=null){ExitReplay();return;}
  if(page=="Battle"){
   if(focus==null)Pause();
   else if(showTerms){showTerms=false;Refresh();}
   else if(flipped){flipped=false;Refresh();}
   else ClearPick();
   return;
  }
  if(page=="Edit"){decks[side]=Read(side);Open("DeckEditor");return;}
  if(page!="Main")Open("Main");
 }
 bool resetStyle,enteringPage;
 string drawnPage;
 void Open(string n){
  ResetCardMotion();
  deferredReaderChoice=null;HideResponse();logShield=null;
  if(ReadingCard){detailView=null;Close();}
  if(n=="Battle")timelineOpen=false;
  if(relayLeg!=0&&n!="Battle"&&n!="Result"){
   side=relayLead;relayLeg=0;
  }
  resetStyle=n=="Customization";
  if(n!="Battle")quiz=null;
  if(n=="Edit")classic=false;
  Silence();
  if(n=="DeckEditor")decks[side]=Read(side);
  if(page=="Battle"&&n!="Battle"){thinkingFade=0;ClearEffects();}
  if(page!=n){
   flushArt=true;
   if(page=="Battle"){markerLog=null;lifeFrames.Clear();rareFrames.Clear();timelineDuel=null;pulseDuel=null;timelineOpen=false;}
  }
  FinishPageMotion();
  bool changed=page!=n;
  bool returning=n=="Main"||page=="Edit"&&n=="DeckEditor"||page=="Result"&&n!="Battle";
  if(changed&&root&&(!smoke||smokeMotion)){
   outgoing=root;root=null;
   outgoingGroup=EnsureUI<CanvasGroup>(outgoing);
   outgoingGroup.interactable=outgoingGroup.blocksRaycasts=false;
   ClearUiSelection();
  }
  page=n;born=Time.unscaledTime;focus=null;Refresh();
  if(changed&&(!smoke||smokeMotion))RevealPage(returning);
 }
 void Refresh(){
  if(transitioning)FinishPageMotion();
  // Keep the exact reader tree alive across board rebuilds, including zoom and scroll.
  var reader=ReadingCard?detailView:null;
  if(reader)reader.SetParent(stage,false);
  ResetModalState();fieldArt.Clear();
  if(root!=null){root.gameObject.SetActive(false);Destroy(root.gameObject);}
  modal=reader;returnToPause=returnToEffects=null;
  root=views.Mount(page=="Main"?"MainMenu":page,stage);fx.SetAsLastSibling();
  if(page!="Battle"){
   if(!glassSky)glassSky=Paint(128,72,(x,y)=>Color.Lerp(new Color32(11,18,32,204),new Color32(19,30,48,174),.55f*x+.45f*y));
   Tile(root,800,450,1600,900,White,glassSky);
  }
  if(page=="Main"&&Node(root,"Menu lights",U("MainMenu/Lights")).TryGetComponent<StageLines>(out var lights))lights.frozen=Get("backgroundQuality",1)==0;
  if(page=="DeckEditor")Node(root,"Deck panels",U("DeckEditor/Lights"));
  if(page=="Edit"&&classic)Node(root,"Collection panels",U("Edit/Lights"));
  if(page!="Battle"&&page!="Edit"&&page!="Main")Header();
  int room=page=="Shop"?4:page=="Result"?8:page=="Story"?11:page=="FreeBattle"?1:page=="Main"?3:
   page=="Customization"||page=="Battle"?Look("mat"):page=="Ranked"?6:page=="Edit"||page=="DeckEditor"?5:2;
  if(page!="Customization")SetPlaymat(room,page=="Battle");
  enteringPage=page!=drawnPage;drawnPage=page;
  switch(page){
   case "Main":Home();break;case "FreeBattle":Opponents();break;case "Story":Story();break;
   case "Customization":StylePanel(false,resetStyle);KeyButton(root,"DISPLAY",670,27,206,38,DisplaySettings);resetStyle=false;break;case "DeckEditor":Decks();break;case "Edit":if(classic)Edit();else Desk();break;
   case "Shop":Market();break;case "Battle":handViews.Clear();Board();ObserveCardMotion();ObserveCoreMotion();CombatMotion();FieldFeedback();break;case "Result":Result();break;
   case "Ranked":League();break;
  }
  if(reader)reader.SetAsLastSibling();
 }
 void Burst(Vector3 world,bool hit){
  var local=fx.InverseTransformPoint(world);
  Emit(hit?DuelCue.Hit:DuelCue.Tap,new Vector2(local.x+800,450-local.y),hit?Gold:Teal);
 }
}
}

namespace BattleSpiritsCrossover {
 public sealed partial class Arena {
  // RestoredZoom owns one high-resolution image per open inspector and releases
  // it on disable. Only the smaller print/art caches retain recently seen faces.
  const int WarmImages=12;
  readonly System.Collections.Generic.List<RawImage> artViews=new System.Collections.Generic.List<RawImage>();
  readonly System.Collections.Generic.HashSet<Texture2D> visibleArt=new System.Collections.Generic.HashSet<Texture2D>();
  readonly System.Collections.Generic.List<Texture2D> artHistory=new System.Collections.Generic.List<Texture2D>();
  readonly System.Collections.Generic.List<int> oldPrintKeys=new System.Collections.Generic.List<int>();
  readonly System.Collections.Generic.List<string> oldArtKeys=new System.Collections.Generic.List<string>();
  int trackedImages;
  bool flushArt;
  AsyncOperation unloadArt;
  void RememberArt(Texture2D t){
   if(!t||t==artSky||models.ContainsValue(t))return;
   int rank=artHistory.IndexOf(t);
   if(rank>=0&&!visibleArt.Contains(t))return;
   if(rank>=0)artHistory.RemoveAt(rank);
   artHistory.Add(t);
  }
  void LateUpdate(){
   // The reader lives above FX so a cut-in cannot obscure its text or controls.
   if(ReadingCard&&detailView.parent==root)detailView.SetParent(stage,false);
   if(!runtimeCanvas||bootFailed||busy||transitioning||modal||retiringDetail)return;
   if(!flushArt&&trackedImages==covers.Count+illustrations.Count)return;
   // Reuse traversal buffers only when the set changes, never every frame.
   runtimeCanvas.GetComponentsInChildren<RawImage>(false,artViews);
   foreach(var image in artViews)if(image&&image.texture is Texture2D texture)visibleArt.Add(texture);
   artViews.Clear();
   foreach(var texture in covers.Values)RememberArt(texture);
   foreach(var texture in illustrations.Values)RememberArt(texture);
   int keep=flushArt?0:WarmImages;
   int released=0;
   for(int i=artHistory.Count-1;i>=0;i--){
    var texture=artHistory[i];
    if(visibleArt.Contains(texture))continue;
    if(keep>0&&texture&&texture.width<3000&&texture.height<3000){keep--;continue;}
    foreach(var item in covers)if(item.Value==texture)oldPrintKeys.Add(item.Key);
    foreach(var item in illustrations)if(item.Value==texture)oldArtKeys.Add(item.Key);
    foreach(int id in oldPrintKeys)covers.Remove(id);
    foreach(string key in oldArtKeys)illustrations.Remove(key);
    oldPrintKeys.Clear();oldArtKeys.Clear();
    // Never destroy shared Resources assets or materials owned by a Spirit.
    if(texture&&decodedPrints.Remove(texture))Destroy(texture);
    artHistory.RemoveAt(i);released++;
   }
   visibleArt.Clear();
   if(flushArt&&released>=8&&(unloadArt==null||unloadArt.isDone))
    unloadArt=Resources.UnloadUnusedAssets();
   trackedImages=covers.Count+illustrations.Count;
   flushArt=false;
  }
 }
}
