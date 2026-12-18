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
 // Keep user-replaced PNGs independent of the Editor's Library texture cache.
 readonly System.Collections.Generic.List<Texture2D> decodedPrints=new System.Collections.Generic.List<Texture2D>();
 Texture2D CardImage(int id){
  if(covers.TryGetValue(id,out var t)&&t)return t;
  string code=db.cards[id].code;
  if(Application.isEditor){
   string path=System.IO.Path.Combine(Application.dataPath,"BattleSpiritsCrossover/Resources/BSC/Cards",code+".png");
   if(System.IO.File.Exists(path)){
    var source=new Texture2D(2,2,TextureFormat.RGBA32,false,false);
    try{
     if(ImageConversion.LoadImage(source,System.IO.File.ReadAllBytes(path),true)){
      source.name=code;source.filterMode=FilterMode.Bilinear;source.wrapMode=TextureWrapMode.Clamp;
      decodedPrints.Add(source);
      return covers[id]=source;
     }
     Debug.LogWarning("Cannot decode "+path+"; trying imported card.");
    }catch(Exception e){
     Debug.LogWarning("Card PNG "+code+" could not be read: "+e.Message);
    }
    Destroy(source);
   }
  }
  t=Resources.Load<Texture2D>("BSC/Cards/"+code);
  if(t)return covers[id]=t;
  Debug.LogError("Missing card print: BSC/Cards/"+code+".png");
  return Texture2D.whiteTexture;
 }
 static void BindPrint(RawImage target,Texture2D texture){
  target.material=null;
  target.color=Color.white;
  target.canvasRenderer.SetColor(Color.white);
  target.uvRect=new Rect(0,0,1,1);
  target.texture=texture;
  target.enabled=true;
 }
 RectTransform Face(Transform p,int id,UiPart slot,bool detail=false,Action click=null){
  var c=db.cards[id];var image=CardImage(id);float w=slot.Width,h=w*image.height/image.width;
  var r=Instantiate(cardTemplate,p,false);
  r.name=c.code;slot.Place(r,h);
  bool foil=Get("foil"+id)>0;
  var edge=r.Find("Border").GetComponent<RawImage>();
  edge.color=foil?Gold:tones[c.side];
  var print=r.Find("Print").GetComponent<RawImage>();
  BindPrint(print,image);
  if(foil||detail){
   var prism=r.Find("Prism").GetComponent<Prism>();prism.gameObject.SetActive(true);
   prism.raycastTarget=false;prism.strength=foil?.52f:.16f;
  }
  if(click!=null)Bind(r,edge,click,true);
  return r;
 }
 void Inspect(int id){
  var p=Panel();var c=db.cards[id];
  Face(p,id,U("Inspect/Face"),false,()=>ReadPrint(id));
  Btn("READ CARD    /    1:1",U("Inspect/Btn_READ_CARD_11"),()=>ReadPrint(id),true,p);
  Txt(p,c.title,U("Inspect/Txt_ctitle"),Gold);
  Art(p,id,U("Inspect/Art"));
  Txt(p,c.Rule,U("Inspect/Txt_cRule"));
  Txt(p,c.code+"   /   FOIL × "+Get("foil"+id),U("Inspect/Txt_FOIL"),Teal);
  Btn("ZOOM ART",U("Inspect/Btn_ZOOM_ART"),()=>{Close();var m=Panel();Art(m,id,U("Inspect/Art__2"));Btn("DETAILS",U("Inspect/Btn_DETAILS"),()=>{Close();Inspect(id);},true,m);},false,p);
  Btn("FLIP",U("Inspect/Btn_FLIP"),()=>{Close();var m=Panel();Sleeve(m,Get("skin"),U("Inspect/Sleeve"));Btn("FRONT",U("Inspect/Btn_FRONT"),()=>{Close();Inspect(id);},false,m);},false,p);
 }
 int Key(){
  int id=Get("key"+side,keys[side]);
  return id>=0&&id<db.cards.Length&&decks[side][id]>0?id:Array.FindIndex(decks[side],i=>i>0);
 }
 void Decks(){
  Btn(Title(side)+"  >",U("DeckEditor/Btn"),Swap,true);
  Txt(root,"COST CURVE      /      "+decks[side].Sum()+" CARDS",U("DeckEditor/Txt_COST_CURVE"));
  for(int i=0;i<=8;i++){
   int n=Enumerable.Range(0,db.cards.Length).Where(k=>Math.Min(8,db.cards[k].cost)==i).Sum(k=>decks[side][k]);
   float y=320+48*i;Txt(root,i==8?"8+":i.ToString(),U("DeckEditor/Txt_8",y:y));
   Box(root,U("DeckEditor/Box",y:y),Ink);var fill=Box(root,U("DeckEditor/Box__2",y:y,w:Mathf.Min(n*30,479)),Gold);
   if(n>0)StartCoroutine(GrowBar(fill.rectTransform,i*.051f));Txt(root,n.ToString(),U("DeckEditor/Txt_nToString",y:y));
  }
  int id=Key();
  Txt(root,"KEY CARD",U("DeckEditor/KeyLabel"),Gold);
  Txt(root,db.cards[id].title,U("DeckEditor/KeyName"));
  int units=0,spells=0;
  for(int k=0;k<db.cards.Length;k++){
   if(db.cards[k].bp>0)units+=decks[side][k];
   else if(db.cards[k].kind=="Magic")spells+=decks[side][k];
  }
  Txt(root,"SPIRIT   "+units+"      /      MAGIC   "+spells+"      /      NEXUS   "+(decks[side].Sum()-units-spells),U("DeckEditor/Balance"),Teal);
  Face(root,id,U("DeckEditor/Face"),true,()=>Inspect(id));
  Btn("BOT LAB   /   100",U("DeckEditor/Btn_BOT_LAB_100"),TrialRoom);
  Btn("EDIT DECK",U("DeckEditor/Btn_EDIT_DECK"),()=>{decks[side]=Read(side);BeginEdit();},true);
  Btn("FREE BATTLE",U("DeckEditor/Btn_FREE_BATTLE"),()=>{Set("side",side);Open("FreeBattle");});
  Btn("COPY RECIPE",U("DeckEditor/Btn_COPY_RECIPE"),()=>{GUIUtility.systemCopyBuffer=string.Concat(decks[side]);Txt(Panel(),"Deck code copied",U("DeckEditor/Txt_Deck_code_copied"));});
  Btn("IMPORT",U("DeckEditor/Btn_IMPORT"),()=>{
   var d=(GUIUtility.systemCopyBuffer??"").Trim().Select(v=>v-'0').ToArray();
   if(!db.Legal(d)){Txt(Panel(),"Invalid deck code",U("DeckEditor/Txt_Invalid_deck_code"));return;}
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
  Txt(root,"DECK EDIT   /   "+total+" OF 60",U("Edit/Txt_DECK_EDIT"),Gold);
  Btn("FILTER   /   "+Title(filter),U("Edit/Btn_FILTER"),()=>{filter=(filter+1)%4;Refresh();});
  Btn("RESET",U("Edit/Btn_RESET"),()=>{Checkpoint();decks[side]=db.Recipe(side);pick=keys[side];draftKey=pick;Refresh();});
  Btn("BACK",U("Edit/Btn_BACK"),Back);
  preview=null;
  detailLine=Txt(root,"",U("Edit/Txt"),Teal);
  Preview(pick);
  Txt(root,"ALL CARDS   /   "+Pool(filter).Count(id=>typeFilter==0||db.cards[id].kind==kinds[typeFilter]),U("Edit/Txt_DRAG_OR_SCROLL"),Teal);
  Btn("TYPE   /   "+kinds[typeFilter],U("Edit/Btn_TYPE"),()=>{typeFilter=(typeFilter+1)%kinds.Length;Refresh();});
  Btn("UNDO  "+undo.Count,U("Edit/Btn_UNDO"),UndoEdit);
  Rail(Pool(filter).Where(id=>typeFilter==0||db.cards[id].kind==kinds[typeFilter]).ToArray(),138,true);
  var activeIds=Enumerable.Range(0,d.Length).Where(i=>d[i]>0).OrderBy(i=>db.cards[i].cost).ToArray();
  int units=activeIds.Where(i=>db.cards[i].bp>0).Sum(i=>d[i]);
  Txt(root,"DECK   /   "+total+" CARDS      "+units+" SPIRITS      "+(total-units)+" SUPPORT      "+(total>=40?"READY":"NEED "+(40-total)),U("Edit/Txt_DECK"),Gold);
  Rail(activeIds,443,false);
  Btn("REMOVE",U("Edit/Btn_REMOVE"),()=>{if(d[pick]>0){Checkpoint();d[pick]--;Refresh();}});
  Btn("ADD",U("Edit/Btn_ADD"),()=>{if(total>=60||Enumerable.Range(0,d.Length).Where(i=>db.cards[i].title==db.cards[pick].title).Sum(i=>d[i])>=3){
    Txt(Panel(),"Maximum 60 cards and 3 per name",U("Edit/Txt_Maximum_60_cards_and_3_per"));return;
   }
   Checkpoint();d[pick]++;deckPos=pick;Refresh();});
  Btn("KEY CARD",U("Edit/Btn_KEY_CARD"),()=>{if(d[pick]>0){Checkpoint();draftKey=pick;Refresh();}});
  Btn("DETAILS",U("Edit/Btn_DETAILS"),()=>Inspect(pick));
  Btn("SAVE   /   "+total+" CARDS",U("Edit/Btn_SAVE"),()=>{
   if(!db.Legal(d)){Txt(Panel(),"Use 40 to 60 cards, up to 3 copies each",U("Edit/Txt_Use_40_to_60_cards_up_to_3"));return;}
   Set("key"+side,draftKey>=0&&d[draftKey]>0?draftKey:Key());
   PlayerPrefs.SetString("club1.deck"+side,string.Concat(d));Set("side",side);Open("DeckEditor");
  },true);
 }
}
}
