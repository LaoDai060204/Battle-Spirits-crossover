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
  var saved=files.Deck(db,i,"Deck");
  if(saved!=null)return saved;
  var legacy=PlayerPrefs.GetString("club1.deck"+i,"");
  if(legacy.Length==db.cards.Length){
   var counts=legacy.Select(c=>c-'0').ToArray();
   if(db.Legal(counts))return counts;
  }
  return files.Deck(db,i,"Deck/Starter")??db.Recipe(i);
 }
 void Swap(){side=(side+1)%4;Set("side",side);Refresh();}
 // Keep user-replaced PNGs independent of the Editor's Library texture cache.
 readonly System.Collections.Generic.List<Texture2D> decodedPrints=new System.Collections.Generic.List<Texture2D>();
 Texture2D CardImage(int id){
  if(covers.TryGetValue(id,out var t)&&t)return t;
  string code=db.cards[id].code;
  string alt=files.Alternate(code);
  if(alt!=null)t=Picture(alt,"Picture/DIY","Picture/CardGenerated","Picture/Art");
  if(!t)t=Picture(code,"Picture/DIY","Picture/CardGenerated","Picture/Art");
  // Editor and Player both use the imported mip chain for bundled prints.
  if(t)return covers[id]=t;
  t=Resources.Load<Texture2D>("BSC/Cards/"+code);
  if(t)return covers[id]=t;
  return MissingFace(id);
 }
 RectTransform Face(Transform p,int id,UiPart slot,bool detail=false,Action click=null,bool? finish=null,float tileWidth=0){
  var r=Instantiate(cardTemplate,p,false);
  r.name=db.cards[id].code;
  float w=tileWidth>0?tileWidth:slot.Width;
  slot.Place(r,w*1.46f);r.sizeDelta=new Vector2(w,w*1.46f);
  DressTile(r,id,finish:finish);
  if(click!=null){
   var interaction=Bind(r,Layer(r,"FrameBorder"),click,true);
   TileHover(r,interaction);
   interaction.right=()=>{if(!modal&&!busy&&!transitioning&&viewing==null)Inspect(id);};
  }
  return r;
 }
 // Editor missing-component proxies can survive C# null coalescing.
 static T EnsureUI<T>(Component owner) where T:Component{
  return owner.TryGetComponent<T>(out var found)&&found?found:owner.gameObject.AddComponent<T>();
 }
 // Readers capture a catalog ID, never a mutable Piece or a transform on the board.
 // This distinguishes a live reference from a blocking menu or decision.
 RectTransform detailView,retiringDetail;
 bool ReadingCard=>page=="Battle"&&detailView&&modal==detailView;
 int detailDismissFrame=-1;
 IEnumerator DetailMotion(RectTransform panel,CanvasGroup group,bool opening){
  if(!panel)yield break;
  // A shrinking fullscreen receiver leaves clickable strips along the board edges.
  bool live=page=="Battle";
  float start=opening||!group?0:group.alpha;
  for(float t=0;t<1;t+=Time.unscaledDeltaTime/.12f){
   if(!panel||panel!=(opening?detailView:retiringDetail))yield break;
   if(!group)break;
   float a=Mathf.SmoothStep(start,opening?1:0,t);
   group.alpha=a;if(!live)panel.localScale=Vector3.one*(.96f+.04f*a);
   yield return null;
  }
  if(!panel)yield break;
  if(opening&&panel==detailView){if(group)group.alpha=1;panel.localScale=Vector3.one;}
  if(!opening&&panel==retiringDetail){Destroy(panel.gameObject);retiringDetail=null;}
 }
 bool DismissDetail(){
  if(!detailView||modal!=detailView)return false;
  bool live=ReadingCard;
  if(live)detailDismissFrame=Time.frameCount;
  var glossary=detailView.Find("Battle glossary");
  if(glossary&&glossary.gameObject.activeSelf){glossary.gameObject.SetActive(false);return true;}
  if(detailParentId>=0){Inspect(detailParentId);return true;}
  // Hand control back immediately, even while the old art fades.
  var old=detailView;var group=EnsureUI<CanvasGroup>(old);
  group.blocksRaycasts=false;group.interactable=false;
  detailView=modal=null;retiringDetail=old;
  foreach(var zoom in old.GetComponentsInChildren<RestoredZoom>())zoom.CancelLoad();
  if(!live)StopCinema();
  if(page=="Edit")SetPlaymat(5,false);
  StartCoroutine(DetailMotion(old,group,false));
  if(live)ResumeReaderDecision();
  return true;
 }
 int detailParentId=-1;
 RectTransform DetailPanel(int parentId=-1){
  detailParentId=parentId;
  if(retiringDetail){retiringDetail.gameObject.SetActive(false);Destroy(retiringDetail.gameObject);retiringDetail=null;}
  if(ReadingCard){
   // Switching from the layered face to the print, sleeve or art is local.
   // Close() also stops active battle projections and resets unrelated panels.
   var previous=detailView;
   detailView=modal=null;
   previous.gameObject.SetActive(false);
   Destroy(previous.gameObject);
  }else Close();
  var p=Panel();detailView=p;
  if(choosing&&!p.Find("BACK"))GlassBack(p,Back);
  var group=EnsureUI<CanvasGroup>(p);
  group.blocksRaycasts=group.interactable=true;
  StartCoroutine(DetailMotion(p,group,true));
  void DismissCurrent(){if(p&&p==detailView&&p==modal)DismissDetail();}
  var back=p.Find("BACK");
  if(back){
   var click=EnsureUI<Button>(back).onClick;
   click.RemoveAllListeners();click.AddListener(DismissCurrent);
  }
  var outside=Layer(p,"Box");
  outside.color=new Color(0,0,0,page=="Battle"?.13f:.67f);
  var dismiss=EnsureUI<Button>(outside);
  dismiss.onClick.RemoveAllListeners();dismiss.onClick.AddListener(DismissCurrent);
  return p;
 }
 void ReaderRules(Transform parent,string copy,int x,int y,int width,int height){
  var summary=Tile(parent,x,y,width,height,Footer).rectTransform;
  summary.name="Rules reference";summary.GetComponent<RawImage>().raycastTarget=true;
  summary.gameObject.AddComponent<RectMask2D>();
  var line=PrintSlot(summary,"Summary",10,0,width-20,height);
  line.pivot=new Vector2(0,1);line.anchoredPosition=new Vector2(10,0);
  float measured=Letter(summary,"Summary",Emphasize(copy),18,White,false,true);
  line.sizeDelta=new Vector2(width-20,Mathf.Max(height,Mathf.Ceil(measured)+6));
  var scroll=summary.gameObject.AddComponent<ScrollRect>();
  scroll.horizontal=false;scroll.movementType=ScrollRect.MovementType.Clamped;
  scroll.content=line;scroll.viewport=summary;scroll.scrollSensitivity=36;
 }
 void Inspect(int id){
  var p=DetailPanel();var c=db.cards[id];
  bool battle=page=="Battle";
  int x=battle?286:386;
  var card=Inspector(p,id,x,battle?426:396,512,744);
  var art=Layer(card,"ArtMask");
  Layer(card,"FrameBorder").raycastTarget=true;
  PrintReader.Attach(card,art.rectTransform);
  var picture=Layer(art.transform,"PrintedFace/Illustration");
  if(CleanPicture(id,false,out var restored)&&restored)
   EnsureUI<RestoredZoom>(picture).Open(c.code);
  bool havePrint=CardImage(id)&&!fallbackPrints.Contains(id);
  void ZoomArt(){
   var m=DetailPanel(id);Art(m,id,U("Inspect/Art__2"),true);
   var reader=m.GetComponentInChildren<PrintReader>();
   if(reader)reader.SetCaption(Label(m,"",293,842,548,42,White,15));
   Btn("DETAILS",U("Inspect/Btn_DETAILS"),()=>Inspect(id),true,m);
  }
  void Flip(){
   var m=DetailPanel(id);Sleeve(m,Look("skin"),U("Inspect/Sleeve"));
   m.GetChild(m.childCount-1).GetComponent<RawImage>().raycastTarget=true;
   Btn("FRONT",U("Inspect/Btn_FRONT"),()=>Inspect(id),false,m);
  }
  if(battle){
   // Keep the full card, including the serial number, clear of the command rail.
   Tile(p,x,816,512,32,Footer);
   card.GetComponent<PrintReader>().SetCaption(Label(p,"",x,816,508,28,White,15));
   KeyButton(p,"ZOOM ART",105,863,150,48,ZoomArt);
   KeyButton(p,"FLIP",233,863,94,48,Flip);
   RectTransform terms=null;
   KeyButton(p,"GLOSSARY",362,863,152,48,()=>{
    if(terms){terms.gameObject.SetActive(!terms.gameObject.activeSelf);return;}
    terms=Tile(p,800,425,462,390,Ink).rectTransform;
    terms.name="Battle glossary";terms.GetComponent<RawImage>().raycastTarget=true;
    Tile(terms,231,2,462,3,Teal);
    Label(terms,c.title,231,36,440,60,Gold,19,true);
    ReaderRules(terms,EffectCopy(c)+"\n\nBP   /   Battle power. Ties destroy both Spirits.\nLV   /   Level depends on assigned cores.\nREST   /   Exhausted Spirits cannot attack or block normally.\nFLASH   /   Respond before or after a block.",231,223,438,306);
   });
   if(havePrint)KeyButton(p,"VIEW ORIGINAL PRINT",568,863,248,48,()=>ReadPrint(id,true));
   return;
  }
  card.GetComponent<PrintReader>().SetCaption(Label(p,"",x,785,510,28,White,15));
  var backdrop=Tile(p,1122,404,836,766,Ink);
  backdrop.raycastTarget=true;
  if(havePrint)Btn("VIEW ORIGINAL PRINT",U("Inspect/Btn_READ_CARD_11"),()=>ReadPrint(id,true),true,p);
  Txt(p,c.title,U("Inspect/Txt_ctitle"),Gold);
  Art(p,id,U("Inspect/Art"));
  ReaderRules(p,c.Rule,1122,552,790,170);
  Txt(p,c.code+"   /   FOIL × "+Get("foil"+id),U("Inspect/Txt_FOIL"),Teal);
  Btn("ZOOM ART",U("Inspect/Btn_ZOOM_ART"),ZoomArt,false,p);
  Btn("FLIP",U("Inspect/Btn_FLIP"),Flip,false,p);
 }
 int Key(){
  int id=Get("key"+side,keys[side]);
  return id>=0&&id<db.cards.Length&&decks[side][id]>0?id:Array.FindIndex(decks[side],i=>i>0);
 }
 void Decks(){
  DeckListSurface();
  Btn(DeckLabel(side)+"  >",U("DeckEditor/Btn"),Swap,true);
  Txt(root,"COST CURVE      /      "+decks[side].Sum()+" CARDS",U("DeckEditor/Txt_COST_CURVE"));
  for(int i=0;i<=8;i++){
   int n=Enumerable.Range(0,db.cards.Length).Where(k=>Math.Min(8,db.cards[k].cost)==i).Sum(k=>decks[side][k]);
   float y=320+48*i;Txt(root,i==8?"8+":i.ToString(),U("DeckEditor/Txt_8",y:y));
   Box(root,U("DeckEditor/Box",y:y),Ink);var fill=Box(root,U("DeckEditor/Box__2",y:y,w:Mathf.Min(n*30,479)),Gold);
   DeskShade(fill,new Color(1,.57f,.07f),new Color(1,.94f,.49f));
   if(n>0)StartCoroutine(GrowBar(fill.rectTransform,i*.051f));Txt(root,n.ToString(),U("DeckEditor/Txt_nToString",y:y));
  }
  SleeveIcon(root,681,233,67,Look("skin"));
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
  Btn("COPY RECIPE",U("DeckEditor/Btn_COPY_RECIPE"),ExportRecipe);
  Btn("IMPORT",U("DeckEditor/Btn_IMPORT"),ImportRecipe);
  BindDeckLibrary();
 }
 int typeFilter;
 readonly string[] kinds={"ALL","Spirit","Nexus","Magic"};
 void BeginEdit(){query="";quantityShelf=false;quantityId=-1;shade=4;mana=-1;word=deskPage=shelfPage=0;ownedOnly=false;typeFilter=0;pick=Key();draftKey=sourcePos=deckPos=pick;filter=db.cards[pick].side;undo.Clear();Open("Edit");}
 readonly System.Collections.Generic.Stack<(int[] list,int key)> undo=new System.Collections.Generic.Stack<(int[],int)>();
 void Checkpoint(){undo.Push(((int[])decks[side].Clone(),draftKey));}
 void UndoEdit(){if(undo.Count==0)return;var state=undo.Pop();decks[side]=state.list;draftKey=state.key;Refresh();}
 void Edit(){
  DeskBackdrop();
  var d=decks[side];int total=d.Sum();
  Txt(root,"DECK EDIT   /   "+total+" OF 60",U("Edit/Txt_DECK_EDIT"),Gold);
  Btn("FILTER   /   "+Title(filter),U("Edit/Btn_FILTER"),()=>{filter=(filter+1)%4;Refresh();});
  Btn("RESET",U("Edit/Btn_RESET"),()=>{Checkpoint();decks[side]=files.Deck(db,side,"Deck/Starter")??db.Recipe(side);pick=keys[side];draftKey=pick;Refresh();});
  Btn("BACK",U("Edit/Btn_BACK"),Back);
  preview=null;
  detailLine=Txt(root,"",U("Edit/Txt"),Teal);
  PlaceUI(detailLine.rectTransform,927,746,1220,57);
  detailLine.resizeTextForBestFit=true;detailLine.resizeTextMinSize=14;
  Preview(pick);
  Txt(root,"ALL CARDS   /   "+Pool(filter).Count(id=>typeFilter==0||db.cards[id].kind==kinds[typeFilter]),U("Edit/Txt_DRAG_OR_SCROLL"),Teal);
  Btn("TYPE   /   "+kinds[typeFilter],U("Edit/Btn_TYPE"),()=>{typeFilter=(typeFilter+1)%kinds.Length;Refresh();});
  Btn("UNDO  "+undo.Count,U("Edit/Btn_UNDO"),UndoEdit);
  Rail(Pool(filter).Where(id=>typeFilter==0||db.cards[id].kind==kinds[typeFilter]).ToArray(),138,true);
  var activeIds=Enumerable.Range(0,d.Length).Where(i=>d[i]>0).OrderBy(i=>db.cards[i].cost).ToArray();
  int units=activeIds.Where(i=>db.cards[i].bp>0).Sum(i=>d[i]);
  Txt(root,"DECK   /   "+total+" CARDS      "+units+" SPIRITS      "+(total-units)+" SUPPORT      "+(total>=40?"READY":"NEED "+(40-total)),U("Edit/Txt_DECK"),Gold);
  Rail(activeIds,443,false);
  Btn("REMOVE",U("Edit/Btn_REMOVE"),()=>ChangeCopies(pick,-1));
  Btn("ADD",U("Edit/Btn_ADD"),()=>ChangeCopies(pick,1));
  Btn("KEY CARD",U("Edit/Btn_KEY_CARD"),()=>{if(d[pick]>0){Checkpoint();draftKey=pick;Refresh();}});
  Btn("DETAILS",U("Edit/Btn_DETAILS"),()=>Inspect(pick));
  Btn("SAVE   /   "+total+" CARDS",U("Edit/Btn_SAVE"),()=>{
   SaveDesk(d);
  },true);
  ActionKey(root,"GRID",174,743,191,()=>{classic=false;Refresh();});
 }
 void SaveDesk(int[] d){
   if(!db.Legal(d)){Txt(Panel(),"Use 40 to 60 cards, up to 3 copies each",U("Edit/Txt_Use_40_to_60_cards_up_to_3"));return;}
   Set("key"+side,draftKey>=0&&d[draftKey]>0?draftKey:Key());
   if(!smoke&&!files.Write("Deck/"+DeckFile.Names[side]+".bscdeck",DeckFile.Encode(db,d))){
    Txt(Panel(),"Cannot save deck. Check Deck folder permissions.",U("Edit/Txt_Use_40_to_60_cards_up_to_3"));return;
   }
   PlayerPrefs.SetString("club1.deck"+side,string.Concat(d));Set("side",side);Open("DeckEditor");
   if(!smoke)UnlockMilestone(10);
 }
}
}
