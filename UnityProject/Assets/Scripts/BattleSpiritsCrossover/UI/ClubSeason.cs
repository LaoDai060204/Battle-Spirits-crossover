using UnityEngine;
using UnityEngine.UI;
namespace BattleSpiritsCrossover {
 // Clip the portrait by moving the UVs with the slanted edges. The face stays upright.
 internal sealed class RivalPortraitCut:BaseMeshEffect {
  public override void ModifyMesh(VertexHelper mesh){
   if(!IsActive())return;
   var image=(RawImage)graphic;
   var rect=image.rectTransform.rect;
   if(rect.width<=0||rect.height<=0)return;
   var v=UIVertex.simpleVert;
   for(int i=0;i<mesh.currentVertCount;i++){
    mesh.PopulateUIVertex(ref v,i);
    float inset=v.position.y>rect.center.y
     ?(v.position.x<rect.center.x?rect.height*.20f:0)
     :(v.position.x>rect.center.x?-rect.height*.20f:0);
    v.position.x+=inset;
    v.uv0.x+=inset*image.uvRect.width/rect.width;
    mesh.SetUIVertex(v,i);
   }
  }
 }
 public sealed partial class Arena {
  int relayLeg,relayLead,relayPartner;
  void TagMenu(){
   if(TagPending){ShowTagIntermission();return;}
   var p=Panel();
   Heading(p,"TAG FINAL    /    BEST OF THREE",800,150,678);
   Glass(p,800,230,1204,68);
   Tile(p,201,230,5,66,tones[side]);
   Label(p,"DECK A    /    "+Title(side),478,230,532,50,White,20,true);
   Label(p,"+",800,230,94,34,Gold,16,true);
   Label(p,"DECK B    /    CHOOSE BELOW",1120,230,536,50,Teal,20,true);
   Label(p,"Start with Deck A. Winning decks lock for the rest of the series. The loser can switch decks.",800,658,1200,37,White,19);
   for(int i=0,pos=0;i<decks.Length;i++){
    if(i==side)continue;
    int partner=i,x=392+408*pos++;
    Glass(p,x,457,388,336);
    Tile(p,x,291,386,5,tones[i]);
    SleeveIcon(p,x,417,126,Get("look."+partner+".skin",Get("skin")));
    string error=TagError(side,partner);
    if(error!=null){
     Label(p,Title(i)+"   /   LOCKED",x,547,368,34,Gold,18,true);
     Label(p,error,x,595,356,58,White,16);
     continue;
    }
    Label(p,"AVAILABLE",x,534,360,28,Teal,16,true);
    ActionKey(p,Title(i),x,590,378,()=>{
     if(!p||modal!=p)return;
     relayLead=side;relayPartner=partner;enemy=4;Close();Launch(false,true,false,1);
    });
   }
   Label(p,Mathf.Clamp(Get("stage"),0,6)+" / 6 LEAGUE    ·    FINAL ROUND",800,774,880,38,Sky,17,true);
   Label(p,"WIN THE SERIES    /    +3,000 G    +800 BC    +1 PACK    +18 XP",800,706,1072,44,Teal,19,true);
  }
  void SleeveIcon(Transform p,int x,int y,int width,int index){
   var pic=Tile(p,x,y,width,Mathf.RoundToInt(width*1.43f),White,skins);
   pic.uvRect=index==0?UV(skins,423,286,326,469):UV(skins,873+189*(index%4),266+187*(index/4),147,162);
  }
  void SeasonBand(Transform parent,int x,int y,int w,int h,Color color){
   Tile(parent,x,y,w,h,color,plate);
   Tile(parent,x,y,w-14,h-7,Footer,plate);
  }
  Color StageLight(int stage){
   if(stage==0)return new Color(1,.64f,.31f);
   return stage==1?new Color(.67f,.58f,1):new Color(.21f,.83f,1);
  }
  void StagePortrait(RawImage face){
   face.uvRect=new Rect(.1f,.46f,.8f,.54f);
   face.gameObject.AddComponent<PortraitBlend>();
  }
  void StoryPresentation(){
   string[] titles={"Shop Battle","Club Qualifier","Cross Grand Prix"};
   string[] lines={"The club is almost empty. Hime deals your first hand and waits for your move.","Rei commands the tide. Keep a fighter ready to block her counterattack.","Shion has reached the final. Break through his defenses to claim the Grand Prix title."};
   SeasonBand(root,1045,405,1090,575,Teal);
   Color lamp=StageLight(chapter);
   DeskShade(Tile(root,1050,411,980,540,White),Ink,Color.Lerp(Ink,lamp,.28f));
   // Sunlit shop window and display case behind the selected rival.
   for(int i=0;i<5;i++){
    DeskShade(Tile(root,958+125*i,346,119,400,White),lamp,chapter==0?new Color(.51f,.56f,.80f):Ink);
    DeskShade(Tile(root,958+125*i,413,119,266,White),Color.Lerp(Ink,lamp,.28f),Color.Lerp(lamp,White,.27f));
   }
   Tile(root,1208,341,621,10,Ink);
   Tile(root,1185,445,840,575,lamp,glow);
   for(int i=0;i<9;i++){
    int x=618+(i%3)*99,y=233+(i/3)*158;
    SleeveIcon(root,x,y,78,(i+chapter)%12);
    Tile(root,x,y+65,99,8,Ink);
   }
   StagePortrait(Tile(root,1170,414,530,547,White,ExpressionFor(chapter,FaceMood.Confident)));
   SeasonBand(root,290,171,532,94,Gold);
   Txt(root,"STORY MODE",U("Story/Txt_STORY_MODE"),Gold);
   Heading(root,"CHAPTER SELECT",275,264,445);
   for(int i=0;i<3;i++){
    int k=i;
    string title="0"+(i+1)+"   /   "+titles[i];
    if(Get("chapter")>=i)Btn(title,U("Story/Btn_0",y:i*106),()=>{chapter=k;Refresh();},chapter==i);
    else{
     SeasonBand(root,273,365+i*106,481,86,Border);
     Txt(root,"0"+(i+1)+"   /   CLEAR CHAPTER "+i,U("Story/Txt_0",y:i*106),Silver);
    }
   }
   SeasonBand(root,789,755,817,104,Teal);
   Txt(root,lines[chapter],U("Story/Txt_lineschapter"));
   Label(root,"+3,000 G   +200 BC    /    "+(chapter<Get("chapter")?"CLEARED":db.cards[keys[chapter]].title+(chapter==0?"  + PLAYMAT":chapter==1?"  + SLEEVE":"")),935,665,797,38,Gold,18,true);
   Tile(root,800,861,1600,75,Footer);Tile(root,800,824,1600,3,Silver);
   ActionKey(root,"BATTLE SUKI QUIZ",239,860,380,QuizList);
   ActionKey(root,"PRACTICE",590,860,282,()=>LessonMenu(true));
   Label(root,"LEFT CLICK   SELECT          /          RIGHT CLICK   BACK",1242,860,648,46,White,18,true);
   Btn("START CHAPTER",U("Story/Btn_START_CHAPTER"),()=>Dialogue(0),true);
  }
  static readonly string[] RivalStyles={"AGGRO","MID GUARD","REMOVAL","SOUL RAMP","TEMPO","TACTICAL"};
  readonly Texture2D[] rivalSeals=new Texture2D[6];
  Color RivalColor(int id){
   switch(id){
    case 0:return Gold;
    case 1:return Sky;
    case 2:return Red;
    case 3:return new Color(.76f,.45f,1);
    case 4:return Silver;
    default:return new Color(.36f,.94f,.52f);
   }
  }
  // Signed silhouettes in portrait order. Keep the negative space visible at 36 logical pixels.
  static float RivalGlyph(int id,float x,float y){
   float Circle(float cx,float cy,float r)=>Mathf.Sqrt((x-cx)*(x-cx)+(y-cy)*(y-cy))-r;
   float ax=Mathf.Abs(x);
   switch(id){
    case 0: // Five-point star, folded into a single sector.
     float angle=Mathf.Repeat(Mathf.Atan2(x,y)+Mathf.PI/5,2*Mathf.PI/5)-Mathf.PI/5;
     return (Mathf.Cos(angle)+2.3f*Mathf.Abs(Mathf.Sin(angle)))*Mathf.Sqrt(x*x+y*y)-.65f;
    case 1: // Drop with a breaking wave.
     float drop=y<-.15f?Circle(0,-.15f,.43f):ax-.43f+.54f*(y+.15f);
     return Mathf.Max(drop,.057f-Mathf.Abs(y+.15f-.08f*Mathf.Sin(8*x)));
    case 2: // Split flame and inner spark.
     float flame=Mathf.Min(Circle(0,-.16f,.42f),Mathf.Abs(x-.11f*Mathf.Sin(y*7))+.46f*y-.30f);
     flame=Mathf.Min(flame,Mathf.Abs(ax-.36f)+.28f*y-.105f);
     return Mathf.Max(flame,Mathf.Max(-.57f-y,-Circle(0,-.26f,.16f)));
    case 3:
     return Mathf.Min(Mathf.Max(Circle(0,0,.56f),-Circle(.20f,.14f,.47f)),ax+Mathf.Abs(y-.11f)-.19f);
    case 4:
     float shield=Mathf.Max(ax-.45f,Mathf.Max(y+.33f*ax-.56f,.85f*ax-y-.58f));
     return Mathf.Abs(shield+.075f)-.075f;
    default:
     float u=.707f*(x+y),v=.707f*(x-y);
     return Mathf.Max(Mathf.Abs(v)+.74f*u*u-.33f,Mathf.Min(.048f-Mathf.Abs(v),.30f-u));
   }
  }
  void RivalSeal(Transform parent,int id,int x,int y,int size){
   if(!rivalSeals[id]){
    Color tint=RivalColor(id);
    rivalSeals[id]=Paint(160,160,(u,v)=>{
     float a=2*u-1,b=2*v-1;
     float edge=Mathf.Max(Mathf.Abs(b),.8660254f*Mathf.Abs(a)+.5f*Mathf.Abs(b));
     float shine=Mathf.Clamp01(1-6*Mathf.Abs(b-.34f*a-.32f));
     Color foil=Color.Lerp(tint,Color.white,.32f*Mathf.Abs(b)+.58f*shine);
     Color fill=Color.Lerp(new Color(.035f,.055f,.09f),foil,Mathf.Clamp01(.5f-64*RivalGlyph(id,a,b)));
     fill=Color.Lerp(fill,foil,Mathf.Clamp01((edge-.72f)*64));
     if(edge>.75f)fill=Color.Lerp(foil,Ink,Mathf.Clamp01((edge-.77f)*17));
     fill.a=Mathf.Clamp01((.84f-edge)*64);
     return fill;
    });
    decodedPrints.Add(rivalSeals[id]);
   }
   Color halo=RivalColor(id);halo.a=id==enemy?.87f:.48f;
   Tile(parent,x,y,size*3/2,size*3/2,halo,glow);
   Tile(parent,x,y,size,size,White,rivalSeals[id]);
  }
  void OpponentPresentation(){
   var screen=root;
   Hero(enemy);
   SeasonBand(root,1106,115,535,83,Teal);
   Txt(root,"FREE BATTLE",U("FreeBattle/Txt_FREE_BATTLE_SELECT"),White);
   Heading(root,"SELECT OPPONENT",1098,180,900);
   for(int i=0;i<6;i++){
    int k=i,x=670+292*(i%3)-i/3*28,y=219+240*(i/3);
    var t=Btn("",U("FreeBattle/Btn",x:x,y:y),()=>{enemy=k;Refresh();},i==enemy);
    var frame=EnsureUI<MetalButton>(t);
    frame.rival=true;frame.rivalTint=i==4?new Color(.71f,.74f,.8f):RivalColor(i);
    // Match the sloped 266 x 222 foil aperture without skewing the painted face.
    var portrait=Tile(t,140,75,242,140,White,ExpressionFor(i,i==enemy?FaceMood.Confident:FaceMood.Neutral));
    portrait.uvRect=new Rect(.145f,.565f,.71f,.435f);
    portrait.gameObject.AddComponent<PortraitBlend>().slanted=true;
    var nameLabel=Txt(t,names[i],U("FreeBattle/Txt_namesi"),i==enemy?Gold:White);
    Tile(t,174,163,99,23,new Color(.11f,.15f,.22f));
    Label(t,RivalStyles[i],174,163,97,22,RivalColor(i),14,true);
    nameLabel.fontStyle=FontStyle.BoldAndItalic;
    EnsureStar();
    for(int j=0;j<5;j++)Tile(t,38+25*j,199,21,21,j<Profile(i).stars?Gold:Border,starBadge);
    RivalSeal(t,i,190,199,42);
    if(Get("cups")>0||i<Get("stage")){
     Tile(t,76,128,92,24,Ink,plate);
     Label(t,"CLEARED",76,128,83,23,Teal,14,true);
    }
   }
   SeasonBand(root,318,744,604,151,Teal);
   Label(root,names[enemy],245,699,318,47,White,32,true);
   Stars(457,699,Profile(enemy).stars,24);
   Label(root,Profile(enemy).name.ToUpperInvariant()+"   /   "+Title(Rival),318,766,486,52,White,22,true);
   Btn(Title(side)+"  >",U("FreeBattle/Btn__2"),Swap);
   Btn("START BATTLE",U("FreeBattle/Btn_START_BATTLE"),()=>{if(screen&&screen==root&&!modal)Launch(false);},true);
   Tile(root,800,861,1600,69,Footer);Tile(root,800,827,1600,2,Silver);
   Btn(Get("clubPlus")==1?"RULES   /   CLUB+":"RULES   /   STANDARD",U("FreeBattle/Btn_clubPlus"),()=>{Set("clubPlus",1-Get("clubPlus"));Refresh();},Get("clubPlus")==1);
   Btn(Get("expert",1)==1?"CPU   /   TACTICAL":"CPU   /   STANDARD",U("FreeBattle/Btn_expert"),()=>{Set("expert",1-Get("expert",1));Refresh();});
  }
  void VersusStamp(Transform parent,int y,int height){
   // Keep the seam between the two portrait centers.
   const int lane=80;
   float angle=Mathf.Min(8f,Mathf.Atan2(lane-22f,height*.5f)*Mathf.Rad2Deg);
   void Slash(int x,int cy,int w,int h,Color tint){
    Tile(parent,x,cy,w,h,tint).rectTransform.localRotation=Quaternion.Euler(0,0,-angle);
   }
   Tile(parent,800,y,155,height,new Color(.44f,.86f,1,.46f),glow);
   Slash(800,y,44,height,new Color(.77f,.89f,.97f,.93f));
   Slash(800,y,39,height,Color.black);
   int d=height/4,offset=Mathf.RoundToInt(d*Mathf.Tan(angle*Mathf.Deg2Rad));
   Slash(800+offset,y-d,18,height/2,Teal);
   Slash(800-offset,y+d,18,height/2,Red);
   Slash(800+offset,y-d,4,height/2,White);
   Slash(800-offset,y+d,4,height/2,Gold);
   if(height==500){
    var badge=Tile(parent,800,y,152,152,new Color(.78f,.93f,1,.85f)).rectTransform;
    badge.localRotation=Quaternion.Euler(0,0,45);
    Tile(badge,76,76,147,147,new Color(.015f,.048f,.09f,.94f));
    Tile(badge,76,76,132,132,new Color(.34f,.57f,.68f,.48f));
    Tile(badge,76,76,128,128,new Color(.04f,.09f,.15f,.87f));
   }
   for(int i=0;i<2;i++){
    var letter=Label(parent,i==0?"V":"S",i==0?772:828,y+(i==0?-23:23),102,131,height==500?new Color(.9f,.98f,1,.94f):i==0?Teal:Red,height==500?87:98,true);
    var edge=EnsureUI<Outline>(letter);
    edge.effectColor=Color.black;edge.effectDistance=new Vector2(4,-4);
   }
  }
  void LeaguePresentation(){
   var screen=root;
   bool Current()=>screen&&screen==root&&!modal;
   int round=Mathf.Clamp(Get("stage"),0,5);
   int xp=Mathf.Max(0,Get("xp"));
   int division=Mathf.Max(1,5-xp/100);
   Heading(root,"LOCAL LEAGUE   /   SEASON "+(1+Get("cups")),376,113,641);
   Label(root,"WIN   +3,000 G   +200 BC   +1 PACK      /      FINAL   +600 BC   +SLEEVE",1116,112,798,44,White);
   for(int i=0;i<2;i++){
    int x=i==0?415:1185,id=i==0?avatar:round;
    Color tint=i==0?Teal:Red;
    SeasonBand(root,x,332,690,357,tint);
    int px=i==0?250:1350,tx=i==0?541:1059;
    Tile(root,px,330,304,312,tint,plate);
    Tile(root,px,327,370,351,tint,glow);
    StagePortrait(Tile(root,px,322,303,328,White,ExpressionFor(id,FaceMood.Confident)));
    Label(root,names[id],tx,226,240,48,White,30,true);
    if(i==0){
     // Local XP drives the league crest. D1 is the last division.
     Tile(root,tx,320,216,142,new Color(.93f,.21f,.18f,.62f),glow);
     void Diamond(int size,Color ink){
      Tile(root,tx,320,size,size,ink).rectTransform.localRotation=Quaternion.Euler(0,0,45);
     }
     Diamond(91,White);Diamond(86,Teal);Diamond(78,Ink);Diamond(66,Red);Diamond(61,Footer);
     Label(root,"D"+division,tx,320,85,53,White,34,true);
     Label(root,division==1?"TOP DIVISION":(100-xp%100)+" XP TO D"+(division-1),tx,407,240,29,White,17,true);
     Tile(root,tx,432,222,11,Border);
     int filled=division==1?218:218*(xp%100)/100;
     if(filled>0)Tile(root,tx-109+filled/2,432,filled,7,Teal);
     Label(root,xp+" XP",tx,463,219,30,Teal,18,true);
    }else{
     RivalSeal(root,id,tx,308,111);
     Tile(root,tx,388,235,43,tint,plate);
     Label(root,RivalStyles[id],tx,388,199,40,Ink,21,true);
     Stars(tx,435,Profile(id).stars,23);
     Label(root,"ROUND "+(round+1)+" OF 6",tx,477,221,32,White,18,true);
    }
   }
   VersusStamp(root,332,350);
   // The thin progress rail sits in the gutter, clear of the six card faces.
   Tile(root,800,518,1255,3,Border);
   if(round>0)Tile(root,173+251*round/2,518,251*round,3,Teal);
   for(int i=0;i<6;i++){
    int k=i,x=173+i*251;
    Tile(root,x,518,9,9,i==round?Gold:i<round?Teal:Silver).rectTransform.localRotation=Quaternion.Euler(0,0,45);
    Glass(root,x,598,239,144);
    Tile(root,x,529,238,5,i==round?Gold:i<round?Teal:Border);
    RivalSeal(root,i,x-84,554,43);
    SleeveIcon(root,x-84,605,33,new[]{5,1,2,6,3,4}[i]);
    Label(root,names[i],x+24,549,168,28,White,18,true);
    Tile(root,x+24,576,156,24,new Color(.11f,.15f,.22f));
    Label(root,RivalStyles[i],x+24,576,155,23,RivalColor(i),16,true);
    Stars(x+24,604,Profile(i).stars,17);
    if(i<round||Get("cups")>0){
     Label(root,"CLEARED",x-78,642,79,24,Teal,14,true);
     KeyButton(root,"REPLAY +G",x+37,642,144,35,()=>{if(!Current())return;enemy=k;Launch(false,false,true);});
    }else Label(root,i==round?"UP NEXT":"ROUND "+(i+1),x+24,642,176,34,i==round?Gold:Silver,16,true);
   }
   Btn(Title(side)+"  >",U("Ranked/Btn"),Swap);
   Btn("PLAY ROUND "+(round+1),U("Ranked/Btn_PLAY_ROUND"),()=>{if(!Current())return;enemy=round;Launch(false,true);},true);
   if(round==5||TagPending)ActionKey(root,TagPending?"RESUME TAG":"TAG FINAL",1397,722,264,()=>{if(Current())TagMenu();});
   Txt(root,"TROPHIES  "+Get("cups")+"     /     WINS  "+Get("wins")+"     /     LOSSES  "+Get("losses"),U("Ranked/Txt_TROPHIES"),Teal);
  }
  static readonly string[] stageNames={"SHOP BATTLE","CLUB QUALIFIER","CROSS GRAND PRIX"};
  static readonly string[][] scriptLines={
   new[]{
    "I saved the window seat for you. See that little nick in the table?",
    "It looks like somebody dropped a Core.",
    "That was me. My first match. I spent everything on one big Spirit.",
    "And your opponent had enough left over to block?",
    "Enough to attack twice. This time, watch what I keep in reserve."
   },
   new[]{
    "I promised Hime I would bring back the last qualifier ticket.",
    "Then why leave that Spirit standing? You could take a Life now.",
    "Look at my reserve. What happens if you attack on your turn?",
    "A Flash. Or you want me to think you have one.",
    "Good. Now decide how much you are willing to risk for that ticket."
   },
   new[]{
    "The shop sent up our old table for the final. The nick is still there.",
    "The lights are brighter. And there are a few more people watching.",
    "When the gate opens I only hear the sound of the first card.",
    "Then listen closely. This is the deck that got me here.",
    "One last game at the window seat. Let us give them a finish to remember."
   }
  };
  static readonly string[] openingBarks={
   "Save your best block. My second Spirit is the dangerous one.",
   "See this open lane? I left it for you.",
   "Pick a Spirit to protect. I know which one I want gone.",
   "One more Core. Then you will see why I waited.",
   "Your move. The second you hesitate, I am through.",
   "I watched your last match. Show me a different ending."
  };
  static readonly string[] relayBarks={
   "Both leads are on the table. Show me your opening move.",
   "One win on the board. Let us see what you picked.",
   "One each. This deck decides the final."
  };
  GameObject storyLog;
  RectTransform victoryGuide;
  void HideVictoryConditions(){
   if(!victoryGuide)return;
   victoryGuide.gameObject.SetActive(false);
   Destroy(victoryGuide.gameObject);
   victoryGuide=null;
  }
  void VictoryConditions(RectTransform p){
   if(!p||modal!=p||victoryGuide)return;
   EnsureHudGems();
   var sheet=Tile(p,800,450,1600,900,White);
   sheet.raycastTarget=true;
   var pageView=victoryGuide=sheet.rectTransform;
   pageView.name="Victory conditions";
   DeskShade(sheet,new Color32(225,243,248,255),new Color32(177,209,215,255));
   Tile(pageView,800,5,1600,10,Teal);
   SeasonBand(pageView,350,65,642,77,Teal);
   Label(pageView,"VICTORY CONDITIONS",350,65,566,68,White,32,true);
   Label(pageView,"WIN BY EITHER CONDITION",1234,64,605,52,Ink,23,true);
   for(int i=0;i<2;i++){
    int x=i==0?430:1170;
    Color accent=i==0?Teal:Sky;
    Tile(pageView,x,392,692,485,Border);
    Tile(pageView,x,392,686,479,new Color32(11,22,37,255));
    Tile(pageView,x,154,688,6,accent);
    Label(pageView,i==0?"REDUCE LIFE TO 0":"OPPONENT DECK OUT",x,211,630,65,White,29,true);
    Tile(pageView,x,372,537,258,accent,glow);
    if(i==0){
     for(int j=-2;j<=2;j++){
      Tile(pageView,x+85*j,315,82,80,White,coreFacet);
      Tile(pageView,x+85*j,405,82,80,new Color(.29f,.32f,.40f),coreFacet);
     }
     Label(pageView,"5 LIFE    >    0 LIFE",x,469,530,41,Teal,22,true);
    }else{
     for(int j=0;j<4;j++)SleeveIcon(pageView,x-112+5*j,365-4*j,107,0);
     Label(pageView,">",x,365,56,80,White,44,true);
     Tile(pageView,x+109,365,109,155,Sky);
     Tile(pageView,x+109,365,103,149,Ink);
     Label(pageView,"0",x+109,365,83,98,White,60,true);
     Label(pageView,"START STEP",x,469,530,41,Sky,22,true);
    }
    Tile(pageView,x,506,605,1,Border);
    Label(pageView,i==0?"Win as soon as your opponent loses their last Life.":"Win if your opponent starts their turn with no cards left in their deck.",x,564,600,88,White,22);
   }
   Tile(pageView,800,789,1600,222,Footer);
   Label(pageView,"To concede a battle, open MENU and choose CONCEDE.",800,731,1370,54,White,22);
   KeyButton(pageView,"RETURN TO GUIDE",800,816,478,62,HideVictoryConditions,true);
  }
  bool CloseStoryLog(){
   if(victoryGuide&&victoryGuide.gameObject.activeInHierarchy){HideVictoryConditions();return true;}
   if(!storyLog||!storyLog.activeInHierarchy)return false;
   storyLog.SetActive(false);return true;
  }
  static bool DialogueSpace(){
#if ENABLE_INPUT_SYSTEM
   var keyboard=UnityEngine.InputSystem.Keyboard.current;
   return keyboard!=null&&keyboard.spaceKey.wasPressedThisFrame;
#else
   return Input.GetKeyDown(KeyCode.Space);
#endif
  }
  void StoryConversation(int index){
   // The entry point is Dialogue(0). All changes of line reuse this same modal.
   int arc=Mathf.Clamp(chapter,0,2);
   var lines=scriptLines[arc];
   if(page!="Story"||modal)return;
   var p=Panel();
   void StartDuel(){
    if(!p||modal!=p)return;
    storyLog=null;Close();enemy=chapter=arc;Launch(true);
   }
   if(index>=lines.Length){StartDuel();return;}
   var back=p.Find("BACK");if(back)back.gameObject.SetActive(false);
   DrawClubroom(p);
   int player=avatar==arc?4:avatar;
   int Actor(int i)=>i%2==0?arc:player;
   SeasonBand(p,422,407,631,506,Teal);
   SeasonBand(p,1178,407,631,506,Red);
   var lead=Img(p,ExpressionFor(player,FaceMood.Neutral),U("Dialogue/Img_actorswho"));
   var other=Tile(p,1178,407,507,486,White,ExpressionFor(arc,FaceMood.Neutral));
   StagePortrait(other);
   lead.gameObject.AddComponent<PortraitBlend>();
   VersusStamp(p,407,506);
   Heading(p,stageNames[arc],286,79,490);
   var progress=Label(p,"",1118,81,356,47,Teal,19,true);
   Glass(p,800,801,1558,158);
   DialogueAccents(p);
   var trim=Tile(p,188,722,286,48,Teal,plate);
   Tile(p,188,722,275,42,Ink,plate);
   var accent=Tile(p,341,722,6,43,Teal);
   accent.rectTransform.localRotation=Quaternion.Euler(0,0,-19);
   var speaker=Label(p,"",188,722,246,40,White,23,true);
   var body=Label(p,"",651,810,1160,102,White,23);
   body.alignment=TextAnchor.MiddleLeft;
   var ink=body.gameObject.AddComponent<StoryInk>();
   int line=Mathf.Max(0,index),shown=0;
   float elapsed=0,beat=0,focusMix=0;
   int advanceFrame=-1;
   float delay=0;
   bool auto=false;
   RectTransform nextButton=null;
   void Next(){
    if(!p||p!=modal||advanceFrame==Time.frameCount)return;
    advanceFrame=Time.frameCount;
    if(CloseStoryLog())return;
    if(shown<lines[line].Length){
     shown=lines[line].Length;elapsed=delay=0;ink.Reveal(shown);
    }else if(line+1==lines.Length)StartDuel();
    else{line++;RenderLine();}
   }
   var tap=Tile(p,800,499,1560,754,Color.clear);
   tap.raycastTarget=true;tap.gameObject.AddComponent<Button>().onClick.AddListener(Next);
   nextButton=KeyButton(p,"NEXT",1420,816,217,52,Next,true);
   var log=Tile(p,800,414,1352,512,Footer);
   log.name="Conversation history";log.raycastTarget=true;log.gameObject.SetActive(false);
   storyLog=log.gameObject;
   var history=Label(log.transform,"",676,245,1268,438,White,21);
   history.alignment=TextAnchor.MiddleLeft;
   log.gameObject.AddComponent<Button>().onClick.AddListener(()=>CloseStoryLog());
   void RenderLine(){
    int who=Actor(line);
    progress.text="CHAPTER "+(arc+1)+"     /     "+(line+1)+" OF "+lines.Length;
    speaker.text=names[who];speaker.color=who==arc?Gold:Teal;trim.color=accent.color=speaker.color;
    beat=0;delay=0;
    lead.texture=ExpressionFor(player,who!=player?FaceMood.Neutral:line==1?FaceMood.Pressed:FaceMood.Confident);
    other.texture=ExpressionFor(arc,who==arc?FaceMood.Confident:FaceMood.Neutral);
    body.text=lines[line];shown=0;elapsed=0;ink.Reveal(0);
    var caption=nextButton?nextButton.Find("Caption"):null;
    if(caption&&caption.TryGetComponent<Text>(out var text))text.text=line+1==lines.Length?"DUEL":"NEXT";
   }
   var state=Label(p,"",1176,723,124,29,Teal,15,true);
   KeyButton(p,"AUTO",1304,723,116,39,()=>{if(!p||p!=modal||!state)return;auto=!auto;state.text=auto?"AUTO ON":"";});
   KeyButton(p,"LOG",1440,723,116,39,()=>{
    if(!p||p!=modal||!history||!log||CloseStoryLog())return;
    var transcript=new System.Text.StringBuilder();
    for(int i=0;i<=line;i++){
     transcript.Append(names[Actor(i)]).Append("    /    ");
     transcript.Append(lines[i],0,i==line?shown:lines[i].Length).Append("\n\n");
    }
    history.text=transcript.ToString();log.gameObject.SetActive(true);
   });
   ActionKey(p,"SKIP",1420,65,225,StartDuel);
   System.Collections.IEnumerator Type(){
    while(p&&modal==p&&body&&ink&&log){
     yield return null;
     if(!p||modal!=p||!ink||!log)yield break;
     if(log.gameObject.activeSelf)continue;
     if(DialogueSpace()){Next();continue;}
     if(!lead||!other)yield break;
     float dt=Time.unscaledDeltaTime;
     beat=Mathf.Min(1,beat+dt/.36f);
     focusMix=Mathf.MoveTowards(focusMix,Actor(line)==player?1:0,dt*5);
     float mix=Mathf.SmoothStep(0,1,focusMix);
     var muted=new Color(.58f,.61f,.72f);
     lead.color=Color.Lerp(muted,White,mix);
     other.color=Color.Lerp(White,muted,mix);
     float lift=detail>0?.016f+.012f*Mathf.Sin(Mathf.PI*beat):0;
     lead.rectTransform.localScale=Vector3.one*(1+lift*mix);
     other.rectTransform.localScale=Vector3.one*(1+lift*(1-mix));
     string words=lines[line];
     if(shown<words.Length){
      delay-=dt;
      while(delay<=0&&shown<words.Length){
       char glyph=words[shown++];
       delay+=glyph==','?.105f:glyph=='.'||glyph=='?'||glyph=='!'?.18f:1f/36;
      }
      ink.Reveal(shown);
     }else{
      elapsed+=dt;
      if(auto&&elapsed>=1.12f+words.Length*.011f)Next();
     }
    }
   }
   RenderLine();StartCoroutine(Type());
  }

