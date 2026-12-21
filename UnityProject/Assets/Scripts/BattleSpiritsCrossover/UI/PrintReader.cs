using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
namespace BattleSpiritsCrossover {
 public sealed class PrintReader:MonoBehaviour,IDragHandler,IScrollHandler {
  public RectTransform paper;
  public Text caption;
  public Canvas screen;
  public Texture2D source;
  float zoom,previousScale=-1;
  RectTransform View=>(RectTransform)transform;
  float Fit=>Mathf.Min(View.rect.width/source.width,View.rect.height/source.height);
  float Scale=>Mathf.Max(.01f,View.lossyScale.x);
  Vector2 cursor;
  float target;
  bool layered;
  public static void Attach(RectTransform view,RectTransform content){
   if(!view.GetComponent<RectMask2D>())view.gameObject.AddComponent<RectMask2D>();
   var reader=view.gameObject.AddComponent<PrintReader>();
   reader.layered=true;reader.paper=content;
   content.anchorMin=content.anchorMax=content.pivot=new Vector2(.5f,.5f);
   content.anchoredPosition=Vector2.zero;
   reader.SetZoom(1);
  }
  void LateUpdate(){
   if(!paper)return;
   if(!layered&&!Mathf.Approximately(Scale,previousScale)){
    // Opening the panel also scales its viewport. Preserve an early wheel/drag input.
    var center=paper.anchoredPosition;
    ApplyZoom(zoom);Pan(center);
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
   target=0;
   ApplyZoom(factor);
   Pan(Vector2.zero);
  }
  void ApplyZoom(float factor){
   previousScale=Scale;
   if(layered){
    zoom=Mathf.Clamp(factor,1,4);
    paper.localScale=new Vector3(zoom,zoom,1);
    return;
   }
   zoom=factor==0?0:Mathf.Clamp(factor,Mathf.Min(.25f,Fit*Scale),4);
   float size=zoom==0?Fit:zoom/Scale;
   paper.sizeDelta=new Vector2(source.width,source.height)*size;
   caption.text=source.width+" x "+source.height+"   /   "+Mathf.RoundToInt(size*Scale*100)+"%    DRAG TO PAN";
  }
  void Pan(Vector2 point){
   var limit=Vector2.Max(Vector2.zero,(paper.sizeDelta*(layered?zoom:1)-View.rect.size)*.5f);
   var pos=Vector2.Min(limit,Vector2.Max(-limit,point));
   if(!layered&&zoom==1){
    // Align the bottom left texture boundary to the framebuffer pixel grid.
    var origin=(pos-paper.sizeDelta*.5f)*Scale+new Vector2(Screen.width,Screen.height)*.5f;
    pos+=new Vector2(Mathf.Round(origin.x)-origin.x,Mathf.Round(origin.y)-origin.y)/Scale;
   }
   paper.anchoredPosition=pos;
  }
  public void OnDrag(PointerEventData e){
   if(e.button!=PointerEventData.InputButton.Left)return;
   target=0;Pan(paper.anchoredPosition+e.delta/Scale);
  }
  public void OnScroll(PointerEventData e){
   if(!RectTransformUtility.ScreenPointToLocalPointInRectangle(View,e.position,e.pressEventCamera,out var pt))return;
   cursor=pt;
   if(zoom==0)zoom=Fit*Scale;
   float min=layered?1:Mathf.Min(Fit*Scale,1);
   float factor=Mathf.Pow(1.18f,Mathf.Clamp(e.scrollDelta.y,-2,2));
   target=Mathf.Clamp((target>0?target:zoom)*factor,min,4);
  }
 }
 public sealed partial class Arena {
  void ReadPrint(int id){
   var panel=DetailPanel();
   var tex=CardImage(id);
   if(!tex||tex==Texture2D.whiteTexture){Inspect(id);return;}
   var view=Node(panel,"Print viewport",U("CardReader/Node_Print_viewport"));
   Box(view,U("CardReader/Box"),Ink).raycastTarget=true;
   var reader=view.gameObject.GetComponent<PrintReader>();
   reader.screen=stage.GetComponentInParent<Canvas>().rootCanvas;
   reader.source=tex;
   reader.paper=Img(view,tex,U("CardReader/Img_tex")).rectTransform;
   if(printClarity)reader.paper.GetComponent<RawImage>().material=printClarity;
   reader.paper.anchorMin=reader.paper.anchorMax=new Vector2(.5f,.5f);
   FaceSheen(reader.paper,id);
   reader.caption=Txt(panel,"",U("CardReader/Txt"),Teal);
   reader.SetZoom(0);
   Btn("FIT",U("CardReader/Btn_FIT"),()=>reader.SetZoom(0),true,panel);
   Btn("1:1",U("CardReader/Btn_11"),()=>reader.SetZoom(1),false,panel);
   Btn("2X",U("CardReader/Btn_2X"),()=>reader.SetZoom(2),false,panel);
   Btn("DETAILS",U("CardReader/Btn_DETAILS"),()=>{Close();Inspect(id);},false,panel);
  }
 }
}
