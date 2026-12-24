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
 Texture2D menuVignette;
 void Hero(int id){
  bool setback=page=="Result"&&!won;
  Color slate=new Color32(75,100,133,255);
  if(setback){
   Tile(root,800,501,1600,798,new Color32(13,21,38,191));
   Tile(root,353,469,824,798,new Color(.52f,.11f,.22f,.48f),glow);
  }
  Img(root,glow,U("Hero/Img_glow"),setback?slate:Teal);
  if(page!="Main"){
   Img(root,plate,U("Hero/Img_plate"),setback?slate:Teal);
   Img(root,plate,U("Hero/Img_plate__2"),Ink);
  }
  bool animate=!setback&&Get("backgroundQuality",1)!=0;
  if(page=="Main"&&animate)StartCoroutine(Wallpaper(root));
  if(page=="Main"){
   if(!menuVignette){
    menuVignette=Paint(384,216,(u,v)=>{
     float dx=(u-.27f)*1.76f,dy=v-.49f;
     float falloff=Mathf.SmoothStep(0,1,dx*dx+dy*dy);
     return new Color(.005f,.032f,.069f,.63f*falloff);
    });
    decodedPrints.Add(menuVignette);
   }
   Tile(root,800,450,1600,900,White,menuVignette);
   Tile(root,440,544,910,875,new Color(0,.91f,1,.39f),glow);
   Tile(root,310,297,520,466,new Color(1,.76f,.40f,.28f),glow);
   var dial=Tile(root,442,477,746,746,new Color(.24f,1,.98f,.28f),Gate()).rectTransform;
   dial.name="Toya gate";
   if(animate&&!smoke)StartCoroutine(TurnDial(dial));
   Tile(root,440,682,620,530,new Color(.15f,1,.93f,.64f),glow);
   // Twin narrow shoulder lights leave the face and menu column clear.
   for(int side=-1;side<=1;side+=2){
    var beam=Tile(root,442+side*202,528,137,652,new Color(.32f,1,.94f,.46f),glow);
    beam.rectTransform.localRotation=Quaternion.Euler(0,0,-side*12);
   }
  }
  bool useHero=page=="Main"&&id==4&&toya;
  var a=Img(root,useHero?toya:ExpressionFor(id,page=="Result"?(won?FaceMood.Victory:FaceMood.Defeat):FaceMood.Neutral),U("Hero/Img_id4toyaactorsid"));
  if(page=="Main"){
   var slot=U("MainMenu/Lead");
   slot.Place(a.rectTransform,slot.Height);
   var rim=EnsureUI<Shadow>(a);
   if(rim){
    rim.effectDistance=new Vector2(-3,1);
    rim.useGraphicAlpha=true;rim.effectColor=new Color(.36f,1,.95f,.7f);
   }
   if(!useHero)a.uvRect=new Rect(.16f,.355f,.68f,.645f);
  }else if(page=="Result"){
   PlaceUI(a.rectTransform,416,499,532,761);
   a.uvRect=new Rect(.16f,.355f,.68f,.645f);
  }
  if(id!=4&&page!="Main"&&page!="Result") {
   if(page!="FreeBattle"){Img(root,plate,U("Hero/Img_plate__3"),Ink);
   Txt(root,names[id],U("Hero/Txt_namesid"),Teal);}
  }
  StartCoroutine(Entrance(a));
  if(animate)for(int i=0;i<(detail==1?10:18);i++)StartCoroutine(Drift(Img(root,glow,U("Hero/Img_glow__2",w:i%4*6,h:i%4*6),i%2==0?White:Sky),i));
 }
 // Recap has installed all four actions. Keep their identities, callbacks
 // and match routing intact, including daily challenges and both relay legs.
 partial void FinishResultChrome(){
  // Keep callback identities stable for replays, league and daily rematches.
  var route=root.Find("NEXT");
  if(route&&route.TryGetComponent<MetalButton>(out var nav)&&nav.caption)nav.caption.text="RETURN";
  if(won)return;
  var slate=new Color32(140,164,195,255);
  var crimson=new Color32(205,62,92,255);
  var crest=Tile(root,380,710,554,108,new Color32(13,24,43,242),plate);
  crest.name="Defeat crest";
  Tile(root,380,657,496,2,slate);
  Tile(root,380,762,496,3,crimson);
  Tile(root,176,710,76,76,slate,Gate());
  Label(root,"REGROUP",417,690,355,38,slate,24,true);
  Label(root,"Try a new opening or tune your deck.",417,729,399,34,White,18);
  var retry=root.Find("REMATCH");
  if(retry&&retry.TryGetComponent<MetalButton>(out var frame)&&frame.caption){
   frame.caption.text="REMATCH";
   frame.trim=crimson;
   frame.Mark(false);
  }
  // Put the two recovery actions side by side.
  if(root.Find("EDIT DECK") is RectTransform edit)PlaceUI(edit,1007,762,206,52);
  if(root.Find("NEXT") is RectTransform nextButton)PlaceUI(nextButton,1232,762,218,52);
  var reward=root.Find("Txt_CHAMPION_18_XP_800_BC");
  if(reward&&reward.TryGetComponent<Text>(out var amount))amount.color=slate;
 }
 IEnumerator TurnDial(RectTransform dial){
  while(dial&&dial.gameObject.activeInHierarchy){
   dial.localRotation=Quaternion.Euler(0,0,Mathf.Repeat(Time.unscaledTime*3.6f,360));
   yield return null;
  }
 }
 IEnumerator Drift(RawImage g,int i){
  while(g!=null&&g.isActiveAndEnabled){
   float depth=(i%4)/3f;
   float t=Mathf.Repeat(Time.unscaledTime*(.065f+.058f*depth)+i*.347f,1);
   g.rectTransform.anchoredPosition=new Vector2(135+(i*7%18)*34+Mathf.Sin(t*6+i)*(28+depth*32),-860+t*710);
   g.transform.localScale=Vector3.one*(Mathf.Sin(t*Mathf.PI)*(.72f+.18f*Mathf.Sin(15*t+i)));yield return null;
  }
 }
 IEnumerator Entrance(RawImage pic){
  Vector2 target=pic.rectTransform.anchoredPosition;
  Color tone=page=="Result"&&!won?new Color32(181,198,218,255):White;
  for(float u=0;enteringPage&&u<1&&pic;u+=Time.unscaledDeltaTime/.20f){
   pic.rectTransform.anchoredPosition=target+Vector2.left*28*Mathf.Pow(1-u,3);
   pic.color=new Color(tone.r,tone.g,tone.b,Mathf.Clamp01(4*u));yield return null;
  }
  if(pic){pic.color=tone;pic.rectTransform.anchoredPosition=target;}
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
 void Guide(){GuideCards(Panel());}
 void Home(){
  Hero(avatar);
  Header();
  // Map the 1672 x 941 menu silhouette into the virtual 1600 x 900 canvas.
  void Entry(int row,string title,UiPart slot,System.Action act,Color stripe){
   var t=Btn(title,slot,act,row==0);
   PlaceUI(t,1204-2*row,226+106*row,558,92);
   if(!t.TryGetComponent<MetalButton>(out var metal)||!metal.caption)return;
   metal.trim=stripe;
   metal.caption.fontStyle=FontStyle.BoldAndItalic;
   metal.caption.fontSize=metal.caption.resizeTextMaxSize=46;
   metal.caption.rectTransform.offsetMin=new Vector2(49,5);
   metal.caption.rectTransform.offsetMax=new Vector2(-49,-5);
   StartCoroutine(Slide(t,row*.035f));
  }
  Entry(0,"STORY MODE",U("MainMenu/Btn_STORY_MODE"),()=>Open("Story"),Teal);
  Entry(1,"FREE BATTLE",U("MainMenu/Btn_FREE_BATTLE"),()=>Open("FreeBattle"),Teal);
  Entry(2,"LOCAL LEAGUE",U("MainMenu/Btn_LOCAL_LEAGUE"),()=>Open("Ranked"),Gold);
  Entry(3,"DECK BUILDER",U("MainMenu/Btn_DECK_BUILDER"),()=>Open("DeckEditor"),Teal);
  Entry(4,"CARD SHOP",U("MainMenu/Btn_CARD_SHOP"),()=>Open("Shop"),new Color32(214,236,66,255));
  Entry(5,"CUSTOMIZATION",U("MainMenu/Btn_CUSTOMIZATION"),()=>Open("Customization"),new Color32(255,122,9,255));
  GlassPane(root,800,863,1600,74);
  Tile(root,800,826,1600,1,White);
  Tile(root,1206,863,1,52,Border);
  Tile(root,800,898,1600,2,Teal);
  Tile(root,800,845,794,1,Border);
  Tile(root,211,845,366,1,Teal);
  KeyButton(root,"HOW TO PLAY",113,882,188,31,()=>LessonMenu(true));
  MusicButton();MilestoneHome();
  KeyButton(root,"REPLAYS",626,882,150,31,()=>ReplayLibrary());
  KeyButton(root,Get("voice",1)==1?"VOICE ON":"VOICE OFF",798,882,164,31,()=>{Set("voice",1-Get("voice",1));Refresh();});
  KeyButton(root,PresentationLabel,1046,882,304,31,()=>{CyclePresentation();Refresh();});
  MouseLegend(1228,true);MouseLegend(1410,false);
 }
 void Opponents(){
  OpponentPresentation();
 }
 void Dialogue(int index)=>StoryConversation(index);
 void Story(){
  StoryPresentation();
 }
 Color Mat(int n)=>Color.Lerp(Ink,MatColor(n),.24f);
 RectTransform Panel(){
  if(modal)Close();
  ClearUiSelection();
  if(fadingShade){fadingShade.gameObject.SetActive(false);Destroy(fadingShade.gameObject);fadingShade=null;}
  modal=views.Mount("Modal",root);
  modalShade=Box(modal,U("Modal/Box"),new Color(0,.025f,.05f,.91f));
  modalShade.raycastTarget=true;
  if(!smoke)StartCoroutine(DimPanel(modal,modalShade,true));
  GlassRim(modal,800,450,1598,898);
  if(!choosing)GlassBack(modal,Back);
  return modal;
 }
 RawImage modalShade,fadingShade;
 static void ClearUiSelection(){
  var events=UnityEngine.EventSystems.EventSystem.current;
  if(events&&!events.alreadySelecting&&events.currentSelectedGameObject)events.SetSelectedGameObject(null);
 }
 IEnumerator DimPanel(RectTransform panel,RawImage shade,bool opening){
  float start=opening?0:shade.canvasRenderer.GetAlpha();
  for(float t=0;t<1;t+=Time.unscaledDeltaTime/(opening?.14f:.095f)){
   if(!shade||!shade.isActiveAndEnabled)yield break;
   if(opening){
    // The reader supplies its own full-panel transition and custom backdrop tint.
    if(panel!=modal)yield break;
    if(panel==detailView){shade.canvasRenderer.SetAlpha(1);yield break;}
   }else if(shade!=fadingShade)yield break;
   float q=1-t;
   shade.canvasRenderer.SetAlpha(opening?1-q*q*q:start*q*q*q);
   yield return null;
  }
  if(!shade)yield break;
  if(opening){if(panel==modal)shade.canvasRenderer.SetAlpha(1);}
  else if(shade==fadingShade){fadingShade=null;Destroy(shade.gameObject);}
 }
 void ResetModalState(){
  RevertDisplay();
  displayPanel=resolutionList=null;secondsLeft=null;revertAt=0;
  if(soundRoomOpen)ExitSoundRoom();
 }
 void Close(){
  ResetModalState();
  returnToPause=returnToEffects=null;
  if(!modal)return;
  ClearUiSelection();
  if(!smoke&&modal!=detailView&&modalShade&&modalShade.transform.parent==modal&&root&&
     modalShade.transform.childCount==0&&!modalShade.TryGetComponent<Button>(out _)){
   // Retire only the tint. Controls and the full-screen click shield die now.
   fadingShade=modalShade;fadingShade.raycastTarget=false;
   fadingShade.transform.SetParent(root,false);
   StartCoroutine(DimPanel(modal,fadingShade,false));
  }
  modalShade=null;
  StopCinema();modal.gameObject.SetActive(false);Destroy(modal.gameObject);modal=null;
  if(page=="Edit")SetPlaymat(5,false);
 }
}
}