  RawImage versusLayer;
  bool versusAnnounced,firstStage;
  partial void MatchSplash(ref bool handled){
   versusAnnounced=false;
   firstStage=story?Get("chapter")<=chapter:league&&(relayLeg>0?Get("relayCleared")==0:Get("cups")==0&&Get("stage")<=enemy);

   handled=true;
   StartCoroutine(VersusIntro());
  }
  System.Collections.IEnumerator VersusIntro(){
   var owner=duel;
   busy=true;
   int clickedAt=Time.frameCount;
   var shade=Tile(fx,800,450,1600,900,new Color(.03f,.07f,.12f));
   shade.name="Versus intro";shade.raycastTarget=true;versusLayer=shade;
   var p=shade.rectTransform;
   bool Live()=>owner==duel&&page=="Battle"&&shade&&versusLayer==shade;
   while(transitioning&&!skipScene&&Live())yield return null;
   if(!Live())yield break;
   Color rival=new Color(1,.29f,.36f);
   for(int sideIndex=0;sideIndex<2;sideIndex++){
    var wash=Tile(p,sideIndex==0?300:1300,450,1000,1250,sideIndex==0?new Color(.02f,.21f,.22f):new Color(.28f,.065f,.13f));
    wash.rectTransform.localRotation=Quaternion.Euler(0,0,-11.31f);
   }
   RectTransform Wing(int id,bool left,Color tone){
    int dx=left?1:-1;
    var wing=Tile(p,left?400:1200,425,862,467,tone);
    wing.gameObject.AddComponent<RivalPortraitCut>();
    var w=wing.rectTransform;
    var bed=Tile(w,431,234,856,459,left?new Color(.019f,.105f,.125f):new Color(.125f,.055f,.098f));
    bed.gameObject.AddComponent<RivalPortraitCut>();
    Tile(w,431+dx*84,232,530,433,tone,glow);
    for(int i=0;i<3;i++){
     var ray=Tile(w,431-dx*(31+i*9),234,i==0?5:2,451,i==0?tone:new Color(1,1,1,.36f));
     ray.rectTransform.localRotation=Quaternion.Euler(0,0,-11.31f);
    }
    var face=Tile(w,431+dx*107,232,452,453,White,ExpressionFor(id,FaceMood.Confident));
    PortraitBlend.FitBust(face);
    face.gameObject.AddComponent<PortraitBlend>();
    int at=431-dx*216;
    Label(w,left?"PLAYER":"RIVAL",at,119,230,32,tone,18,true);
    Label(w,names[id],at,179,248,68,White,39,true);
    Tile(w,at,239,246,40,tone,plate);
    Label(w,left?ThemeNames[Mathf.Clamp(Look("banner",5),0,11)]:RivalStyles[id],at,239,225,38,Ink,20,true);
    var crest=Tile(w,at,339,78,78,Gold).rectTransform;
    crest.localRotation=Quaternion.Euler(0,0,45);
    Tile(crest,39,39,73,73,Ink);
    Tile(crest,39,39,63,63,tone);
    Tile(crest,39,39,60,60,Ink);
    Label(w,left?"D"+Mathf.Max(1,5-Get("xp")/100):new[]{"D3","D2","C3","C1","B3","B1"}[id],at,339,74,46,White,29,true);
    return w;
   }
   var leftWing=Wing(avatar,true,Teal);
   var rightWing=Wing(enemy,false,rival);
   VersusStamp(p,425,500);
   var ready=Tile(p,800,803,350,65,Gold,plate).rectTransform;
   Tile(ready,175,33,342,59,Ink,plate);
   Label(ready,"READY!",175,33,316,56,Gold,40,true);
   ready.localRotation=Quaternion.Euler(0,0,4);
   string stageName=relayLeg>0?"TAG FINAL    /    BEST OF THREE":story?stageNames[chapter]:dailyMatch?"DAILY CHALLENGE":league?"LOCAL LEAGUE   R"+(1+enemy):"FREE BATTLE";
   Heading(p,stageName,800,64,646);
   if(relayLeg>0){
    int wins=tagSeries?.PlayerWins??0,losses=tagSeries?.RivalWins??0;
    Tile(p,800,133,804,54,Ink,plate);
    Tile(p,562,133,288,44,Teal,plate);
    Tile(p,1038,133,288,44,rival,plate);
    Label(p,"PLAYER     "+wins,562,133,250,40,Ink,24,true);
    Label(p,"ROUND  "+relayLeg,800,133,178,44,Gold,24,true);
    Label(p,losses+"     RIVAL",1038,133,250,40,Ink,24,true);
   }
   string bark=relayLeg>0?relayBarks[relayLeg-1]:openingBarks[enemy];
   Label(p,bark,800,708,1310,56,White,25,true);
   if(!skipScene&&!smoke){versusAnnounced=true;SpeakPack(enemy,"start",false);}
   bool still=ReducedMotion;
   for(float t=0;Live()&&t<1.4f;t+=Time.unscaledDeltaTime/AIScale){
    if(skipScene||OpeningEscape()||Time.frameCount!=clickedAt&&LeftPressed())break;
    float slide=still?0:610*(1-Mathf.SmoothStep(0,1,t/.34f));
    leftWing.anchoredPosition=new Vector2(400-slide,-425+slide*.14f);
    rightWing.anchoredPosition=new Vector2(1200+slide,-425-slide*.14f);
    ready.localScale=Vector3.one*(still?1:t<.85f?0:Mathf.SmoothStep(1.38f,1,(t-.85f)/.16f));
    yield return null;
   }
   if(shade){shade.gameObject.SetActive(false);Destroy(shade.gameObject);}
   if(versusLayer==shade)versusLayer=null;
   if(owner!=duel||page!="Battle")yield break;
   skipScene=false;
   if(smoke){busy=false;yield break;}
   yield return OpeningOrder();
   if(owner!=duel||page!="Battle")yield break;
   skipScene=false;
   yield return GateOpen();
  }

