using UnityEngine;
using UnityEngine.UI;

namespace BattleSpiritsCrossover {
 public sealed partial class Arena {
  static void PlaceFooter(RectTransform slot,float width,float height){
   slot.anchorMin=slot.anchorMax=new Vector2(.5f,0);
   slot.pivot=new Vector2(.5f,0);
   slot.sizeDelta=new Vector2(width-2,height);
   slot.anchoredPosition=new Vector2(0,1);
  }

  Material printClarity;
  void LayoutFace(RawImage target,int id,float width,float height,float margin,bool large){
   float scale=Mathf.Min((width-2*margin)/1038f,(height-2*margin)/1516f);
   var slot=target.rectTransform;
   slot.anchorMin=slot.anchorMax=new Vector2(.5f,1);
   slot.pivot=new Vector2(.5f,.5f);
   slot.sizeDelta=new Vector2(1038,1516)*scale;
   slot.anchoredPosition=new Vector2(0,-height*.5f);
   PrintLayout(target,id,large);
  }

  RectTransform DeckPrint(Transform parent,int id,int copies){
   var c=db.cards[id];
   var panel=(RectTransform)new GameObject("DeckPrint",typeof(RectTransform)).transform;
   panel.SetParent(parent,false);
   PlaceUI(panel,227,423,396,698);
   Tile(panel,201,309,426,619,new Color(0,0,0,.44f));
   var view=Tile(panel,198,307,418,610,White);
   view.name="ArtMask";
   LayoutFace(view,id,418,610,0,true);
   view.rectTransform.anchoredPosition+=Vector2.down*2;
   // The separate rules box owns scrolling. Every point on the printed preview opens the inspector.
   var embedded=Layer(view.transform,"PrintedFace/Effects");
   embedded.raycastTarget=false;
   var miniScroll=embedded.GetComponent<ScrollRect>();
   if(miniScroll)miniScroll.enabled=false;
   view.raycastTarget=true;
   var inspect=view.gameObject.AddComponent<Button>();
   inspect.transition=Selectable.Transition.None;
   void ReadCard(){
    if(!modal&&!busy&&!transitioning)Inspect(id);
   }
   inspect.onClick.AddListener(ReadCard);
   var pointer=view.GetComponent<Pulse>()??view.gameObject.AddComponent<Pulse>();
   pointer.right=ReadCard;
   pointer.onHover=()=>PlayCue(ClubCue.Hover,.16f);

   Label(panel,c.code+"   /   "+c.kind+"   ×"+copies+"    COST "+c.cost+"   REDUCE "+c.reduce,
    198,625,416,22,Teal,15,true);
   const int top=638;
   int height=698-top;
   var viewport=Tile(panel,198,top+height/2,390,height,Footer);
   viewport.name="Deck rules";viewport.raycastTarget=true;
   var box=viewport.rectTransform;
   box.gameObject.AddComponent<RectMask2D>();
   var body=PrintSlot(box,"Rules",9,0,369,height);
   body.pivot=new Vector2(0,1);body.anchoredPosition=new Vector2(9,0);
   string rules=Emphasize(EffectCopy(c)).Replace("CLUB+","<color=#2DD4BF><b>CLUB+</b></color>");
   float used=Letter(box,"Rules",rules,16,White,false,true);
   body.sizeDelta=new Vector2(369,Mathf.Max(height,Mathf.Ceil(used)+8));
   var scroll=box.gameObject.AddComponent<ScrollRect>();
   scroll.horizontal=false;scroll.viewport=box;scroll.content=body;
   scroll.movementType=ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=32;
   if(body.sizeDelta.y>height){
    int thumb=Mathf.Max(12,(int)(height*height/body.sizeDelta.y));
    var mark=Tile(box,387,thumb/2,3,thumb,Teal).rectTransform;
    scroll.onValueChanged.AddListener(v=>mark.anchoredPosition=new Vector2(387,-thumb*.5f-(height-thumb)*(1-Mathf.Clamp01(v.y))));
   }
   return panel;
  }
 }
}
