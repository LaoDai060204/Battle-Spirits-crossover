using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Linq;
namespace BattleSpiritsCrossover {
public sealed partial class Arena {
 int enemy,chapter,tab,pack;
 int Rival=>new[]{2,3,0,1,0,1}[enemy];
 bool story;
 RectTransform modal;
 Rect UV(Texture2D t,float x,float y,float w,float h)=>new Rect(x/t.width,1-(y+h)/t.height,w/t.width,h/t.height);
 void Portrait(Transform p,int i,float x,float y,float w,float h){
  var pic=Img(p,actors[i],x,y,w,h);
  pic.uvRect=new Rect(.285f,.67f,.43f,.29f);
 }
 void Sleeve(Transform p,int i,float x,float y,float w,float h){
  var pic=Img(p,skins,x,y,w,h);
  pic.uvRect=i==0?UV(skins,423,286,326,469):UV(skins,873+189*(i%4),266+187*(i/4),147,162);
 }
 void Hero(int id){
  Img(root,glow,-210,10,1280,1200,Teal);
  Img(root,plate,32,137,554,699,Teal);
  Img(root,plate,38,141,542,690,Ink);
  var a=Img(root,id==4?toya:actors[id],58,138,485,710);
  if(id!=4) {
   a.rectTransform.sizeDelta=new Vector2(480,710);
   if(page!="FreeBattle"){Img(root,plate,37,742,534,70,Ink);
   Txt(root,names[id],58,745,485,64,32,Teal,FontStyle.BoldAndItalic);}
  }
  StartCoroutine(Entrance(a));
  for(int i=0;i<25;i++)StartCoroutine(Drift(Img(root,glow,0,0,15+i%4*6,15+i%4*6,i%2==0?Gold:Teal),i));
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
  Txt(root,"LOCAL LEAGUE    /    SEASON "+(1+Get("cups")),220,122,1160,88,50,Gold);
  Txt(root,"Six CPU rivals. A loss keeps your place. Clear all six to earn 600 bonus BC.",165,218,1270,65,29);
  for(int i=0;i<6;i++){
   float x=95+i*237;
   Box(root,x,312,215,298,i==round?Gold:i<round?Teal:Ink);
   Box(root,x+4,316,207,290,Ink);
   Portrait(root,i,x+20,330,175,184);
   Txt(root,names[i],x,515,215,45,25);
   Txt(root,i<round?"CLEARED":i==round?"UP NEXT":"ROUND "+(i+1),x,560,215,36,20,i==round?Gold:Teal);
  }
  Btn(Title(side)+"  >",284,680,500,85,Swap);
  Btn("PLAY ROUND "+(round+1),810,680,507,85,()=>{enemy=round;Launch(false,true);},true);
  Txt(root,"TROPHIES  "+Get("cups")+"     /     WINS  "+Get("wins")+"     /     LOSSES  "+Get("losses"),290,811,993,65,26,Teal);
 }
 void Guide(){
  var p=Panel();
  Txt(p,"HOW TO PLAY",210,60,1180,76,48,Gold);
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
   Img(p,plate,97,161+i*87,1406,73,new Color(.02f,.21f,.24f));
   Txt(p,lessons[i],184,165+i*87,1232,65,23);
  }
 }
 void Home(){
  var menu=Instantiate(menuTemplate,root,false);
  menu.anchoredPosition=new Vector2(800,-450);
  RawImage Layer(string key,Texture tex,Color tint){
   var img=menu.Find(key).GetComponent<RawImage>();
   img.texture=tex;img.color=tint;return img;
  }
  Layer("Aura",glow,Teal);Layer("Frame",plate,Teal);Layer("Inset",plate,Ink);
  StartCoroutine(Entrance(Layer("Hero",avatar==4?toya:actors[avatar],White)));
  Txt(root,"BATTLE SPIRITS   /   CROSSOVER",645,107,938,54,23,Teal,FontStyle.BoldAndItalic);
  string[] labels={"STORY MODE","FREE BATTLE","LOCAL LEAGUE","DECK BUILDER","CARD SHOP","CUSTOMIZATION"};
  string[] pages={"Story","FreeBattle","Ranked","DeckEditor","Shop","Customization"};
  for(int i=0;i<6;i++){
   int k=i;
   var slot=Layer(pages[i],plate,Color.clear).rectTransform;
   var b=Btn(labels[i],0,0,slot.rect.width,slot.rect.height,()=>Open(pages[k]),i==0,slot);
   StartCoroutine(Slide(b,.14f*i));
  }
  Box(root,0,826,1600,65,Ink);
  Btn("HOW TO PLAY",40,836,330,48,Guide);
  MusicButton();
  Txt(root,"LEFT CLICK    /    SELECT                   RIGHT CLICK    /    BACK",710,834,854,46,21);
 }
 void Opponents(){
  Hero(enemy);
  Txt(root,"FREE BATTLE    /    SELECT OPPONENT",646,112,910,70,38,Teal);
  for(int i=0;i<6;i++){
   int k=i;float x=663+295*(i%3),y=204+244*(i/3);
   var t=Btn("",x,y,282,226,()=>{enemy=k;Refresh();},i==enemy);
   Portrait(t,i,69,12,144,156);Txt(t,names[i],23,168,236,47,28,i==enemy?Gold:White);
  }
  Img(root,plate,18,749,614,74,Ink);
  Txt(root,names[enemy]+"    /    "+Title(Rival),34,752,585,68,27,Gold);
  Btn(Title(side)+"  >",665,729,395,78,Swap);
  Btn("START BATTLE",1070,729,458,78,()=>Launch(false),true);
  Btn(Get("clubPlus")==1?"RULES   /   CLUB+":"RULES   /   STANDARD",300,828,462,54,()=>{Set("clubPlus",1-Get("clubPlus"));Refresh();},Get("clubPlus")==1);
  Btn(Get("expert",1)==1?"CPU   /   TACTICAL":"CPU   /   STANDARD",765,828,554,54,()=>{Set("expert",1-Get("expert",1));Refresh();});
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
  Img(p,actors[who],109,90,458,687);
  Txt(p,names[who],610,192,841,87,49,Gold);
  Txt(p,dialogue[chapter][index],620,296,810,246,37);
  Btn(index==2?"DUEL":"NEXT",818,615,494,85,()=>Dialogue(index+1),true,p);
 }
 void Story(){
  Hero(chapter);string[] titles={"The First Card","The Battle Expands","Crossing Paths"};
  string[] lines={"The club is almost empty. Hime deals your first hand and waits for your move.","Rei commands the tide. Keep a fighter ready to block her counterattack.","Shion has reached the final. Break through his defenses to claim the club title."};
  Txt(root,"STORY MODE",720,133,760,73,51,Gold);
  for(int i=0;i<3;i++){int k=i;
   if(Get("chapter")>=i)Btn("0"+(i+1)+"   /   "+titles[i],717,239+i*106,763,86,()=>{chapter=k;Refresh();},chapter==i);
   else Txt(root,"0"+(i+1)+"   /   LOCKED",717,239+i*106,763,86,31,Color.gray);
  }
  Txt(root,lines[chapter],731,559,740,114,29);
  Btn("START CHAPTER",802,710,608,88,()=>Dialogue(0),true);
 }
 Color Mat(int n)=>new[]{new Color(.075f,.087f,.11f),new Color(.017f,.22f,.21f),new Color(.22f,.04f,.11f),new Color(.07f,.09f,.28f)}[n%4];
 void Customize(){
  Hero(avatar);
  for(int i=0;i<3;i++){int k=i;Btn(new[]{"CARD SLEEVES","PLAYMATS","AVATARS"}[i],630+310*i,146,303,61,()=>{tab=k;Refresh();},tab==k);}
  int count=tab==2?6:12;
  string key=new[]{"skin","mat","avatar"}[tab];
  for(int i=0;i<count;i++){
   int k=i;var t=Node(root,key+i,674+i%4*218,231+i/4*188,151,174);
   var g=Box(t,0,0,151,174,Get(key,tab==2?4:0)==i?Gold:Teal);
   if(tab==0)Sleeve(t,i,5,5,141,164);
   else if(tab==1){
    Box(t,5,5,141,164,Mat(i));
    bool chosen=Get("mat")==i;
    Img(t,glow,5,1,140,104,ThemeColor(i));
    Txt(t,(i+1).ToString("00"),0,10,151,52,29);
    Txt(t,ThemeNames[i],10,64,131,62,19);
    Txt(t,chosen?"ACTIVE":i<4?"ORBIT":i<8?"CIRCUIT":"AURORA",8,126,135,38,17,chosen?Gold:White);
   }
   else Portrait(t,i,5,5,141,164);
   Bind(t,g,()=>{Set(key,k);Refresh();},true);
  }
  PlaymatSettings();
  Btn("AI   /   "+(Get("fast")==1?"FAST":"NORMAL"),606,823,406,56,()=>{Set("fast",1-Get("fast"));Refresh();});
 }
 RectTransform Panel(){
  modal=Node(root,"Modal",0,0,1600,900);
  Box(modal,0,0,1600,900,new Color(0,.025f,.05f,.94f)).raycastTarget=true;
  Btn("BACK",1300,812,256,62,Close,false,modal);return modal;
 }
 void Close(){if(modal!=null){Destroy(modal.gameObject);modal=null;}}
 void Shop(){
  Txt(root,"BOOSTER PACK",535,121,530,68,45);
  for(int i=0;i<4;i++){
   int k=i;var t=Btn("",44+380*i,210,368,405,()=>{pack=k;Refresh();},pack==i);
   Face(t,keys[i],86,11,196);
   Txt(t,Title(i),14,314,340,62,29,Gold);
  }
  Txt(root,"3 random foils   /   300 BC   /   Duplicates possible",254,632,1092,55,26);
  Btn("BUY PACK",405,715,383,70,Buy,true);Btn("CARD LIST",815,715,383,70,()=>{side=pack;Open("DeckEditor");});
 }
 IEnumerator Reveal(RectTransform front,float delay){
  var reverse=Node(front.parent,"Card back",0,0,315,453.6f);
  reverse.anchoredPosition=front.anchoredPosition;
  Sleeve(reverse,Get("skin"),0,0,315,453.6f);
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
  if(bc<300){Txt(Panel(),"Not enough BC",400,365,800,88,42);return;}
  Set("bc",bc-300);Refresh();var p=Panel();
  Txt(p,"FOIL   /   "+Title(pack),300,66,1000,74,40,Gold);
  for(int i=0;i<3;i++){
   var pool=Pool(pack);int id=pool[UnityEngine.Random.Range(0,pool.Length)];
   Set("foil"+id,Get("foil"+id)+1);
   var card=Face(p,id,260+385*i,209,315,true);
   StartCoroutine(Reveal(card,i*.21f));
  }
 }
}
}
