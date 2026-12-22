using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace BattleSpiritsCrossover {
 public sealed partial class Arena {
  int quantityId=-1;
  bool quantityShelf;
  bool MayChange(int id,int delta){
   var d=decks[side];
   if(delta==-1)return d[id]>0;
   if(delta!=1||d.Sum()>=60)return false;
   int copies=0;
   for(int n=0;n<d.Length;n++)if(db.cards[n].title==db.cards[id].title)copies+=d[n];
   return copies<3;
  }
  System.Collections.IEnumerator DeckNotice(string text,RectTransform face){
   bool editing=page=="Edit";
   int width=editing?676:304;
   var notice=Tile(root,editing?1018:1344,828,width,36,Footer).rectTransform;
   notice.name="Deck notice";
   Label(notice,text,width/2,18,width-20,34,Teal,16,true);
   var fade=notice.gameObject.AddComponent<CanvasGroup>();fade.blocksRaycasts=false;
   RawImage highlight=null;
   if(face)highlight=Tile(face,(int)(face.rect.width/2),(int)(face.rect.height/2),(int)face.rect.width,(int)face.rect.height,Teal);
   for(float t=0;notice&&t<1.4f;t+=Time.unscaledDeltaTime){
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
   if(modal||!MayChange(id,delta))return;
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
     var fade=button.gameObject.AddComponent<CanvasGroup>();
     fade.alpha=.36f;
    }
   }
   ButtonFor(-1,half/2);ButtonFor(1,half+half/2);
   return group;
  }
 }
}
