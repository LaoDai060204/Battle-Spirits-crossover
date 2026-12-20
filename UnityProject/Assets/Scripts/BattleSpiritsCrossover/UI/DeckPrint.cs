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
  void FitPrint(RawImage target,Texture2D source,float width,float height,float margin){
   BindImage(target,source);
   if(printClarity)target.material=printClarity;
   float scale=Mathf.Min((width-2*margin)/source.width,(height-2*margin)/source.height);
   var slot=target.rectTransform;
   slot.anchorMin=slot.anchorMax=new Vector2(.5f,1);
   slot.pivot=new Vector2(.5f,.5f);
   slot.sizeDelta=new Vector2(source.width,source.height)*scale;
   slot.anchoredPosition=new Vector2(0,-height*.5f);
  }

  RectTransform DeckPrint(Transform parent,int id,int copies){
   var c=db.cards[id];
   var panel=(RectTransform)new GameObject("DeckPrint",typeof(RectTransform)).transform;
   panel.SetParent(parent,false);
   PlaceUI(panel,213,369,396,698);
   void Label(string key,string value,int y,int height,int size,Color tint){
    var slot=(RectTransform)new GameObject(key,typeof(RectTransform),typeof(CanvasRenderer)).transform;
    slot.SetParent(panel,false);
    PlaceUI(slot,198,y,390,height);
    Letter(panel,key,value,size,tint,true);
   }
   Label("PrintTitle",c.title,33,62,25,Gold);
   var view=Tile(panel,198,327,364,524,White);
   view.name="ArtMask";
   FitPrint(view,CardImage(id),364,524,0);
   view.rectTransform.anchoredPosition+=Vector2.down*65;
   AddPrintFocus(view,c);
   Label("PrintStats","COST "+c.cost+"   REDUCE "+c.reduce+"   /   "+c.kind+"  x"+copies,608,31,20,White);
   if(c.kind!="Magic"){
    void Row(int n,int core,int bp,string color){
     string power=bp>0?"     "+bp+" BP":"";
     Label("Level"+n,"<color=#"+color+">Lv"+n+"</color>    "+core+(core==1?" CORE":" CORES")+power,
      611+n*24,24,19,White);
    }
    Row(1,c.Minimum,c.bp,"55DDFF");
    Row(2,c.level,c.high,"FFB95D");
    if(c.HasLv3)Row(3,c.lv3Cores,c.lv3BP,"DCAAFF");
   }
   return panel;
  }
 }
}
