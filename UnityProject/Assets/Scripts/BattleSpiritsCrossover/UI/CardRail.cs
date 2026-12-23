using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
namespace BattleSpiritsCrossover {
 // Fixed pool of seven views. Only the texture and copy badges change on wrap.
 public sealed class CardRail:MonoBehaviour,IBeginDragHandler,IDragHandler,IEndDragHandler,IScrollHandler {
  public int[] ids;
  public RectTransform[] slots=new RectTransform[7];
  public Action<int,int> paint;
  public Action<int> selected;
  public Func<bool> blocked;
  float pos,speed,target;
  bool held,moving;
  int center=int.MinValue;
  const float Step=151;
  public static int Index(int i,int n)=>((i%n)+n)%n;
  bool Paused=>!isActiveAndEnabled||ids==null||ids.Length==0||blocked==null||blocked();
  public void Init(int index){
   if(ids==null||ids.Length==0)return;
   held=moving=false;speed=0;center=int.MinValue;
   pos=target=Mathf.Clamp(index,0,ids.Length-1);Layout();
  }
  public void Shift(int amount){
   if(Paused||held||ids.Length<2)return;
   speed=0;
   // Limit queued momentum so a fast wheel burst cannot keep repainting
   // previews for seconds after the pointer switches to the other row.
   float nearest=Mathf.Round(pos);
   // A direction change cancels the old destination on this wheel tick.
   bool continuing=moving&&(target-pos)*amount>0;
   target=Mathf.Clamp((continuing?target:nearest)+amount,nearest-4,nearest+4);
   moving=true;
  }
  public void OnScroll(PointerEventData e){
   float d=e.scrollDelta.y!=0?-e.scrollDelta.y:e.scrollDelta.x;
   if(d!=0)Shift(d>0?1:-1);
  }
  public void OnBeginDrag(PointerEventData e){
   if(Paused||ids.Length<2||e.button!=PointerEventData.InputButton.Left)return;
   held=true;speed=0;moving=false;
   e.eligibleForClick=false;
  }
  public void OnDrag(PointerEventData e){
   if(!held||Paused)return;
   var rect=(RectTransform)transform;
   if(!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect,e.position,e.pressEventCamera,out var a)||
      !RectTransformUtility.ScreenPointToLocalPointInRectangle(rect,e.position-e.delta,e.pressEventCamera,out var b))return;
   float dx=(b.x-a.x)/Step;
   pos+=dx;
   speed=Mathf.Lerp(speed,Mathf.Clamp(dx/Mathf.Max(.005f,Time.unscaledDeltaTime),-18,18),.6f);
   Layout();
  }
  public void OnEndDrag(PointerEventData e){if(e.button==PointerEventData.InputButton.Left)held=false;}
  void OnDisable(){held=moving=false;speed=0;}
  void OnApplicationFocus(bool active){if(!active){held=moving=false;speed=0;}}
  void Update(){
   if(Paused){held=moving=false;speed=0;return;}
   if(held){speed*=Mathf.Exp(-5*Time.unscaledDeltaTime);return;}
   float dt=Mathf.Min(.05f,Time.unscaledDeltaTime);
   if(!moving&&Mathf.Abs(speed)>.55f){
    pos+=speed*dt;speed*=Mathf.Exp(-5.4f*dt);
   }else{
    speed=0;if(!moving)target=Mathf.Round(pos);
    if(pos==target&&!moving)return;
    pos=Mathf.Lerp(pos,target,1-Mathf.Exp(-24*dt));
    if(Mathf.Abs(pos-target)<.002f){pos=Mathf.Repeat(target,ids.Length);moving=false;}
   }
   Layout();
  }
  void Layout(){
   int c=Mathf.FloorToInt(pos+.5f);
   for(int i=0;i<7;i++){
    var t=slots[i];float delta=c+i-3-pos;
    t.anchoredPosition=new Vector2(525+delta*Step,-105);
    t.localScale=Vector3.one*(.9f-.006f*Mathf.Min(3,Mathf.Abs(delta)));
    t.localRotation=Quaternion.identity;
    if(c!=center)paint(i,ids[Index(c+i-3,ids.Length)]);
   }
   if(center!=c){center=c;selected(ids[Index(c,ids.Length)]);}
  }
 }
 public sealed partial class Arena {
  readonly System.Collections.Generic.Dictionary<int,Texture2D> covers=new System.Collections.Generic.Dictionary<int,Texture2D>();
  int sourcePos,deckPos;
  RectTransform preview;
  Text detailLine;
  void Preview(int id){
   if(!classic||page!="Edit"||!detailLine||!detailLine.isActiveAndEnabled)return;
   if(preview&&pick==id)return;
   pick=id;
   bool animate=!preview;
   if(preview){preview.gameObject.SetActive(false);Destroy(preview.gameObject);}
   // The GRID shortcut starts at y=717. Keep the entire print above it.
   preview=Inspector(root,id,248,411,406,594);
   if(animate)StartCoroutine(PreviewIn(preview));
   detailLine.text=db.cards[id].title+"   /   "+db.cards[id].code+"   /   "+decks[side][id]+" OF 3";
  }
  void Rail(int[] ids,int y,bool upper){
   int[] d=decks[side];
   Box(root,U("Rail/Box",y:y),upper?new Color(.01f,.34f,.34f,.32f):new Color(.02f,.05f,.09f,.56f));
   if(ids.Length==0){Txt(root,upper?"No matches. Change the type or collection.":"No cards in deck. Select a card above and press ADD.",U("Rail/Txt_No_matches_Change_the_type",y:y));return;}
   var clip=Node(root,"Card carousel",U("Rail/Node_Card_carousel",y:y));
   Box(clip,U("Rail/Box__2"),Color.clear).raycastTarget=true;
   var rail=EnsureUI<CardRail>(clip);rail.ids=ids;
   rail.blocked=()=>!classic||page!="Edit"||modal||busy||transitioning;
   RectTransform counter=null;
   // Keep sparse filtered pools centered without showing duplicate prints.
   int first=Mathf.Max(0,3-ids.Length/2);
   int limit=Mathf.Min(7,first+ids.Length);
   var track=Tile(root,1012,y+248,1050,4,Footer).rectTransform;
   int thumbWidth=Mathf.Clamp(1050*7/ids.Length,64,1050);
   var handle=Tile(track,thumbWidth/2,2,thumbWidth,6,White);
   DeskShade(handle,upper?Teal:Gold,White);
   var thumb=handle.rectTransform;
   var faces=new RectTransform[7];var shown=new int[7];
   for(int i=0;i<shown.Length;i++)shown[i]=-1;
   for(int i=0;i<7;i++){
    int k=i;
    var slot=rail.slots[i]=Node(clip,"Slot",U("Rail/Node_Slot"));
    if(i<first||i>=limit){slot.gameObject.SetActive(false);continue;}
    // Same card proportions at center and edges. Reserve a separate strip for +/-.
    var t=Node(slot,"Card",U("Rail/Node_Card"));
    var edge=Box(t,U("Rail/Box__3"),i==3?Gold:new Color(.14f,.39f,.42f));
    faces[i]=PlaceUI(Instantiate(cardTemplate,t,false),72,105,144,210);
    var pulse=Bind(t,edge,()=>{if(k==3)Preview(shown[k]);else rail.Shift(k-3);},true);
    pulse.right=()=>{if(!busy&&!modal&&!transitioning)Inspect(shown[k]);};
    TileHover(faces[i],pulse);
   }
   rail.paint=(slot,id)=>{
    if(!faces[slot]||shown[slot]==id)return;
    shown[slot]=id;
    if(slot==3){
     if(counter){counter.gameObject.SetActive(false);Destroy(counter.gameObject);}
     counter=QuantityButtons(rail.slots[3],id,72,242,true);
    }
    DressTile(faces[slot],id,upper?Owned(id):d[id],id==draftKey,Owned(id)==0);
   };
   bool initial=true;
   rail.selected=id=>{
    if(upper)sourcePos=id;else deckPos=id;
    if(ids.Length>7){
     float fraction=(float)Array.IndexOf(ids,id)/(ids.Length-1);
     thumb.anchoredPosition=new Vector2(thumbWidth*.5f+(1050-thumbWidth)*fraction,-2);
    }
    if(!initial)Preview(id);
   };
   int start=Array.IndexOf(ids,upper?sourcePos:deckPos);
   rail.Init(start);initial=false;
   Btn("<",U("Rail/Btn",y:y+88),()=>rail.Shift(-1));
   Btn(">",U("Rail/Btn__2",y:y+88),()=>rail.Shift(1));
  }
 }
}
