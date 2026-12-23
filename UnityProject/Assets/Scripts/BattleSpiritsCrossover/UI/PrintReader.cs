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
  static string[] layeredLabels,printLabels;
  static Vector2Int printSize;
  string[] labels;
  static string[] BuildLabels(string prefix,string separator){
   var result=new string[401];
   for(int i=0;i<result.Length;i++)
    result[i]=prefix+i+"%"+separator+"WHEEL ZOOM   /   DRAG PAN   /   DOUBLE-CLICK RESET";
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
    if(layeredLabels==null)layeredLabels=BuildLabels("","   /   ");
    labels=layeredLabels;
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
   if(labels!=null)caption.text=percent>=0&&percent<labels.Length?labels[percent]:"FIT   /   WHEEL ZOOM   /   DRAG PAN   /   DOUBLE-CLICK RESET";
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
  void PrintReference(RectTransform panel,Card card){
   // The print viewport keeps its original wheel and 1:1 controls. These tabs
   // share a dismissible surface so Escape closes only the topmost layer.
   int x=page=="Battle"?805:1277;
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
    PlaceUI(view,286,416,524,736);
    PlaceUI(surfaceBox.rectTransform,262,368,524,736);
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
    PlaceUI(fit,77,813,106,44);
    PlaceUI(pixels,191,813,106,44);
    PlaceUI(twice,305,813,106,44);
    PlaceUI(details,457,813,182,44);
    PlaceUI(label.rectTransform,286,25,524,44);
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
  bool wasFlash,manualAtCommit;
  RectTransform previousBoard,enemyRail,transferStrip;
  CanvasGroup railGroup;
  const string EnemyPlay="ENEMY PLAY",EnemyEffect="EFFECT ACTIVE",EnemyFlash="FLASH",EnemyReveal="REVEALED";
  readonly Queue<(int id,string tag)> notices=new Queue<(int,string)>();
  readonly Queue<(string heading,int[] ids)> transfers=new Queue<(string,int[])>();
  readonly List<int> handChanges=new List<int>(6),trashChanges=new List<int>(6);
  int railCard=-1;
  string railTag;
  bool compactRail;
  float railStart,railEnd,stripEnd,previewScale;
  int[] stripCards;
  string stripHeading;

  void TrackPreviewHover(Pulse pulse){
   if(pulse)pulse.onHover+=()=>manualHover=pulse;
  }
  bool ManualInspection=>ReadingCard||focus!=null||HandDrag.DragActive||
   (manualHover&&manualHover.isActiveAndEnabled&&(manualHover.hover||manualHover.down));

  void SnapshotPreviewZones(){
   previousTrash.Clear();previousTrash.AddRange(duel.bot.trash);previousTrash.AddRange(duel.me.trash);
   previousHand.Clear();previousHand.AddRange(duel.me.hand);
   previousField.Clear();previousField.AddRange(duel.bot.field);
   hiddenHand.Clear();hiddenHand.AddRange(duel.bot.hand);
   previousUsed.Clear();
   foreach(var unit in previousField)if(unit.used)previousUsed.Add(unit);
   previousAttacker=duel.pending;wasFlash=duel.flash;
   previousBoard=root;
  }
  void StartPreviewSession(){
   previewDuel=duel;previewScale=AIScale;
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
   duel.revealedCard=null;duel.triggeredCard=null;
   ReadTransfers();
   var bot=duel.bot;
   bool first=true;
   void Notice(Piece card,string tag){
    if(first){
     notices.Clear();railCard=-1;RetirePreview(ref enemyRail);
     manualAtCommit=ManualInspection;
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
   if(railCard<0||page!="Battle"||previewDuel!=duel||busy||choosing||modal&&!ReadingCard)return;
   int id=railCard;
   railCard=-1;RetirePreview(ref enemyRail);
   Inspect(id);
  }
  void RenderNotice(RectTransform parent){
   RetirePreview(ref enemyRail);
   var edge=railTag==EnemyFlash?Red:railTag==EnemyEffect?Gold:railTag==EnemyReveal?new Color32(196,219,234,255):Teal;
   var tone=railTag==EnemyFlash?new Color32(149,23,51,255):railTag==EnemyEffect?new Color32(6,85,67,255):
    railTag==EnemyReveal?new Color32(63,82,103,255):new Color32(21,65,78,255);
   if(compactRail){
    // Leave the reader's wheel target, caption, glossary and command row intact.
    var chip=Tile(parent,ReadingCard?782:265,790,438,54,Footer,plate);
    enemyRail=chip.rectTransform;enemyRail.name="Enemy card shortcut";
    chip.raycastTarget=true;
    EnsureUI<Button>(chip).onClick.AddListener(InspectNotice);
    Tile(enemyRail,12,27,4,30,edge);
    string prefix=railTag==EnemyEffect?"Enemy effect":railTag==EnemyReveal?"Enemy revealed":"Enemy played";
    Label(enemyRail,prefix+": "+db.cards[railCard].title,219,17,400,28,White,16,true);
    Label(enemyRail,"Click to view",219,40,394,22,edge,15,true);
    return;
   }
   enemyRail=Tile(parent,328,410,398,620,Footer,plate).rectTransform;
   enemyRail.name="Enemy card preview";
   railGroup=EnsureUI<CanvasGroup>(enemyRail);
   railGroup.blocksRaycasts=railGroup.interactable=false;
   Tile(enemyRail,199,23,388,38,tone,plate);
   Tile(enemyRail,199,43,366,2,edge);
   Label(enemyRail,railTag,199,22,366,34,White,21,true);
   Inspector(enemyRail,railCard,199,331,386,564);
  }
  void HideTransfers(){
   stripCards=null;transfers.Clear();RetirePreview(ref transferStrip);
  }
  void RenderTransfers(RectTransform parent){
   RetirePreview(ref transferStrip);
   int n=Mathf.Min(6,stripCards.Length),extra=stripCards.Length-n;
   int w=Mathf.Max(230,68*n+28+(extra>0?52:0));
   int y=duel.AwaitingPlayer&&(duel.flash||duel.window==2)&&!hideTray?551:614;
   var tray=Tile(parent,800,y,w,126,new Color32(6,16,28,244),plate);
   transferStrip=tray.rectTransform;transferStrip.name="Card transfers";
   var edge=stripHeading=="SENT TO TRASH"?Red:stripHeading=="ADDED TO HAND"?Teal:Sky;
   Tile(transferStrip,w/2,1,w-24,2,edge);
   Label(transferStrip,stripHeading,w/2,17,w-24,26,White,16,true);
   int x=(w-68*n-(extra>0?52:0))/2+34;
   for(int i=0;i<n;i++)Mini(transferStrip,stripCards[i],x+i*68,74,58);
   if(extra>0)Label(transferStrip,"+"+extra,w-38,74,56,44,Gold,22,true);
   // A single receiver covers thumbnail masks, margins and heading.
   var hit=Tile(transferStrip,w/2,63,w,126,Color.clear);
   hit.raycastTarget=true;EnsureUI<Button>(hit).onClick.AddListener(HideTransfers);
  }
  void TickEnemyPreview(){
   if(duel==null||viewing!=null||page!="Battle"||busy||!root)return;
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
    stripEnd=now+(stripEnd-now)*ratio;
    previewScale=AIScale;
   }
   if(railCard>=0&&now>=railEnd){railCard=-1;RetirePreview(ref enemyRail);}
   if(railCard<0&&notices.Count>0){
    (railCard,railTag)=notices.Dequeue();
    compactRail=manualAtCommit||ManualInspection;
    railStart=now;railEnd=now+1.24f*AIScale;
    EnemyCardCue(railTag==EnemyFlash||railTag==EnemyEffect);
   }
   var parent=ReadingCard?detailView:root;
   if(railCard>=0){
    bool shrink=!compactRail&&ManualInspection;
    if(shrink)compactRail=true;
    if(shrink||!enemyRail||enemyRail.parent!=parent)RenderNotice(parent);
    if(!compactRail){
     float slide=Mathf.Min(.18f,(railEnd-railStart)*.32f);
     float u=1-Mathf.Clamp01((now-railStart)/slide);
     enemyRail.anchoredPosition=new Vector2(328-530*u*u*u,-410);
     railGroup.alpha=Mathf.Min(1-u*u,Mathf.Clamp01((railEnd-now)/slide));
    }
   }
   if(stripCards!=null&&now>=stripEnd){stripCards=null;RetirePreview(ref transferStrip);}
   if(stripCards==null&&transfers.Count>0){
    (stripHeading,stripCards)=transfers.Dequeue();
    stripEnd=now+1.6f*AIScale;
   }
   if(stripCards!=null){
    if(!transferStrip||transferStrip.parent!=parent)RenderTransfers(parent);
    // A glossary can be toggled without rebuilding the surrounding reader.
    var terms=ReadingCard?detailView.Find("Battle glossary"):null;
    bool hide=terms&&terms.gameObject.activeSelf;
    if(transferStrip.gameObject.activeSelf==hide)transferStrip.gameObject.SetActive(!hide);
   }
  }
 }
}
