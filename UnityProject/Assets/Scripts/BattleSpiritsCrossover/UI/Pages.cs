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
   Tile(root,335,338,750,627,new Color(.25f,1,.9f,.44f),glow);
   var orbit=Tile(root,344,470,685,685,new Color(.54f,.30f,1,.55f),Gate());
   if(animate)StartCoroutine(Spin(orbit.rectTransform));
  }
  var a=Img(root,actors[id],U("Hero/Img_id4toyaactorsid"));
  if(page=="Main"){
   var slot=U("MainMenu/Lead");
   slot.Place(a.rectTransform,slot.Height);
   a.uvRect=new Rect(.06f,.24f,.88f,.76f);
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
   g.rectTransform.anchoredPosition=new Vector2(70+i*23+Mathf.Sin(t*6+i)*64,-860+t*710);
   g.transform.localScale=Vector3.one*Mathf.Sin(t*Mathf.PI);yield return null;
  }
 }
 IEnumerator Spin(RectTransform disc){
  while(disc&&disc.gameObject.activeInHierarchy){disc.localRotation=Quaternion.Euler(0,0,Time.unscaledTime*2);yield return null;}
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
  if(Get("stage")==5)ActionKey(root,"TAG FINAL",1450,722,210,TagMenu);
  int round=Mathf.Clamp(Get("stage"),0,5);
  Heading(root,"LOCAL LEAGUE   /   SEASON "+(1+Get("cups")),364,121,536);
  Label(root,"WIN   +3,000 G   +200 BC   +1 PACK      /      FINAL   +600 BC   +SLEEVE",1073,121,821,44,White);
  Label(root,round+" / 6 LEAGUE",207,163,211,30,Sky,15,true);
  for(int i=0;i<6;i++)Tile(root,341+i*52,163,45,4,i<round?Teal:Border);
  string[] styles={"AGGRO","MID GUARD","REMOVAL","SOUL RAMP","TEMPO","TACTICAL"};
  for(int i=0;i<6;i++){
   int k=i,cx=320+i%3*480,y=295+i/3*232;
   var bot=Profile(i);
   Glass(root,cx,y,454,200);
   Tile(root,cx-224,y,5,200,tones[rivalDecks[i]]);
   Tile(root,cx-150,y-4,132,206,White,actors[i]).uvRect=new Rect(.12f,.45f,.76f,.55f);
   Label(root,names[i],cx-1,y-66,160,40,White,22,true);
   var status=i==round?Gold:i<round?Teal:Border;
   Tile(root,cx+145,y-66,128,30,status,plate);
   Tile(root,cx+145,y-66,125,27,Footer,plate);
   Label(root,i<round?"CLEARED":i==round?"UP NEXT":"ROUND "+(i+1),cx+145,y-66,143,37,i==round?Gold:i<round?Teal:White,15,true);
   Tile(root,cx+33,y-22,192,30,Footer,plate);
   Label(root,styles[i],cx+33,y-22,184,28,Sky,15,true);
   SleeveIcon(root,cx+160,y-1,43,new[]{5,1,2,6,3,4}[i]);
   Stars(cx+33,y+18,bot.stars,20);
   if(i<round||Get("cups")>0)KeyButton(root,"REPLAY +G",cx+65,y+65,235,38,()=>{enemy=k;Launch(false,false,true);});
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
  Header();
  const int center=1175;
  Tile(root,center,151,690,184,new Color(Sky.r,Sky.g,Sky.b,.17f),glow);
  Label(root,"BATTLE  SPIRITS",center,102,324,46,Sky,30,true);
  for(int direction=-1;direction<=1;direction+=2){
   int wing=center+direction*218;
   Tile(root,wing,102,130,2,Teal);
   Tile(root,wing-direction*18,108,90,1,Border);
   Tile(root,center+direction*147,102,9,9,Sky).rectTransform.localRotation=Quaternion.Euler(0,0,45);
   Tile(root,center+direction*145,225,256,1,Border);
   Tile(root,center+direction*71,225,107,2,Teal);
   Tile(root,center+direction*13,225,3,21,Sky).rectTransform.localRotation=Quaternion.Euler(0,0,-36*direction);
  }
  var logo=Label(root,"CROSSOVER",center,168,630,102,White,88,true);
  logo.fontStyle=FontStyle.BoldAndItalic;logo.lineSpacing=1;
  logo.gameObject.AddComponent<SilverHeading>();
  var relief=logo.gameObject.AddComponent<Shadow>();
  relief.effectDistance=new Vector2(0,-3);relief.effectColor=Border;
  Tile(root,center,225,12,12,Teal).rectTransform.localRotation=Quaternion.Euler(0,0,45);
  Tile(root,center,225,6,6,White).rectTransform.localRotation=Quaternion.Euler(0,0,45);
  StartCoroutine(Slide(Btn("STORY MODE",U("MainMenu/Btn_STORY_MODE"),()=>Open("Story"),true),0*.05f));
  StartCoroutine(Slide(Btn("FREE BATTLE",U("MainMenu/Btn_FREE_BATTLE"),()=>Open("FreeBattle"),false),1*.05f));
  StartCoroutine(Slide(Btn("LOCAL LEAGUE",U("MainMenu/Btn_LOCAL_LEAGUE"),()=>Open("Ranked"),false),2*.05f));
  StartCoroutine(Slide(Btn("DECK BUILDER",U("MainMenu/Btn_DECK_BUILDER"),()=>Open("DeckEditor"),false),3*.05f));
  StartCoroutine(Slide(Btn("CARD SHOP",U("MainMenu/Btn_CARD_SHOP"),()=>Open("Shop"),false),4*.05f));
  StartCoroutine(Slide(Btn("CUSTOMIZATION",U("MainMenu/Btn_CUSTOMIZATION"),()=>Open("Customization"),false),5*.05f));
  Tile(root,800,882,1600,37,new Color(0,0,0,.82f));
  KeyButton(root,"HOW TO PLAY",113,882,188,31,()=>LessonMenu(true));
  MusicButton();
  KeyButton(root,"REPLAYS",626,882,150,31,()=>ReplayLibrary());
  KeyButton(root,Get("voice",1)==1?"VOICE ON":"VOICE OFF",798,882,164,31,()=>{Set("voice",1-Get("voice",1));Refresh();});
  KeyButton(root,PresentationLabel,1046,882,304,31,()=>{CyclePresentation();Refresh();});
  MouseLegend(1290,true);MouseLegend(1450,false);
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
  StoryBackdrop(p);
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
