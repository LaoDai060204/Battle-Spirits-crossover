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

  readonly System.Collections.Generic.HashSet<int> fallbackPrints=new System.Collections.Generic.HashSet<int>();
  // 26RBS03-022 ships as an illustration only. Resolve by exact code, never by a numeric neighbour.
  Texture2D ResolvePrintAsset(string code){
   var print=Resources.Load<Texture2D>("BSC/Cards/"+code);
   if(!print)print=Resources.Load<Texture2D>("BSC/Restored/"+code);
   if(!print)print=Resources.Load<Texture2D>("BSC/Models/"+code);
   return print;
  }
  Texture2D MissingFace(int id){
   fallbackPrints.Add(id);
   var art=CleanPicture(id,false,out _);
   if(!art)art=ResolvePrintAsset(db.cards[id].code);
   return covers[id]=art?art:ArtSky();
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
   // Fit the complete 1038:1516 face between the header and the reading tray.
   const int width=438, faceHeight=640, top=670, height=68;
   PlaceUI(panel,227,430,width,top+height);
   Tile(panel,222,322,442,644,new Color(0,0,0,.42f));
   Tile(panel,219,320,442,644,Color.Lerp(Suit(c),White,.38f));
   var view=Tile(panel,219,320,width,faceHeight,White);
   view.name="ArtMask";
   LayoutFace(view,id,width,faceHeight,0,true);
   // The separate rules box owns scrolling. Every point on the printed preview opens the inspector.
   var embedded=Layer(view.transform,"PrintedFace/Effects");
   embedded.raycastTarget=false;
   var miniScroll=embedded.GetComponent<ScrollRect>();
   if(miniScroll)miniScroll.enabled=false;
   view.raycastTarget=true;
   var inspect=EnsureUI<Button>(view);
   inspect.transition=Selectable.Transition.None;
   void ReadCard(){
    if(!modal&&!busy&&!transitioning)Inspect(id);
   }
   inspect.onClick.AddListener(ReadCard);
   var pointer=EnsureUI<Pulse>(view);
   pointer.right=ReadCard;
   pointer.onHover=()=>PlayCue(ClubCue.Hover,.16f);

   Tile(panel,219,656,width,25,Ink);
   Label(panel,c.code+"   /   "+c.kind+"   ×"+copies+"    COST "+c.cost+"   REDUCE "+c.reduce,
    219,656,width-10,23,Teal,16,true);
   var viewport=Tile(panel,219,top+height/2,width,height,Footer);
   viewport.name="Deck rules";viewport.raycastTarget=true;
   var box=viewport.rectTransform;
   EnsureUI<RectMask2D>(box);
   var body=PrintSlot(box,"Rules",9,0,width-21,height);
   body.pivot=new Vector2(0,1);body.anchoredPosition=new Vector2(9,0);
   string rules=Emphasize(EffectCopy(c)).Replace("CLUB+","<color=#2DD4BF><b>CLUB+</b></color>");
   float used=Letter(box,"Rules",rules,16,White,false,true);
   body.sizeDelta=new Vector2(width-21,Mathf.Max(height,Mathf.Ceil(used)+8));
   var scroll=EnsureUI<ScrollRect>(box);
   scroll.horizontal=false;scroll.viewport=box;scroll.content=body;
   scroll.movementType=ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=32;
   if(body.sizeDelta.y>height){
    int thumb=Mathf.Max(12,(int)(height*height/body.sizeDelta.y));
    var mark=Tile(box,width-3,thumb/2,3,thumb,Teal).rectTransform;
    scroll.onValueChanged.AddListener(v=>mark.anchoredPosition=new Vector2(width-3,-thumb*.5f-(height-thumb)*(1-Mathf.Clamp01(v.y))));
   }
   return panel;
  }
 }
}
