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
  void Desk(){
   var d=decks[side];int total=d.Sum();
   var ids=Enumerable.Range(0,d.Length).OrderBy(i=>db.cards[i].cost).ThenBy(i=>db.cards[i].kind).ThenBy(i=>db.cards[i].side).ToArray();
   var list=ids.Where(i=>d[i]>0).ToArray();
   var pool=ids.Where(i=>{
    var c=db.cards[i];return (shade==4||c.side==shade)&&(mana<0||c.cost==mana)&&
     (typeFilter==0||c.kind==kinds[typeFilter])&&HasWord(c)&&(!ownedOnly||Owned(i)>0);
   }).ToArray();
   Tile(root,213,447,408,864,Ink);Tile(root,768,447,682,864,new Color(.04f,.085f,.15f,.96f));
   Tile(root,1355,447,468,864,Ink);
   RectTransform current=null;
   void PreviewDesk(int id){
    if(current&&pick==id)return;
    if(current){current.gameObject.SetActive(false);Destroy(current.gameObject);}
    pick=id;current=Inspector(root,id,213,369,396,698);
    var art=Layer(current,"ArtMask");art.raycastTarget=true;
    art.gameObject.AddComponent<Button>().onClick.AddListener(()=>ReadPrint(id));
   }
   PreviewDesk(pick);
   ActionKey(root,"SIGNATURE PREVIEW",213,762,369,()=>{galleryMode=0;foilGallery=Get("foil"+pick)>0;GalleryCard(pick);},true);
   ActionKey(root,"DETAILS",114,836,182,()=>Inspect(pick));
   ActionKey(root,"KEY CARD",312,836,189,()=>{if(d[pick]>0){Checkpoint();draftKey=pick;Refresh();}});
   MediaLabel(root,Title(side)+"    /    "+total+" OF 60    /    "+(db.Legal(d)?"READY":"INVALID"),768,53,646,54,db.Legal(d)?Teal:Red);
   void Move(int id,int delta){
    if(modal)return;
    if(delta<0&&d[id]==0)return;
    if(delta>0&&(total>=60||ids.Where(i=>db.cards[i].title==db.cards[id].title).Sum(i=>d[i])>=3)){
     Notice("Maximum 60 cards and 3 copies per name");return;
    }
    Checkpoint();pick=id;d[id]+=delta;Refresh();
   }
   void Grid(int[] source,bool shelf){
    int cols=shelf?5:8,count=cols*3,last=Math.Max(0,(source.Length-1)/count);
    int currentPage=Math.Min(last,shelf?shelfPage:deskPage);
    void Scroll(int step){
     int to=CardRail.Index(currentPage+step,last+1);
     if(shelf)shelfPage=to;else deskPage=to;Refresh();
    }
    if(source.Length==0){
     MediaLabel(root,shelf?"NO MATCHES":"EMPTY DECK",shelf?1355:768,384,400,55,Gold);
     if(shelf)ActionKey(root,"RESET FILTERS",1355,471,315,()=>{
      shade=4;mana=-1;typeFilter=word=shelfPage=0;ownedOnly=false;Refresh();
     });
    }
    for(int j=0;j<count&&currentPage*count+j<source.Length;j++){
     int id=source[currentPage*count+j],x=(shelf?1175:474)+(j%cols)*(shelf?90:84),y=(shelf?305:160)+j/cols*151;

     var r=Mini(root,id,x,y,shelf?84:78,()=>Move(id,shelf?1:-1));
     var pulse=r.GetComponent<Pulse>();pulse.onHover+=()=>PreviewDesk(id);
     pulse.right=()=>Move(id,-1);pulse.wheel=Scroll;
     DressTile(r,id,shelf?Owned(id):d[id],id==draftKey,Owned(id)==0);
    }
    int mid=shelf?1355:768,line=shelf?732:590;
    ActionKey(root,"<",mid-150,line,92,()=>Scroll(-1));
    MediaLabel(root,(currentPage+1)+" / "+(last+1),mid,line,172,46,White);
    ActionKey(root,">",mid+150,line,92,()=>Scroll(1));
   }
   Grid(list,false);Grid(pool,true);
   for(int i=0;i<9;i++){
    int n=list.Where(j=>Math.Min(8,db.cards[j].cost)==i).Sum(j=>d[j]),x=496+i*68;
    int h=Math.Min(58,4*n);
    if(h>0)Tile(root,x,684-h/2,46,h,Teal);
    MediaLabel(root,i+(i==8?"+":"")+" / "+n,x,704,67,30,White);
   }
   void Cycle(Action action){action();shelfPage=0;Refresh();}
   ActionKey(root,shade==4?"ALL COLORS":Title(shade),1355,53,431,()=>Cycle(()=>shade=(shade+1)%5));
   ActionKey(root,mana<0?"ALL COSTS":"COST "+mana,1241,117,211,()=>Cycle(()=>mana=mana>=db.cards.Max(c=>c.cost)?-1:mana+1));
   ActionKey(root,kinds[typeFilter],1465,117,210,()=>Cycle(()=>typeFilter=(typeFilter+1)%kinds.Length));
   ActionKey(root,new[]{"KEYWORD","FLASH","SOUL MAGIC","EX","CLUB+"}[word],1241,183,211,()=>Cycle(()=>word=(word+1)%5));
   ActionKey(root,"OWNED",1465,183,210,()=>Cycle(()=>ownedOnly=!ownedOnly),ownedOnly);
   ActionKey(root,"TEST HAND",549,769,205,()=>TestHand(d));
   ActionKey(root,"BOT LAB",768,769,205,()=>{if(db.Legal(d))TrialRoom();else Notice("Save a legal deck first");});
   ActionKey(root,"UNDO",987,769,205,UndoEdit);
   ActionKey(root,"BACK",549,836,205,Back);
   ActionKey(root,"RAILS",768,836,205,()=>{classic=true;Refresh();});
   ActionKey(root,"SAVE",987,836,205,()=>SaveDesk(d),db.Legal(d));
   ActionKey(root,"DECK STYLE",1355,831,399,()=>StylePanel(true));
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
