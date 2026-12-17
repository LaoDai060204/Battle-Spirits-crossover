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
 static readonly Color Teal=new Color(.03f,.96f,.89f), Gold=new Color(1,.83f,.19f),Ink=new Color(.018f,.06f,.088f),White=Color.white, Red=new Color(1,.28f,.22f);
 RectTransform stage,root,fx;
 Font font;
 Texture2D plate,glow,back,skins,toya;
 AudioSource audioOut;
 AudioClip tick,boom;
 Catalog db;
 Texture2D[] actors=new Texture2D[6];
 string page;
 float born;
 bool busy;
 string[] names={"HIME","REI","SHION","AKUTO","TOYA","MIYABI"};
 int Get(string key,int def=0)=>PlayerPrefs.GetInt("club1."+key,def);
 void Set(string key,int v){PlayerPrefs.SetInt("club1."+key,v);PlayerPrefs.Save();}
 int avatar=>Get("avatar",4);
 int bc=>Get("bc",3000);
 int gold=>Get("gold",300000);
 RectTransform Node(Transform p,string label,float x,float y,float w,float h){
  var t=new GameObject(label,typeof(RectTransform)).GetComponent<RectTransform>();
  t.SetParent(p,false);t.anchorMin=t.anchorMax=new Vector2(0,1);
  t.sizeDelta=new Vector2(w,h);t.anchoredPosition=new Vector2(x+w/2,-y-h/2);return t;
 }
 RawImage Img(Transform p,Texture texture,float x,float y,float w,float h,Color? tint=null){
  var g=Node(p,"Layer",x,y,w,h).gameObject.AddComponent<RawImage>();
  g.texture=texture;g.color=tint??White;g.raycastTarget=false;return g;
 }
 RawImage Box(Transform p,float x,float y,float w,float h,Color color)=>Img(p,Texture2D.whiteTexture,x,y,w,h,color);
 Text Txt(Transform p,string s,float x,float y,float w,float h,int size,Color? c=null,FontStyle fs=FontStyle.Bold){
  var t=Node(p,"Label",x,y,w,h).gameObject.AddComponent<Text>();
  t.font=font;t.text=s;t.fontSize=size;t.alignment=TextAnchor.MiddleCenter;t.fontStyle=fs;t.color=c??White;
  t.supportRichText=false;t.resizeTextForBestFit=true;t.resizeTextMinSize=Math.Min(size,10);t.resizeTextMaxSize=size;t.raycastTarget=false;return t;
 }
 Pulse Bind(RectTransform t,RawImage g,Action action,bool card=false){
  g.raycastTarget=true;
  var b=t.gameObject.AddComponent<Button>();b.targetGraphic=g;b.transition=Selectable.Transition.None;
  b.navigation=new Navigation{mode=Navigation.Mode.None};
  var pulse=t.gameObject.AddComponent<Pulse>();pulse.rim=g;pulse.idle=g.color;pulse.card=card;
  pulse.onHover=()=>audioOut.PlayOneShot(tick,.16f);
  b.onClick.AddListener(()=>{if(busy)return;audioOut.PlayOneShot(tick,.75f);Burst(t.position,false);action();});return pulse;
 }
 RectTransform Btn(string label,float x,float y,float w,float h,Action act,bool accent=false,Transform parent=null){
  var t=Node(parent??root,label,x,y,w,h);
  var rim=Img(t,plate,0,0,w,h,accent?Gold:Teal);
  Img(t,plate,5,3,w-10,h-6,accent?new Color(.32f,.19f,.01f):Ink);
  Img(t,plate,12,5,w-24,h*.38f,new Color(1,1,1,.075f));
  if(w>=400&&h>=72){
   Img(t,plate,w*.082f,6,9,h-12,accent?Gold:Teal).rectTransform.localRotation=Quaternion.Euler(0,0,-29);
   Img(t,plate,w*.914f-9,6,9,h-12,accent?Gold:Teal).rectTransform.localRotation=Quaternion.Euler(0,0,-29);
  }
  Txt(t,label,w*.08f,1,w*.84f,h-2,(int)(h*.53f),accent?Gold:White,FontStyle.BoldAndItalic);
  Bind(t,rim,act);return t;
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
 void Awake(){
  var cam=gameObject.AddComponent<Camera>();cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Color.black;
  gameObject.AddComponent<AudioListener>();audioOut=gameObject.AddComponent<AudioSource>();
  tick=Sound(970,.11f);boom=Sound(185,.47f);
  MusicInit();
  var canvas=new GameObject("Crossover",typeof(RectTransform),typeof(Canvas),typeof(GraphicRaycaster)).GetComponent<Canvas>();
  canvas.renderMode=RenderMode.ScreenSpaceOverlay;
  stage=Node(canvas.transform,"Viewport",0,0,1600,900);stage.anchorMin=stage.anchorMax=new Vector2(.5f,.5f);stage.anchoredPosition=Vector2.zero;stage.gameObject.AddComponent<RectMask2D>();
#if ENABLE_INPUT_SYSTEM
  new GameObject("Event System",typeof(EventSystem),typeof(InputSystemUIInputModule));
#else
  new GameObject("Event System",typeof(EventSystem),typeof(StandaloneInputModule));
#endif
  font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
  db=JsonUtility.FromJson<Catalog>(Resources.Load<TextAsset>("BSC/Catalog").text);
  Texture2D Load(string n)=>Resources.Load<Texture2D>("BSC/"+n);
  skins=Load("Skins");toya=Load("Hero");
  string[] files={"Hime","Rei","Shion","Akuto","Toya","Miyabi"};
  for(int i=0;i<6;i++)actors[i]=Load("Actors/"+files[i]);
  plate=Paint(384,96,(x,y)=>x<.105f*y||x>.895f+.105f*y?Color.clear:new Color(.78f+.22f*y,.78f+.22f*y,1,1));
  glow=Paint(128,128,(x,y)=>new Color(1,1,1,Mathf.Pow(Mathf.Max(0,1-2*Vector2.Distance(new Vector2(x,y),Vector2.one*.5f)),3)));
  back=Paint(800,450,(x,y)=>{
   float a=x*7+y*2.2f,b=x*7-y*2.2f;
   float f=.5f+.25f*Mathf.Sin(Mathf.Floor(a)*4+Mathf.Floor(b)*7)+.2f*y;
   return Color.Lerp(new Color(.005f,.042f,.085f),new Color(.008f,.32f,.36f),f*(1.1f-x*.7f));});
  fx=Node(stage,"FX",0,0,1600,900);
  decks=new[]{Read(0),Read(1),Read(2),Read(3)};side=Get("side");
 }
 void OnDestroy(){foreach(var clip in tracks)if(clip!=null)Destroy(clip);ReleaseMotion();foreach(UnityEngine.Object o in new UnityEngine.Object[]{back,plate,glow,tick,boom})if(o!=null)Destroy(o);}
 void Start(){Open("Main");}
 void Update(){
  Animate();Mix();
  stage.localScale=Vector3.one*Mathf.Min(Screen.width/1600f,Screen.height/900f);
#if ENABLE_INPUT_SYSTEM
  if(!busy && ((Mouse.current!=null && Mouse.current.rightButton.wasPressedThisFrame)||(Keyboard.current!=null && Keyboard.current.escapeKey.wasPressedThisFrame)))Back();
#else
  if(!busy&&(Input.GetMouseButtonDown(1)||Input.GetKeyDown(KeyCode.Escape)))Back();
#endif
  if(page=="Battle"&&!busy&&modal==null)BotTick();
 }
 void Back(){
  if(modal!=null){Close();return;}
  if(page=="Battle"){if(focus!=null){focus=null;Refresh();}else Pause();return;}
  if(page=="Edit"){decks[side]=Read(side);Open("DeckEditor");return;}
  if(page!="Main")Open("Main");
 }
 void Open(string n){
  if(n=="DeckEditor")decks[side]=Read(side);
  page=n;born=Time.unscaledTime;focus=null;Refresh();
 }
 void Refresh(){
  if(root!=null){root.gameObject.SetActive(false);Destroy(root.gameObject);}
  modal=null;
  root=Node(stage,page,0,0,1600,900);fx.SetAsLastSibling();
  Img(root,back,0,0,1600,900);
  for(int k=0;k<7;k++){
   var band=Img(root,plate,35+k*256,42,8,880,new Color(.29f,1,1,.08f));
   band.rectTransform.localRotation=Quaternion.Euler(0,0,-31);
  }
  Box(root,0,0,1600,4,Teal);Box(root,0,895,1600,5,Teal);
  if(page!="Battle"&&page!="Edit"){
   Img(root,plate,-70,24,745,86,Teal);Img(root,plate,-73,29,734,76,Ink);
   Portrait(root,avatar,41,31,76,71);
   Txt(root,names[avatar]+"    /    D"+Math.Max(1,5-Get("xp")/100),130,32,340,66,32);
   Img(root,plate,1190,22,386,80,Teal);Img(root,plate,1195,26,376,72,Ink);
   Txt(root,bc+" BC   /   "+gold+" G",1210,31,346,60,26,Gold);
   if(page!="Main"&&page!="Result")Btn("BACK",1340,824,223,54,Back);
  }
  if(page!="Battle"){
   int room=page=="Shop"?4:page=="Result"?8:page=="Story"?11:page=="FreeBattle"?1:
    page=="Customization"?Get("mat"):page=="Ranked"?6:page=="Edit"||page=="DeckEditor"?5:2;
   SetMotion(room,.85f);
   if(player!=null)player.Layer.transform.SetSiblingIndex(1);
  }
  switch(page){
   case "Main":Home();break;case "FreeBattle":Opponents();break;case "Story":Story();break;
   case "Customization":Customize();break;case "DeckEditor":Decks();break;case "Edit":Edit();break;
   case "Shop":Shop();break;case "Battle":Board();break;case "Result":Result();break;
   case "Ranked":League();break;
  }
 }
 void Burst(Vector3 world,bool hit){
  var local=fx.InverseTransformPoint(world);
  StartCoroutine(Sparks(new Vector2(local.x+800,450-local.y),hit));
 }
 IEnumerator Sparks(Vector2 p,bool hit){
  int n=hit?24:10;
  var group=Node(fx,"Burst",p.x,p.y,1,1);
  var halo=Img(group,glow,-160,-160,320,320,hit?Gold:Teal);
  var shards=new RawImage[n];
  for(int i=0;i<n;i++){
   shards[i]=Box(group,0,0,hit?32:12,3,i%3==0?White:hit?Gold:Teal);
   shards[i].transform.localRotation=Quaternion.Euler(0,0,i*360f/n);
  }
  for(float u=0;u<1;u+=Time.unscaledDeltaTime/(hit ? 0.54f:.33f)){
   halo.transform.localScale=Vector3.one*(1-u);
   for(int i=0;i<n;i++){
    float angle=6.283f*i/n;
    shards[i].rectTransform.anchoredPosition=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*(hit?180:75)*(2*u-u*u)*(.7f+.15f*(i%3));
    shards[i].transform.localScale=Vector3.one*(1-u);
   }yield return null;
  }Destroy(group.gameObject);
 }
}
}
