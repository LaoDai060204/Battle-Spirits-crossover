using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
namespace BattleSpiritsCrossover {
 // A vertex ramp keeps the lattice and foil marks crisp at any Canvas scale.
 internal sealed class DeskRamp:BaseMeshEffect {
  internal Color low,high;
  public override void ModifyMesh(VertexHelper mesh){
   if(!IsActive())return;
   var r=graphic.rectTransform.rect;
   var v=UIVertex.simpleVert;
   for(int i=0;i<mesh.currentVertCount;i++){
    mesh.PopulateUIVertex(ref v,i);
    v.color=(Color)v.color*Color.Lerp(low,high,Mathf.InverseLerp(r.yMin,r.yMax,v.position.y));
    mesh.SetUIVertex(v,i);
   }
  }
 }
 public sealed partial class Arena {
  static void DeskShade(RawImage image,Color low,Color high){
   image.color=Color.white;
   var ramp=image.gameObject.AddComponent<DeskRamp>();
   ramp.low=low;ramp.high=high;
  }
  void DeskLane(int y,int height,bool pool){
   var bed=Tile(root,800,y,1600,height,White,deskLattice);
   DeskShade(bed,pool?new Color32(9,79,84,255):new Color32(25,32,45,255),
    pool?new Color32(15,171,150,255):new Color32(69,84,97,255));
   Tile(root,800,y-height/2+4,1600,6,new Color(0,0,0,.21f));
   Tile(root,800,y+height/2-2,1600,2,pool?Teal:Silver);
  }
  bool classic,ownedOnly;
  int deskPage,shelfPage,shade=4,mana=-1,word;
  int[] acquired;
  // An optional manifest extends the in-memory pool only after the shipped catalog passes validation.
  [Serializable] sealed class ExpansionSet {
   public int version=0;
   public ExpansionRow[] cards=Array.Empty<ExpansionRow>();
  }
  [Serializable] sealed class ExpansionRow {
   public Card card=null;
   public string family="",rarity="";
   public int owned=0;
  }
  readonly Dictionary<string,int> expansionCopies=new Dictionary<string,int>();
  static bool Plain(string s,int max)=>!string.IsNullOrWhiteSpace(s)&&s.Length<=max&&
   s==s.Trim()&&!s.Any(ch=>char.IsControl(ch)||ch=='<'||ch=='>');
  bool ExpansionValid(ExpansionRow row){
   var c=row?.card;
   if(c==null||!Plain(c.title,110)||!Plain(c.code,48)||!Plain(row.family,90)||
     !System.Text.RegularExpressions.Regex.IsMatch(c.code,@"^[A-Z0-9]+-[A-Z0-9-]+$")||
     !new[]{"C","R","M","X"}.Contains(row.rarity)||Rare(c)!=(row.rarity=="X")||
     c.side<0||c.side>3||row.owned<0||row.owned>3||c.copies!=0||
     c.cost<0||c.cost>30||c.reduce<0||c.reduce>c.cost||c.changeCost<0||c.changeCost>30||
     !Plain(c.families,100)||string.IsNullOrWhiteSpace(c.effect)||c.effect.Length>2000||
     !string.IsNullOrEmpty(c.clubSkill)||!db.cards.Any(b=>b.kind==c.kind&&b.skill==c.skill))return false;
   if(c.kind=="Spirit"){
    if(c.bp<=0||c.bp>100000||c.high<=0||c.high>100000||c.level<2||c.level>60)return false;
    return (c.lv3Cores==0&&c.lv3BP==0)||(c.HasLv3&&c.lv3Cores<=60&&c.lv3BP<=100000);
   }
   return !c.model&&c.bp==0&&c.high==0&&c.lv3BP==0&&c.lv3Cores==0&&
    (c.kind=="Magic"?c.level==0:c.kind=="Nexus"&&c.level>=1&&c.level<=60);
  }
  void LoadExpansions(){
   if(smoke||!files.Enabled("expansions"))return;
   var set=files.Json<ExpansionSet>("expansions/Cards.json");
   if(set==null)return;
   if(set.version!=1||set.cards==null||set.cards.Length>451){
    Debug.LogWarning("Cards.json requires version 1 with at most 451 additions");return;
   }
   var codes=new HashSet<string>(db.cards.Select(c=>c.code),StringComparer.OrdinalIgnoreCase);
   for(int i=0;i<set.cards.Length;i++){
    var row=set.cards[i];
    if(!ExpansionValid(row)||!codes.Add(row.card.code)){
     Debug.LogWarning("Ignoring entire expansion. Invalid or duplicate row "+(i+1));return;
    }
   }
   foreach(var row in set.cards){
    var code=row.card.code;
    styles[code]=new PrintStyle{code=code,family=row.family,rarity=row.rarity};
    expansionCopies[code]=row.owned;
   }
   db.cards=db.cards.Concat(set.cards.Select(row=>row.card)).ToArray();
  }
  void Inventory(){
   acquired=new int[db.cards.Length];
   for(int i=0;i<acquired.Length;i++){
    // A saved deck is a recipe, not a purchase.
    int floor=expansionCopies.TryGetValue(db.cards[i].code,out int gift)?gift:db.cards[i].copies;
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
  int unfilteredStart;
  void SetDeskQuery(string value){
   if(query.Length==0)unfilteredStart=shelfPage;
   query=value;shelfPage=value.Length==0?unfilteredStart:0;
  }
  InputField searchField;
  RectTransform filterPopup;
  Texture2D searchPill;
  int searchExitFrame=-1;
  // The project enables both input backends. Consume the IMGUI key event only
  // when the desk can actually accept text, leaving other screens untouched.
  void DeckShortcuts(){
   if(page!="Edit"||smoke)return;
   var key=Event.current;
   if(key.type==EventType.KeyDown&&key.control&&key.keyCode==KeyCode.F&&FocusDeckSearch())key.Use();
  }
  bool FocusDeckSearch(){
   if(page!="Edit"||busy||transitioning||modal||!EventSystem.current)return false;
   if(filterPopup)HideFilters();
   if(classic){classic=false;Refresh();}
   if(!searchField||!searchField.isActiveAndEnabled)return false;
   EventSystem.current.SetSelectedGameObject(searchField.gameObject);
   searchField.ActivateInputField();
   searchField.selectionAnchorPosition=0;
   searchField.selectionFocusPosition=searchField.text.Length;
   return true;
  }
  void HideFilters(){
   if(filterPopup){filterPopup.gameObject.SetActive(false);Destroy(filterPopup.gameObject);}
   filterPopup=null;
  }
  bool CloseDeskControl(){
   if(page!="Edit"||classic||modal)return false;
   if(filterPopup){HideFilters();return true;}
   if(searchField&&(searchField.isFocused||searchExitFrame==Time.frameCount||
      (EventSystem.current&&EventSystem.current.currentSelectedGameObject==searchField.gameObject))){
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
   input.placeholder=Line("Name, effect or ID   (Ctrl+F)",Border);
   input.characterLimit=96;input.lineType=InputField.LineType.SingleLine;
   input.text=query;
   var clear=Label(bg.transform,"X",300,20,39,38,Border,17,true);
   clear.name="Clear search";clear.raycastTarget=true;
   var reset=clear.gameObject.AddComponent<Button>();reset.targetGraphic=clear;
   reset.onClick.AddListener(()=>{
    if(query.Length==0)return;
    SetDeskQuery("");input.text="";clear.gameObject.SetActive(false);
    update();input.ActivateInputField();
   });
   clear.gameObject.SetActive(query.Length>0);
   input.onValueChanged.AddListener(value=>{
    if(input.wasCanceled||query==value)return;
    SetDeskQuery(value);clear.gameObject.SetActive(value.Length>0);update();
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
    HideFilters();shelfPage=unfilteredStart=0;apply();
   },true);
   Draw();
  }
  void DeckStatus(int[] deck,int total){
   bool ok=db.Legal(deck);
   var status=Label(root,total+" / 60"+(ok?"":"\nINVALID"),569,27,99,47,ok?Teal:Red,17,true);
   status.lineSpacing=1;
   var counts=Tile(root,730,27,207,43,Footer,plate).rectTransform;
   counts.name="Deck breakdown";
   void Kind(string kind,int x){
    int n=Enumerable.Range(0,deck.Length).Where(i=>db.cards[i].kind==kind).Sum(i=>deck[i]);
    Label(counts,kind.ToUpperInvariant(),x,12,64,18,Sky,13,true);
    Label(counts,n.ToString(),x,31,64,21,White,16,true);
   }
   Kind("Spirit",36);Kind("Nexus",104);Kind("Magic",172);
   status.name="Deck status";
   if(ok)return;
   int gap=total<40?40-total:total-60;
   string reason=(total<40?"Add ":"Remove ")+gap+(gap==1?" card":" cards");
   var over=Enumerable.Range(0,deck.Length).GroupBy(i=>db.cards[i].title).FirstOrDefault(g=>g.Sum(i=>deck[i])>3);
   if(over!=null)reason="Maximum 3 copies of "+over.Key;
   else if(deck.Any(n=>n<0))reason="Card counts cannot be negative";
   status.raycastTarget=true;
   var hover=status.gameObject.AddComponent<Pulse>();
   var tip=Tile(root,730,85,502,56,Footer);
   tip.name="Deck warning";
   Label(tip.transform,reason,251,28,482,51,White,16);
   tip.gameObject.SetActive(false);
   hover.onHover=()=>{tip.transform.SetAsLastSibling();tip.gameObject.SetActive(true);};
   hover.leave=()=>tip.gameObject.SetActive(false);
  }
  void CostCurve(int[] list,int[] deck){
   var tip=Tile(root,1200,0,740,40,Footer).rectTransform;
   tip.name="Cost tooltip";
   Tile(tip,370,1,740,2,Teal);
   var title=Label(tip,"",370,21,716,34,Teal,17,true);
   title.name="Cost summary";
   var rows=Label(tip,"",370,53,708,22,White,15);
   rows.alignment=TextAnchor.MiddleLeft;rows.lineSpacing=1;
   tip.gameObject.SetActive(false);
   void Slot(int cost){
    var ids=list.Where(i=>Math.Min(db.cards[i].cost,8)==cost).ToArray();
    int n=ids.Sum(i=>deck[i]),x=1024+cost*64;
    string bracket=cost==8?"8+":cost.ToString();
    Label(root,bracket,x-18,434,27,29,Sky,13,true);
    int h=Math.Min(24,2*n);
    if(h>0)DeskShade(Tile(root,x-1,446-h/2,8,h,White),new Color(1,.54f,.08f),new Color(1,.96f,.54f));
    Label(root,n.ToString(),x+17,434,26,27,White,14,true);
    var hit=Tile(root,x,434,62,32,Color.clear);
    hit.name="Cost slot "+cost;hit.raycastTarget=true;
    var pulse=EnsureUI<Pulse>(hit);
    pulse.onHover=()=>{
     if(modal||filterPopup||transitioning)return;
     int height=22*Math.Max(1,ids.Length);
     PlaceUI(tip,Mathf.Min(x,1200),409-(height+50)/2,740,height+50);
     title.text="COST "+bracket+"    /    "+n+(n==1?" CARD":" CARDS");
     PlaceUI(rows.rectTransform,370,40+height/2,708,height);
     rows.text=n==0?"No cards at this cost":string.Join("\n",ids.Select(i=>"×"+deck[i]+"    "+db.cards[i].kind+"    /    "+db.cards[i].title));
     hit.color=new Color(1,1,1,.10f);
     tip.SetAsLastSibling();tip.gameObject.SetActive(true);
    };
    pulse.leave=()=>{hit.color=Color.clear;tip.gameObject.SetActive(false);};
   }
   for(int k=0;k<9;k++)Slot(k);
  }
  // Shared triangular embossing, sampled continuously across the full-width desk.
  Texture2D deskLattice,deskStrip;
  Texture2D DeskStrip(){
   if(!deskStrip){
    deskStrip=Paint(512,128,(x,y)=>new Color(1,1,1,Mathf.Clamp01(512*Mathf.Min(x-.105f*y,1-x-.105f*(1-y)))));
    decodedPrints.Add(deskStrip);
   }
   return deskStrip;
  }
  Texture2D DeskPattern(){
   if(!deskLattice){
    deskLattice=Paint(800,450,(u,v)=>{
     float a=u*16,b=v*18;
     float seam=Mathf.Min(Mathf.Abs(b-Mathf.Round(b)),
      Mathf.Min(Mathf.Abs(a+b*.5f-Mathf.Round(a+b*.5f)),Mathf.Abs(a-b*.5f-Mathf.Round(a-b*.5f))));
     float shine=Mathf.Clamp01(1-seam*32);
     float facet=Mathf.Repeat(a+b*.5f,1)<Mathf.Repeat(a-b*.5f,1)?.04f:0;
     float lum=.85f+.12f*v+facet+.19f*shine;
     return new Color(lum,lum,lum,1);
    });
    decodedPrints.Add(deskLattice);
   }
   return deskLattice;
  }
  void DeskBackdrop(){
   Tile(root,800,450,1600,900,new Color32(207,232,232,255),DeskPattern());
   Tile(root,800,3,1600,5,Teal);
   if(classic&&page=="Edit"){
    Tile(root,800,61,1600,80,Footer);
    DeskLane(243,290,true);
    DeskLane(556,315,false);
    Tile(root,800,750,1600,63,Ink);
    Tile(root,800,841,1600,84,Footer);
   }
  }
  TagSeries tagSeries;
  int tagSlot,tagRival;
  int[][] tagRecipes;
  bool TagPending=>relayLeg==0&&tagSeries!=null&&!tagSeries.Complete&&tagSeries.Round>1;
  string TagError(int lead,int partner)=>TagError(lead,partner,out _,out _);
  string TagError(int lead,int partner,out int[] a,out int[] b){
   a=b=null;
   if(lead<0||partner<0||lead>=decks.Length||partner>=decks.Length||lead==partner)return "Choose two different decks";
   a=Read(lead);b=Read(partner);
   return TagSeries.Invalid(db,a,b);
  }
  int[] TagOpponent(int slot){
   int id=rivalDecks[4+slot];
   return (!smoke?files.Deck(db,id,"Data/Windbot/Decks"):null)??db.Recipe(id);
  }
  bool PrepareTagRound(ref int leg){
   if(leg==0){tagSeries=null;tagRecipes=null;return true;}
   if(leg!=1&&(!TagPending||leg!=tagSeries.Round))return false;
   if(leg==1){
    tagSlot=tagRival=0;
    tagSeries=new TagSeries();
   }
   if(!tagSeries.Available(true,tagSlot)||!tagSeries.Available(false,tagRival))return false;
   // Read through the same saved / legacy / starter fallback as BeginMatch.
   string error=TagError(relayLead,relayPartner,out var a,out var b);
   if(error==null){
    var current=new[]{a,b,TagOpponent(0),TagOpponent(1)};
    string botError=TagSeries.Invalid(db,current[2],current[3]);
    if(botError!=null)error="Rival decks    /    "+botError;
    else if(leg==1)tagRecipes=current;
    else if(tagRecipes==null||current.Where((recipe,i)=>!recipe.SequenceEqual(tagRecipes[i])).Any())
     error="Decks changed during the final. Start a new series.";
   }
   if(error!=null){
    tagSeries=null;tagRecipes=null;
    Notice(error);return false;
   }
   side=tagSlot==0?relayLead:relayPartner;
   enemy=4+tagRival;
   return true;
  }
  bool ResolveTagRound(){
   if(relayLeg==0)return false;
   if(tagSeries==null||!tagSeries.Record(relayLeg,tagSlot,tagRival,won)){
    Open("Ranked");return true;
   }
   if(tagSeries.Complete){tagRecipes=null;return false;}
   // Commit the rival's next pick once, before showing either player option.
   tagRival=tagSeries.Available(false,0)?
    (tagSeries.Available(false,1)?UnityEngine.Random.Range(0,2):0):1;
   choosing=busy=false;
   Open("Ranked");
   ShowTagIntermission();
   return true;
  }
  void TagPill(Transform p,int x,int y,string status){
   bool locked=status=="LOCKED";
   Tile(p,x,y,142,34,locked?Border:Gold,plate);
   Label(p,status,x,y,123,29,locked?White:Ink,16,true);
  }
  void ShowTagIntermission(){
   if(!TagPending)return;
   var p=Panel();
   var series=tagSeries;
   int round=series.Round;
   Heading(p,"TAG FINAL    /    ROUND "+round,800,131,648);
   DeskShade(Tile(p,800,228,1280,94,White,DeskStrip()),Ink,Border);
   Label(p,"YOU",470,228,342,48,Teal,25,true);
   Label(p,series.PlayerWins+"    -    "+series.RivalWins,800,228,270,70,White,46,true);
   Label(p,"RIVAL",1130,228,342,48,Silver,25,true);
   Label(p,round==3?"Deciding game. Each side must use its remaining deck.":
    series.PlayerWins==1?"Deck A won the first game. Play Deck B to finish the series.":"Pick either deck for the next game. A winning deck locks for the series.",
    800,320,1350,54,White,21,true);
   for(int slot=0;slot<2;slot++){
    int k=slot,index=k==0?relayLead:relayPartner,x=446+708*k;
    bool ready=series.Available(true,k);
    Tile(p,x,488,680,210,ready?new Color32(255,237,28,255):Border);
    DeskShade(Tile(p,x,488,668,198,White),Ink,Color.Lerp(Ink,tones[index],ready?.26f:.07f));
    Tile(p,x-222,488,212,198,ready?tones[index]:Border,DeskStrip());
    SleeveIcon(p,x-222,488,120,Mathf.Clamp(Get("look."+index+".skin",Get("skin")),0,11));
    Label(p,k==0?"DECK A":"DECK B",x-35,427,140,42,White,20,true);
    TagPill(p,x+207,427,ready?"AVAILABLE":"WON");
    Label(p,DeckLabel(index),x+96,483,402,50,White,27,true);
    if(ready)KeyButton(p,k==0?"PLAY DECK A":"PLAY DECK B",x+96,548,371,52,()=>{
     if(!p||modal!=p||tagSeries!=series||!TagPending||!series.Available(true,k))return;
     tagSlot=k;Close();Launch(false,true,false,round);
    },true);
    else TagPill(p,x+96,548,"LOCKED");
    Label(p,"RIVAL "+(k==0?"A":"B")+"    /    "+names[4+k],x-94,645,376,46,Silver,19,true);
    TagPill(p,x+195,645,series.Won(false,k)?"LOCKED":"AVAILABLE");
   }
   Label(p,"Next opponent    /    "+names[4+tagRival],800,725,960,42,Teal,21,true);
   Label(p,"Select RESUME TAG in the league to continue later. Starting another battle ends this series.",800,793,992,42,Silver,17);
  }
  bool tagLibrary;
  int libraryPartner=-1;
  void DeckListSurface(){
   if(enteringPage){
    tagLibrary=false;
    for(int i=0;i<decks.Length;i++)decks[i]=Read(i);
   }
   if(libraryPartner<0||libraryPartner==side)libraryPartner=(side+1)%decks.Length;
   Color lemon=new Color32(255,237,28,255);
   Tile(root,800,477,1600,846,new Color32(42,50,62,255),DeskPattern());
   Heading(root,"DECK LIST",211,114,327);
   void Tab(bool pair){
    int x=pair?958:642;
    KeyButton(root,pair?"TAG":"SINGLE",x,114,302,54,()=>{
     tagLibrary=pair;Refresh();
     if(pair&&TagPending)ShowTagIntermission();
    },pair==tagLibrary);
    if(pair==tagLibrary)Tile(root,x,144,292,6,lemon,DeskStrip());
   }
   Tab(false);Tab(true);
   Label(root,tagLibrary?"Choose Deck B. Change Deck A under SINGLE. Both decks share a three-copy limit per name and cannot share a Contract.":"Select a deck to play, inspect or edit.",800,177,1456,44,White,20);
   for(int i=0;i<decks.Length;i++){
    int slot=i,x=420+760*(i%2),y=313+219*(i/2);
    var d=decks[i];
    int key=Get("key"+i,keys[i]);
    if(key<0||key>=d.Length||d[key]==0)key=Array.FindIndex(d,n=>n>0);
    var colors=new int[tones.Length];
    for(int j=0;j<d.Length;j++)colors[db.cards[j].side]+=d[j];
    Color hue=tones[Array.IndexOf(colors,colors.Max())];
    bool lead=i==side,partner=tagLibrary&&i==libraryPartner,active=lead||partner;
    if(active)Tile(root,x,y,790,254,new Color(1,.89f,0,.6f),glow);
    Tile(root,x,y+5,726,192,Ink);
    var rim=Tile(root,x,y,726,192,active?lemon:Border);
    rim.name="Deck slot "+slot;
    DeskShade(Tile(root,x,y,714,180,White),Ink,Color.Lerp(Ink,hue,.27f));
    Tile(root,x-232,y,242,180,hue,DeskStrip());
    SleeveIcon(root,x-291,y,90,Mathf.Clamp(Get("look."+slot+".skin",Get("skin")),0,11));
    Tile(root,x-170,y,168,180,Ink,DeskStrip());
    Tile(root,x-125,y,28,180,hue,DeskStrip());
    if(key>=0)Mini(root,key,x-208,y,112);
    string status=lead?(tagLibrary?"DECK A":"ACTIVE"):partner?"DECK B":"SLOT "+(slot+1);
    Label(root,status,x-54,y-55,138,32,active?lemon:Silver,17,true);
    if(tagLibrary)TagPill(root,x+92,y-55,lead||TagSeries.Invalid(db,decks[side],d)==null?"AVAILABLE":"LOCKED");
    Label(root,d.Sum()+" CARDS",x+255,y-55,158,32,White,18,true);
    Label(root,DeckLabel(slot),x+104,y-5,454,57,White,29,true);
    Tile(root,x+104,y+31,445,2,hue);
    Label(root,key>=0?"KEY    /    "+db.cards[key].title:"EMPTY",x+104,y+56,447,40,White,16);
    var hit=Tile(root,x,y,726,192,Color.clear);
    Bind(hit.rectTransform,hit,()=>{
     if(tagLibrary){
      if(slot==side)return;
      libraryPartner=slot;
     }else{side=slot;Set("side",slot);}
     Refresh();
    }).rim=rim;
    hit.GetComponent<Pulse>().idle=rim.color;
   }
   BindDeckLibrary();
   KeyButton(root,"VIEW DECK",210,738,316,62,()=>FullDeck(side),true);
   Btn("EDIT DECK",U("DeckEditor/Btn_EDIT_DECK"),()=>{decks[side]=Read(side);BeginEdit();},true);
   if(tagLibrary){
    KeyButton(root,"VIEW PARTNER",965,738,312,62,()=>FullDeck(libraryPartner));
    bool ready=Get("stage")>=5;
    string error=TagSeries.Invalid(db,decks[side],decks[libraryPartner]);
    KeyButton(root,TagPending?"RESUME TAG":ready?"TAG FINAL":"LOCAL LEAGUE",1352,738,374,62,()=>{
     if(TagPending){ShowTagIntermission();return;}
     if(!ready){Open("Ranked");return;}
     relayLead=side;relayPartner=libraryPartner;enemy=4;Launch(false,true,false,1);
    },true);
    Label(root,TagPending?"Select RESUME TAG to continue with your original decks.":error??(ready?"First to two wins. Each winning deck locks for the rest of the series.":"Reach round 6 of the local league to play the tag final."),800,820,1280,48,error==null||TagPending?White:Gold,20);
   }else{
    Btn("BOT LAB   /   100",U("DeckEditor/Btn_BOT_LAB_100"),TrialRoom);
    Btn("FREE BATTLE",U("DeckEditor/Btn_FREE_BATTLE"),()=>{Set("side",side);Open("FreeBattle");});
    Btn("COPY RECIPE",U("DeckEditor/Btn_COPY_RECIPE"),ExportRecipe);
    Btn("IMPORT",U("DeckEditor/Btn_IMPORT"),ImportRecipe);
    KeyButton(root,"MANAGE",965,821,312,54,ManageRecipes);
    KeyButton(root,"COST CURVE",1352,821,374,54,DeckCurve);
   }
  }
  void DeckCurve(){
   var p=Panel();
   Heading(p,DeckLabel(side)+"    /    COST CURVE",800,117,908);
   Glass(p,800,450,1050,552);
   int[] counts=new int[9];
   for(int i=0;i<db.cards.Length;i++)counts[Math.Min(db.cards[i].cost,8)]+=decks[side][i];
   for(int i=0;i<counts.Length;i++){
    int y=218+58*i,w=764*counts[i]/Math.Max(1,counts.Max());
    Label(p,i==8?"8+":i.ToString(),350,y,78,44,White,23,true);
    Tile(p,800,y,764,26,Ink);
    if(w>0){
     var bar=Tile(p,418+w/2,y,w,26,Gold);
     DeskShade(bar,Gold,White);StartCoroutine(GrowBar(bar.rectTransform,i*.04f));
    }
    Label(p,counts[i].ToString(),1250,y,78,44,Teal,23,true);
   }
   SleeveIcon(p,800,802,70,Look("skin"));
  }
  void FullDeck(int slot,int order=0,int start=0){
   var p=Panel();
   var deck=decks[slot];
   var cards=Enumerable.Range(0,deck.Length).Where(i=>deck[i]>0);
   int SortKey(int i){
    var c=db.cards[i];
    return order==0?c.cost:order==1?"XMRC".IndexOf(StyleFor(c).rarity,StringComparison.Ordinal):c.side;
   }
   var ids=cards.OrderBy(SortKey).ThenBy(i=>db.cards[i].cost).ThenBy(i=>db.cards[i].code,StringComparer.Ordinal)
    .SelectMany(i=>Enumerable.Repeat(i,deck[i])).ToArray();
   Tile(p,800,393,1600,786,new Color32(42,48,57,255),DeskPattern());
   Heading(p,DeckLabel(slot),265,41,480);
   Label(p,(start+1)+" - "+Math.Min(start+40,ids.Length)+"    /    "+ids.Length+" CARDS",770,41,405,44,White,21,true);
   KeyButton(p,"SORT    /    "+new[]{"COST","RARITY","COLOR"}[order]+"    >",1370,41,402,50,()=>FullDeck(slot,(order+1)%3),true);
   RectTransform pinned=null;
   var readout=Label(p,"",268,832,484,80,White,19,true);
   int shown=-1;
   void Show(int id){
    if(id==shown||!p||modal!=p)return;
    if(pinned){pinned.gameObject.SetActive(false);Destroy(pinned.gameObject);}
    shown=id;
    pinned=Inspector(p,id,264,431,474,692);
    var card=db.cards[id];
    readout.text=card.title+"\n"+card.code+"    /    "+StyleFor(card).rarity+"    /    COST "+card.cost+"    /    ×"+deck[id];
   }
   for(int j=0;j<40&&start+j<ids.Length;j++){
    int id=ids[start+j],x=572+106*(j%10),y=167+175*(j/10);
    var face=Mini(p,id,x,y,100,()=>Show(id));
    // A canvas text layer stays legible when the printed cost shrinks below 10 px.
    Tile(face,17,16,32,29,Footer);
    Tile(face,17,30,32,2,tones[db.cards[id].side]);
    var cost=Label(face,db.cards[id].cost.ToString(),17,16,32,28,White,19,true);
    cost.name="Grid cost";cost.lineSpacing=1;cost.resizeTextForBestFit=false;
    face.GetComponent<Pulse>().onHover+=()=>Show(id);
   }
   if(ids.Length>0)Show(ids[start]);
   Label(p,"Hover a card to read it",748,838,388,42,Silver,17);
   if(ids.Length>40)KeyButton(p,start==0?"NEXT PAGE":"PREVIOUS PAGE",1112,838,284,46,()=>FullDeck(slot,order,start==0?40:0));
  }
  string DeckLabel(int slot)=>smoke?Title(slot):PlayerPrefs.GetString("club1.alias."+slot,Title(slot));
  void DeckAnalysis(int[] d,int key,int x,int y,int width){
   int sum=0,total=0,early=0,quick=0;
   int[] symbols=new int[4],colors=new int[4],kindsCount=new int[3];
   for(int i=0;i<d.Length;i++){
    if(d[i]==0)continue;
    var c=db.cards[i];int n=d[i];
    sum+=n*c.cost;total+=n;colors[c.side]+=n;
    kindsCount[c.kind=="Spirit"?0:c.kind=="Nexus"?1:2]+=n;
    if(c.kind!="Magic"){
     symbols[c.side]+=n;
     if(c.cost<=3)early+=n;
    }
    if(c.kind=="Magic")quick+=n;
   }
   int main=Array.IndexOf(colors,colors.Max());
   string archetype=total==0?"EMPTY":Title(main)+"   /   AVG "+(sum/(float)total).ToString("0.0")+
    "    S "+kindsCount[0]+"   N "+kindsCount[1]+"   M "+kindsCount[2];
   bool hasKey=key>=0&&key<d.Length&&d[key]>0;
   string note="Choose a key card";
   if(hasKey){
    var c=db.cards[key];int links=symbols[c.side]-(c.kind=="Magic"?0:1);
    note="KEY   "+links+" MATCHING SYMBOLS"+(c.exSymbol?"   EX":"")+(c.SoulMagic?"   SOUL":"");
    if(c.reduce>0&&links<c.reduce)note+="    /    Add matching symbols";
    else if(early<Math.Max(4,total/6))note+="    /    Few early plays";
    else if(quick==0)note+="    /    No Magic responses";
   }
   Tile(root,x,y,width,40,Footer,plate).name="Deck analysis";
   // Keep the count labels separate from the key advice on narrow displays.
   Tile(root,x,y,1,26,Border);
   Label(root,archetype,x-width/4,y-2,width/2-18,32,Teal,16,true);
   int available=width/2-34;
   int left=x-width/2+17,filled=0;
   for(int sideId=0;sideId<4;sideId++){
    filled+=colors[sideId];
    int end=x-width/2+17+available*filled/Math.Max(1,total);
    if(end>left)Tile(root,(left+end)/2,y+16,end-left,3,tones[sideId]);
    left=end;
   }
   Label(root,note,x+width/4,y,width/2-12,35,White,15,true);
  }
  readonly int[] lastPoolStart=new int[4],lastDeckStart=new int[4];
  int[] orderedCards;
  void Desk(){
   HideFilters();searchExitFrame=-1;
   var d=decks[side];int total=d.Sum();
   if(pick<0||pick>=d.Length)pick=0;
   if(enteringPage&&!smoke){deskPage=lastDeckStart[side];shelfPage=lastPoolStart[side];}
   if(orderedCards==null||orderedCards.Length!=d.Length)
    orderedCards=Enumerable.Range(0,d.Length).OrderBy(i=>db.cards[i].cost).ThenBy(i=>db.cards[i].kind).ThenBy(i=>db.cards[i].side).ToArray();
   var ids=orderedCards;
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
   DeskBackdrop();
   DeskLane(244,328,true);
   DeskLane(628,336,false);
   Tile(root,800,80,1600,2,White);
   Tile(root,800,460,1600,2,White);
   Tile(root,401,27,862,54,Teal,plate);
   Tile(root,399,27,855,49,Footer,plate);
   Tile(root,1376,27,432,46,Footer,DeskStrip());
   KeyButton(root,"<",36,27,53,38,Back);
   Heading(root,"DECK EDIT",191,27,235);
   Tile(root,191,52,236,3,Teal);
   SleeveIcon(root,345,27,30,Look("skin"));
   Label(root,DeckLabel(side),444,27,144,44,White,17,true);
   DeckStatus(d,total);
   var results=Label(root,"",1364,27,104,36,White,16);
   RawImage selectedEdge=null,hoveredEdge=null;
   Text selectionLine=null;
   void CaptionFor(int id){
    if(!selectionLine)return;
    var card=db.cards[id];
    selectionLine.text=card.title+"    /    "+card.code+"    ·    "+d[id]+" IN DECK";
   }
   RectTransform poolBand=null,deckBand=null;
   int renderedStart=-1;
   int[] visiblePool=null;
   var chips=Tile(root,1016,108,610,34,Color.clear).rectTransform;
   chips.name="Deck chips";
   Slider poolTrack=null,deckTrack=null;
   void DrawChips(){
    foreach(Transform old in chips){
     old.name="Retired";old.gameObject.SetActive(false);Destroy(old.gameObject);
    }
    int x=0;
    void Chip(string name,string caption,int width,Action clear){
     var button=KeyButton(chips,caption+"  ×",x+width/2,17,width,29,()=>{
      clear();shelfPage=unfilteredStart=0;DrawChips();UpdatePool();
     },true);
     button.name="Chip "+name;
     x+=width+5;
    }
    if(shade!=4)Chip("Color",Title(shade),159,()=>shade=4);
    if(mana>=0)Chip("Cost","COST "+mana,93,()=>mana=-1);
    if(typeFilter!=0)Chip("Type",kinds[typeFilter],97,()=>typeFilter=0);
    if(word!=0)Chip("Keyword",new[]{"","FLASH","SOUL MAGIC","EX","CLUB+"}[word],130,()=>word=0);
    if(ownedOnly)Chip("Owned","OWNED",100,()=>ownedOnly=false);
    if(x==0){Tile(chips,305,17,530,30,Ink,plate);Label(chips,"SORT    /    COST     ·     TYPE     ·     COLOR",305,17,560,29,White,14,true);}
   }
   DrawChips();
   SearchBar(UpdatePool);
   KeyButton(root,"FILTER",1240,27,126,38,()=>Filters((a,b,c,e,f)=>Matches(a,b,c,e,f).Length,()=>{DrawChips();UpdatePool();}));
   KeyButton(root,"SAVE",1500,27,151,38,()=>{SaveDesk(d);if(page=="DeckEditor")StartCoroutine(DeckNotice("DECK SAVED",null));},db.Legal(d));
   Tile(root,227,770,448,170,Footer);
   DeckPrint(root,pick,d[pick]);
   KeyButton(root,"SIGNATURE PREVIEW",90,825,159,40,()=>{galleryMode=0;foilGallery=Get("foil"+pick)>0;GalleryCard(pick);});
   KeyButton(root,"DETAILS",215,825,86,40,()=>Inspect(pick));
   KeyButton(root,"KEY CARD",309,825,98,40,()=>{if(d[pick]>0){Checkpoint();draftKey=pick;Refresh();}});
   QuantityButtons(root,pick,403,824).localScale=Vector3.one*1.14f;
   void UpdatePool(){
    var pool=Pool();
    results.text=pool.Length+" / "+ids.Length;
    if(visiblePool!=null&&visiblePool.SequenceEqual(pool)&&renderedStart==shelfPage)return;
    visiblePool=pool;
    Band(pool,true);
   }
   // A stable track keeps the pointer captured as the moving row is replaced.
   void Band(int[] source,bool shelf){
    int count=shelf?8:9,step=shelf?130:115,w=shelf?122:107,h=shelf?178:156;
    int cy=shelf?244:628;
    int last=Math.Max(0,source.Length-count);
    int pos=Mathf.Clamp(shelf?shelfPage:deskPage,0,last);
    if(shelf)renderedStart=shelfPage=pos;else deskPage=pos;
    var old=shelf?poolBand:deckBand;
    if(old){
     if(hoveredEdge&&hoveredEdge.transform.IsChildOf(old)){hoveredEdge=null;CaptionFor(pick);if(selectedEdge)selectedEdge.enabled=true;}
     if(selectedEdge&&selectedEdge.transform.IsChildOf(old))selectedEdge=null;
     old.gameObject.SetActive(false);
    }
    var band=Tile(root,800,450,1600,900,Color.clear).rectTransform;
    band.name=shelf?"Card Pool":"Active Deck";
    if(shelf)poolBand=band;else deckBand=band;
    EnsureUI<Pulse>(band).wheel=Move;
    var area=Tile(band,1018,cy,1123,shelf?328:336,Color.clear);
    area.raycastTarget=true;
    Tile(band,598,cy-136,236,39,shelf?Footer:Teal,DeskStrip());
    Label(band,shelf?"ALL CARDS":"DECK   "+total+" / 60",598,cy-136,205,35,shelf?White:Ink,20,true);
    if(!shelf){
     selectionLine=Label(band,"",1018,cy-136,596,34,White,16,true);
     selectionLine.name="Card readout";
     selectionLine.supportRichText=false;selectionLine.lineSpacing=1;
     CaptionFor(pick);
    }
    Tile(band,598,cy-114,210,2,Teal);
    Tile(band,1440,cy-136,220,35,Footer,DeskStrip());
    Label(band,source.Length==0?"EMPTY":(pos+1)+" - "+Math.Min(pos+count,source.Length)+"   /   "+source.Length,1440,cy-136,223,36,White,16);
    void Move(int delta)=>Seek(pos+Math.Sign(delta));
    void Seek(int target){
     if(last==0||busy||modal||filterPopup||transitioning||classic||!band||!band.gameObject.activeInHierarchy)return;
     int start=Mathf.Clamp(target,0,last);
     if(start==pos)return;
     if(shelf){
      shelfPage=start;
      if(shade==4&&mana<0&&word==0&&typeFilter==0&&!ownedOnly&&query.Length==0)lastPoolStart[side]=start;
     }else lastDeckStart[side]=deskPage=start;
     Band(source,shelf);
    }
    void Arrow(int delta,bool enabled){
     // Arrows move one visible page, wheels move one print.
     var arrow=KeyButton(band,delta<0?"<":">",delta<0?477:1559,cy,34,76,()=>Seek(pos+count*delta));
     if(enabled)return;
     arrow.GetComponent<Button>().interactable=false;
     EnsureUI<CanvasGroup>(arrow).alpha=.33f;
    }
    Arrow(-1,pos>0);Arrow(1,pos<last);
    for(int j=0;j<count&&pos+j<source.Length;j++){
     int id=source[pos+j],x=1018+(2*j-count+1)*step/2;
     Tile(band,x+2,cy+4,w+2,h+2,new Color(0,0,0,.37f));
     // Reuse unchanged layered faces on wheel/slider motion. Never rebind a pressed
     // face to a different card, even if the list changed under the pointer.
     string faceName=(shelf?"Library ":"Deck ")+db.cards[id].code;
     var face=old?old.Find(faceName) as RectTransform:null;
     if(face&&face.TryGetComponent<Button>(out var prior)&&prior&&face.TryGetComponent<Pulse>(out var motion)&&motion&&!motion.down){
      prior.onClick.RemoveAllListeners();
      motion.leave=null;motion.OnPointerExit(null);
      motion.onHover=motion.leave=motion.right=null;motion.wheel=null;
      if(motion.rim)motion.rim.color=motion.idle;
      face.SetParent(band,false);PlaceUI(face,x,cy,w,h);
     }else{
      face=PlaceUI(Instantiate(cardTemplate,band,false),x,cy,w,h);
      face.name=faceName;
      DressTile(face,id,shelf?Owned(id):d[id],id==draftKey,shelf&&Owned(id)==0);
     }
     var edge=Layer(face,"HoverHighlight");bool selected=id==pick&&quantityShelf==shelf;
     edge.enabled=selected;
     if(selected){
      selectedEdge=edge;
      // Keep the controls outside the scaling face and inside this band's wheel target.
      int actionsX=Mathf.Clamp(x,586,1450);
      QuantityButtons(band,id,actionsX,cy+h/2+27,true);
     }
     void Change(int delta){
      if(!band||!band.gameObject.activeInHierarchy||InputLocked(delta))return;
      pick=quantityId=id;quantityShelf=shelf;
      ChangeCopies(id,delta);
     }
     var pulse=Bind(face,Layer(face,"FrameBorder"),()=>Change(1),true);
     pulse.right=()=>Change(-1);pulse.wheel=Move;
     pulse.onHover+=()=>{
      if(selectedEdge)selectedEdge.enabled=false;
      if(hoveredEdge)hoveredEdge.enabled=false;
      hoveredEdge=edge;edge.enabled=true;CaptionFor(id);
     };
     pulse.leave+=()=>{
      if(hoveredEdge!=edge)return;
      hoveredEdge=null;edge.enabled=false;CaptionFor(pick);
      if(selectedEdge)selectedEdge.enabled=true;
     };
    }
    if(old)Destroy(old.gameObject);
    if(source.Length==0){
     if(shelf)KeyButton(band,"CLEAR FILTERS",1018,cy,332,43,()=>{
      shade=4;mana=-1;typeFilter=word=0;ownedOnly=false;
      DrawChips();
      SetDeskQuery("");
      searchField.text="";
      searchField.transform.Find("Clear search").gameObject.SetActive(false);
      UpdatePool();
     });
     else Label(band,"ADD FROM CARD POOL",1018,cy,332,43,White);
    }
    var track=shelf?poolTrack:deckTrack;
    if(!track){
     var hit=Tile(root,1018,cy+149,1040,20,Color.clear);
     hit.name=shelf?"Collection position":"Deck position";hit.raycastTarget=true;
     Tile(hit.transform,520,10,1040,8,Footer);
     var travel=Tile(hit.transform,520,10,1040,20,Color.clear);
     var grip=Tile(travel.transform,0,10,90,12,White);
     for(int mark=-1;mark<=1;mark++){
      var ridge=Tile(grip.transform,0,0,2,7,Ink).rectTransform;
      ridge.anchorMin=ridge.anchorMax=new Vector2(.5f,.5f);
      ridge.anchoredPosition=new Vector2(mark*5,0);
     }
     // Slider tint multiplies this bevel, retaining hover and disabled states.
     DeskShade(grip,new Color(.68f,.79f,.85f),White);
     var glint=Tile(grip.transform,0,0,1,2,new Color(1,1,1,.47f)).rectTransform;
     glint.anchorMin=new Vector2(0,1);glint.anchorMax=Vector2.one;
     glint.sizeDelta=new Vector2(-4,2);glint.anchoredPosition=Vector2.down;
     track=hit.gameObject.AddComponent<Slider>();
     track.navigation=new Navigation{mode=Navigation.Mode.None};
     // Tint only this handle. Slider owns the full 20px pointer target and
     // restores the disabled colour when a filter leaves no overflow.
     track.targetGraphic=grip;
     track.transition=Selectable.Transition.ColorTint;
     var colors=track.colors;
     colors.normalColor=Teal;
     colors.highlightedColor=Color.Lerp(Teal,White,.84f);
     colors.pressedColor=Gold;
     colors.selectedColor=Teal;
     colors.disabledColor=Border;
     colors.fadeDuration=.055f;
     track.colors=colors;
     track.wholeNumbers=true;track.handleRect=grip.rectTransform;
     EnsureUI<Pulse>(hit).wheel=delta=>track.value+=Math.Sign(delta);
     if(shelf)poolTrack=track;else deckTrack=track;
    }
    track.onValueChanged.RemoveAllListeners();
    int bar=Math.Max(48,1040*count/Math.Max(count,source.Length));
    PlaceUI((RectTransform)track.handleRect.parent,520,10,1040-bar,20);
    // Slider stretches the handle vertically across its 20px hit target.
    track.handleRect.sizeDelta=new Vector2(bar,-8);
    track.handleRect.anchoredPosition=Vector2.zero;
    track.maxValue=last;track.interactable=last>0;
    track.SetValueWithoutNotify(pos);
    track.onValueChanged.AddListener(value=>Seek(Mathf.RoundToInt(value)));
    track.transform.SetAsLastSibling();
    if(shelf)chips.SetAsLastSibling();
   }
   UpdatePool();Band(list,false);
   Tile(root,1018,434,1123,36,Ink);
   Label(root,"LEFT   +1     /     RIGHT   -1",613,434,279,30,White,15,true);
   Label(root,"COST CURVE    /    HOVER",873,434,223,30,Teal,14,true);
   CostCurve(list,d);
   DeckAnalysis(d,draftKey,1018,823,1090);
   Tile(root,800,878,1600,44,Footer);
   Tile(root,800,856,1600,2,White);
   KeyButton(root,"TEST HAND",240,880,234,35,()=>TestHand(d));
   KeyButton(root,"BOT LAB",520,880,234,35,()=>{if(db.Legal(d))TrialRoom();else Notice("Save a legal deck first");});
   KeyButton(root,"UNDO",800,880,234,35,UndoEdit);
   KeyButton(root,"DECK STYLE",1080,880,234,35,()=>StylePanel(true));
   if(total<40)KeyButton(root,"AUTO",1540,880,101,35,FillOwnedDeck);
   KeyButton(root,"RAILS",1360,880,234,35,()=>{classic=true;Refresh();});
  }
  void TestHand(int[] d){
   var pool=Enumerable.Range(0,d.Length).SelectMany(i=>Enumerable.Repeat(i,d[i])).ToList();
   if(pool.Count<4){RecipeError("Add at least four cards");return;}
   Close();var p=Panel();
   MediaLabel(p,"OPENING HAND   /   4 CARDS",800,123,920,59,Teal);
   int[] costs=new int[4];
   for(int i=0;i<4;i++){
    int j=UnityEngine.Random.Range(0,pool.Count);
    costs[i]=db.cards[pool[j]].cost;
    Mini(p,pool[j],290+i*340,433,306);pool.RemoveAt(j);
   }
   Array.Sort(costs);
   Glass(p,800,697,996,49);
   Label(p,"CORE CURVE    "+string.Join("   /   ",costs)+"      ·      AVG COST    "+costs.Average().ToString("0.0")+"      ·      DECK LEFT    "+pool.Count,800,697,965,40,White,17,true);
   ActionKey(p,"REDRAW",800,773,323,()=>{if(p&&modal==p)TestHand(d);},true);
  }
 }
}
