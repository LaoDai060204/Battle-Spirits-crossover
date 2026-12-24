using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
namespace BattleSpiritsCrossover {
 public sealed class PrintReader:MonoBehaviour,IBeginDragHandler,IEndDragHandler,IDragHandler,IScrollHandler,IPointerClickHandler {
  public RectTransform paper;
  public Text caption;
  public Canvas screen;
  public Texture2D source;
  float zoom,previousScale=-1;
  RectTransform View=>(RectTransform)transform;
  float Fit=>Mathf.Min(View.rect.width/source.width,View.rect.height/source.height);
  float Scale=>Mathf.Max(.01f,View.lossyScale.x);
  Vector2 cursor;
  float target,lastDrag;
  Vector2 momentum,panPosition;
  bool dragging;
  // uGUI Text needs an immutable string. Bound the shared cache to one
  // print resolution and one layered set, independent of reader lifetime.
  static string[] layeredLabels,compactLabels,printLabels;
  static Vector2Int printSize;
  string[] labels;
  static string[] BuildLabels(string prefix,string separator){
   var result=new string[401];
   for(int i=0;i<result.Length;i++)
    result[i]=prefix+i+"%"+separator+"SCROLL ZOOM / DRAG / DOUBLE-CLICK RESET";
   return result;
  }
  bool layered;
  int displayed=-1;
  public void SetCaption(Text label){
   caption=label;displayed=-1;
   if(!caption)return;
   caption.raycastTarget=false;
   caption.fontStyle=FontStyle.Normal;
   if(layered){
    if(caption.rectTransform.rect.width<400){
     if(compactLabels==null)compactLabels=BuildLabels("","\n");
     labels=compactLabels;
    }else{
     if(layeredLabels==null)layeredLabels=BuildLabels("","   /   ");
     labels=layeredLabels;
    }
   }else if(source){
    var size=new Vector2Int(source.width,source.height);
    if(printLabels==null||printSize!=size){
     printSize=size;
     printLabels=BuildLabels(size.x+" x "+size.y+"   /   ","\n");
    }
    labels=printLabels;
   }
   if(!caption.TryGetComponent<Shadow>(out var shadow)||!shadow)shadow=caption.gameObject.AddComponent<Shadow>();
   shadow.effectDistance=new Vector2(1,-1);
   shadow.effectColor=new Color(0,0,0,.92f);
   UpdateCaption();
  }
  void UpdateCaption(){
   if(!caption||(!layered&&!source))return;
   int percent=Mathf.RoundToInt((!layered&&zoom==0?Fit*Scale:zoom)*100);
   if(percent==displayed)return;
   displayed=percent;
   if(labels!=null)caption.text=percent>=0&&percent<labels.Length?labels[percent]:"FIT   /   SCROLL ZOOM / DRAG / DOUBLE-CLICK RESET";
  }
  public void OnPointerClick(PointerEventData e){
   if(e.button==PointerEventData.InputButton.Left&&e.clickCount==2&&!e.dragging)
    SetZoom(layered?1:0);
  }
  public static void Attach(RectTransform view,RectTransform content){
   if(!view.TryGetComponent<RectMask2D>(out var mask)||!mask)view.gameObject.AddComponent<RectMask2D>();
   if(!view.TryGetComponent<PrintReader>(out var reader)||!reader)reader=view.gameObject.AddComponent<PrintReader>();
   reader.layered=true;reader.paper=content;
   content.anchorMin=content.anchorMax=content.pivot=new Vector2(.5f,.5f);
   content.anchoredPosition=Vector2.zero;
   reader.SetZoom(1);
  }
  bool Ready=>isActiveAndEnabled&&paper&&(layered||source);
  void StopMotion(){
   dragging=false;momentum=Vector2.zero;target=0;
  }
  void OnDisable()=>StopMotion();
  void OnApplicationFocus(bool focused){if(!focused)StopMotion();}
  void LateUpdate(){
   if(!Ready)return;
   if(!layered&&!Mathf.Approximately(Scale,previousScale)){
    // Opening the panel also scales its viewport. Preserve an early wheel/drag input.
    var center=paper.anchoredPosition;
    ApplyZoom(zoom);Pan(center);
   }
   if(!dragging&&momentum.sqrMagnitude>0){
    const float friction=12f;
    float decay=Mathf.Exp(-friction*Time.unscaledDeltaTime);
    Vector2 next=panPosition+momentum*((1-decay)/friction);
    Pan(next);
    momentum*=decay;
    if(next.x!=panPosition.x)momentum.x=0;
    if(next.y!=panPosition.y)momentum.y=0;
    if(momentum.sqrMagnitude<4)momentum=Vector2.zero;
   }
   if(target<=0||target==zoom)return;
   float step=Mathf.Lerp(zoom,target,1-Mathf.Exp(-24*Time.unscaledDeltaTime));
   if(Mathf.Abs(step-target)<.001f)step=target;
   Vector2 before=paper.anchoredPosition;
   float ratio=step/zoom;
   ApplyZoom(step);
   Pan(cursor+(before-cursor)*ratio);
  }
  public void SetZoom(float factor){
   if(!Ready)return;
   StopMotion();
   ApplyZoom(factor);
   Pan(Vector2.zero);
  }
  void ApplyZoom(float factor){
   previousScale=Scale;
   if(layered){
    zoom=Mathf.Clamp(factor,1,4);
    paper.localScale=new Vector3(zoom,zoom,1);
    UpdateCaption();
    return;
   }
   zoom=factor==0?0:Mathf.Clamp(factor,Mathf.Min(.25f,Fit*Scale),4);
   float size=zoom==0?Fit:zoom/Scale;
   paper.sizeDelta=new Vector2(source.width,source.height)*size;
   UpdateCaption();
  }
  void Pan(Vector2 point){
   var limit=Vector2.Max(Vector2.zero,(paper.sizeDelta*(layered?zoom:1)-View.rect.size)*.5f);
   var pos=Vector2.Min(limit,Vector2.Max(-limit,point));
   panPosition=pos;
   if(!layered&&zoom==1){
    // Align the bottom left texture boundary to the framebuffer pixel grid.
    var camera=screen&&screen.renderMode!=RenderMode.ScreenSpaceOverlay?screen.worldCamera:null;
    var origin=RectTransformUtility.WorldToScreenPoint(camera,View.position)+(pos-paper.sizeDelta*.5f)*Scale;
    pos+=new Vector2(Mathf.Round(origin.x)-origin.x,Mathf.Round(origin.y)-origin.y)/Scale;
   }
   paper.anchoredPosition=pos;
  }
  public void OnBeginDrag(PointerEventData e){
   if(!Ready||e.button!=PointerEventData.InputButton.Left)return;
   StopMotion();dragging=true;
   lastDrag=Time.unscaledTime-Time.unscaledDeltaTime;
  }
  public void OnEndDrag(PointerEventData e){
   if(e.button!=PointerEventData.InputButton.Left)return;
   dragging=false;
   if(Time.unscaledTime-lastDrag>.065f)momentum=Vector2.zero;
  }
  public void OnDrag(PointerEventData e){
   if(!Ready||e.button!=PointerEventData.InputButton.Left)return;
   if(!dragging)OnBeginDrag(e);
   float dt=Mathf.Max(.001f,Time.unscaledTime-lastDrag);
   lastDrag=Time.unscaledTime;
   var before=panPosition;
   Pan(before+e.delta/Scale);
   var velocity=Vector2.ClampMagnitude((panPosition-before)/dt,1800);
   momentum=Vector2.Lerp(momentum,velocity,1-Mathf.Exp(-38*dt));
  }
  public void OnScroll(PointerEventData e){
   if(dragging||!Ready||e.scrollDelta.y==0||!RectTransformUtility.ScreenPointToLocalPointInRectangle(View,e.position,e.enterEventCamera,out var pt))return;
   momentum=Vector2.zero;
   // A letterboxed illustration has no pixels under the cursor in the margins.
   // Clamp to the nearest visible edge before using it as the zoom anchor.
   var half=paper.sizeDelta*(layered?zoom*.5f:.5f);
   var center=paper.anchoredPosition;
   cursor=Vector2.Min(center+half,Vector2.Max(center-half,pt));
   if(zoom==0){
    if(e.scrollDelta.y<0&&Fit*Scale<=1)return;
    zoom=Fit*Scale;
   }
   if(zoom<=0)return;
   float min=layered?1:Mathf.Min(Fit*Scale,1);
   float factor=Mathf.Pow(1.18f,Mathf.Clamp(e.scrollDelta.y,-2,2));
   target=Mathf.Clamp((target>0?target:zoom)*factor,min,4);
  }
 }
 public sealed partial class Arena {
  // The reference occupies the sheet itself. Outside clicks and Escape still
  // close this layer first, without resetting the player's zoom underneath.
  string RuleHelp(Card c){
   string effects=EffectCopy(c);
   bool Has(string word)=>effects.IndexOf(word,System.StringComparison.OrdinalIgnoreCase)>=0;
   var help=new System.Text.StringBuilder();
   var other=new System.Text.StringBuilder();
   void Term(bool relevant,string name,string explanation){
    var list=relevant?help:other;
    if(list.Length>0)list.Append("\n\n");
    list.Append(name).Append("   /   ").Append(explanation);
   }
   Term(c.kind=="Magic"||Has("Flash"),"FLASH",Has("Flash:")?
    "Use the Flash text before or after a block. Main text applies on your Main Step.":
    "Players alternate responses before and after a block. Two passes close the window.");
   Term(c.releaseLv2||c.SoulMagic||Has("Soul Core"),"SOUL CORE",
    c.releaseLv2?"True Release grants Lv2 while this card holds your Soul Core.":
    c.SoulMagic?"With a matching symbol, pay only your Soul Core for this Magic.":
    "Your one special core can pay costs or satisfy the printed Soul Core condition.");
   Term(c.contract||c.Family("Contract")||c.Family("契約")||Has("contract"),"CONTRACT",
    "In Tag Battle, keep a Contract name in only one of your two decks.");
   Term(Has("Burst"),"BURST","Set face down and reveal when the printed condition occurs.");
   Term(c.kind=="Brave"||Has("Brave"),"BRAVE","Combine with a Spirit that meets the printed condition to share its bonuses.");
   Term(Has("protect")||Has("cannot target")||Has("without active"),"PROTECTION",
    "Only the sources or effects named by a protection rule are restricted.");
   bool posture=c.kind=="Spirit"||Has("exhaust")||Has("refresh");
   Term(posture,"EXHAUST","Turn sideways. An exhausted Spirit normally cannot attack or block.");
   Term(posture,"REFRESH","Ready exhausted cards and return spent cores to Reserve. Heavy exhaustion takes an extra refresh.");
   if(c.kind!="Magic")Term(true,"LEVEL","Lv2 needs "+c.level+" cores"+(c.HasLv3?", Lv3 needs "+c.lv3Cores:"")+".");
   if(c.reduce>0)Term(true,"REDUCTION","Matching symbols reduce the printed cost of "+c.cost+" by up to "+c.reduce+".");
   if(other.Length>0)help.Append("\n\nOTHER TERMS\n\n").Append(other.ToString());
   return help.ToString();
  }
  RectTransform clausePanel;
  Card readerCard;
  void BattleRulebook(RectTransform panel,Card card){
   readerCard=card;clausePanel=panel;
   RectTransform book=null;
   void Toggle(){
    if(!panel||modal!=panel)return;
    if(book){book.gameObject.SetActive(!book.gameObject.activeSelf);return;}
    var sheet=Tile(panel,375,443,356,518,new Color32(6,19,32,255));
    sheet.raycastTarget=true;
    book=sheet.rectTransform;book.name="Battle glossary";
    Tile(book,178,2,356,4,Teal);
    Label(book,card.title,178,32,334,54,Gold,19,true);
    var rules=RuleHelp(card);
    var info=card.Rule+(!string.IsNullOrEmpty(card.clubText)&&duel!=null&&duel.clubPlus?"\n\nCLUB+   "+card.clubText:"");
    ReaderRules(book,rules,178,293,338,374);
    var first=book.GetChild(book.childCount-1).gameObject;
    ReaderRules(book,info,178,293,338,374);
    var second=book.GetChild(book.childCount-1).gameObject;
    var marker=Tile(book,94,101,154,3,Gold);
    void Select(bool rule){
     first.SetActive(rule);second.SetActive(!rule);
     marker.rectTransform.anchoredPosition=new Vector2(rule?94:262,-101);
    }
    KeyButton(book,"RULE",94,79,157,36,()=>Select(true));
    KeyButton(book,"INFO",262,79,157,36,()=>Select(false));
    Label(book,"SCROLL TO READ    /    ESC TO CLOSE",178,499,337,26,Teal,14,true);
    Select(rules.Length!=0);
   }
   KeyButton(panel,"RULE / INFO",362,863,152,48,Toggle);
   RefreshClause();
  }
  void PrintReference(RectTransform panel,Card card){
   // The print viewport keeps its original wheel and 1:1 controls. These tabs
   // share a dismissible surface so Escape closes only the topmost layer.
   if(page=="Battle"){BattleRulebook(panel,card);return;}
   int x=1277;
   RectTransform glossary=null;
   bool showingLevels=false;
   void Show(bool levels){
    if(!panel||modal!=panel)return;
    if(glossary){
     bool collapse=glossary.gameObject.activeSelf&&showingLevels==levels;
     glossary.gameObject.SetActive(false);glossary.name="Old glossary";
     Destroy(glossary.gameObject);
     if(collapse)return;
    }
    showingLevels=levels;
    var box=Tile(panel,x,324,430,426,Footer);
    box.raycastTarget=true;glossary=box.rectTransform;glossary.name="Battle glossary";
    Tile(glossary,215,2,430,3,Suit(card)).raycastTarget=false;
    Tile(glossary,215,71,400,1,new Color(.97f,.84f,.48f,.62f)).raycastTarget=false;
    Label(glossary,card.title,215,38,406,64,Gold,18,true);
    string text=levels?card.Rule:EffectCopy(card)+
     "\n\nFLASH   /   Response window before or after a block."+
     "\nEX   /   Matching symbols can reduce a cost."+
     "\nREST   /   Exhausted cards cannot normally attack or block."+
     "\nBP   /   The higher power wins. Equal BP destroys both combatants.";
    ReaderRules(glossary,text,215,243,409,335);
   }
   KeyButton(panel,card.kind=="Magic"?"COST":card.HasLv3?"Lv1 / Lv2 / Lv3":"Lv1 / Lv2",x-112,78,206,39,()=>Show(true));
   KeyButton(panel,"EFFECT KEYWORDS",x+108,78,211,39,()=>Show(false));
  }
  void ReadPrint(int id,bool fromInspector=false){
   var tex=CardImage(id);
   if(!tex||tex==Texture2D.whiteTexture||fallbackPrints.Contains(id)){Inspect(id);return;}
   var panel=DetailPanel(fromInspector?id:-1);
   var view=Node(panel,"Print viewport",U("CardReader/Node_Print_viewport"));
   var surfaceBox=Box(view,U("CardReader/Box"),Ink);
   surfaceBox.raycastTarget=true;
   if(page=="Battle"){
    PlaceUI(view,375,443,356,518);
    PlaceUI(surfaceBox.rectTransform,178,259,356,518);
    surfaceBox.color=new Color(.03f,.04f,.05f,.85f);
   }
   EnsureUI<RectMask2D>(view);
   var edge=Color.Lerp(Suit(db.cards[id]),White,.4f);
   edge.a=.76f;
   int w=Mathf.RoundToInt(view.rect.width),h=Mathf.RoundToInt(view.rect.height);
   Tile(view,w/2,1,w,2,edge).raycastTarget=false;
   Tile(view,w/2,h-1,w,2,edge).raycastTarget=false;
   var reader=EnsureUI<PrintReader>(view);
   var canvas=stage.GetComponentInParent<Canvas>();
   reader.screen=canvas?canvas.rootCanvas:null;
   reader.source=tex;
   reader.paper=Img(view,tex,U("CardReader/Img_tex")).rectTransform;
   if(printClarity&&reader.paper.TryGetComponent<RawImage>(out var ink)&&ink)ink.material=printClarity;
   reader.paper.anchorMin=reader.paper.anchorMax=new Vector2(.5f,.5f);
   FaceSheen(reader.paper,id);
   if(page=="Battle")Tile(panel,375,731,356,50,Footer);
   var label=Txt(panel,"",U("CardReader/Txt"),Teal);
   label.resizeTextForBestFit=false;label.fontSize=16;label.lineSpacing=1;
   reader.SetCaption(label);
   reader.SetZoom(0);
   PrintReference(panel,db.cards[id]);
   var fit=Btn("FIT",U("CardReader/Btn_FIT"),()=>reader.SetZoom(0),true,panel);
   var pixels=Btn("1:1",U("CardReader/Btn_11"),()=>reader.SetZoom(1),false,panel);
   var twice=Btn("2X",U("CardReader/Btn_2X"),()=>reader.SetZoom(2),false,panel);
   var details=Btn("DETAILS",U("CardReader/Btn_DETAILS"),()=>{if(panel&&panel==detailView&&panel==modal)Inspect(id);},false,panel);
   if(page=="Battle"){
    // Leave the full command bar and the right-hand response tray visible.
    PlaceUI(fit,237,782,80,40);
    PlaceUI(pixels,321,782,80,40);
    PlaceUI(twice,405,782,80,40);
    PlaceUI(details,501,782,104,40);
    PlaceUI(label.rectTransform,375,731,356,50);
    label.fontSize=14;
   }
  }
 }
}

