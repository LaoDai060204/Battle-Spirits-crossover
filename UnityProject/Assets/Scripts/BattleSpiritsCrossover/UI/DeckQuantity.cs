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
  void ChangeCopies(int id,int delta){
   if(modal||!MayChange(id,delta))return;
   Checkpoint();pick=id;
   decks[side][id]+=delta;
   if(classic)deckPos=id;
   if(decks[side][id]==0&&!quantityShelf)quantityId=-1;
   Refresh();
  }
  RectTransform QuantityButtons(Transform parent,int id,int x,int y){
   var group=(RectTransform)new GameObject("Quantity",typeof(RectTransform)).transform;
   group.SetParent(parent,false);
   PlaceUI(group,x,y,102,30);
   void ButtonFor(int delta,int center){
    bool enabled=MayChange(id,delta);
    var button=PlaceUI(Btn(delta<0?"-":"+",U("Edit/Btn_ADD"),()=>ChangeCopies(id,delta),delta>0&&enabled,group),center,15,48,30);
    var caption=button.Find("Caption").GetComponent<Text>();
    caption.rectTransform.anchorMin=Vector2.zero;caption.rectTransform.anchorMax=Vector2.one;
    caption.rectTransform.offsetMin=caption.rectTransform.offsetMax=Vector2.zero;
    caption.resizeTextForBestFit=false;caption.fontSize=24;caption.alignment=TextAnchor.MiddleCenter;
    button.GetComponent<Button>().interactable=enabled;
    if(!enabled){
     var fade=button.gameObject.AddComponent<CanvasGroup>();
     fade.alpha=.36f;
    }
   }
   ButtonFor(-1,25);ButtonFor(1,77);
   return group;
  }
 }
}
