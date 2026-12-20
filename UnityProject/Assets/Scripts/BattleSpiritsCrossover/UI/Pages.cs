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
  if(page=="Main" && Get("backgroundQuality",1)!=0)StartCoroutine(Wallpaper(root));
  if(page=="Main"){
   var orbit=Tile(root,386,470,684,684,new Color(.54f,.25f,1,.44f),Gate());
   StartCoroutine(Spin(orbit.rectTransform));
  }
  var a=Img(root,actors[id],U("Hero/Img_id4toyaactorsid"));
  if(page=="Main"){
   var slot=U("MainMenu/Lead");
   slot.Place(a.rectTransform,slot.Height);
   a.uvRect=new Rect(.06f,.24f,.88f,.76f);
  }
  if(id!=4) {
   if(page!="FreeBattle"){Img(root,plate,U("Hero/Img_plate__3"),Ink);
   Txt(root,names[id],U("Hero/Txt_namesid"),Teal);}
  }
  StartCoroutine(Entrance(a));
  for(int i=0;i<25;i++)StartCoroutine(Drift(Img(root,glow,U("Hero/Img_glow__2",w:i%4*6,h:i%4*6),i%2==0?Gold:Teal),i));
 }
 IEnumerator Drift(RawImage g,int i){
  while(g!=null&&g.isActiveAndEnabled){
   float t=(Time.unscaledTime*(.14f+.01f*(i%7))+i*.347f)%1;
   g.rectTransform.anchoredPosition=new Vector2(70+i*23+Mathf.Sin(t*6+i)*64,-860+t*710);
   g.transform.localScale=Vector3.one*Mathf.Sin(t*Mathf.PI);yield return null;
  }
 }
 IEnumerator Spin(RectTransform disc){
  while(disc&&disc.gameObject.activeInHierarchy){disc.localRotation=Quaternion.Euler(0,0,Time.unscaledTime*6);yield return null;}
 }
 IEnumerator Entrance(RawImage pic){
  Vector2 target=pic.rectTransform.anchoredPosition;
  for(float u=0;u<1&&pic!=null;u+=Time.unscaledDeltaTime*2.8f){
   pic.rectTransform.anchoredPosition=target+Vector2.left*275*Mathf.Pow(1-u,3);
   pic.color=new Color(1,1,1,Mathf.Clamp01(4*u));yield return null;
  }
  if(pic!=null){pic.color=White;pic.rectTransform.anchoredPosition=target;}
  while(pic&&page=="Main"&&pic.isActiveAndEnabled){
   var pt=StagePointer();
   pic.rectTransform.anchoredPosition=target+new Vector2((pt.x-800)*.012f,(450-pt.y)*.012f+3*Mathf.Sin(Time.unscaledTime*1.8f));
   pic.transform.localScale=new Vector3(1,1+.005f*Mathf.Sin(Time.unscaledTime*1.8f),1);
   yield return null;
  }
 }
 IEnumerator Slide(RectTransform t,float lag){
  Vector2 dest=t.anchoredPosition;
  for(float f=-lag;f<1&&t!=null;f+=Time.unscaledDeltaTime*3.7f){
   t.anchoredPosition=dest+Vector2.right*930*Mathf.Pow(1-Mathf.Max(0,f),3);yield return null;
  }if(t!=null)t.anchoredPosition=dest;
  if(!t)yield break;
  var metal=t.GetComponent<MetalButton>();
  while(t&&t.gameObject.activeInHierarchy){
   t.anchoredPosition=Vector2.Lerp(t.anchoredPosition,dest+Vector2.left*(metal.accent?12:0),Time.unscaledDeltaTime*15);
   yield return null;
  }
 }
 bool league;
 Texture2D starBadge;
 void Stars(int center,int y,int count,int size){
  if(!starBadge)starBadge=Paint(96,96,(u,v)=>{
   float x=u*2-1,z=v*2-1,sector=2*Mathf.PI/5;
   float a=Mathf.Abs(Mathf.Repeat(Mathf.Atan2(x,z)+sector*.5f,sector)-sector*.5f);
   float r=Mathf.Sqrt(x*x+z*z);
   float edge=.96f/(Mathf.Cos(a)+2.75f*Mathf.Sin(a));
   return new Color(1,1,1,Mathf.Clamp01((edge-r)*60+.5f));
  });
  for(int j=0;j<5;j++)Tile(root,center+(j-2)*(size+5),y,size,size,
   j<Mathf.Clamp(count,1,5)?Gold:new Color(.29f,.33f,.43f),starBadge);
 }
 void League(){
  if(Get("stage")==5)ActionKey(root,"TAG FINAL",1416,722,238,TagMenu);
  int round=Mathf.Clamp(Get("stage"),0,5);
  Txt(root,"LOCAL LEAGUE    /    SEASON "+(1+Get("cups")),U("Ranked/Txt_LOCAL_LEAGUE_SEASON"),Gold);
  Txt(root,"WIN   +3,000 G   +200 BC   +1 PACK      /      FINAL   +600 BC   +SLEEVE",U("Ranked/Txt_Six_CPU_rivals_A_loss_keep"));
  for(int i=0;i<6;i++){
   float x=95+i*237;
   Box(root,U("Ranked/Box",x:x),i==round?Gold:i<round?Teal:Ink);
   Box(root,U("Ranked/Box__2",x:x+4),Ink);
   Portrait(root,i,U("Ranked/Portrait",x:x+20));
   Txt(root,names[i],U("Ranked/Txt_namesi",x:x));
   Txt(root,i<round?"CLEARED":i==round?"UP NEXT":"ROUND "+(i+1),U("Ranked/Txt_CLEARED",x:x),i==round?Gold:Teal);
  }
  for(int i=0;i<6;i++){
   int k=i;var bot=Profile(i);
   int cx=203+i*237;
   Tile(root,cx,310,214,43,Ink);
   MediaLabel(root,new[]{"AGGRO","MID GUARD","REMOVAL","SOUL RAMP","TEMPO","TACTICAL"}[i],cx+15,310,165,38,Teal);
   Tile(root,cx-77,310,26,26,tones[rivalDecks[i]],Gate());
   MediaLabel(root,new[]{"A","G","C","R","T","B"}[i],cx-77,310,20,21,White);
   SleeveIcon(root,cx+78,456,39,new[]{5,1,2,6,3,4}[i]);
   Tile(root,cx,492,176,34,Ink);
   Stars(cx,492,bot.stars,24);
   if(i<round||Get("cups")>0)ActionKey(root,"REPLAY +G",203+i*237,645,210,()=>{enemy=k;Launch(false,false,true);});
  }
  Btn(Title(side)+"  >",U("Ranked/Btn"),Swap);
  Btn("PLAY ROUND "+(round+1),U("Ranked/Btn_PLAY_ROUND"),()=>{enemy=round;Launch(false,true);},true);
  Txt(root,"TROPHIES  "+Get("cups")+"     /     WINS  "+Get("wins")+"     /     LOSSES  "+Get("losses"),U("Ranked/Txt_TROPHIES"),Teal);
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
  var logo=Txt(root,"BATTLE SPIRITS   /   CROSSOVER",U("MainMenu/Txt_BATTLE_SPIRITS_CROSSO"),White);
  PlaceUI(logo.rectTransform,1180,137,725,56);logo.fontSize=41;logo.resizeTextForBestFit=true;logo.resizeTextMaxSize=41;
  MouseLegend(72,true);MouseLegend(235,false);
  StartCoroutine(Slide(Btn("STORY MODE",U("MainMenu/Btn_STORY_MODE"),()=>Open("Story"),true),0*.22f));
  StartCoroutine(Slide(Btn("FREE BATTLE",U("MainMenu/Btn_FREE_BATTLE"),()=>Open("FreeBattle"),false),1*.22f));
  StartCoroutine(Slide(Btn("LOCAL LEAGUE",U("MainMenu/Btn_LOCAL_LEAGUE"),()=>Open("Ranked"),false),2*.22f));
  StartCoroutine(Slide(Btn("DECK BUILDER",U("MainMenu/Btn_DECK_BUILDER"),()=>Open("DeckEditor"),false),3*.22f));
  StartCoroutine(Slide(Btn("CARD SHOP",U("MainMenu/Btn_CARD_SHOP"),()=>Open("Shop"),false),4*.22f));
  StartCoroutine(Slide(Btn("CUSTOMIZATION",U("MainMenu/Btn_CUSTOMIZATION"),()=>Open("Customization"),false),5*.22f));
  Box(root,U("MainMenu/Box"),Ink);
  Btn("HOW TO PLAY",U("MainMenu/Btn_HOW_TO_PLAY"),()=>LessonMenu(true));
  MusicButton();
  ActionKey(root,"REPLAYS",820,860,230,()=>ReplayLibrary(),true);
  ActionKey(root,Get("voice",1)==1?"VOICE ON":"VOICE OFF",1080,860,240,()=>{Set("voice",1-Get("voice",1));Refresh();});
  ActionKey(root,PresentationLabel,1390,860,340,()=>{CyclePresentation();Refresh();});
 }
 void Opponents(){
  Hero(enemy);
  Txt(root,"FREE BATTLE    /    SELECT OPPONENT",U("FreeBattle/Txt_FREE_BATTLE_SELECT"),Teal);
  for(int i=0;i<6;i++){
   int k=i;float x=663+295*(i%3),y=204+244*(i/3);
   var t=Btn("",U("FreeBattle/Btn",x:x,y:y),()=>{enemy=k;Refresh();},i==enemy);
   Portrait(t,i,U("FreeBattle/Portrait"));Txt(t,names[i],U("FreeBattle/Txt_namesi"),i==enemy?Gold:White);
  }
  Img(root,plate,U("FreeBattle/Img_plate"),Ink);
  Tile(root,327,703,500,44,Ink);
  MediaLabel(root,Profile(enemy).name.ToUpperInvariant(),222,703,245,39,Gold);
  Stars(431,703,Profile(enemy).stars,26);
  Txt(root,names[enemy]+"    /    "+Title(Rival),U("FreeBattle/Txt"),Gold);
  Btn(Title(side)+"  >",U("FreeBattle/Btn__2"),Swap);
  Btn("START BATTLE",U("FreeBattle/Btn_START_BATTLE"),()=>Launch(false),true);
  Btn(Get("clubPlus")==1?"RULES   /   CLUB+":"RULES   /   STANDARD",U("FreeBattle/Btn_clubPlus"),()=>{Set("clubPlus",1-Get("clubPlus"));Refresh();},Get("clubPlus")==1);
  Btn(Get("expert",1)==1?"CPU   /   TACTICAL":"CPU   /   STANDARD",U("FreeBattle/Btn_expert"),()=>{Set("expert",1-Get("expert",1));Refresh();});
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
  if(index==0||index==2)StoryBackdrop(p);
  var speakerImage=Img(p,actors[who],U("Dialogue/Img_actorswho"));
  StartCoroutine(PreviewIn(speakerImage.rectTransform));
  Txt(p,names[who],U("Dialogue/Txt_nameswho"),Gold);
  Txt(p,dialogue[chapter][index],U("Dialogue/Txt_dialoguechapterindex"));
  var skip=Tile(p,800,410,1540,745,Color.clear);
  skip.raycastTarget=true;skip.gameObject.AddComponent<Button>().onClick.AddListener(()=>Dialogue(index+1));
  ActionKey(p,"SKIP",1420,65,225,()=>Dialogue(3));
  Btn(index==2?"DUEL":"NEXT",U("Dialogue/Btn_DUEL"),()=>Dialogue(index+1),true,p);
 }
 void Story(){
  Hero(chapter);string[] titles={"Shop Battle","Club Qualifier","Cross Grand Prix"};
  string[] lines={"The club is almost empty. Hime deals your first hand and waits for your move.","Rei commands the tide. Keep a fighter ready to block her counterattack.","Shion has reached the final. Break through his defenses to claim the Grand Prix title."};
  Txt(root,"STORY MODE",U("Story/Txt_STORY_MODE"),Gold);
  for(int i=0;i<3;i++){int k=i;
   if(Get("chapter")>=i)Btn("0"+(i+1)+"   /   "+titles[i],U("Story/Btn_0",y:i*106),()=>{chapter=k;Refresh();},chapter==i);
   else Txt(root,"0"+(i+1)+"   /   CLEAR CHAPTER "+i,U("Story/Txt_0",y:i*106),Color.gray);
  }
  Txt(root,lines[chapter],U("Story/Txt_lineschapter"));
  MediaLabel(root,"+3,000 G    +200 BC    /    "+(chapter<Get("chapter")?"CLEARED":db.cards[keys[chapter]].title+(chapter==0?"  + PLAYMAT":chapter==1?"  + SLEEVE":"")),1102,680,790,44,Gold);
  ActionKey(root,"BATTLE SUKI QUIZ",311,845,408,QuizList);
  ActionKey(root,"PRACTICE",685,845,282,()=>LessonMenu(true));
  Btn("START CHAPTER",U("Story/Btn_START_CHAPTER"),()=>Dialogue(0),true);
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