namespace BattleSpiritsCrossover {
 using System.Collections.Generic;
 public sealed partial class Arena {
  // Physical copies stay distinct. Only publicly revealed Pieces can enter the
  // strip from an opponent's deck. Hidden draws have no presentation path.
  readonly List<Piece> previousTrash=new List<Piece>(80),previousHand=new List<Piece>(40),
   previousField=new List<Piece>(20),hiddenHand=new List<Piece>(40),previousUsed=new List<Piece>(20),
   publicReveals=new List<Piece>(6),enemyTriggers=new List<Piece>(6);
  Duel previewDuel;
  Piece previousAttacker,enemyReveal;
  Pulse manualHover;
  bool wasFlash;
  RectTransform previousBoard,enemyRail,transferStrip;
  CanvasGroup stripGroup;
  const string EnemyPlay="ENEMY PLAY",EnemyEffect="EFFECT ACTIVE",EnemyFlash="FLASH",EnemyReveal="REVEALED";
  readonly Queue<(int id,string tag)> notices=new Queue<(int,string)>();
  readonly Queue<(string heading,int[] ids)> transfers=new Queue<(string,int[])>();
  readonly List<int> handChanges=new List<int>(6),trashChanges=new List<int>(6);
  int railCard=-1;
  string railTag;
  bool reducedStrip;
  float stripStart;
  float railStart,railEnd,stripEnd,previewScale;
  int[] stripCards;
  string stripHeading;

