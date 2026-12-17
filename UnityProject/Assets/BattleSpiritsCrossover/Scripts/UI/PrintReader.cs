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
  float Scale=>Mathf.Max(.01f,screen.scaleFactor);
  void LateUpdate(){if(!Mathf.Approximately(Scale,previousScale))SetZoom(zoom);}
  public void SetZoom(float factor){
   previousScale=Scale;
   zoom=factor==0?0:Mathf.Clamp(factor,.25f,4);
   float size=zoom==0?Fit:zoom/Scale;
   paper.sizeDelta=new Vector2(source.width,source.height)*size;
   Pan(Vector2.zero);
   caption.text=source.width+" x "+source.height+"   /   "+Mathf.RoundToInt(size*Scale*100)+"%    DRAG TO PAN";
  }
  void Pan(Vector2 point){
   var limit=Vector2.Max(Vector2.zero,(paper.sizeDelta-View.rect.size)*.5f);
   var pos=Vector2.Min(limit,Vector2.Max(-limit,point));
   if(zoom==1){
    // Align the bottom left texture boundary to the framebuffer pixel grid.
    var origin=(pos-paper.sizeDelta*.5f)*Scale+new Vector2(Screen.width,Screen.height)*.5f;
    pos+=new Vector2(Mathf.Round(origin.x)-origin.x,Mathf.Round(origin.y)-origin.y)/Scale;
   }
   paper.anchoredPosition=pos;
  }
  public void OnDrag(PointerEventData e){Pan(paper.anchoredPosition+e.delta/Scale);}
  public void OnScroll(PointerEventData e){
   if(!RectTransformUtility.ScreenPointToLocalPointInRectangle(View,e.position,e.pressEventCamera,out var pt))return;
   var before=paper.anchoredPosition;
   float old=paper.sizeDelta.x;
   SetZoom((zoom==0?Fit*Scale:zoom)*Mathf.Pow(1.18f,Mathf.Clamp(e.scrollDelta.y,-2,2)));
   Pan(pt+(before-pt)*(paper.sizeDelta.x/old));
  }
 }
 public sealed partial class Arena {
  void ReadPrint(int id){
   Close();var panel=Panel();
   var tex=CardImage(id);
   var view=Node(panel,"Print viewport",20,8,1560,788);
   view.gameObject.AddComponent<RectMask2D>();
   Box(view,0,0,1560,788,Ink).raycastTarget=true;
   var reader=view.gameObject.AddComponent<PrintReader>();
   reader.screen=stage.GetComponentInParent<Canvas>().rootCanvas;
   reader.source=tex;
   reader.paper=Img(view,tex,0,0,1,1).rectTransform;
   reader.paper.anchorMin=reader.paper.anchorMax=new Vector2(.5f,.5f);
   reader.caption=Txt(panel,"",485,809,523,62,21,Teal);
   reader.SetZoom(1);
   Btn("FIT",30,812,143,62,()=>reader.SetZoom(0),false,panel);
   Btn("1:1",179,812,143,62,()=>reader.SetZoom(1),true,panel);
   Btn("2X",328,812,143,62,()=>reader.SetZoom(2),false,panel);
   Btn("DETAILS",1020,812,258,62,()=>{Close();Inspect(id);},false,panel);
  }
 }
}
