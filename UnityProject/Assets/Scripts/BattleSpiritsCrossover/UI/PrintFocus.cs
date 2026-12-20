using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace BattleSpiritsCrossover {
 // Keep the original face and its pointer target fixed while the rules are shown.
 public sealed class PrintFocus : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler {
  public RectTransform panel;
  public ScrollRect rules;
  public void OnPointerEnter(PointerEventData e){
   if(!panel)return;
   panel.gameObject.SetActive(true);
   rules.StopMovement();
   rules.content.anchoredPosition=Vector2.zero;
  }
  public void OnPointerExit(PointerEventData e){
   if(panel)panel.gameObject.SetActive(false);
  }
 }

 public sealed partial class Arena {
  static RectTransform FocusSlot(Transform parent,string name,float x,float y,float width,float height){
   var slot=(RectTransform)new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer)).transform;
   slot.SetParent(parent,false);
   slot.anchorMin=slot.anchorMax=slot.pivot=new Vector2(0,1);
   slot.anchoredPosition=new Vector2(x,-y);
   slot.sizeDelta=new Vector2(width,height);
   return slot;
  }

  void AddPrintFocus(RawImage print,Card c){
   // All 61 bundled prints have their title band at approximately half height.
   var size=print.rectTransform.rect.size;
   float w=size.x*.90f, h=size.y*.475f;
   var plate=FocusSlot(print.transform,"LivePrint",size.x*.05f,size.y*.48f,w,h);
   void Strip(string name,float top,float height,Color color){
    var img=FocusSlot(plate,name,0,top,w,height).gameObject.AddComponent<RawImage>();
    img.color=color;img.raycastTarget=false;
   }
   Strip("Paper",0,h,new Color(.023f,.033f,.058f,1));
   Strip("Nameplate",0,69,Color.Lerp(Paper,Suit(c),.25f));
   Strip("Top",0,2,Gold);
   Strip("Edge",68,1,Gold);
   Strip("Base",h-2,2,Suit(c));
   FocusSlot(plate,"Lineage",4,2,w-8,21);
   Letter(plate,"Lineage",StyleFor(c).family,15,Gold,true);
   FocusSlot(plate,"PrintTitle",5,23,w-10,44);
   Letter(plate,"PrintTitle",c.title,20,White,true);
   bool magic=c.kind=="Magic";
   float gutter=magic?0:74;
   void Rank(int n,int cores,int power,string tint){
    string key="Rank"+n;
    FocusSlot(plate,key,2,74+55*(n-1),70,51);
    var label="<color=#"+tint+">"+cores+"  Lv"+n+"</color>";
    if(power>0)label+="\n"+power;
    Letter(plate,key,label,17,White,true,false,true);
   }
   if(!magic){
    Rank(1,c.Minimum,c.bp,"53DCFF");
    Rank(2,c.level,c.high,"FFAE50");
    if(c.HasLv3)Rank(3,c.lv3Cores,c.lv3BP,"CA99FF");
   }
   var box=FocusSlot(plate,"Rules",gutter+5,76,w-gutter-12,h-84);
   var hit=box.gameObject.AddComponent<RawImage>();hit.color=Color.clear;hit.raycastTarget=true;
   box.gameObject.AddComponent<RectMask2D>();
   var scroll=box.gameObject.AddComponent<ScrollRect>();
   scroll.viewport=box;scroll.horizontal=false;scroll.inertia=false;
   scroll.movementType=ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=40;
   var body=FocusSlot(box,"Body",0,0,box.rect.width,box.rect.height);
   float needed=Letter(box,"Body",Emphasize(EffectCopy(c)),18,White,false,true);
   body.sizeDelta=new Vector2(box.rect.width,Mathf.Max(box.rect.height,Mathf.Ceil(needed)+6));
   scroll.content=body;
   if(needed>box.rect.height)Strip("ScrollCue",h-6,3,Gold);
   var focus=print.gameObject.AddComponent<PrintFocus>();
   focus.panel=plate;focus.rules=scroll;
   plate.gameObject.SetActive(false);
  }
 }
}
