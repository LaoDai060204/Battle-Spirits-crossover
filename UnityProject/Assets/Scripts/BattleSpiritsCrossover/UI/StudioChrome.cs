using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
namespace BattleSpiritsCrossover {
 public sealed partial class Arena {
  Vector2 Pointer(){
#if ENABLE_INPUT_SYSTEM
   var mouse=UnityEngine.InputSystem.Mouse.current;
   return mouse==null?new Vector2(Screen.width*.5f,Screen.height*.5f):mouse.position.ReadValue();
#else
   return Input.mousePosition;
#endif
  }
  bool LeftPressed(){
#if ENABLE_INPUT_SYSTEM
   return UnityEngine.InputSystem.Mouse.current?.leftButton.wasPressedThisFrame==true;
#else
   return Input.GetMouseButtonDown(0);
#endif
  }
  bool skipScene;
  Vector2 StagePointer(){
   RectTransformUtility.ScreenPointToLocalPointInRectangle(stage,Pointer(),null,out var at);
   return new Vector2(800+at.x,450-at.y);
  }
  void FitScreen(){
   var size=((RectTransform)stage.parent).rect.size;
   if(size.x<=0||size.y<=0)return;
   float scale=Mathf.Min(size.x/1600,size.y/900)*(984f/1080f);
   if(!Mathf.Approximately(stage.localScale.x,scale))stage.localScale=Vector3.one*scale;
   var fit=new Vector2(size.x/scale+4,size.y/scale+4);
   if(surface&&surface.rectTransform.sizeDelta!=fit)surface.rectTransform.sizeDelta=fit;
   if(fallback&&fallback.rectTransform.sizeDelta!=fit)fallback.rectTransform.sizeDelta=fit;
   if(busy&&LeftPressed()){
    var pt=StagePointer();if(pt.x>240&&pt.x<1360&&pt.y>112&&pt.y<748)skipScene=true;
   }
  }
  void Emblem(int x,int y,string glyph,string info,Color tint){
   var ring=Tile(root,x,y,30,30,tint,Gate());
   MediaLabel(root,glyph,x,y,25,25,tint);
   var tip=MediaLabel(root,info,x,y+67,355,47,Gold);
   tip.gameObject.SetActive(false);
   ring.raycastTarget=true;
   var events=ring.gameObject.AddComponent<EventTrigger>();
   foreach(var type in new[]{EventTriggerType.PointerEnter,EventTriggerType.PointerExit}){
    var ev=new EventTrigger.Entry{eventID=type};
    ev.callback.AddListener(e=>{tip.transform.SetAsLastSibling();tip.gameObject.SetActive(type==EventTriggerType.PointerEnter);});
    events.triggers.Add(ev);
   }
  }
  void MouseLegend(int x,bool left){
   Tile(root,x,775,28,42,Teal);Tile(root,x,775,24,38,Ink);
   Tile(root,x+(left?-6:6),765,10,16,Gold);
   MediaLabel(root,left?"SELECT":"BACK",x+72,775,98,33,White);
  }
 }
}