  void TrackPreviewHover(Pulse pulse){
   if(pulse)pulse.onHover+=()=>manualHover=pulse;
  }
  bool ManualInspection=>ReadingCard||focus!=null||HandDrag.DragActive||
   (manualHover&&manualHover.isActiveAndEnabled&&(manualHover.hover||manualHover.down));

  // Store levels at dispatch. A source can leave the field before commit.
  struct Clause {
   public Card card;
   public Piece enemySource;
   public int level;
   public string timing,name;
   public float until;
  }
  readonly List<Clause> pendingClauses=new List<Clause>(8);
  readonly Dictionary<Card,Clause> activeClauses=new Dictionary<Card,Clause>();
  RectTransform clauseStripe;
  float stripeUntil;
  void RecordClause(Player owner,Piece unit,string phase,string name){
   var c=unit.card;
   if(name=="Play"){
    switch(c.skill){
     case "draw":case "seek":case "search":case "aster":case "revive":case "drain3":
     case "despair":case "lum":case "ritenia":case "strip":case "nurse":case "void":
     case "shark":case "stock":case "rush":case "daisy":case "nest":case "genm":break;
     default:
      if(!duel.clubPlus||!(c.clubSkill=="weaken"||c.clubSkill=="boostEx"||c.clubSkill=="readyGreen"||c.clubSkill=="recoverPurple"))return;
      name="CLUB+";break;
    }
   }
   pendingClauses.Add(new Clause{card=c,enemySource=owner==previewDuel.bot?unit:null,level=name=="Level Up"?Mathf.Max(2,unit.Level):unit.Level,timing=phase,name=name});
  }
  static string ClauseCopy(Clause hit){
   var c=hit.card;
   if(hit.name=="CLUB+"||hit.name=="BP up"||hit.name=="Destroy"&&c.clubSkill=="attackDestroy")return c.clubText;
   string text=c.effect??"";
   int split=text.IndexOf(". Lv2",System.StringComparison.Ordinal);
   if(split<0)split=text.IndexOf(". Flash:",System.StringComparison.Ordinal);
   if(hit.name=="Level Up"&&c.skill=="para"){
    int start=text.IndexOf("First attack",System.StringComparison.Ordinal);
    if(start>=0)text=text.Substring(start);
   }
   if(hit.name=="Level Up"){
    int end=text.IndexOf('.');
    return end<0?text:text.Substring(0,end+1);
   }
   if(hit.timing=="LIFE HIT"&&hit.name=="Destroy Nexus")return "On a direct hit, destroy an enemy Nexus costing up to 4.";
   if(split<0)return text;
   bool first=hit.name=="Play"||hit.timing=="MAIN"||
    hit.timing=="ATTACK"&&(c.skill=="sea"||c.skill=="phoenix")||
    hit.timing=="DESTRUCTION"&&c.skill=="legacy";
   return first?text.Substring(0,split+1):text.Substring(split+2);
  }
  void RefreshClause(){
   RetirePreview(ref clauseStripe);
   if(!ReadingCard||clausePanel!=detailView||readerCard==null||previewDuel!=duel||
      !activeClauses.TryGetValue(readerCard,out var hit)||Time.unscaledTime>=hit.until)return;
   stripeUntil=hit.until;
   clauseStripe=Tile(clausePanel,375,118,356,124,new Color32(5,14,23,247)).rectTransform;
   clauseStripe.name="Active effect clause";
   Tile(clauseStripe,178,16,356,32,new Color32(12,53,56,255));
   Tile(clauseStripe,64,16,128,32,Teal);
   Label(clauseStripe,hit.level>0?"LV"+hit.level+" ACTIVE":"ACTIVE",64,16,120,30,Footer,16,true);
   Label(clauseStripe,hit.timing,242,16,216,30,Gold,17,true);
   var copy=Label(clauseStripe,ClauseCopy(hit),178,77,332,86,White,18);
   copy.alignment=TextAnchor.MiddleLeft;
   copy.horizontalOverflow=HorizontalWrapMode.Wrap;
   copy.lineSpacing=1.04f;
   Tile(clauseStripe,178,123,356,2,Teal);
   EnsureUI<CanvasGroup>(clauseStripe).blocksRaycasts=false;
  }
  RectTransform enemyClausePanel;
  Clause enemyClause;
  string enemyClauseText;
  void UpdateEnemyClause(bool available){
   if(enemyClauseText==null)return;
   if(duel!=previewDuel||Time.unscaledTime>=enemyClause.until){
    enemyClauseText=null;enemyClause=default;RetirePreview(ref enemyClausePanel);
    return;
   }
   // During combat only borrow the static rules area. Keep BP, the response
   // prompt, required blocks and the defender comparison visible.
   bool combat=available&&duel.pending!=null;
   bool visible=available&&!modal&&!retiringDetail&&!timelineOpen&&!transitioning&&!ManualInspection&&
    !duel.over&&(!combat||duel.blocker==null&&duel.window!=2&&!duel.AwaitingPlayer);
   if(visible&&combat){
    var pointer=StagePointer();
    if(pointer.x>=15&&pointer.x<=459&&pointer.y>=350&&pointer.y<=544)visible=false;
   }
   if(enemyClausePanel&&enemyClausePanel.parent!=root)RetirePreview(ref enemyClausePanel);
   if(enemyClausePanel){
    if(enemyClausePanel.gameObject.activeSelf!=visible)enemyClausePanel.gameObject.SetActive(visible);
    return;
   }
   if(!visible)return;
   var panel=Tile(root,combat?237:346,combat?447:315,404,194,new Color32(13,16,23,255)).rectTransform;
   enemyClausePanel=panel;panel.name="Enemy active effect";
   var group=EnsureUI<CanvasGroup>(panel);
   group.blocksRaycasts=group.interactable=false;
   if(combat)Tile(panel,202,97,444,194,new Color32(13,16,23,255));
   Tile(panel,202,17,404,34,new Color32(139,22,47,255));
   Tile(panel,202,1,404,2,Red);
   Label(panel,enemyClause.level>0?"ENEMY   /   LV"+enemyClause.level:"ENEMY EFFECT",92,17,172,30,White,17,true);
   Label(panel,enemyClause.timing,291,17,208,30,White,17,true);
   Label(panel,enemyClause.card.title,202,53,380,34,Gold,20,true);
   Tile(panel,202,72,378,1,Silver);
   var body=Label(panel,enemyClauseText,202,131,376,108,White,19);
   body.alignment=TextAnchor.MiddleLeft;
   body.horizontalOverflow=HorizontalWrapMode.Wrap;
   body.resizeTextForBestFit=true;body.lineSpacing=1.04f;
   Tile(panel,202,193,404,2,Red);
  }
  void CommitClauses(){
   bool changed=false;
   foreach(var entry in pendingClauses){
    var hit=entry;hit.until=Time.unscaledTime+3.2f*AIScale;
    // Check the committed physical piece, never a shared card definition.
    var unit=hit.enemySource;
    hit.enemySource=null;
    if(unit!=null&&(duel.bot.field.Contains(unit)||duel.bot.trash.Contains(unit)||
       previousField.Contains(unit)||enemyTriggers.Contains(unit))){
     var text=ClauseCopy(hit);
     if(!string.IsNullOrWhiteSpace(text)){
      enemyClause=hit;enemyClauseText=text;RetirePreview(ref enemyClausePanel);
     }
    }
    activeClauses[hit.card]=hit;
    if(hit.card==readerCard)changed=true;
   }
   if(changed)RefreshClause();
   pendingClauses.Clear();
  }
  void SnapshotPreviewZones(){
   previousTrash.Clear();previousTrash.AddRange(duel.bot.trash);previousTrash.AddRange(duel.me.trash);
   previousHand.Clear();previousHand.AddRange(duel.me.hand);
   previousField.Clear();previousField.AddRange(duel.bot.field);
   hiddenHand.Clear();hiddenHand.AddRange(duel.bot.hand);
   previousUsed.Clear();
   foreach(var unit in previousField)if(unit.used)previousUsed.Add(unit);
   foreach(var unit in duel.me.field)if(unit.used)previousUsed.Add(unit);
   previousAttacker=duel.pending;wasFlash=duel.flash;
   previousBoard=root;
  }
  void StartPreviewSession(){
   enemyClause=default;enemyClauseText=null;RetirePreview(ref enemyClausePanel);
   previewDuel=duel;previewScale=AIScale;activeClauses.Clear();pendingClauses.Clear();
   notices.Clear();transfers.Clear();railCard=-1;stripCards=null;
   RetirePreview(ref enemyRail);RetirePreview(ref transferStrip);
   SnapshotPreviewZones();
  }
  void RecordReveal(Player owner,Piece unit){
   publicReveals.Add(unit);
   if(owner==previewDuel.bot&&enemyReveal==null)enemyReveal=unit;
  }
  void RecordTrigger(Player owner,Piece unit){
   if(owner==previewDuel.bot&&!enemyTriggers.Contains(unit))enemyTriggers.Add(unit);
  }
  // Each Answer replays from the beginning. Replace the provisional events on
  // every attempt and render only from the committed command's callback.
  void CaptureEnemyBefore(){
   if(previewDuel!=duel)StartPreviewSession();
   SnapshotPreviewZones();
   publicReveals.Clear();enemyTriggers.Clear();enemyReveal=null;
   pendingClauses.Clear();duel.firedClause=RecordClause;
   duel.revealedCard=RecordReveal;duel.triggeredCard=RecordTrigger;
  }
  void ReadTransfers(){
   handChanges.Clear();trashChanges.Clear();
   foreach(var card in duel.me.trash)if(!previousTrash.Contains(card))trashChanges.Add(card.id);
   foreach(var card in duel.bot.trash)if(!previousTrash.Contains(card))trashChanges.Add(card.id);
   foreach(var card in duel.me.hand)if(!previousHand.Contains(card))handChanges.Add(card.id);
   foreach(var card in duel.bot.hand)
    if(previousTrash.Contains(card)||previousField.Contains(card)||publicReveals.Contains(card))handChanges.Add(card.id);
   if(publicReveals.Count>0){
    var ids=new int[publicReveals.Count];
    for(int i=0;i<ids.Length;i++)ids[i]=publicReveals[i].id;
    transfers.Enqueue(("REVEALED CARDS",ids));
   }
   if(trashChanges.Count>0)transfers.Enqueue(("SENT TO TRASH",trashChanges.ToArray()));
   if(handChanges.Count>0)transfers.Enqueue(("ADDED TO HAND",handChanges.ToArray()));
  }
  void ShowEnemyAfter(){
   duel.firedClause=null;duel.revealedCard=null;duel.triggeredCard=null;
   ReadTransfers();
   var bot=duel.bot;
   bool first=true;
   void Notice(Piece card,string tag){
    if(first){
     notices.Clear();railCard=-1;RetirePreview(ref enemyRail);

     first=false;
    }
    notices.Enqueue((card.id,tag));
   }
   if(duel.active==bot&&duel.pending!=null&&previousAttacker!=duel.pending)
    Notice(duel.pending,EnemyPlay);
   foreach(var card in bot.field){
    if(!previousField.Contains(card))Notice(card,EnemyPlay);
    else if(wasFlash&&card.skill=="nest"&&card.used&&!previousUsed.Contains(card))Notice(card,EnemyFlash);
   }
   foreach(var card in bot.trash)
    if(hiddenHand.Contains(card)&&card.card.kind=="Magic")
     Notice(card,wasFlash?EnemyFlash:EnemyPlay);
   if(wasFlash){
    void CaptureNest(Player owner){
     foreach(var source in owner.field)
      if(source.skill=="nest"&&source.used&&!previousUsed.Contains(source))RecordClause(owner,source,"FLASH","Refresh");
    }
    CaptureNest(duel.me);CaptureNest(bot);
   }
   CommitClauses();
   foreach(var source in enemyTriggers)Notice(source,EnemyEffect);
   if(enemyReveal!=null)Notice(enemyReveal,EnemyReveal);
   publicReveals.Clear();enemyTriggers.Clear();enemyReveal=null;
   SnapshotPreviewZones();
  }
  void RetirePreview(ref RectTransform item){
   if(item){item.gameObject.SetActive(false);Destroy(item.gameObject);}
   item=null;
  }
  void InspectNotice(){
   if(ManualInspection&&!ReadingCard||HandDrag.DragActive||railCard<0||page!="Battle"||previewDuel!=duel||busy||choosing||modal&&!ReadingCard)return;
   int id=railCard;
   railCard=-1;RetirePreview(ref enemyRail);
   Inspect(id);
  }
  void RenderNotice(RectTransform parent){
   RetirePreview(ref enemyRail);
   var edge=railTag==EnemyFlash?(Color)new Color32(255,114,130,255):railTag==EnemyEffect?Gold:railTag==EnemyReveal?new Color32(196,219,234,255):Teal;
   var chip=Tile(parent,770,707,410,32,new Color32(5,14,23,247),plate);
   enemyRail=chip.rectTransform;enemyRail.name="Enemy card shortcut";
   chip.raycastTarget=true;
   EnsureUI<Button>(chip).onClick.AddListener(InspectNotice);
   Tile(enemyRail,70,16,128,26,edge);
   Label(enemyRail,railTag,70,16,122,26,Footer,15,true);
   var title=Label(enemyRail,db.cards[railCard].title,270,16,256,28,White,16,true);
   title.lineSpacing=1;
  }
  void HideTransfers(){
   stripCards=null;transfers.Clear();RetirePreview(ref transferStrip);
  }
  void RenderTransfers(RectTransform parent){
   RetirePreview(ref transferStrip);
   int n=Mathf.Min(6,stripCards.Length),extra=stripCards.Length-n;
   int w=Mathf.Max(238,56*n+24+(extra>0?46:0));
   var tray=Tile(parent,770,774,w,96,new Color32(5,15,27,238),plate);
   transferStrip=tray.rectTransform;transferStrip.name="Card transfers";
   stripGroup=EnsureUI<CanvasGroup>(transferStrip);
   var edge=stripHeading=="SENT TO TRASH"?Red:stripHeading=="ADDED TO HAND"?Teal:Sky;
   Tile(transferStrip,w/2,1,w-18,2,edge);
   Tile(transferStrip,w/2,25,w-24,1,new Color32(110,173,201,120));
   Label(transferStrip,stripHeading,w/2,13,w-48,22,White,15,true);
   Label(transferStrip,"×",w-16,13,23,22,edge,18,true);
   int x=(w-56*n-(extra>0?46:0))/2+28;
   for(int i=0;i<n;i++){
    Tile(transferStrip,x+i*56,60,46,66,edge);
    Mini(transferStrip,stripCards[i],x+i*56,60,44);
   }
   if(extra>0)Label(transferStrip,"+"+extra,w-31,60,48,38,Gold,20,true);
   var hit=Tile(transferStrip,w/2,48,w,96,Color.clear);
   hit.raycastTarget=true;EnsureUI<Button>(hit).onClick.AddListener(HideTransfers);
  }
  void TickEnemyPreview(){
   bool live=duel!=null&&viewing==null&&page=="Battle"&&!busy&&root;
   UpdateEnemyClause(live&&!choosing&&!duel.PendingChoice);
   if(!live)return;
   if(previewDuel!=duel)StartPreviewSession();
   if(choosing||duel.PendingChoice||modal&&!ReadingCard)return;
   if(previousBoard!=root){
    // Core recall and recycling can finish without an interactive command.
    ReadTransfers();SnapshotPreviewZones();
   }
   float now=Time.unscaledTime;
   if(previewScale!=AIScale){
    float ratio=AIScale/previewScale;
    railStart=now+(railStart-now)*ratio;
    railEnd=now+(railEnd-now)*ratio;
    stripStart=now+(stripStart-now)*ratio;stripEnd=now+(stripEnd-now)*ratio;
    previewScale=AIScale;
   }
   if(railCard>=0&&now>=railEnd){railCard=-1;RetirePreview(ref enemyRail);}
   if(railCard<0&&notices.Count>0){
    (railCard,railTag)=notices.Dequeue();

    railStart=now;railEnd=now+1.24f*AIScale;
    EnemyCardCue(railTag==EnemyFlash||railTag==EnemyEffect);
   }
   var parent=ReadingCard?detailView:root;
   if(clauseStripe&&now>=stripeUntil)RetirePreview(ref clauseStripe);
   if(railCard>=0&&(!enemyRail||enemyRail.parent!=parent))RenderNotice(parent);
   if(stripCards!=null&&now>=stripEnd){stripCards=null;RetirePreview(ref transferStrip);}
   if(stripCards==null&&transfers.Count>0){
    (stripHeading,stripCards)=transfers.Dequeue();
    reducedStrip=ReducedMotion;stripStart=now;stripEnd=now+1.6f*AIScale;
   }
   if(stripCards!=null){
    if(!transferStrip||transferStrip.parent!=parent)RenderTransfers(parent);
    float progress=Mathf.Clamp01(Mathf.Min(now-stripStart,stripEnd-now)/Mathf.Max(.001f,.14f*AIScale));
    float eased=1-(1-progress)*(1-progress);
    stripGroup.alpha=eased;
    transferStrip.localScale=Vector3.one*(reducedStrip?1f:.89f+.11f*eased);
   }
  }
 }
}
