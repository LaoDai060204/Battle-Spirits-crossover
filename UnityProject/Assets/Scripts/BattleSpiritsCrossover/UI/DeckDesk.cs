using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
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
  bool HasWord(Card c,int word){
   switch(word){
    case 1:return c.kind=="Magic"||c.Rule.IndexOf("flash",StringComparison.OrdinalIgnoreCase)>=0;
    case 2:return c.SoulMagic;
    case 3:return c.exSymbol||c.inherit;
    case 4:return !string.IsNullOrEmpty(c.clubSkill);
    default:return true;
   }
  }
  string query="";
  InputField searchField;
  RectTransform filterPopup;
  Texture2D searchPill;
  int searchExitFrame=-1;
  void HideFilters(){
   if(filterPopup){filterPopup.gameObject.SetActive(false);Destroy(filterPopup.gameObject);}
   filterPopup=null;
  }
  bool CloseDeskControl(){
   if(page!="Edit"||classic||modal)return false;
   if(filterPopup){HideFilters();return true;}
   if(searchField&&(searchField.isFocused||searchExitFrame==Time.frameCount)){
    searchField.DeactivateInputField();
    if(EventSystem.current)EventSystem.current.SetSelectedGameObject(null);
    return true;
   }
   return false;
  }
  void SearchBar(Action update){
   const int width=324;
   if(!searchPill)searchPill=Paint(width*2,80,(u,v)=>{
    float dx=Mathf.Max(0,Mathf.Abs(u-.5f)*width-142),dy=(v-.5f)*40;
    return new Color(1,1,1,Mathf.Clamp01(20-Mathf.Sqrt(dx*dx+dy*dy)));
   });
   var bg=Tile(root,1004,27,width,40,new Color32(226,232,240,252),searchPill);
   bg.name="Deck search";bg.raycastTarget=true;
   var input=bg.gameObject.AddComponent<InputField>();searchField=input;
   input.targetGraphic=bg;input.transition=Selectable.Transition.None;
   input.navigation=new Navigation{mode=Navigation.Mode.None};
   Text Line(string value,Color color){
    var line=Label(bg.transform,value,148,20,264,34,color,16);
    line.resizeTextForBestFit=false;line.supportRichText=false;line.lineSpacing=1;
    line.alignment=TextAnchor.MiddleLeft;line.raycastTarget=false;
    return line;
   }
   input.textComponent=Line("",new Color32(11,18,32,255));
   input.placeholder=Line("Name, effect or card ID",Border);
   input.characterLimit=96;input.lineType=InputField.LineType.SingleLine;
   input.text=query;
   var clear=Label(bg.transform,"X",300,20,39,38,Border,17,true);
   clear.name="Clear search";clear.raycastTarget=true;
   var reset=clear.gameObject.AddComponent<Button>();reset.targetGraphic=clear;
   reset.onClick.AddListener(()=>{
    if(query.Length==0)return;
    query="";input.text="";clear.gameObject.SetActive(false);
    shelfPage=0;update();input.ActivateInputField();
   });
   clear.gameObject.SetActive(query.Length>0);
   input.onValueChanged.AddListener(value=>{
    if(input.wasCanceled||query==value)return;
    query=value;clear.gameObject.SetActive(value.Length>0);shelfPage=0;update();
   });
   input.onEndEdit.AddListener(value=>{
    if(input.wasCanceled){searchExitFrame=Time.frameCount;input.text=query;}
   });
  }
  void Filters(Func<int,int,int,int,bool,int> matching,Action apply){
   HideFilters();
   var shadeLayer=Tile(root,800,450,1600,900,Color.clear);
   shadeLayer.name="Deck filters";
   filterPopup=shadeLayer.rectTransform;shadeLayer.raycastTarget=true;
   shadeLayer.gameObject.AddComponent<Button>().onClick.AddListener(HideFilters);
   var panel=Tile(filterPopup,1217,198,510,274,Footer);panel.raycastTarget=true;
   panel.gameObject.AddComponent<EventTrigger>();
   Glass(filterPopup,1217,198,510,274);
   int color=shade,cost=mana,kind=typeFilter,tag=word;bool owned=ownedOnly;
   var count=Label(filterPopup,"",1217,89,462,34,Teal,17,true);
   var captions=new Text[5];
   void Draw(){
    captions[0].text=color==4?"ALL COLORS":Title(color);
    captions[1].text=cost<0?"ALL COSTS":"COST "+cost;
    captions[2].text="TYPE   /   "+kinds[kind];
    captions[3].text=new[]{"KEYWORD","FLASH","SOUL MAGIC","EX","CLUB+"}[tag];
    captions[4].text=owned?"OWNED ONLY":"ALL CARDS";
    count.text="MATCHES   "+matching(color,cost,kind,tag,owned)+" / "+db.cards.Length;
   }
   void Option(int n,Action change){
    var key=KeyButton(filterPopup,"Filter "+n,1097+n%2*240,137+n/2*53,229,43,()=>{change();Draw();});
    captions[n]=key.Find("Caption").GetComponent<Text>();
   }
   Option(0,()=>color=(color+1)%5);
   Option(1,()=>cost=cost>=db.cards.Max(c=>c.cost)?-1:cost+1);
   Option(2,()=>kind=(kind+1)%kinds.Length);
   Option(3,()=>tag=(tag+1)%5);
   Option(4,()=>owned=!owned);
   KeyButton(filterPopup,"RESET",1337,243,229,43,()=>{color=4;cost=-1;kind=tag=0;owned=false;Draw();});
   KeyButton(filterPopup,"APPLY",1217,299,469,42,()=>{
    shade=color;mana=cost;typeFilter=kind;word=tag;ownedOnly=owned;
    HideFilters();shelfPage=0;apply();
   },true);
   Draw();
  }
  void DeckStatus(int[] deck,int total){
   bool ok=db.Legal(deck);
   var status=Label(root,total+" / 60"+(ok?"":"   INVALID"),730,27,203,38,ok?Teal:new Color32(255,136,151,255),17,true);
   if(ok)return;
   int gap=total<40?40-total:total-60;
   string reason=(total<40?"Add ":"Remove ")+gap+(gap==1?" card":" cards");
   var over=Enumerable.Range(0,deck.Length).GroupBy(i=>db.cards[i].title).FirstOrDefault(g=>g.Sum(i=>deck[i])>3);
   if(over!=null)reason="Maximum 3 copies of "+over.Key;
   else if(deck.Any(n=>n<0))reason="Card counts cannot be negative";
   status.raycastTarget=true;
   var hover=status.gameObject.AddComponent<Pulse>();
   var tip=Tile(root,730,85,502,56,Footer);
   Label(tip.transform,reason,251,28,482,51,White,16);
   tip.gameObject.SetActive(false);
   hover.onHover=()=>{tip.transform.SetAsLastSibling();tip.gameObject.SetActive(true);};
   hover.leave=()=>tip.gameObject.SetActive(false);
  }
  void Desk(){
   var d=decks[side];int total=d.Sum();
   if(pick<0||pick>=d.Length)pick=0;
   var ids=Enumerable.Range(0,d.Length).OrderBy(i=>db.cards[i].cost).ThenBy(i=>db.cards[i].kind).ThenBy(i=>db.cards[i].side).ToArray();
   var list=ids.Where(i=>d[i]>0).ToArray();
   int[] Matches(int color,int cost,int kind,int keyword,bool owned){
    string term=query.Trim();
    bool Contains(string value)=>value!=null&&value.IndexOf(term,StringComparison.OrdinalIgnoreCase)>=0;
    return ids.Where(i=>{
     var c=db.cards[i];
     return (color==4||c.side==color)&&(cost<0||c.cost==cost)&&
      (kind==0||c.kind==kinds[kind])&&HasWord(c,keyword)&&(!owned||Owned(i)>0)&&
      (term.Length==0||Contains(c.title)||Contains(c.code)||Contains(c.Rule)||Contains(c.clubText)||Contains(c.clubSkill)||Contains(c.skill));
    }).ToArray();
   }
   int[] Pool()=>Matches(shade,mana,typeFilter,word,ownedOnly);
   Tile(root,800,27,1600,54,Ink);
   KeyButton(root,"<",36,27,53,38,Back);
   Heading(root,"DECK EDIT",191,27,235);
   Tile(root,191,52,236,3,Teal);
   SleeveIcon(root,345,27,30,Look("skin"));
   Label(root,Title(side),496,27,251,44,White,20,true);
   DeckStatus(d,total);
   var results=Label(root,"",1364,27,104,36,White,16);
   RawImage selectedEdge=null,hoveredEdge=null;
   RectTransform poolBand=null,deckBand=null;
   int renderedStart=-1;
   int[] visiblePool=null;
   SearchBar(UpdatePool);
   KeyButton(root,"FILTER",1240,27,126,38,()=>Filters((a,b,c,e,f)=>Matches(a,b,c,e,f).Length,UpdatePool));
   KeyButton(root,"SAVE",1500,27,151,38,()=>SaveDesk(d),db.Legal(d));
   Glass(root,227,450,413,760);
   var preview=DeckPrint(root,pick,d[pick]);
   int chosen=pick;
   var art=Layer(preview,"ArtMask");art.raycastTarget=true;
   art.gameObject.AddComponent<Button>().onClick.AddListener(()=>ReadPrint(chosen));
   KeyButton(root,"SIGNATURE PREVIEW",101,798,148,34,()=>{galleryMode=0;foilGallery=Get("foil"+pick)>0;GalleryCard(pick);});
   KeyButton(root,"DETAILS",215,798,77,34,()=>Inspect(pick));
   KeyButton(root,"KEY CARD",301,798,91,34,()=>{if(d[pick]>0){Checkpoint();draftKey=pick;Refresh();}});
   QuantityButtons(root,pick,388,798).localScale=Vector3.one*.76f;
   void UpdatePool(){
    var pool=Pool();
    results.text=pool.Length+" / "+ids.Length;
    if(visiblePool!=null&&visiblePool.SequenceEqual(pool)&&renderedStart==shelfPage)return;
    visiblePool=pool;
    Band(pool,true);
   }
   void Band(int[] source,bool shelf){
    int count=shelf?8:9,step=shelf?131:116,w=shelf?124:111,h=shelf?181:162;
    int cy=shelf?244:628;
    int last=Math.Max(0,source.Length-count);
    int pos=Mathf.Clamp(shelf?shelfPage:deskPage,0,last);
    if(shelf)renderedStart=shelfPage=pos;else deskPage=pos;
    var old=shelf?poolBand:deckBand;
    if(old){
     if(hoveredEdge&&hoveredEdge.transform.IsChildOf(old)){hoveredEdge=null;if(selectedEdge)selectedEdge.enabled=true;}
     if(selectedEdge&&selectedEdge.transform.IsChildOf(old))selectedEdge=null;
     old.gameObject.SetActive(false);Destroy(old.gameObject);
    }
    var band=Tile(root,800,450,1600,900,Color.clear).rectTransform;
    band.name=shelf?"Card Pool":"Active Deck";
    if(shelf)poolBand=band;else deckBand=band;
    band.gameObject.AddComponent<Pulse>().wheel=Move;
    var area=Tile(band,1018,cy,1123,shelf?328:336,Color.clear);
    area.raycastTarget=true;
    Glass(band,1018,cy,1123,shelf?328:336);
    Label(band,shelf?"CARD POOL":"ACTIVE DECK",598,cy-136,240,35,White,20,true);
    Tile(band,598,cy-114,210,2,Teal);
    Label(band,source.Length==0?"EMPTY":(pos+1)+" - "+Math.Min(pos+count,source.Length)+"   /   "+source.Length,1440,cy-136,223,36,White,16);
    void Move(int delta){
     if(last==0||busy||modal||transitioning)return;
     int start=CardRail.Index(pos+delta,last+1);
     if(shelf)shelfPage=start;else deskPage=start;
     Band(source,shelf);
    }
    KeyButton(band,"<",477,cy,34,76,()=>Move(-1));
    KeyButton(band,">",1559,cy,34,76,()=>Move(1));
    for(int j=0;j<count&&pos+j<source.Length;j++){
     int id=source[pos+j],x=1018+(2*j-count+1)*step/2;
     var face=PlaceUI(Instantiate(cardTemplate,band,false),x,cy,w,h);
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
    if(source.Length==0){
     if(shelf)KeyButton(band,"CLEAR FILTERS",1018,cy,332,43,()=>{
      query="";shade=4;mana=-1;typeFilter=word=shelfPage=0;ownedOnly=false;Refresh();
     });
     else Label(band,"ADD FROM CARD POOL",1018,cy,332,43,White);
    }
    Tile(band,1018,cy+127,1010,2,Border);
    int bar=1010*count/Math.Max(count,source.Length);
    Tile(band,513+bar/2+(1010-bar)*pos/Math.Max(1,last),cy+127,bar,3,Teal);
   }
   UpdatePool();Band(list,false);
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
