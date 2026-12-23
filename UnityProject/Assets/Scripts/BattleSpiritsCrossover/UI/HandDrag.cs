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
  // One shared pointer selection per dealt hand. Keep the deal and drag writers exclusive.
  internal sealed class Fan { internal int selected=-1; internal bool dragging; internal System.Func<bool> canHover; }
  Fan fan;
  int slot,order;
  bool raised;
  Vector2 home,shift,velocity;
  Pulse source;
  UnityEngine.UI.Graphic hit;
  Vector4 padding;
  internal void Arrange(Fan group,int seat,Pulse pulse){
   if(!pulse||!pulse.rim)return;
   source=pulse;
   fan=group;slot=seat;rect=(RectTransform)transform;home=rect.anchoredPosition;
   hit=pulse.rim;padding=hit.raycastPadding;
   pulse.onHover+=Raise;
   pulse.leave+=Lower;
   if(pulse.hover)Raise();
  }
  void Raise(){
   if(!source||!hit||!rect||fan.dragging||raised||!fan.canHover())return;
   fan.selected=slot;raised=true;
   order=rect.GetSiblingIndex();rect.SetAsLastSibling();
   // Extend the lower hit edge to keep a stationary pointer over the lifted card.
   hit.raycastPadding=padding+new Vector4(0,-27,0,0);
  }
  void Lower(){
   if(!raised)return;
   raised=false;
   if(fan.selected==slot)fan.selected=-1;
   if(hit)hit.raycastPadding=padding;
   if(rect)rect.SetSiblingIndex(order);
  }
  void LateUpdate(){
   if(fan==null||moving)return;
   int distance=slot-fan.selected;
   Vector2 goal=fan.selected<0?Vector2.zero:distance==0?new Vector2(0,24):
    new Vector2(Mathf.Sign(distance)*(Mathf.Abs(distance)==1?21:Mathf.Abs(distance)==2?11:4),0);
   // Reserve both paging controls, including the rotated outer corners.
   goal.x=Mathf.Clamp(goal.x,1054-home.x,1452-home.x);
   if(shift.Equals(goal)&&velocity.sqrMagnitude==0)return;
   // Exact damped spring with a small overshoot, stable across variable frame rates.
   float dt=Time.unscaledDeltaTime,decay=Mathf.Exp(-20*dt),c=Mathf.Cos(16*dt),s=Mathf.Sin(16*dt);
   var error=shift-goal;
   shift=goal+decay*(error*c+(velocity+20*error)*(s/16));
   velocity=decay*(velocity*c-(20*velocity+656*error)*(s/16));
   if((shift-goal).sqrMagnitude<.001f&&velocity.sqrMagnitude<.2f){shift=goal;velocity=Vector2.zero;}
   rect.anchoredPosition=home+shift;
  }
  public void OnBeginDrag(PointerEventData e){
   if(!allowed()||e.button!=PointerEventData.InputButton.Left)return;
   if(!RectTransformUtility.ScreenPointToLocalPointInRectangle(zone,e.pressPosition,e.pressEventCamera,out start))return;
   rect=(RectTransform)transform;
   if(fan!=null){Lower();fan.dragging=true;}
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
   if(fan!=null)fan.dragging=false;
   rect.anchoredPosition=origin;rect.localRotation=rotation;rect.SetSiblingIndex(index);
   if(!allowed()||!RectTransformUtility.ScreenPointToLocalPointInRectangle(zone,e.position,e.pressEventCamera,out var local))return;
   if(Mathf.Abs(local.x)<610&&local.y>=-185&&local.y<=72)drop(0);
   else if(Mathf.Abs(local.x-start.x)>65)drop(local.x<start.x?1:-1);
  }
 }
}
