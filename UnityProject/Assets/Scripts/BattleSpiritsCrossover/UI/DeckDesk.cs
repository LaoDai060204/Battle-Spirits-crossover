using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
namespace BattleSpiritsCrossover {
 public sealed partial class Arena {
  bool classic,ownedOnly;
  int deskPage,shelfPage,shade=4,mana=-1,word;
  int[] acquired;
  void Inventory(){
   acquired=new int[db.cards.Length];
   for(int i=0;i<acquired.Length;i++){
    // A saved deck is a recipe, not a purchase.
    int floor=db.cards[i].copies;
    acquired[i]=Math.Max(floor,Get("owned."+db.cards[i].code,Math.Min(3,floor+Get("foil"+i))));
   }
  }
  bool HasWord(Card c){
   switch(word){
    case 1:return c.kind=="Magic"||c.Rule.IndexOf("flash",StringComparison.OrdinalIgnoreCase)>=0;
    case 2:return c.SoulMagic;
    case 3:return c.code.StartsWith("26RCB",StringComparison.Ordinal);
    case 4:return !string.IsNullOrEmpty(c.clubSkill);
    default:return true;
   }
  }
  string query="";
  void SearchDesk(){
   Close();var p=Panel();
   void Apply(){shelfPage=0;Close();Refresh();}
   var back=p.Find("BACK").GetComponent<Button>();
   back.onClick.RemoveAllListeners();back.onClick.AddListener(()=>Apply());
   void Next(Action action){action();SearchDesk();}
   Heading(p,"SEARCH   /   FILTER",800,118,690);
   var input=Label(p,query==""?"NAME OR CARD NUMBER":query,800,197,930,56,White,22,true);
   for(int i=0;i<36;i++){
    string key="ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789"[i].ToString();
    KeyButton(p,key,360+i%12*80,277+i/12*57,71,48,()=>{if(query.Length<32)input.text=query+=key;});
   }
   KeyButton(p,"SPACE",555,455,208,42,()=>{if(query.Length<32)input.text=query+=" ";});
   KeyButton(p,"-",800,455,208,42,()=>{if(query.Length<32)input.text=query+="-";});
   KeyButton(p,"DELETE",1045,455,208,42,()=>{if(query.Length>0)input.text=query=query.Substring(0,query.Length-1);});
   KeyButton(p,shade==4?"ALL COLORS":Title(shade),293,558,248,48,()=>Next(()=>shade=(shade+1)%5));
   KeyButton(p,mana<0?"ALL COSTS":"COST "+mana,548,558,226,48,()=>Next(()=>mana=mana>=db.cards.Max(c=>c.cost)?-1:mana+1));
   KeyButton(p,kinds[typeFilter],800,558,226,48,()=>Next(()=>typeFilter=(typeFilter+1)%kinds.Length));
   KeyButton(p,new[]{"KEYWORD","FLASH","SOUL MAGIC","EX","CLUB+"}[word],1052,558,226,48,()=>Next(()=>word=(word+1)%5));
   KeyButton(p,ownedOnly?"OWNED ONLY":"ALL CARDS",1307,558,226,48,()=>Next(()=>ownedOnly=!ownedOnly),ownedOnly);
   KeyButton(p,"CLEAR",593,688,360,52,()=>{query="";shade=4;mana=-1;typeFilter=word=0;ownedOnly=false;Apply();});
   KeyButton(p,"SHOW CARDS",1007,688,360,52,Apply,true);
  }
  void Desk(){
   var d=decks[side];int total=d.Sum();
   if(pick<0||pick>=d.Length)pick=0;
   var ids=Enumerable.Range(0,d.Length).OrderBy(i=>db.cards[i].cost).ThenBy(i=>db.cards[i].kind).ThenBy(i=>db.cards[i].side).ToArray();
   var list=ids.Where(i=>d[i]>0).ToArray();
   var pool=ids.Where(i=>{
    var c=db.cards[i];return (shade==4||c.side==shade)&&(mana<0||c.cost==mana)&&
     (typeFilter==0||c.kind==kinds[typeFilter])&&HasWord(c)&&(!ownedOnly||Owned(i)>0)
     &&(c.title+" "+c.code).IndexOf(query.Trim(),StringComparison.OrdinalIgnoreCase)>=0;
   }).ToArray();
   Tile(root,800,27,1600,54,Ink);
   KeyButton(root,"<",36,27,53,38,Back);
   Heading(root,"DECK EDIT",191,27,235);
   Tile(root,191,52,236,3,Teal);
   SleeveIcon(root,405,27,30,Look("skin"));
   Label(root,Title(side),569,27,267,44,White,20,true);
   Label(root,total+" / 60"+(db.Legal(d)?"":"   INVALID"),820,27,217,38,db.Legal(d)?Teal:Red,17,true);
   var search=KeyButton(root,"SEARCH / FILTER",1101,27,284,37,SearchDesk).GetComponent<MetalButton>();
   search.search=true;search.Mark(false);
   Label(root,pool.Length+" RESULTS",1320,27,144,36,White,16);
   KeyButton(root,"SAVE",1490,27,172,38,()=>SaveDesk(d),db.Legal(d));
   Glass(root,227,450,413,760);
   var preview=DeckPrint(root,pick,d[pick]);
   int chosen=pick;
   var art=Layer(preview,"ArtMask");art.raycastTarget=true;
   art.gameObject.AddComponent<Button>().onClick.AddListener(()=>ReadPrint(chosen));
   KeyButton(root,"SIGNATURE PREVIEW",101,798,148,34,()=>{galleryMode=0;foilGallery=Get("foil"+pick)>0;GalleryCard(pick);});
   KeyButton(root,"DETAILS",215,798,77,34,()=>Inspect(pick));
   KeyButton(root,"KEY CARD",301,798,91,34,()=>{if(d[pick]>0){Checkpoint();draftKey=pick;Refresh();}});
   QuantityButtons(root,pick,388,798).localScale=Vector3.one*.76f;
   RawImage selectedEdge=null,hoveredEdge=null;
   void Band(int[] source,bool shelf){
    int count=shelf?8:9,step=shelf?131:116,w=shelf?124:111,h=shelf?181:162;
    int cy=shelf?244:628;
    int last=Math.Max(0,source.Length-count);
    int pos=Mathf.Clamp(shelf?shelfPage:deskPage,0,last);
    if(shelf)shelfPage=pos;else deskPage=pos;
    Glass(root,1018,cy,1123,shelf?328:336);
    Label(root,shelf?"CARD POOL":"ACTIVE DECK",598,cy-136,240,35,White,20,true);
    Tile(root,598,cy-114,210,2,Teal);
    Label(root,source.Length==0?"EMPTY":(pos+1)+" - "+Math.Min(pos+count,source.Length)+"   /   "+source.Length,1440,cy-136,223,36,White,16);
    void Move(int delta){
     if(last==0||busy||modal||transitioning)return;
     int start=CardRail.Index(pos+delta,last+1);
     if(shelf)shelfPage=start;else deskPage=start;Refresh();
    }
    KeyButton(root,"<",477,cy,34,76,()=>Move(-1));
    KeyButton(root,">",1559,cy,34,76,()=>Move(1));
    for(int j=0;j<count&&pos+j<source.Length;j++){
     int id=source[pos+j],x=1018+(2*j-count+1)*step/2;
     var face=PlaceUI(Instantiate(cardTemplate,root,false),x,cy,w,h);
     face.name=(shelf?"Library ":"Deck ")+db.cards[id].code;
     DressTile(face,id,shelf?Owned(id):d[id],id==draftKey,shelf&&Owned(id)==0);
     var edge=Layer(face,"HoverHighlight");bool selected=id==pick&&quantityShelf==shelf;
     edge.enabled=selected;if(selected)selectedEdge=edge;
     void Change(int delta){
      if(busy||modal||transitioning)return;
      pick=quantityId=id;quantityShelf=shelf;
      if(MayChange(id,delta))ChangeCopies(id,delta);else Refresh();
     }
     var pulse=Bind(face,Layer(face,"FrameBorder"),()=>Change(1),true);
     pulse.right=()=>Change(-1);pulse.wheel=Move;
     pulse.onHover+=()=>{
      if(selectedEdge)selectedEdge.enabled=false;
      if(hoveredEdge)hoveredEdge.enabled=false;
      hoveredEdge=edge;edge.enabled=true;
     };
     pulse.leave+=()=>{
      if(hoveredEdge!=edge)return;
      hoveredEdge=null;edge.enabled=false;
      if(selectedEdge)selectedEdge.enabled=true;
     };
    }
    if(source.Length==0)KeyButton(root,shelf?"CLEAR FILTERS":"ADD FROM CARD POOL",1018,cy,332,43,()=>{query="";shade=4;mana=-1;typeFilter=word=shelfPage=0;ownedOnly=false;Refresh();});
    Tile(root,1018,cy+127,1010,2,Border);
    int bar=1010*count/Math.Max(count,source.Length);
    Tile(root,513+bar/2+(1010-bar)*pos/Math.Max(1,last),cy+127,bar,3,Teal);
   }
   Band(pool,true);Band(list,false);
   Tile(root,1018,434,1123,32,Ink);
   Label(root,"LEFT   +1     /     RIGHT   -1",613,434,279,30,White,15,true);
   int Kind(string kind)=>list.Where(i=>db.cards[i].kind==kind).Sum(i=>d[i]);
   Label(root,"SPIRIT "+Kind("Spirit")+"     NEXUS "+Kind("Nexus")+"     MAGIC "+Kind("Magic"),949,434,385,30,White,15);
   Label(root,"COST",1194,434,75,30,Teal,14);
   for(int k=0;k<9;k++){
    int n=list.Where(i=>Math.Min(db.cards[i].cost,8)==k).Sum(i=>d[i]);
    int h=Math.Min(24,2*n);
    if(h>0)Tile(root,1248+k*36,446-h/2,24,h,Teal);
    Label(root,n.ToString(),1248+k*36,434,31,28,White,13,true);
   }
   Tile(root,800,880,1600,40,Footer);
   KeyButton(root,"TEST HAND",240,880,234,35,()=>TestHand(d));
   KeyButton(root,"BOT LAB",520,880,234,35,()=>{if(db.Legal(d))TrialRoom();else Notice("Save a legal deck first");});
   KeyButton(root,"UNDO",800,880,234,35,UndoEdit);
   KeyButton(root,"DECK STYLE",1080,880,234,35,()=>StylePanel(true));
   KeyButton(root,"RAILS",1360,880,234,35,()=>{classic=true;Refresh();});
  }
  void TestHand(int[] d){
   var pool=Enumerable.Range(0,d.Length).SelectMany(i=>Enumerable.Repeat(i,d[i])).ToList();
   if(pool.Count<4){Notice("Add at least four cards");return;}
   Close();var p=Panel();
   MediaLabel(p,"OPENING HAND   /   4 CARDS",800,123,920,59,Teal);
   for(int i=0;i<4;i++){
    int j=UnityEngine.Random.Range(0,pool.Count);
    Mini(p,pool[j],290+i*340,433,306);pool.RemoveAt(j);
   }
   ActionKey(p,"REDRAW",800,762,323,()=>TestHand(d),true);
  }
 }
}
