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
  var a=Img(root,id==4?toya:actors[id],U("Hero/Img_id4toyaactorsid"));
  if(page=="Main"){
   var slot=U("MainMenu/Lead");
   slot.Place(a.rectTransform,slot.Height);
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
 IEnumerator Entrance(RawImage pic){
  Vector2 target=pic.rectTransform.anchoredPosition;
  for(float u=0;u<1&&pic!=null;u+=Time.unscaledDeltaTime*2.8f){
   pic.rectTransform.anchoredPosition=target+Vector2.left*275*Mathf.Pow(1-u,3);
   pic.color=new Color(1,1,1,Mathf.Clamp01(4*u));yield return null;
  }
  if(pic!=null){pic.color=White;pic.rectTransform.anchoredPosition=target;}
 }
 IEnumerator Slide(RectTransform t,float lag){
  Vector2 dest=t.anchoredPosition;
  for(float f=-lag;f<1&&t!=null;f+=Time.unscaledDeltaTime*3.7f){
   t.anchoredPosition=dest+Vector2.right*930*Mathf.Pow(1-Mathf.Max(0,f),3);yield return null;
  }if(t!=null)t.anchoredPosition=dest;
 }
 bool league;
 void League(){
  int round=Get("stage");
  Txt(root,"LOCAL LEAGUE    /    SEASON "+(1+Get("cups")),U("Ranked/Txt_LOCAL_LEAGUE_SEASON"),Gold);
  Txt(root,"Six CPU rivals. A loss keeps your place. Clear all six to earn 600 bonus BC.",U("Ranked/Txt_Six_CPU_rivals_A_loss_keep"));
  for(int i=0;i<6;i++){
   float x=95+i*237;
   Box(root,U("Ranked/Box",x:x),i==round?Gold:i<round?Teal:Ink);
   Box(root,U("Ranked/Box__2",x:x+4),Ink);
   Portrait(root,i,U("Ranked/Portrait",x:x+20));
   Txt(root,names[i],U("Ranked/Txt_namesi",x:x));
   Txt(root,i<round?"CLEARED":i==round?"UP NEXT":"ROUND "+(i+1),U("Ranked/Txt_CLEARED",x:x),i==round?Gold:Teal);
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
   "INSPECT    /    Select once to preview, twice to zoom. Optional targets are automated in this edition. See Docs/Rules.pdf."
  };
  for(int i=0;i<lessons.Length;i++){
   Img(p,plate,U("Guide/Img_plate",y:i*87),new Color(.02f,.21f,.24f));
   Txt(p,lessons[i],U("Guide/Txt_lessonsi",y:i*87));
  }
 }
 void Home(){
  Hero(avatar);
  Txt(root,"BATTLE SPIRITS     /     CROSSOVER",U("MainMenu/Txt_BATTLE_SPIRITS_CROSSO"),Teal);
  StartCoroutine(Slide(Btn("STORY MODE",U("MainMenu/Btn_STORY_MODE"),()=>Open("Story"),true),0*.22f));
  StartCoroutine(Slide(Btn("FREE BATTLE",U("MainMenu/Btn_FREE_BATTLE"),()=>Open("FreeBattle"),false),1*.22f));
  StartCoroutine(Slide(Btn("LOCAL LEAGUE",U("MainMenu/Btn_LOCAL_LEAGUE"),()=>Open("Ranked"),false),2*.22f));
  StartCoroutine(Slide(Btn("DECK BUILDER",U("MainMenu/Btn_DECK_BUILDER"),()=>Open("DeckEditor"),false),3*.22f));
  StartCoroutine(Slide(Btn("CARD SHOP",U("MainMenu/Btn_CARD_SHOP"),()=>Open("Shop"),false),4*.22f));
  StartCoroutine(Slide(Btn("CUSTOMIZATION",U("MainMenu/Btn_CUSTOMIZATION"),()=>Open("Customization"),false),5*.22f));
  Box(root,U("MainMenu/Box"),Ink);
  Btn("HOW TO PLAY",U("MainMenu/Btn_HOW_TO_PLAY"),Guide);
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
   new[]{"The club trophy used to sit beside the classroom door.","I always wondered whose name would go on it next.","Only one way to find out. Show me your strongest deck."}
  };
  var p=Panel();int who=index==1?(avatar==chapter?4:avatar):chapter;
  Img(p,actors[who],U("Dialogue/Img_actorswho"));
  Txt(p,names[who],U("Dialogue/Txt_nameswho"),Gold);
  Txt(p,dialogue[chapter][index],U("Dialogue/Txt_dialoguechapterindex"));
  Btn(index==2?"DUEL":"NEXT",U("Dialogue/Btn_DUEL"),()=>Dialogue(index+1),true,p);
 }
 void Story(){
  Hero(chapter);string[] titles={"The First Card","The Battle Expands","Crossing Paths"};
  string[] lines={"The club is almost empty. Hime deals your first hand and waits for your move.","Rei commands the tide. Keep a fighter ready to block her counterattack.","Shion has reached the final. Break through his defenses to claim the club title."};
  Txt(root,"STORY MODE",U("Story/Txt_STORY_MODE"),Gold);
  for(int i=0;i<3;i++){int k=i;
   if(Get("chapter")>=i)Btn("0"+(i+1)+"   /   "+titles[i],U("Story/Btn_0",y:i*106),()=>{chapter=k;Refresh();},chapter==i);
   else Txt(root,"0"+(i+1)+"   /   LOCKED",U("Story/Txt_0",y:i*106),Color.gray);
  }
  Txt(root,lines[chapter],U("Story/Txt_lineschapter"));
  Btn("START CHAPTER",U("Story/Btn_START_CHAPTER"),()=>Dialogue(0),true);
 }
 Color Mat(int n)=>new[]{new Color(.075f,.087f,.11f),new Color(.017f,.22f,.21f),new Color(.22f,.04f,.11f),new Color(.07f,.09f,.28f)}[n%4];
 void Customize(){
  Hero(avatar);
  for(int i=0;i<3;i++){int k=i;Btn(new[]{"CARD SLEEVES","PLAYMATS","AVATARS"}[i],U("Customization/Btn_CARD_SLEEVES",x:310*i),()=>{tab=k;Refresh();},tab==k);}
  int count=tab==2?6:12;
  string key=new[]{"skin","mat","avatar"}[tab];
  for(int i=0;i<count;i++){
   int k=i;var t=Node(root,key+i,U("Customization/Node_keyi",x:i%4*218,y:i/4*188));
   var g=Box(t,U("Customization/Box"),Get(key,tab==2?4:0)==i?Gold:Teal);
   if(tab==0)Sleeve(t,i,U("Customization/Sleeve"));
   else if(tab==1){
    Box(t,U("Customization/Box__2"),Mat(i));
    bool chosen=Get("mat")==i;
    Img(t,glow,U("Customization/Img_glow"),ThemeColor(i));
    Txt(t,(i+1).ToString("00"),U("Customization/Txt_00"));
    Txt(t,ThemeNames[i],U("Customization/Txt_ThemeNamesi"));
    Txt(t,chosen?"ACTIVE":i<4?"ORBIT":i<8?"CIRCUIT":"AURORA",U("Customization/Txt_ACTIVE"),chosen?Gold:White);
   }
   else Portrait(t,i,U("Customization/Portrait"));
   Bind(t,g,()=>{Set(key,k);Refresh();},true);
  }
  PlaymatSettings();
  Btn("AI   /   "+(Get("fast")==1?"FAST":"NORMAL"),U("Customization/Btn_AI"),()=>{Set("fast",1-Get("fast"));Refresh();});
 }
 RectTransform Panel(){
  modal=views.Mount("Modal",root);
  Box(modal,U("Modal/Box"),new Color(0,.025f,.05f,.94f)).raycastTarget=true;
  Btn("BACK",U("Modal/Btn_BACK"),Close,false,modal);return modal;
 }
 void Close(){if(modal!=null){StopCinema();Destroy(modal.gameObject);modal=null;}}
 void Shop(){
  Txt(root,"BOOSTER PACK",U("Shop/Txt_BOOSTER_PACK"));
  for(int i=0;i<4;i++){
   int k=i;var t=Btn("",U("Shop/Btn",x:380*i),()=>{pack=k;Refresh();},pack==i);
   Face(t,keys[i],U("Shop/Face"));
   Txt(t,Title(i),U("Shop/Txt_Titlei"),Gold);
  }
  Txt(root,"3 random foils   /   300 BC   /   Duplicates possible",U("Shop/Txt_3_random_foils_300_BC"));
  Btn("BUY PACK",U("Shop/Btn_BUY_PACK"),Buy,true);Btn("CARD LIST",U("Shop/Btn_CARD_LIST"),()=>{side=pack;Open("DeckEditor");});
 }
 IEnumerator Reveal(RectTransform front,float delay){
  var reverse=Node(front.parent,"Card back",U("Reveal/Node_Card_back"));
  reverse.anchoredPosition=front.anchoredPosition;
  Sleeve(reverse,Get("skin"),U("Reveal/Sleeve"));
  front.localScale=Vector3.zero;
  yield return new WaitForSecondsRealtime(delay);
  for(float t=0;t<1&&front!=null&&reverse!=null;t+=Time.unscaledDeltaTime*1.6f){
   float x=Mathf.Cos(Mathf.PI*t);
   reverse.localScale=new Vector3(Mathf.Max(x,0),1,1);
   front.localScale=new Vector3(Mathf.Max(-x,0),1,1);
   if(t<.5f && t+Time.unscaledDeltaTime*1.6f>=.5f)audioOut.PlayOneShot(tick);
   yield return null;
  }
  if(reverse!=null)Destroy(reverse.gameObject);
  if(front!=null){front.localScale=Vector3.one;Burst(front.position,true);}
 }
 void Buy(){
  if(bc<300){Txt(Panel(),"Not enough BC",U("PackOpening/Txt_Not_enough_BC"));return;}
  Set("bc",bc-300);Refresh();var p=Panel();
  Txt(p,"FOIL   /   "+Title(pack),U("PackOpening/Txt_FOIL"),Gold);
  for(int i=0;i<3;i++){
   var pool=Pool(pack);int id=pool[UnityEngine.Random.Range(0,pool.Length)];
   Set("foil"+id,Get("foil"+id)+1);
   var card=Face(p,id,U("PackOpening/Face",x:385*i),true);
   StartCoroutine(Reveal(card,i*.21f));
  }
 }
}
}
