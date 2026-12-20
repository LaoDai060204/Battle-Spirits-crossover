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
   void Label(string key,string value,int y,int height,int size,Color tint){
    var slot=(RectTransform)new GameObject(key,typeof(RectTransform),typeof(CanvasRenderer)).transform;
    slot.SetParent(panel,false);
    PlaceUI(slot,198,y,390,height);
    Letter(panel,key,value,size,tint,true);
   }
   Label("PrintTitle",c.title,26,48,21,White);
   var view=Tile(panel,198,333,383,559,White);
   view.name="ArtMask";
   LayoutFace(view,id,383,559,0,true);
   view.rectTransform.anchoredPosition+=Vector2.down*54;

   Label("PrintStats","COST "+c.cost+"   REDUCE "+c.reduce+"   /   "+c.kind+"  x"+copies,631,29,17,White);
   if(c.kind!="Magic"){
    void Row(int n,int core,int bp,string color){
     string power=bp>0?"     "+bp+" BP":"";
     Label("Level"+n,"<color=#"+color+">Lv"+n+"</color>    "+core+(core==1?" CORE":" CORES")+power,
      645+n*15,16,14,White);
    }
    Row(1,c.Minimum,c.bp,"55DDFF");
    Row(2,c.level,c.high,"D9EFF7");
    if(c.HasLv3)Row(3,c.lv3Cores,c.lv3BP,"DCAAFF");
   }
   return panel;
  }
 }
}
