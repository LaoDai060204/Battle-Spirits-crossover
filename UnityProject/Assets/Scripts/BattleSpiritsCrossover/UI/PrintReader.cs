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
