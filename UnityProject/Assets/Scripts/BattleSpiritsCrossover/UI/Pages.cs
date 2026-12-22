using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Linq;
namespace BattleSpiritsCrossover {
public sealed partial class Arena {
 int enemy,chapter,tab,pack;
 int Rival=>rivalDecks[enemy];
 bool story;
 RectTransform modal;
 Rect UV(Texture2D t,float x,float y,float w,float h)=>new Rect(x/t.width,1-(y+h)/t.height,w/t.width,h/t.height);
 void Hero(int id){
  Img(root,glow,U("Hero/Img_glow"),Teal);
  if(page!="Main"){
   Img(root,plate,U("Hero/Img_plate"),Teal);
   Img(root,plate,U("Hero/Img_plate__2"),Ink);
  }
  bool animate=Get("backgroundQuality",1)!=0;
  if(page=="Main"&&animate)StartCoroutine(Wallpaper(root));
  if(page=="Main"){
   Tile(root,440,544,910,875,new Color(0,.97f,1,.6f),glow);
  }
  bool useHero=page=="Main"&&id==4&&toya;
  var a=Img(root,useHero?toya:actors[id],U("Hero/Img_id4toyaactorsid"));
  if(page=="Main"){
   var slot=U("MainMenu/Lead");
   slot.Place(a.rectTransform,slot.Height);
   if(!useHero)a.uvRect=new Rect(.17f,.34f,.66f,.66f);
  }
  if(id!=4&&page!="Main") {
   if(page!="FreeBattle"){Img(root,plate,U("Hero/Img_plate__3"),Ink);
   Txt(root,names[id],U("Hero/Txt_namesid"),Teal);}
  }
  StartCoroutine(Entrance(a));
  if(animate)for(int i=0;i<18;i++)StartCoroutine(Drift(Img(root,glow,U("Hero/Img_glow__2",w:i%4*6,h:i%4*6),i%2==0?White:Sky),i));
 }
 IEnumerator Drift(RawImage g,int i){
  while(g!=null&&g.isActiveAndEnabled){
   float t=(Time.unscaledTime*(.14f+.01f*(i%7))+i*.347f)%1;
   g.rectTransform.anchoredPosition=new Vector2(135+i*34+Mathf.Sin(t*6+i)*64,-860+t*710);
   g.transform.localScale=Vector3.one*Mathf.Sin(t*Mathf.PI);yield return null;
  }
 }
 IEnumerator Entrance(RawImage pic){
  Vector2 target=pic.rectTransform.anchoredPosition;
  for(float u=0;enteringPage&&u<1&&pic;u+=Time.unscaledDeltaTime/.20f){
   pic.rectTransform.anchoredPosition=target+Vector2.left*92*Mathf.Pow(1-u,3);
   pic.color=new Color(1,1,1,Mathf.Clamp01(4*u));yield return null;
  }
  if(pic!=null){pic.color=White;pic.rectTransform.anchoredPosition=target;}
  if(Get("backgroundQuality",1)==0)yield break;
  var offset=Vector2.zero;
  while(pic&&page=="Main"&&pic.isActiveAndEnabled){
   var pt=StagePointer();
   var aim=new Vector2(Mathf.Clamp((pt.x-800)*.008f,-6,6),Mathf.Clamp((450-pt.y)*.008f,-3,3));
   offset=Vector2.Lerp(offset,aim,1-Mathf.Exp(-9*Time.unscaledDeltaTime));
   float rise=Mathf.Sin(Time.unscaledTime*1.35f);
   pic.rectTransform.anchoredPosition=target+offset+Vector2.up*(1.6f*rise);
   pic.transform.localScale=new Vector3(1,1+.004f*rise,1);
   yield return null;
  }
 }
 bool league;
 Texture2D starBadge;
 void EnsureStar(){
  if(!starBadge)starBadge=Paint(96,96,(u,v)=>{
   float x=u*2-1,z=v*2-1,sector=2*Mathf.PI/5;
   float a=Mathf.Abs(Mathf.Repeat(Mathf.Atan2(x,z)+sector*.5f,sector)-sector*.5f);
   float r=Mathf.Sqrt(x*x+z*z);
   float edge=.96f/(Mathf.Cos(a)+2.75f*Mathf.Sin(a));
   return new Color(1,1,1,Mathf.Clamp01((edge-r)*60+.5f));
  });
 }
 void Stars(int center,int y,int count,int size){
  EnsureStar();
  for(int j=0;j<5;j++)Tile(root,center+(j-2)*(size+5),y,size,size,
   j<Mathf.Clamp(count,1,5)?Gold:new Color(.29f,.33f,.43f),starBadge);
 }
 void League(){
  LeaguePresentation();
 }
 void Guide(){
  var p=Panel();
  Txt(p,"HOW TO PLAY",U("Guide/Txt_HOW_TO_PLAY"),Gold);
  string[] lessons={
   "START    /    Begin with 5 Life, 4 cores and 4 cards. Lose at 0 Life or with an empty deck at Start.",
   "MAIN    /    Select a hand card. PLAY pays its reduced cost and minimum cores. A Nexus can start at zero.",
   "CORES    /    Select a permanent. Add or return a core. Removing the last sustaining core depletes a Spirit.",
   "ATTACK    /    After turn one, enter Attack Step. Select a ready Spirit, then ATTACK.",
   "FLASH    /    Defender acts first. Use an eligible Magic card or pass. Two consecutive passes close a window.",
   "BLOCK    /    Choose a blocker, then Confirm Block. Equal BP destroys both. Take Hit costs Life.",
   "INSPECT    /    Select once to preview, twice to zoom. Right click a card for a quick view. SKIP declines optional Club+ effects."
  };
  for(int i=0;i<lessons.Length;i++){
   Img(p,plate,U("Guide/Img_plate",y:i*87),new Color(.02f,.21f,.24f));
   Txt(p,lessons[i],U("Guide/Txt_lessonsi",y:i*87));
  }
 }
 void Home(){
  Hero(avatar);
  Header();
  // Map the 1672 x 941 menu silhouette into the virtual 1600 x 900 canvas.
  void Entry(int row,string title,UiPart slot,System.Action act,Color stripe){
   var t=Btn(title,slot,act,row==0);
   PlaceUI(t,1204-2*row,226+106*row,558,92);
   var metal=t.GetComponent<MetalButton>();
   metal.trim=stripe;
   metal.caption.fontStyle=FontStyle.BoldAndItalic;
   metal.caption.fontSize=metal.caption.resizeTextMaxSize=46;
   metal.caption.rectTransform.offsetMin=new Vector2(49,5);
   metal.caption.rectTransform.offsetMax=new Vector2(-49,-5);
   StartCoroutine(Slide(t,row*.05f));
  }
  Entry(0,"STORY MODE",U("MainMenu/Btn_STORY_MODE"),()=>Open("Story"),Teal);
  Entry(1,"FREE BATTLE",U("MainMenu/Btn_FREE_BATTLE"),()=>Open("FreeBattle"),Teal);
  Entry(2,"LOCAL LEAGUE",U("MainMenu/Btn_LOCAL_LEAGUE"),()=>Open("Ranked"),Gold);
  Entry(3,"DECK BUILDER",U("MainMenu/Btn_DECK_BUILDER"),()=>Open("DeckEditor"),Teal);
  Entry(4,"CARD SHOP",U("MainMenu/Btn_CARD_SHOP"),()=>Open("Shop"),new Color32(214,236,66,255));
  Entry(5,"CUSTOMIZATION",U("MainMenu/Btn_CUSTOMIZATION"),()=>Open("Customization"),new Color32(255,122,9,255));
  Tile(root,800,863,1600,74,new Color(0,0,0,.67f));
  Tile(root,800,826,1600,3,White);
  Tile(root,800,898,1600,2,Teal);
  Label(root,"BATTLE SPIRITS   /   CROSSOVER",203,845,380,30,Teal,16,true);
  KeyButton(root,"HOW TO PLAY",113,882,188,31,()=>LessonMenu(true));
  MusicButton();
  KeyButton(root,"REPLAYS",626,882,150,31,()=>ReplayLibrary());
  KeyButton(root,Get("voice",1)==1?"VOICE ON":"VOICE OFF",798,882,164,31,()=>{Set("voice",1-Get("voice",1));Refresh();});
  KeyButton(root,PresentationLabel,1046,882,304,31,()=>{CyclePresentation();Refresh();});
  MouseLegend(1228,true);MouseLegend(1410,false);
 }
 void Opponents(){
  OpponentPresentation();
 }
 void Dialogue(int index){
  Close();
  if(index==3){enemy=chapter;Launch(true);return;}
  string[][] dialogue={
   new[]{"Everyone remembers their first draw. I remember what I kept back.","One fighter for the attack, one to protect my last Life?","Exactly. See if you can keep your nerve when the field fills up."},
   new[]{"Hime told me you plan a turn ahead. Try planning for two.","You saved cores for a Flash. I saw you pass.","A pass is only the end if you pass too. Shall we?"},
   new[]{"The Cross Grand Prix started at one table in this shop.","I always wondered whose name would go on it next.","Only one way to find out. Show me your strongest deck."}
  };
  var p=Panel();int who=index==1?(avatar==chapter?4:avatar):chapter;
  StoryBackdrop(p,who);
  var speakerImage=Img(p,actors[who],U("Dialogue/Img_actorswho"));
  StartCoroutine(PreviewIn(speakerImage.rectTransform));
  Glass(p,800,801,1558,158);
  Heading(p,names[who],188,722,264);
  Label(p,dialogue[chapter][index],681,808,1206,101,White,22).alignment=TextAnchor.MiddleLeft;
  var skip=Tile(p,800,410,1540,745,Color.clear);
  skip.raycastTarget=true;skip.gameObject.AddComponent<Button>().onClick.AddListener(()=>Dialogue(index+1));
  p.Find("BACK").gameObject.SetActive(false);
  ActionKey(p,"SKIP",1420,65,225,()=>Dialogue(3));
  KeyButton(p,index==2?"DUEL":"NEXT",1420,819,222,51,()=>Dialogue(index+1),true);
 }
 void Story(){
  StoryPresentation();
 }
 Color Mat(int n)=>new[]{new Color(.075f,.087f,.11f),new Color(.017f,.22f,.21f),new Color(.22f,.04f,.11f),new Color(.07f,.09f,.28f)}[n%4];
 RectTransform Panel(){
  modal=views.Mount("Modal",root);
  Box(modal,U("Modal/Box"),new Color(0,.025f,.05f,.94f)).raycastTarget=true;
  if(!choosing)Btn("BACK",U("Modal/Btn_BACK"),()=>{CancelPayment();Close();},false,modal);return modal;
 }
 void Close(){if(modal!=null){StopCinema();modal.gameObject.SetActive(false);Destroy(modal.gameObject);modal=null;if(page=="Edit")SetPlaymat(5,false);}}
}
}
