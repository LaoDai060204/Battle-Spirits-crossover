using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
namespace BattleSpiritsCrossover {
public class Pulse : MonoBehaviour,IPointerEnterHandler,IPointerExitHandler,IPointerDownHandler,IPointerUpHandler {
 public bool hover,down,card;
 public Graphic rim;
 public Color idle;
 public System.Action onHover;
 public void OnPointerEnter(PointerEventData e){hover=true;onHover?.Invoke();}
 public void OnPointerExit(PointerEventData e){hover=false;down=false;}
 public void OnPointerDown(PointerEventData e){down=true;}
 public void OnPointerUp(PointerEventData e){down=false;}
 void Update(){
  if(!down&&!hover&&transform.localScale==Vector3.one&&rim.color==idle)return;
  float k=1-Mathf.Exp(-24*Time.unscaledDeltaTime);
  transform.localScale=Vector3.Lerp(transform.localScale,Vector3.one*(down ? 0.93f:hover?(card?1.09f:1.04f):1),k);
  rim.color=Color.Lerp(rim.color,down?Color.white:hover?new Color(1,.83f,.15f):idle,k);
 }
}
}
