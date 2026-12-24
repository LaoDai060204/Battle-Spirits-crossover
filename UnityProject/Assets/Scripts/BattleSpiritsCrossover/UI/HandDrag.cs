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
  int pendingOrder=-1;
  bool moving;
  // Only the physical left-button drag owns the board, never a hover.
  static HandDrag capture;
  internal static bool DragActive=>capture&&capture.isActiveAndEnabled&&capture.moving;
  internal static bool CancelActive(){
   if(!DragActive)return false;
   capture.CancelDrag();
   return true;
  }
  // One shared pointer selection per dealt hand. Keep the deal and drag writers exclusive.
  internal sealed class Fan {
   internal int selected=-1;
   internal bool dragging;
   internal HandDrag owner;
   internal System.Func<bool> canHover;
   internal UnityEngine.UI.RawImage cursor;
   internal float lastExit;
   internal bool placed;
  }
  // A single passive outline follows the spring. Reuse the previous seat
  // only for a contiguous sweep; re-entering the hand starts at the pointer.
  void FollowSeat(){
   if(!raised||fan.owner!=this||!fan.cursor)return;
   var marker=fan.cursor.rectTransform;
   float blend=1-Mathf.Exp(-38*Time.unscaledDeltaTime);
   marker.anchoredPosition=Vector2.Lerp(marker.anchoredPosition,rect.anchoredPosition,blend);
   marker.localRotation=Quaternion.Slerp(marker.localRotation,rect.localRotation,blend);
   marker.localScale=rect.localScale;
  }
  Fan fan;
  int slot,order;
  bool raised;
  Vector2 home,shift,velocity;
  Pulse source;
  UnityEngine.UI.Graphic hit;
  Vector4 padding;
  internal void Arrange(Fan group,int seat,Pulse pulse){
   if(!pulse||!pulse.rim)return;
   Unbind();
   source=pulse;
   fan=group;slot=seat;rect=(RectTransform)transform;home=rect.anchoredPosition;rotation=rect.localRotation;
   hit=pulse.rim;padding=hit.raycastPadding;
   pulse.onHover+=Raise;
   pulse.leave+=Lower;
   if(pulse.hover)Raise();
  }
  // Keep the same spring in charge of deal spacing and pointer hover. Reflow
  // only visible neighbours; paging a large hand must not sweep across the HUD.
  internal void Reflow(float previousX){
   if(fan==null||!rect||moving||raised||fan.dragging||!isActiveAndEnabled)return;
   float dx=previousX-home.x;
   if(Mathf.Abs(dx)<1||Mathf.Abs(dx)>115)return;
   shift.x=dx;velocity.x=0;
   rect.anchoredPosition=home+shift;
  }
  void Raise(){
   if(!isActiveAndEnabled||!source||!hit||!rect||fan.dragging||raised||!fan.canHover())return;
   RestorePendingOrder();
   if(fan.owner)fan.owner.Lower();
   fan.owner=this;fan.selected=slot;raised=true;
   order=rect.GetSiblingIndex();rect.SetAsLastSibling();
   if(fan.cursor){
    var marker=fan.cursor.rectTransform;
    if(!fan.placed||Time.unscaledTime-fan.lastExit>.085f||
       (marker.anchoredPosition-rect.anchoredPosition).sqrMagnitude>180*180){
     marker.anchoredPosition=rect.anchoredPosition;
     marker.localRotation=rect.localRotation;
    }
    fan.placed=true;fan.cursor.enabled=true;
    marker.SetAsLastSibling();
   }
   // Extend the lower hit edge to keep a stationary pointer over the lifted card.
   hit.raycastPadding=padding+new Vector4(0,-36,0,0);
  }
  // Unity locks sibling order during parent activation. A discarded hand never
  // needs a reorder. A reused hand restores its seat after it becomes active.
  void RestorePendingOrder(){
   if(pendingOrder<0||!rect||!isActiveAndEnabled||!gameObject.activeInHierarchy)return;
   int seat=pendingOrder;
   pendingOrder=-1;
   if(rect.GetSiblingIndex()!=seat)rect.SetSiblingIndex(seat);
  }
  void Lower()=>ReleaseHover(true);
  void ReleaseHover(bool restoreNow){
   if(!raised)return;
   raised=false;
   if(fan.owner==this){
    fan.selected=-1;fan.owner=null;fan.lastExit=Time.unscaledTime;
    if(fan.cursor)fan.cursor.enabled=false;
   }
   if(hit)hit.raycastPadding=padding;
   pendingOrder=order;
   if(restoreNow)RestorePendingOrder();
  }
  void Unbind(){
   CancelDrag();
   if(source){source.onHover-=Raise;source.leave-=Lower;}
   source=null;fan=null;
  }
  void OnDestroy()=>Unbind();
  void OnDisable()=>ResetDrag(false);
  void OnApplicationFocus(bool active){
   if(active)return;
   if(source)source.leave?.Invoke();
   CancelDrag();
  }
  internal void CancelDrag()=>ResetDrag(true);
  void ResetDrag(bool restoreNow){
   if(capture==this)capture=null;
   ReleaseHover(false);
   if(moving){
    moving=false;
    if(fan!=null)fan.dragging=false;
    pendingOrder=index;
    if(rect){rect.localRotation=rotation;rect.anchoredPosition=origin;}
   }
   if(restoreNow)RestorePendingOrder();
   shift=velocity=Vector2.zero;
   if(rect&&fan!=null){rect.anchoredPosition=home;rect.localRotation=rotation;}
  }
  void LateUpdate(){
   RestorePendingOrder();
   if(moving){if(!zone||allowed==null||!allowed())CancelDrag();return;}
   if(fan==null||!rect)return;
   if(raised&&(!source||!source.hover||!fan.canHover())){
    if(source)source.leave?.Invoke();
    Lower();
   }
   int distance=slot-fan.selected;
   Vector2 goal=fan.selected<0?Vector2.zero:distance==0?new Vector2(0,30):
    new Vector2(Mathf.Sign(distance)*(Mathf.Abs(distance)==1?24:Mathf.Abs(distance)==2?12:4),0);
   // Reserve both paging controls, including the rotated outer corners.
   if(fan.selected>=0)goal.x=Mathf.Clamp(goal.x,1054-home.x,1452-home.x);
   if(shift.Equals(goal)&&velocity.sqrMagnitude==0){FollowSeat();return;}
   // Exact damped spring with a small overshoot, stable across variable frame rates.
   float dt=Mathf.Min(.12f,Time.unscaledDeltaTime);
   float damping=distance==0?32:26;
   const float frequency=16;
   float decay=Mathf.Exp(-damping*dt),c=Mathf.Cos(frequency*dt),s=Mathf.Sin(frequency*dt)/frequency;
   var error=shift-goal;
   shift=goal+decay*(error*c+(velocity+damping*error)*s);
   velocity=decay*(velocity*c-(damping*velocity+(damping*damping+frequency*frequency)*error)*s);
   if((shift-goal).sqrMagnitude<.001f&&velocity.sqrMagnitude<.2f){shift=goal;velocity=Vector2.zero;}
   rect.anchoredPosition=home+shift;
   // Straighten the selected print as it rises. Keep the original pose exact on exit.
   rect.localRotation=shift.y<=0?rotation:Quaternion.Slerp(rotation,Quaternion.identity,shift.y/30);
   FollowSeat();
  }
  public void OnBeginDrag(PointerEventData e){
   if(!isActiveAndEnabled||moving||DragActive||!zone||allowed==null||!allowed()||fan!=null&&fan.dragging||e.button!=PointerEventData.InputButton.Left)return;
   if(!RectTransformUtility.ScreenPointToLocalPointInRectangle(zone,e.pressPosition,e.pressEventCamera,out start))return;
   rect=(RectTransform)transform;
   RestorePendingOrder();
   if(fan!=null){
    var previous=fan.owner;
    if(previous&&previous.source)previous.source.leave?.Invoke();
    if(previous)previous.Lower();
    fan.dragging=true;
   }
   index=rect.GetSiblingIndex();rect.SetAsLastSibling();if(fan==null)rotation=rect.localRotation;
   rect.localRotation=Quaternion.identity;origin=rect.anchoredPosition;
   moving=true;capture=this;e.eligibleForClick=false;
  }
  public void OnDrag(PointerEventData e){
   if(!moving||!zone||!rect||e.button!=PointerEventData.InputButton.Left)return;
   if(RectTransformUtility.ScreenPointToLocalPointInRectangle(zone,e.position,e.pressEventCamera,out var point)){
    var delta=point-start;
    // Cosmetic arc peaks halfway to the field. Drop tests use the raw pointer.
    float t=Mathf.Clamp01(delta.y/300f);
    rect.anchoredPosition=origin+delta+Vector2.up*(64*t*(1-t));
    rect.localRotation=Quaternion.Euler(0,0,Mathf.Clamp(-delta.x*.04f,-6,6)*(1-t));
   }
  }
  public void OnEndDrag(PointerEventData e){
   if(!moving||e.button!=PointerEventData.InputButton.Left)return;
   CancelDrag();
   if(!zone||allowed==null||drop==null||!allowed()||!RectTransformUtility.ScreenPointToLocalPointInRectangle(zone,e.position,e.pressEventCamera,out var local))return;
   if(Mathf.Abs(local.x)<610&&local.y>=-185&&local.y<=72)drop(0);
   else if(Mathf.Abs(local.x-start.x)>65)drop(local.x<start.x?1:-1);
  }
 }
}
