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
  b.onClick.AddListener(()=>{if(busy||transitioning||Time.unscaledTime<freezeUntil)return;PlayCue(ClubCue.Click,.43f);Burst(t.position,false);action();});return pulse;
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
  if(!bootFailed&&page=="Edit"&&!busy&&!transitioning&&!modal)DeckShortcuts();
  if(bootFailed)GUI.Box(new Rect(20,20,Mathf.Min(580,Screen.width-40),88),
   "Cannot load the card set. Restore Data/pack/Catalog.json and restart.");
 }
 void Awake(){
  BeginSmoke();files=new ContentFiles();
  var cam=gameObject.AddComponent<Camera>();cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Color.black;
  gameObject.AddComponent<AudioListener>();audioOut=gameObject.AddComponent<AudioSource>();
  clickSample=Resources.Load<AudioClip>("BSC/Sfx/chipLay1");
  tick=Sound(970,.11f);boom=Sound(185,.47f);
  MusicInit();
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
  curtain=Node(fx,"Page reveal",U("Overlay/Curtain")).GetComponent<StageLines>();
  curtain.gameObject.SetActive(false);
  decks=new[]{Read(0),Read(1),Read(2),Read(3)};side=Mathf.Clamp(Get("side"),0,3);Inventory();
 }
 void OnDestroy(){
  if(smoke)Application.logMessageReceived-=WatchErrors;
  StopAllCoroutines();
  if(runtimeCanvas){
   // The screen-space Canvas is a scene root, not a child of the Arena.
   runtimeCanvas.gameObject.SetActive(false);
   Destroy(runtimeCanvas.gameObject);
  }
  ReleasePresentation();Silence();ReleasePlaymat();SpiritFigure.Release();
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
  if(hoverTip&&(!tipOwner||!tipOwner.isActiveAndEnabled||!tipOwner.hover))ClearHint();
  FitScreen();TickPlaymat();Mix();PerformanceTick();
  if(Time.unscaledTime<freezeUntil)return;
  if(smoke){SmokeStep();return;}
  if(transitioning)return;

#if ENABLE_INPUT_SYSTEM
  if(!busy && ((Mouse.current!=null && Mouse.current.rightButton.wasPressedThisFrame&&CanBackAt(Pointer()))||(Keyboard.current!=null && Keyboard.current.escapeKey.wasPressedThisFrame))){Back();return;}
#else
  if(!busy&&((Input.GetMouseButtonDown(1)&&CanBackAt(Pointer()))||Input.GetKeyDown(KeyCode.Escape))){Back();return;}
#endif
  if(viewing!=null){if(playing&&Time.unscaledTime>=advanceAt)Jump(frameIndex+1);return;}
  if(page=="Battle"&&!busy&&modal==null)BotTick();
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
  // Never discard a mandatory choice that is still awaiting a rules-engine answer.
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
  if(CloseDeskControl())return;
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
  if(relayLeg!=0&&n!="Battle"&&n!="Result"){
   side=relayLead;relayLeg=0;
  }
  resetStyle=n=="Customization";
  if(n!="Battle")quiz=null;
  if(n=="Edit")classic=false;
  Silence();
  if(n=="DeckEditor")decks[side]=Read(side);
  if(page=="Battle"&&n!="Battle")ClearEffects();
  bool changed=page!=n;page=n;born=Time.unscaledTime;focus=null;Refresh();
  if(changed)RevealPage();
 }
 void Refresh(){
  if(root!=null){root.gameObject.SetActive(false);Destroy(root.gameObject);}
  modal=returnToPause=returnToEffects=null;
  root=views.Mount(page=="Main"?"MainMenu":page,stage);fx.SetAsLastSibling();
  if(page!="Battle"){
   if(!glassSky)glassSky=Paint(128,72,(x,y)=>Color.Lerp(new Color32(11,18,32,204),new Color32(19,30,48,174),.55f*x+.45f*y));
   Tile(root,800,450,1600,900,White,glassSky);
  }
  if(page=="Main")Node(root,"Menu lights",U("MainMenu/Lights")).GetComponent<StageLines>().frozen=Get("backgroundQuality",1)==0;
  if(page=="DeckEditor")Node(root,"Deck panels",U("DeckEditor/Lights"));
  if(page=="Edit"&&classic)Node(root,"Collection panels",U("Edit/Lights"));
  if(page!="Battle"&&page!="Edit"&&page!="Main")Header();
  int room=page=="Shop"?4:page=="Result"?8:page=="Story"?11:page=="FreeBattle"?1:page=="Main"?3:
   page=="Customization"||page=="Battle"?Look("mat"):page=="Ranked"?6:page=="Edit"||page=="DeckEditor"?5:2;
  if(page!="Customization")SetPlaymat(room,page=="Battle");
  enteringPage=page!=drawnPage;drawnPage=page;
  switch(page){
   case "Main":Home();break;case "FreeBattle":Opponents();break;case "Story":Story();break;
   case "Customization":StylePanel(false,resetStyle);resetStyle=false;break;case "DeckEditor":Decks();break;case "Edit":if(classic)Edit();else Desk();break;
   case "Shop":Market();break;case "Battle":Board();break;case "Result":Result();break;
   case "Ranked":League();break;
  }
 }
 void Burst(Vector3 world,bool hit){
  var local=fx.InverseTransformPoint(world);
  Emit(hit?DuelCue.Hit:DuelCue.Tap,new Vector2(local.x+800,450-local.y),hit?Gold:Teal);
 }
}
}
