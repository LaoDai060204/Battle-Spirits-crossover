using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace BattleSpiritsCrossover {
 public sealed partial class Arena {
  int quantityId=-1;
  bool quantityShelf;
  float nextDeckAdd;
  bool InputLocked(int delta)=>page!="Edit"||busy||modal||filterPopup||transitioning||
   (delta>0&&Time.unscaledTime<nextDeckAdd);
  string AddLimit(int[] d,int id){
   if(d.Sum()>=60)return "DECK FULL 60";
   int copies=0;
   for(int n=0;n<d.Length;n++)if(db.cards[n].title==db.cards[id].title)copies+=d[n];
   if(copies>=3)return "MAX 3";
   if(d[id]>=Owned(id))return "NOT OWNED";
   return "";
  }
  bool MayChange(int id,int delta)=>delta==-1?decks[side][id]>0:delta==1&&AddLimit(decks[side],id)=="";
  void FillOwnedDeck(){
   if(InputLocked(1))return;
   var draft=(int[])decks[side].Clone();
   int need=40-draft.Sum();
   if(need<=0)return;
   if(draft.Where((copies,id)=>copies>Owned(id)).Any()){
    StartCoroutine(DeckNotice("REMOVE UNOWNED COPIES BEFORE AUTO",null));return;
   }
   // Complete the current list in one undoable step, favoring starter cards.
   foreach(int id in Enumerable.Range(0,draft.Length)
    .OrderByDescending(i=>db.cards[i].side==side).ThenBy(i=>db.cards[i].cost)){
    while(need>0&&AddLimit(draft,id)==""){draft[id]++;need--;}
    if(need==0)break;
   }
   if(need>0||!db.Legal(draft)){StartCoroutine(DeckNotice("NOT ENOUGH ELIGIBLE CARDS",null));return;}
   Checkpoint();decks[side]=draft;nextDeckAdd=Time.unscaledTime+.18f;
   Refresh();StartCoroutine(DeckNotice("AUTO   /   40 CARDS",null));
  }
  System.Collections.IEnumerator DeckNotice(string text,RectTransform face){
   bool editing=page=="Edit";
   int width=editing?676:304;
   var notice=Tile(root,editing?1018:1344,828,width,36,Footer).rectTransform;
   notice.name="Deck notice";
   Label(notice,text,width/2,18,width-20,34,Teal,16,true);
   var fade=EnsureUI<CanvasGroup>(notice);fade.blocksRaycasts=false;
   RawImage highlight=null;
   if(face)highlight=Tile(face,(int)(face.rect.width/2),(int)(face.rect.height/2),(int)face.rect.width,(int)face.rect.height,Teal);
   for(float t=0;notice&&fade&&t<1.4f;t+=Time.unscaledDeltaTime){
    fade.alpha=Mathf.Clamp01((1.4f-t)*4);
    if(highlight){
     highlight.color=new Color(Teal.r,Teal.g,Teal.b,.4f*Mathf.Clamp01(1-t*2.6f));
    }
    yield return null;
   }
   if(highlight)Destroy(highlight.gameObject);
   if(notice)Destroy(notice.gameObject);
  }
  void ChangeCopies(int id,int delta){
   if(InputLocked(delta))return;
   if(!MayChange(id,delta)){
    if(!classic)Refresh();
    StartCoroutine(DeckNotice(delta<0?"NO COPIES IN DECK":AddLimit(decks[side],id),null));
    return;
   }
   // Suppress the second click on a freshly rebuilt tile, even if the
   // collection has shifted underneath it. Reversing the edit stays instant.
   nextDeckAdd=delta>0?Time.unscaledTime+.18f:0;
   Checkpoint();pick=id;
   decks[side][id]+=delta;
   if(classic)deckPos=id;
   if(decks[side][id]==0&&!quantityShelf)quantityId=-1;
   Refresh();
   if(!classic){
    var tile=root.Find("Active Deck/Deck "+db.cards[id].code) as RectTransform;
    StartCoroutine(DeckNotice((delta>0?"+1   ":"-1   ")+db.cards[id].title,tile));
   }
  }
  RectTransform QuantityButtons(Transform parent,int id,int x,int y,bool inline=false){
   var group=(RectTransform)new GameObject("Quantity",typeof(RectTransform)).transform;
   group.SetParent(parent,false);
   // The rail uses a wider action strip. Keep the compact preview controls
   // and the +/- object names used by keyboard-free automation.
   int half=inline?86:26;
   PlaceUI(group,x,y,half*2,30);
   if(inline){
    Tile(group,half,1,half*2,2,Gold);
    Tile(group,half,-3,14,5,Gold);
   }
   void ButtonFor(int delta,int center){
    bool enabled=MayChange(id,delta);
    var button=PlaceUI(Btn(delta<0?"-":"+",U("Edit/Btn_ADD"),()=>ChangeCopies(id,delta),delta>0&&enabled,group),center,15,half-4,30);
    var caption=button.Find("Caption").GetComponent<Text>();
    caption.rectTransform.anchorMin=Vector2.zero;caption.rectTransform.anchorMax=Vector2.one;
    caption.rectTransform.offsetMin=caption.rectTransform.offsetMax=Vector2.zero;
    caption.resizeTextForBestFit=false;caption.fontSize=inline?14:24;
    if(inline)caption.text=delta<0?"- REMOVE":"+ ADD";
    caption.alignment=TextAnchor.MiddleCenter;
    button.GetComponent<Button>().interactable=enabled;
    // A secondary click here must never discard the unsaved deck via Arena.Back.
    var pulse=button.GetComponent<Pulse>();
    if(pulse)pulse.right=()=>{if(!busy&&!modal&&!transitioning)Inspect(id);};
    if(!enabled){
     var fade=EnsureUI<CanvasGroup>(button);
     fade.alpha=.36f;
     if(delta>0){
      string reason=AddLimit(decks[side],id);
      if(inline){
       caption.text=reason;caption.fontSize=11;
       fade.alpha=.84f;
      }else{
       // The narrow preview button cannot fit a whole reason. Pin it
       // immediately below both controls, just above the footer.
       Label(group,reason,half,34,70,12,White,9,true);
      }
     }
    }
   }
   ButtonFor(-1,half/2);ButtonFor(1,half+half/2);
   return group;
  }
 }
}
