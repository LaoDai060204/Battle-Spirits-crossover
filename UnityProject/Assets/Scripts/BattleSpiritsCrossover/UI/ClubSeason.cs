using UnityEngine;
using UnityEngine.UI;
namespace BattleSpiritsCrossover {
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
  void StoryBackdrop(RectTransform p){
   Glass(p,800,429,1510,690);
   Tile(p,390,401,626,622,ThemeColor(chapter+1),glow);
   if(chapter<2){
    for(int i=0;i<12;i++){
     int x=134+(i%4)*146,y=192+(i/4)*226;
     SleeveIcon(p,x,y,102,i);
     Tile(p,x,y+86,146,5,Silver);
    }
   }else{
    for(int i=0;i<3;i++){
     int y=210+170*i;
     Tile(p,320,y,411,65,i==2?Gold:Teal);
     Tile(p,320,y,403,57,Ink);
     Label(p,names[i],235,y,214,50,White,18,true);
     Label(p,i<Get("chapter")?"CLEARED":i==chapter?"CURRENT":"ROUND "+(i+1),435,y,160,43,i==chapter?Gold:Sky,15,true);
     Tile(p,578,y,105,3,Teal);
    }
    Tile(p,630,380,3,340,Teal);
   }
   Label(p,Mathf.Clamp(Get("chapter"),0,3)+" / 3 CHAPTERS",1050,184,490,34,Teal,16,true);
   Heading(p,new[]{"01   /   SHOP BATTLE","02   /   CLUB QUALIFIER","03   /   CROSS GRAND PRIX"}[chapter],1050,131,636);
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
