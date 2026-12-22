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
   var p=Panel();
   Heading(p,"TAG FINAL    /    TWO DECKS",800,150,678);
   MediaLabel(p,Title(side)+" vs TOYA   /   Pick a second deck to face MIYABI. Win both for one final reward.",800,244,1270,58,White);
   for(int i=0,pos=0;i<decks.Length;i++){
    if(i==side)continue;
    int partner=i,x=392+408*pos++;
    Glass(p,x,457,388,336);
    Tile(p,x,291,386,5,tones[i]);
    SleeveIcon(p,x,417,126,Get("look."+partner+".skin",Get("skin")));
    ActionKey(p,Title(i),x,590,378,()=>{
     relayLead=side;relayPartner=partner;enemy=4;Close();Launch(false,true,false,1);
    });
   }
   Label(p,Mathf.Clamp(Get("stage"),0,6)+" / 6 LEAGUE    ·    FINAL ROUND",800,774,880,38,Sky,17,true);
   Label(p,"WIN BOTH    /    +3,000 G    +800 BC    +1 PACK    +18 XP",800,706,1072,44,Teal,19,true);
  }
  void SleeveIcon(Transform p,int x,int y,int width,int index){
   var pic=Tile(p,x,y,width,Mathf.RoundToInt(width*1.43f),White,skins);
   pic.uvRect=index==0?UV(skins,423,286,326,469):UV(skins,873+189*(index%4),266+187*(index/4),147,162);
  }
  void SeasonBand(Transform parent,int x,int y,int w,int h,Color color){
   Tile(parent,x,y,w,h,color,plate);
   Tile(parent,x,y,w-14,h-7,Footer,plate);
  }
  void StoryPresentation(){
   string[] titles={"Shop Battle","Club Qualifier","Cross Grand Prix"};
   string[] lines={"The club is almost empty. Hime deals your first hand and waits for your move.","Rei commands the tide. Keep a fighter ready to block her counterattack.","Shion has reached the final. Break through his defenses to claim the Grand Prix title."};
   SeasonBand(root,1045,405,1090,575,Teal);
   Tile(root,1050,411,980,540,new Color(.27f,.19f,.25f));
   // Sunlit shop window and display case behind the selected rival.
   for(int i=0;i<5;i++){
    Tile(root,958+125*i,346,119,400,new Color(.66f,.64f,.83f));
    Tile(root,958+125*i,413,119,266,new Color(.99f,.72f,.47f));
   }
   Tile(root,1208,341,621,10,Ink);
   Tile(root,1185,445,840,575,Gold,glow);
   for(int i=0;i<9;i++){
    int x=618+(i%3)*99,y=233+(i/3)*158;
    SleeveIcon(root,x,y,78,(i+chapter)%12);
    Tile(root,x,y+65,99,8,Ink);
   }
   Tile(root,1170,414,530,547,White,actors[chapter]).uvRect=new Rect(.1f,.46f,.8f,.54f);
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
  void OpponentPresentation(){
   Hero(enemy);
   SeasonBand(root,1106,115,535,83,Teal);
   Txt(root,"FREE BATTLE",U("FreeBattle/Txt_FREE_BATTLE_SELECT"),White);
   Heading(root,"SELECT OPPONENT",1098,180,900);
   Color[] hues={Gold,Sky,Red,new Color(.73f,.42f,1),Silver,new Color(.25f,.87f,.43f)};
   for(int i=0;i<6;i++){
    int k=i,x=670+292*(i%3)-i/3*28,y=219+240*(i/3);
    var t=Btn("",U("FreeBattle/Btn",x:x,y:y),()=>{enemy=k;Refresh();},i==enemy);
    var frame=t.GetComponent<MetalButton>();
    frame.rival=true;frame.rivalTint=i==4?new Color(.71f,.74f,.8f):hues[i];
    var portrait=Tile(t,140,75,240,142,White,actors[i]);
    portrait.uvRect=new Rect(.17f,.59f,.66f,.41f);
    portrait.gameObject.AddComponent<RivalPortraitCut>();
    var nameLabel=Txt(t,names[i],U("FreeBattle/Txt_namesi"),i==enemy?Gold:White);
    nameLabel.fontStyle=FontStyle.BoldAndItalic;
    EnsureStar();
    for(int j=0;j<5;j++)Tile(t,38+25*j,199,21,21,j<Profile(i).stars?Gold:Border,starBadge);
    Tile(t,193,194,27,27,frame.rivalTint).rectTransform.localRotation=Quaternion.Euler(0,0,45);
    Tile(t,193,194,20,20,Ink).rectTransform.localRotation=Quaternion.Euler(0,0,45);
    Tile(t,193,194,12,12,frame.rivalTint).rectTransform.localRotation=Quaternion.Euler(0,0,45);
   }
   SeasonBand(root,318,744,604,151,Teal);
   Label(root,names[enemy],245,699,318,47,White,32,true);
   Stars(457,699,Profile(enemy).stars,24);
   Label(root,Profile(enemy).name.ToUpperInvariant()+"   /   "+Title(Rival),318,766,486,52,White,22,true);
   Btn(Title(side)+"  >",U("FreeBattle/Btn__2"),Swap);
   Btn("START BATTLE",U("FreeBattle/Btn_START_BATTLE"),()=>Launch(false),true);
   Tile(root,800,861,1600,69,Footer);Tile(root,800,827,1600,2,Silver);
   Btn(Get("clubPlus")==1?"RULES   /   CLUB+":"RULES   /   STANDARD",U("FreeBattle/Btn_clubPlus"),()=>{Set("clubPlus",1-Get("clubPlus"));Refresh();},Get("clubPlus")==1);
   Btn(Get("expert",1)==1?"CPU   /   TACTICAL":"CPU   /   STANDARD",U("FreeBattle/Btn_expert"),()=>{Set("expert",1-Get("expert",1));Refresh();});
  }
  void VersusStamp(Transform parent,int y,int height){
   void Slash(int x,int cy,int w,int h,Color tint){
    Tile(parent,x,cy,w,h,tint).rectTransform.localRotation=Quaternion.Euler(0,0,-8);
   }
   Slash(800,y,44,height,White);
   Slash(800,y,39,height,Color.black);
   int d=height/4;
   Slash(800+Mathf.RoundToInt(d*.14f),y-d,18,height/2,Teal);
   Slash(800-Mathf.RoundToInt(d*.14f),y+d,18,height/2,Red);
   for(int i=0;i<2;i++){
    var letter=Label(parent,i==0?"V":"S",i==0?777:823,y+(i==0?-36:36),117,131,i==0?Teal:Red,98,true);
    var edge=letter.gameObject.AddComponent<Outline>();
    edge.effectColor=Color.black;edge.effectDistance=new Vector2(4,-4);
   }
  }
  void LeaguePresentation(){
   int round=Mathf.Clamp(Get("stage"),0,5);
   Heading(root,"LOCAL LEAGUE   /   SEASON "+(1+Get("cups")),376,113,641);
   Label(root,"WIN   +3,000 G   +200 BC   +1 PACK      /      FINAL   +600 BC   +SLEEVE",1116,112,798,44,White);
   string[] styles={"AGGRO","MID GUARD","REMOVAL","SOUL RAMP","TEMPO","TACTICAL"};
   for(int i=0;i<2;i++){
    int x=i==0?415:1185,id=i==0?avatar:round;
    Color tint=i==0?Teal:Red;
    SeasonBand(root,x,332,690,357,tint);
    int px=i==0?250:1350,tx=i==0?541:1059;
    Tile(root,px,330,304,312,tint,plate);
    Tile(root,px,322,303,328,White,actors[id]).uvRect=new Rect(.1f,.46f,.8f,.54f);
    Label(root,names[id],tx,226,240,48,White,30,true);
    Tile(root,tx,317,221,52,tint,plate);
    Label(root,i==0?"D"+Mathf.Max(1,5-Get("xp")/100):styles[id],tx,317,197,50,Ink,24,true);
    if(i==0)Label(root,round+" / 6 LEAGUE",tx,399,219,48,White,21,true);
    else Stars(tx,399,Profile(id).stars,23);
   }
   VersusStamp(root,332,350);
   for(int i=0;i<6;i++){
    int k=i,x=173+i*251;
    Glass(root,x,589,239,126);
    Tile(root,x,529,238,5,i==round?Gold:i<round?Teal:Border);
    SleeveIcon(root,x-88,588,41,new[]{5,1,2,6,3,4}[i]);
    Label(root,names[i],x+24,551,178,30,White,18,true);
    Label(root,styles[i],x+24,580,178,27,Sky,16);
    if(i<round||Get("cups")>0)KeyButton(root,"REPLAY +G",x+25,622,154,35,()=>{enemy=k;Launch(false,false,true);});
    else Label(root,i==round?"UP NEXT":"ROUND "+(i+1),x+24,621,176,34,i==round?Gold:Silver,16,true);
   }
   Btn(Title(side)+"  >",U("Ranked/Btn"),Swap);
   Btn("PLAY ROUND "+(round+1),U("Ranked/Btn_PLAY_ROUND"),()=>{enemy=round;Launch(false,true);},true);
   if(round==5)ActionKey(root,"TAG FINAL",1397,722,264,TagMenu);
   Txt(root,"TROPHIES  "+Get("cups")+"     /     WINS  "+Get("wins")+"     /     LOSSES  "+Get("losses"),U("Ranked/Txt_TROPHIES"),Teal);
  }
  void StoryBackdrop(RectTransform p,int who){
   Tile(p,800,450,1600,900,new Color(.14f,.14f,.19f));
   SeasonBand(p,422,407,631,506,Teal);
   SeasonBand(p,1178,407,631,506,Red);
   int rival=who==chapter?(avatar==chapter?4:avatar):chapter;
   Tile(p,1178,407,507,486,White,actors[rival]).uvRect=new Rect(.1f,.46f,.8f,.54f);
   VersusStamp(p,407,506);
   Heading(p,new[]{"SHOP BATTLE","CLUB QUALIFIER","CROSS GRAND PRIX"}[chapter],286,79,490);
   Label(p,"CHAPTER "+(chapter+1)+"    /    "+Mathf.Clamp(Get("chapter"),0,3)+" CLEARED",1118,81,456,47,Teal,19,true);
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
    case "TAG FINAL":return "Win two consecutive battles with different decks";
    case "RESET":return "Restart the current setup";
    case "UNDO":return "Restore the previous deck change";
    case "FLASH":return "Respond before the battle resolves";
    case "+":return "Add one copy";
    case "-":return "Remove one copy";
    case "BACK":return "Return to the previous screen";
    default:
     if(label.StartsWith("SUMMON   /"))return "Cycle full, smart and fast summons";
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
