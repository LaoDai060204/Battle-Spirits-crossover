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
   PrintSlot(panel,"PrintTitle",3,0,390,50);
   Letter(panel,"PrintTitle",c.title,21,White,true);
   Label(panel,Title(c.side)+"   /   "+c.kind+"   ×"+copies+"     ·     "+c.code,198,61,383,21,Teal,15,true);
   var hue=Suit(c);
   Tile(panel,198,283,394,422,new Color(hue.r,hue.g,hue.b,.49f),glow);
   for(int i=0;i<2;i++){
    int x=i==0?48:348;
    Tile(panel,x,283,1,410,Border);
    Tile(panel,x,283,3,53,hue);
   }

   var view=Tile(panel,198,283,286,418,White);
   view.name="ArtMask";
   LayoutFace(view,id,286,418,0,true);
   view.rectTransform.anchoredPosition+=Vector2.down*74;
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

   Label(panel,"COST "+c.cost+"     /     REDUCE "+c.reduce,198,508,390,26,White,17,true);
   if(c.kind!="Magic"){
    void Row(int n,int core,int bp){
     int x=198+(2*n-(c.HasLv3?4:3))*(c.HasLv3?65:94);
     int width=c.HasLv3?126:184;
     Tile(panel,x,bp>0?546:536,width-4,bp>0?42:22,Footer);
     Tile(panel,x-width/2+3,bp>0?546:536,2,bp>0?40:20,n==1?Sky:n==2?Teal:hue);
     Label(panel,"Lv"+n+"   ·   "+core+(core==1?" Core":" Cores"),x,536,width,22,Sky,15,true);
     if(bp>0)Label(panel,bp+" BP",x,557,width,21,White,16,true);
    }
    Row(1,c.Minimum,c.bp);
    Row(2,c.level,c.high);
    if(c.HasLv3)Row(3,c.lv3Cores,c.lv3BP);
   }
   int top=c.kind=="Magic"?526:c.kind=="Nexus"?551:572;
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
