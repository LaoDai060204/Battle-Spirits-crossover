using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
namespace BattleSpiritsCrossover {
 public class Pulse:MonoBehaviour,IPointerEnterHandler,IPointerExitHandler,IPointerDownHandler,IPointerUpHandler,IPointerClickHandler,IScrollHandler {
  public System.Action right,leave;
  public System.Action<int> wheel;
  public void OnPointerClick(PointerEventData e){if(e.button==PointerEventData.InputButton.Right)right?.Invoke();}
  public void OnScroll(PointerEventData e){if(e.scrollDelta.y==0)return;if(wheel!=null)wheel(e.scrollDelta.y>0?-1:1);else if(transform.parent)ExecuteEvents.ExecuteHierarchy(transform.parent.gameObject,e,ExecuteEvents.scrollHandler);}
  public bool hover,down,card,liftHand;
  float lifted;
  public Graphic rim;
  public Color idle;
  public System.Action onHover;
  MetalButton metal;
  Button button;
  float heat,compression,release,travel=1;
  bool settling;
  void OnEnable(){TryGetComponent(out metal);TryGetComponent(out button);}
  void OnApplicationFocus(bool active){if(!active)ResetPulse();}
  void OnDisable()=>ResetPulse();
  void ResetPulse(){
   if(!hover&&!down&&!settling&&lifted==0)return;
   hover=down=settling=false;
   if(lifted!=0)((RectTransform)transform).anchoredPosition-=Vector2.up*lifted;
   if(card)transform.localScale=Vector3.one;
   lifted=heat=compression=release=0;travel=1;
   if(metal)metal.Paint(0,1,0);
   else if(rim)rim.color=idle;
  }
  bool Disabled=>button&&!button.IsInteractable();
  public void OnPointerEnter(PointerEventData e){
   if(Disabled)return;
   hover=settling=true;travel=0;if(metal){heat=1;metal.Paint(1,0,0);}onHover?.Invoke();
  }
  public void OnPointerExit(PointerEventData e){leave?.Invoke();hover=down=false;travel=1;release=0;settling=true;}
  public void OnPointerDown(PointerEventData e){
   if(Disabled||e.button!=PointerEventData.InputButton.Left)return;
   down=settling=true;compression=1;release=0;if(metal)metal.Paint(1,travel,1);
  }
  public void OnPointerUp(PointerEventData e){
   if(!down)return;
   down=false;release=1;travel=1;if(metal){compression=0;metal.Paint(heat,1,0);}settling=true;
  }
  void Update(){
   if(!settling||!rim)return;
   float dt=Mathf.Min(.06f,Time.unscaledDeltaTime);
   heat=Mathf.MoveTowards(heat,hover?1:0,dt*20);
   compression=Mathf.MoveTowards(compression,down?1:0,dt*13);
   travel=Mathf.Min(1,travel+dt*4.6f);
   release=Mathf.Max(0,release-dt*8);
   float bounce=release*Mathf.Sin((1-release)*7.8f);
   // Keep button hit areas fixed while the mesh animates its pressed state.
   if(card)transform.localScale=Vector3.one*(1+heat*.035f-compression*.03f+bounce*.017f);
   if(liftHand){
    float y=down?0:heat*18;var rect=(RectTransform)transform;
    rect.anchoredPosition+=Vector2.up*(y-lifted);lifted=y;
   }
   if(metal){
    float eased=heat*heat*(3-2*heat);
    metal.Paint(eased,travel*travel*(3-2*travel),Mathf.Clamp(compression-bounce*.32f,-.22f,1));
   }
   else rim.color=Color.Lerp(Color.Lerp(idle,new Color32(255,212,59,255),heat),Color.white,compression);
   settling=release>0||travel<1||heat!=(hover?1:0)||compression!=(down?1:0);
  }
 }
}
