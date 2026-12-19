using UnityEngine;
using UnityEngine.EventSystems;
namespace BattleSpiritsCrossover {
 public sealed class HandDrag:MonoBehaviour,IBeginDragHandler,IDragHandler,IEndDragHandler {
  public RectTransform zone;
  public System.Action<int> drop;
  public System.Func<bool> allowed;
  RectTransform rect;
  Vector2 start,origin;
  Quaternion rotation;
  int index;
  bool moving;
  public void OnBeginDrag(PointerEventData e){
   if(!allowed()||e.button!=PointerEventData.InputButton.Left)return;
   if(!RectTransformUtility.ScreenPointToLocalPointInRectangle(zone,e.pressPosition,e.pressEventCamera,out start))return;
   rect=(RectTransform)transform;
   index=rect.GetSiblingIndex();rect.SetAsLastSibling();rotation=rect.localRotation;
   rect.localRotation=Quaternion.identity;origin=rect.anchoredPosition;
   moving=true;e.eligibleForClick=false;
  }
  public void OnDrag(PointerEventData e){
   if(!moving)return;
   if(RectTransformUtility.ScreenPointToLocalPointInRectangle(zone,e.position,e.pressEventCamera,out var point))rect.anchoredPosition=origin+point-start;
  }
  public void OnEndDrag(PointerEventData e){
   if(!moving)return;
   moving=false;
   rect.anchoredPosition=origin;rect.localRotation=rotation;rect.SetSiblingIndex(index);
   if(!allowed()||!RectTransformUtility.ScreenPointToLocalPointInRectangle(zone,e.position,e.pressEventCamera,out var local))return;
   if(Mathf.Abs(local.x)<610&&local.y>=-185&&local.y<=72)drop(0);
   else if(Mathf.Abs(local.x-start.x)>65)drop(local.x<start.x?1:-1);
  }
 }
}