  // Battle buttons normally reject input during busy. Only this overlay accepts clicks.
  void OpeningClick(RawImage image,System.Action choose){
   image.raycastTarget=true;
   var button=image.gameObject.AddComponent<Button>();
   button.targetGraphic=image;button.navigation=new Navigation{mode=Navigation.Mode.None};
   var colors=button.colors;colors.highlightedColor=new Color(1.5f,1.5f,1.5f);
   button.colors=colors;
   button.onClick.AddListener(()=>{PlayCue(ClubCue.Click,.48f);choose();});
  }
  void OpeningButton(Transform parent,string title,int x,int y,int w,System.Action click){
   var edge=Tile(parent,x,y,w,64,Gold,plate);
   var cell=Tile(edge.rectTransform,w/2,32,w-6,58,new Color(.02f,.39f,.34f),plate);
   Label(cell.rectTransform,title,(w-6)/2,29,w-18,48,White,23,true);
   OpeningClick(cell,click);
  }
  RawImage Gesture(Transform parent,int pick,int x,int y,bool rival){
   var edge=Tile(parent,x,y,170,170,Gold);
   edge.rectTransform.localRotation=Quaternion.Euler(0,0,45);
   var cell=Tile(edge.rectTransform,85,85,162,162,rival?new Color(.54f,.08f,.17f):new Color(.02f,.39f,.34f));
   var icon=Tile(cell.rectTransform,81,81,200,200,Color.clear).rectTransform;
   icon.localRotation=Quaternion.Euler(0,0,-45);
   if(pick==0){
    Tile(icon,100,84,53,53,White).rectTransform.localRotation=Quaternion.Euler(0,0,45);
    Tile(icon,100,84,43,43,Ink).rectTransform.localRotation=Quaternion.Euler(0,0,45);
    Tile(icon,100,84,29,29,Gold).rectTransform.localRotation=Quaternion.Euler(0,0,45);
   }else if(pick==1){
    Tile(icon,100,83,48,59,White);
    for(int i=0;i<3;i++)Tile(icon,100,72+i*11,32,4,Ink);
   }else{
    for(int sign=-1;sign<=1;sign+=2){
     Tile(icon,100,78,7,58,White).rectTransform.localRotation=Quaternion.Euler(0,0,sign*32);
     Tile(icon,100+sign*16,104,19,19,Gold);
     Tile(icon,100+sign*16,104,10,10,Ink);
    }
   }
   Label(icon,new[]{"ROCK","PAPER","SCISSORS"}[pick],100,139,138,34,White,20,true);
   return cell;
  }
  System.Collections.IEnumerator OpeningOrder(){
   var owner=duel;
   var random=new System.Random(matchLog.seed);
   bool first=random.Next(2)==0;
   if(Get("skipRps")==0){
    var shade=Tile(fx,800,450,1600,900,new Color(.035f,.073f,.12f));
    shade.name="Turn order";shade.raycastTarget=true;versusLayer=shade;
    bool Live()=>owner==duel&&page=="Battle"&&shade&&versusLayer==shade;
    var p=shade.rectTransform;
    Tile(p,800,450,1430,1430,new Color(.05f,.43f,.38f,.24f),Gate());
    Label(p,"TURN ORDER",800,62,580,70,White,42,true);
    Label(p,"RIVAL KEY CARD",1390,162,310,46,Gold,21,true);
    int key=keys[Rival];
    if(!owner.bot.hand.Exists(u=>u.id==key)&&!owner.bot.deck.Exists(u=>u.id==key)){
     var cards=new System.Collections.Generic.List<Piece>(owner.bot.hand);
     cards.AddRange(owner.bot.deck);
     cards.Sort((a,b)=>a.id.CompareTo(b.id));
     if(cards.Count>0)key=(cards.Find(u=>Rare(u.card))??cards[0]).id;
    }
    Mini(p,key,1390,353,212);
    Label(p,"OPENING HAND",800,543,500,44,Teal,23,true);
    for(int i=0;i<4&&i<owner.me.hand.Count;i++)Mini(p,owner.me.hand[i].id,497+i*202,720,184);
    int pick=-1;
    bool skip=false;
    OpeningButton(p,"SKIP",1480,57,162,()=>skip=true);
    bool Choosing(){if(OpeningEscape())skip=true;return Live()&&!skip;}
    while(Choosing()){
     var round=Tile(p,800,450,1600,900,Color.clear).rectTransform;
     var prompt=Label(round,"Choose your sign",800,146,780,54,Gold,30,true);
     var choices=Tile(round,800,450,1600,900,Color.clear).rectTransform;
     pick=-1;
     for(int i=0;i<3;i++){
      int sign=i;
      OpeningClick(Gesture(choices,i,526+i*274,333,false),()=>pick=sign);
     }
     while(Choosing()&&pick<0)yield return null;
     if(!Live()||skip)break;
     choices.gameObject.SetActive(false);
     int other=random.Next(3);
     bool wonRound=(pick-other+3)%3==1;
     prompt.text=pick==other?"Tie   /   Choose again":wonRound?"You choose the turn order":"Rival chooses the turn order";
     Gesture(round,pick,620,333,false);
     var rival=Gesture(round,other,980,333,true).transform.parent;
     Label(round,"VS",800,333,106,65,White,38,true);
     for(float t=0;t<.85f&&Choosing();t+=Time.unscaledDeltaTime){
      rival.localScale=Vector3.one*Mathf.SmoothStep(0,1,t/.2f);
      yield return null;
     }
     if(!Live()||skip)break;
     round.gameObject.SetActive(false);Destroy(round.gameObject);
     if(pick==other)continue;
     if(wonRound){
      int order=-1;
      Label(p,"You won!   Choose turn order",800,216,780,64,Gold,32,true);
      OpeningButton(p,"GO FIRST",622,336,310,()=>order=0);
      OpeningButton(p,"GO SECOND",978,336,310,()=>order=1);
      while(Choosing()&&order<0)yield return null;
      if(!skip)first=order==0;
     }else{
      first=random.Next(2)==0;
      Label(p,first?"Rival chose second   /   You go first":"Rival chose first   /   You go second",800,314,850,74,Gold,32,true);
      for(float t=0;t<1.1f&&Choosing();t+=Time.unscaledDeltaTime)yield return null;
     }
     break;
    }
    if(skip)first=random.Next(2)==0;
    if(shade){shade.gameObject.SetActive(false);Destroy(shade.gameObject);}
    if(versusLayer==shade)versusLayer=null;
   }
   if(owner!=duel||page!="Battle")yield break;
   skipScene=false;
   if(owner.ChooseOpener(first)){
    matchLog.frames.Clear();lastFrame=null;pulseDuel=null;Refresh();
   }
  }
  static string HelpFor(string label){
   switch(label){
    case "HOW TO PLAY":return "Practise four situations on the battle field";
    case "DECK STYLE":return "Choose sleeves, playmat, avatar, voice and banner";
    case "USE FLASH":return "Play this card before combat resolves";
    case "TAKE HIT":return "Allow a direct attack on Life";
    case "PASS":return "Yield priority to your opponent";
    case "SHOW SYMBOLS":return "Check symbols available for reduction";
    case "PAY COST":return "Spend your Soul Core as part of this payment";
    case "KEEP":return "Preserve your Soul Core";
    case "PLACE":return "Move your Soul Core onto the summoned unit";
    case "SAVE":return "Save this deck when its card count is legal";
    case "BOT LAB":return "Test the deck against computer opponents";
    case "REDRAW":return "Deal another practice hand";
    case "SIGNATURE PREVIEW":return "Preview the selected card's effect";
    case "OWNED":return "Toggle cards in your collection";
    case "RAILS":return "Switch to the scrolling card rows";
    case "GRID":return "Return to the deck grid";
    case "KEY CARD":return "Feature this card on the cover and during summons";
    case "DETAILS":return "Read the full card and effect text";
    case "TEST HAND":return "Draw a practice hand without changing your deck";
    case "SAVE TO DECK":return "Remember this look and voice for this deck";
    case "TAG FINAL":return "Win once with each deck in a best-of-three series";
    case "RESET":return "Restart the current setup";
    case "UNDO":return "Restore the previous deck change";
    case "FLASH":return "Respond before the battle resolves";
    case "+":return "Add one copy";
    case "-":return "Remove one copy";
    case "BACK":return "Return to the previous screen";
    default:
     if(label.StartsWith("EFFECT PACE:"))return "Switch between normal and fast effects";
     if(label.StartsWith("BANNER   /"))return "Cycle your deck accent colour";
     if(label.StartsWith("VOICE   /"))return "Preview the next character voice";
     if(label.StartsWith("PLAY   /"))return "Review reductions and choose your cores";
     return label;
   }
  }
  GameObject hoverTip;
  Pulse tipOwner;
  void ClearHint(){
   if(hoverTip)Destroy(hoverTip);
   hoverTip=null;tipOwner=null;
  }
  void Hint(Pulse owner,string label){
   if(smoke||busy||transitioning||string.IsNullOrEmpty(label))return;
   ClearHint();tipOwner=owner;
   StartCoroutine(HintAfterDelay(owner,label));
  }
  System.Collections.IEnumerator HintAfterDelay(Pulse owner,string label){
   yield return new WaitForSecondsRealtime(.43f);
   if(!owner||owner!=tipOwner||!owner.hover||!owner.isActiveAndEnabled||busy||transitioning||hoverTip)yield break;
   int y=owner.transform.position.y>Screen.height*.5f?845:54;
   var bar=Tile(fx,800,y,672,48,Ink);
   hoverTip=bar.gameObject;
   Tile(bar.transform,336,47,672,2,Teal);
   MediaLabel(bar.transform,HelpFor(label),336,23,649,42,White);
  }
 }
}
