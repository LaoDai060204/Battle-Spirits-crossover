using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
namespace BattleSpiritsCrossover {
public sealed partial class Arena {
 int[][] decks;
 int side,pick,filter,draftKey=-1;
 string[] themes={"CRIMSON WINGS","DARK PURPLE","GREEN ABYSS","EX-AID"};
 Color[] tones={new Color(1,.24f,.21f),new Color(.82f,.44f,1),new Color(.19f,1,.58f),new Color(.19f,.74f,1)};
 int[] keys={22,25,52,38};
 int[] Pool(int s)=>Enumerable.Range(0,db.cards.Length).Where(k=>db.cards[k].side==s).ToArray();
 string Title(int i)=>themes[i];
 int[] Read(int i){
  if(smoke)return db.Recipe(i);
  var s=PlayerPrefs.GetString("club1.deck"+i,"").Select(c=>c-'0').ToArray();
  return db.Legal(s)?s:db.Recipe(i);
 }
 void Swap(){side=(side+1)%4;Set("side",side);Refresh();}
 Texture2D CardImage(int id){
  if(!covers.TryGetValue(id,out var t))covers[id]=t=Resources.Load<Texture2D>("BSC/Cards/"+db.cards[id].code);
  return t;
 }
 void Art(Transform p,int id,float x,float y,float w,float h){
  var t=Model(id);if(t==null)t=CardImage(id);
  float s=Mathf.Min(w/t.width,h/t.height);
  Img(p,t,x+(w-t.width*s)/2,y+(h-t.height*s)/2,t.width*s,t.height*s);
 }
 RectTransform Face(Transform p,int id,float x,float y,float w,bool detail=false,Action click=null){
  var c=db.cards[id];var image=CardImage(id);float h=w*image.height/image.width;
  var r=Instantiate(cardTemplate,p,false);
  r.name=c.code;r.sizeDelta=new Vector2(w,h);r.anchoredPosition=new Vector2(x+w/2,-y-h/2);
  bool foil=Get("foil"+id)>0;
  var edge=r.Find("Border").GetComponent<RawImage>();
  edge.color=foil?Gold:tones[c.side];
  var print=r.Find("Print").GetComponent<RawImage>();
  print.texture=image;print.color=White;
  if(foil||detail){
   var prism=Node(r,"Prism",0,0,w,h).gameObject.AddComponent<Prism>();
   prism.raycastTarget=false;prism.strength=foil?.52f:.16f;
  }
  if(click!=null)Bind(r,edge,click,true);
  return r;
 }
 void Inspect(int id){
  var p=Panel();var c=db.cards[id];
  Face(p,id,130,22,512,false,()=>ReadPrint(id));
  Btn("READ CARD    /    1:1",98,803,578,68,()=>ReadPrint(id),true,p);
  Txt(p,c.title,722,36,800,100,48,Gold);
  Art(p,id,722,150,800,319);
  Txt(p,c.Rule,730,467,790,171,29);
  Txt(p,c.code+"   /   FOIL × "+Get("foil"+id),755,638,731,60,24,Teal);
  Btn("ZOOM ART",751,715,361,66,()=>{Close();var m=Panel();Art(m,id,35,25,1530,770);Btn("DETAILS",586,809,375,65,()=>{Close();Inspect(id);},true,m);},false,p);
  Btn("FLIP",1124,715,343,66,()=>{Close();var m=Panel();Sleeve(m,Get("skin"),541,68,518,752);Btn("FRONT",1130,405,302,66,()=>{Close();Inspect(id);},false,m);},false,p);
 }
 int Key(){
  int id=Get("key"+side,keys[side]);
  return id>=0&&id<db.cards.Length&&decks[side][id]>0?id:Array.FindIndex(decks[side],i=>i>0);
 }
 void Decks(){
  Btn(Title(side)+"  >",55,149,747,77,Swap,true);
  Txt(root,"COST CURVE      /      "+decks[side].Sum()+" CARDS",52,239,654,63,32);
  for(int i=0;i<=8;i++){
   int n=Enumerable.Range(0,db.cards.Length).Where(k=>Math.Min(8,db.cards[k].cost)==i).Sum(k=>decks[side][k]);
   float y=320+48*i;Txt(root,i==8?"8+":i.ToString(),66,y,61,42,25);
   Box(root,144,y,479,35,Ink);Box(root,144,y,Mathf.Min(n*30,479),35,tones[side]);Txt(root,n.ToString(),628,y,60,43,24);
  }
  int id=Key();Face(root,id,752,264,335,true,()=>Inspect(id));
  Btn("BOT LAB   /   100",1131,188,426,70,TrialRoom);
  Btn("EDIT DECK",1131,295,426,80,()=>{decks[side]=Read(side);BeginEdit();},true);
  Btn("FREE BATTLE",1131,411,426,80,()=>{Set("side",side);Open("FreeBattle");});
  Btn("COPY RECIPE",1131,527,426,80,()=>{GUIUtility.systemCopyBuffer=string.Concat(decks[side]);Txt(Panel(),"Deck code copied",320,350,960,96,44);});
  Btn("IMPORT",1131,643,426,80,()=>{
   var d=(GUIUtility.systemCopyBuffer??"").Trim().Select(v=>v-'0').ToArray();
   if(!db.Legal(d)){Txt(Panel(),"Invalid deck code",320,350,960,96,44);return;}
   decks[side]=d;BeginEdit();
  });
 }
 int typeFilter;
 readonly string[] kinds={"ALL","Spirit","Nexus","Magic"};
 void BeginEdit(){typeFilter=0;pick=Key();draftKey=sourcePos=deckPos=pick;filter=db.cards[pick].side;undo.Clear();Open("Edit");}
 readonly System.Collections.Generic.Stack<(int[] list,int key)> undo=new System.Collections.Generic.Stack<(int[],int)>();
 void Checkpoint(){undo.Push(((int[])decks[side].Clone(),draftKey));}
 void UndoEdit(){if(undo.Count==0)return;var state=undo.Pop();decks[side]=state.list;draftKey=state.key;Refresh();}
 void Edit(){
  var d=decks[side];int total=d.Sum();
  Txt(root,"DECK EDIT   /   "+total+" OF 60",35,30,566,64,35,Gold);
  Btn("FILTER   /   "+Title(filter),583,30,448,61,()=>{filter=(filter+1)%4;Refresh();});
  Btn("RESET",1052,30,222,61,()=>{Checkpoint();decks[side]=db.Recipe(side);pick=keys[side];draftKey=pick;Refresh();});
  Btn("BACK",1286,30,272,61,Back);
  preview=null;
  detailLine=Txt(root,"",27,722,1540,56,28,Teal);
  Preview(pick);
  Txt(root,"DRAG OR SCROLL",482,91,332,43,21,Teal);
  Btn("TYPE   /   "+kinds[typeFilter],832,96,372,37,()=>{typeFilter=(typeFilter+1)%kinds.Length;Refresh();});
  Btn("UNDO  "+undo.Count,1220,96,311,37,UndoEdit);
  Rail(Pool(filter).Where(id=>typeFilter==0||db.cards[id].kind==kinds[typeFilter]).ToArray(),138,true);
  var activeIds=Enumerable.Range(0,d.Length).Where(i=>d[i]>0).OrderBy(i=>db.cards[i].cost).ToArray();
  int units=activeIds.Where(i=>db.cards[i].bp>0).Sum(i=>d[i]);
  Txt(root,"DECK   /   "+total+" CARDS      "+units+" SPIRITS      "+(total-units)+" SUPPORT      "+(total>=40?"READY":"NEED "+(40-total)),492,390,1030,48,23,Gold);
  Rail(activeIds,443,false);
  Btn("REMOVE",35,797,244,69,()=>{if(d[pick]>0){Checkpoint();d[pick]--;Refresh();}});
  Btn("ADD",287,797,200,69,()=>{if(total>=60||Enumerable.Range(0,d.Length).Where(i=>db.cards[i].title==db.cards[pick].title).Sum(i=>d[i])>=3){
    Txt(Panel(),"Maximum 60 cards and 3 per name",150,350,1300,100,43);return;
   }
   Checkpoint();d[pick]++;deckPos=pick;Refresh();});
  Btn("KEY CARD",498,797,279,69,()=>{if(d[pick]>0){Checkpoint();draftKey=pick;Refresh();}});
  Btn("DETAILS",789,797,239,69,()=>Inspect(pick));
  Btn("SAVE   /   "+total+" CARDS",1040,797,514,69,()=>{
   if(!db.Legal(d)){Txt(Panel(),"Use 40 to 60 cards, up to 3 copies each",200,350,1200,118,42);return;}
   Set("key"+side,draftKey>=0&&d[draftKey]>0?draftKey:Key());
   PlayerPrefs.SetString("club1.deck"+side,string.Concat(d));Set("side",side);Open("DeckEditor");
  },true);
 }
}
}
