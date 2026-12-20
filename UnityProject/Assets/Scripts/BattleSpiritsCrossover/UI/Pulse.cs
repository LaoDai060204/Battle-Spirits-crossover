using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
namespace BattleSpiritsCrossover {
 public class Pulse:MonoBehaviour,IPointerEnterHandler,IPointerExitHandler,IPointerDownHandler,IPointerUpHandler,IPointerClickHandler,IScrollHandler {
  public System.Action right,leave;
  public System.Action<int> wheel;
  public void OnPointerClick(PointerEventData e){if(e.button==PointerEventData.InputButton.Right)right?.Invoke();}
  public void OnScroll(PointerEventData e){if(wheel!=null)wheel(e.scrollDelta.y>0?-1:1);else if(transform.parent)ExecuteEvents.ExecuteHierarchy(transform.parent.gameObject,e,ExecuteEvents.scrollHandler);}
  public bool hover,down,card,liftHand;
  float lifted,shift;
  public Graphic rim;
  public Color idle;
  public System.Action onHover;
  MetalButton metal;
  float heat,compression,release,travel=1;
  bool settling;
  void OnEnable(){metal=GetComponent<MetalButton>();}
  public void OnPointerEnter(PointerEventData e){
   hover=settling=true;travel=0;onHover?.Invoke();
  }
  public void OnPointerExit(PointerEventData e){leave?.Invoke();hover=down=false;settling=true;}
  public void OnPointerDown(PointerEventData e){
   if(e.button!=PointerEventData.InputButton.Left)return;
   down=settling=true;compression=.62f;release=0;
  }
  public void OnPointerUp(PointerEventData e){
   if(!down)return;
   down=false;release=1;travel=0;settling=true;
  }
  void Update(){
   if(!settling||!rim)return;
   float dt=Mathf.Min(.06f,Time.unscaledDeltaTime);
   heat=Mathf.MoveTowards(heat,hover?1:0,dt*7);
   compression=Mathf.MoveTowards(compression,down?1:0,dt*13);
   travel=Mathf.Min(1,travel+dt*2.4f);
   release=Mathf.Max(0,release-dt*3.6f);
   float bounce=release*Mathf.Sin((1-release)*7.8f);
   float lift=card?.072f:metal&&metal.major?.044f:.024f;
   transform.localScale=Vector3.one*(1+heat*lift-compression*.052f+bounce*.034f);
   if(liftHand){
    float y=down?0:heat*18;var rect=(RectTransform)transform;
    rect.anchoredPosition+=Vector2.up*(y-lifted);lifted=y;
   }
   if(metal&&!card&&!metal.major&&((RectTransform)transform).sizeDelta.x>=140){
    float x=heat*12;
    ((RectTransform)transform).anchoredPosition+=Vector2.right*(x-shift);shift=x;
   }
   if(metal)metal.Paint(heat,travel,compression);
   else rim.color=Color.Lerp(Color.Lerp(idle,new Color(1,.83f,.15f),heat),Color.white,compression);
   settling=release>0||travel<1||heat!=(hover?1:0)||compression!=(down?1:0);
  }
 }
}
