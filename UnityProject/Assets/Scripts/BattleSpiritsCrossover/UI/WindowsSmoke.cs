using System.Linq;
using UnityEngine;
using UnityEngine.UI;
namespace BattleSpiritsCrossover {
 public sealed partial class Arena {
  // Opt-in Play Mode or standalone test. Use starter decks and suppress progression writes.
  bool smoke;
  bool smokeMuted,smokeMotion;
  int phase,frames;
  int reportedPhase=-1;
  bool smokeFailed,smokePassed;
  float deadline,startedSmoke;
  int startFrame;
  Duel previousMatch;
  // Only the opt-in Windows build test records game frames. Batch Editor has no end-of-frame guarantee.
  string reviewFolder,reviewFrame;
  bool recordingFrame;
  System.Collections.IEnumerator RecordFrame(string label,float delay=.48f){
   recordingFrame=true;
   yield return new WaitForSecondsRealtime(delay);
   yield return new WaitForEndOfFrame();
   var image=new Texture2D(Screen.width,Screen.height,TextureFormat.RGBA32,false);
   var previous=RenderTexture.active;
   try{
    RenderTexture.active=null;
    image.ReadPixels(new Rect(0,0,image.width,image.height),0,0,false);
    var path=System.IO.Path.Combine(reviewFolder,label+".png");
    System.IO.File.WriteAllBytes(path,image.EncodeToPNG());
    Debug.Log("BSC_VISUAL "+label+" "+image.width+"x"+image.height);
   }finally{
    RenderTexture.active=previous;
    Destroy(image);
    recordingFrame=false;
   }
  }
  string ReviewLabel(){
   switch(phase){
    case 3:return "Menu";
    case 1:return "DeckList";
    case 2:return "DeckEdit";
    case 27:return "Inspector";
    case 28:return "DeckRails";
    case 4:return "FreeBattle";
    case 50:return "Opening";
    case 5:return page=="Result"?"Result":null;
    case 10:return "Customization";
    case 12:return "Shop";
    case 15:return "Pack";
    case 19:return "Field";
    case 52:return "FieldInspector";
    case 53:return "FieldGlossary";
    default:return null;
   }
  }
  void BeginSmoke(){
   smoke=System.Environment.GetCommandLineArgs().Contains("-clubSmoke");
   if(!smoke)return;
   SetAISpeed(AISpeedMode.SMOKE_FAST);
   if(GetAISpeed()!=AISpeedMode.SMOKE_FAST)throw new System.InvalidOperationException("Smoke speed override missing");
   var args=System.Environment.GetCommandLineArgs();
   int capture=System.Array.IndexOf(args,"-clubVisuals");
   if(!Application.isEditor&&capture>0&&capture+1<args.Length&&System.IO.Directory.Exists(args[capture+1]))
    reviewFolder=args[capture+1];
   Application.runInBackground=true;
   startedSmoke=Time.realtimeSinceStartup;startFrame=Time.frameCount;deadline=startedSmoke+240;
   Application.logMessageReceived+=WatchErrors;
  }
  void WatchErrors(string message,string trace,LogType type){
   if(smokeFailed||!(type==LogType.Error||type==LogType.Exception||type==LogType.Assert))return;
   smokeFailed=true;
   Debug.Log("BSC_SMOKE_FAILED phase="+phase+" page="+page+" "+type+" "+message+"\n"+trace);
   Application.Quit(2);
  }
  void ClickTest(string label){
   var matches=root.GetComponentsInChildren<Button>().Where(b=>b.name==label).ToArray();
   if(matches.Length!=1)throw new System.InvalidOperationException("Expected one "+label+" on "+page+", found "+matches.Length);
   var button=matches[0];
   if(!button.IsInteractable())throw new System.InvalidOperationException(label);
   Debug.Log("SMOKE click "+label);
   button.onClick.Invoke();frames=0;phase++;
  }
  void CheckDeckSearch(){
   var field=searchField;
   var originalDeck=decks[side].ToArray();
   var originalBand=root.GetComponentsInChildren<Pulse>().Single(p=>p.name=="Active Deck");
   Button[] PoolButtons()=>root.GetComponentsInChildren<Button>().Where(b=>b.name.StartsWith("Library ")).ToArray();
   if(!field||PoolButtons().Length!=8)throw new System.InvalidOperationException("Deck search not ready");
   var scroller=root.GetComponentsInChildren<Pulse>().Single(p=>p.name=="Card Pool");
   var wheel=new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current);
   wheel.scrollDelta=new Vector2(0,-1);
   scroller.OnScroll(wheel);
   if(shelfPage!=1||deskPage!=0)throw new System.InvalidOperationException("Pool scroll leaked to deck");
   var poolSlider=root.Find("Collection position").GetComponent<Slider>();
   var deckSlider=root.Find("Deck position").GetComponent<Slider>();
   if(poolSlider.value!=1||deckSlider.value!=0||poolSlider.maxValue!=db.cards.Length-8)
    throw new System.InvalidOperationException("Deck tracks did not follow wheel movement");
   var sample=db.cards[0];
   field.text=sample.code.ToLowerInvariant();
   if(field!=searchField||shelfPage!=0||PoolButtons().Single().name!="Library "+sample.code)
    throw new System.InvalidOperationException("Live card ID lookup failed");
   if(poolSlider.interactable||poolSlider.maxValue!=0||poolSlider.value!=0)
    throw new System.InvalidOperationException("Single result did not lock collection track");
   var events=UnityEngine.EventSystems.EventSystem.current;
   if(!events||!FocusDeckSearch()||events.currentSelectedGameObject!=field.gameObject||
      Mathf.Abs(field.selectionFocusPosition-field.selectionAnchorPosition)!=field.text.Length)
    throw new System.InvalidOperationException("Ctrl+F did not select the existing search");
   root.GetComponentsInChildren<Button>().Single(b=>b.name=="FILTER").onClick.Invoke();
   if(!filterPopup)throw new System.InvalidOperationException("Search filter did not open");
   Back();
   if(filterPopup||events.currentSelectedGameObject!=field.gameObject||page!="Edit")
    throw new System.InvalidOperationException("Back closed more than the filter");
   Back();
   if(page!="Edit"||events.currentSelectedGameObject==field.gameObject||field.text!=sample.code.ToLowerInvariant())
    throw new System.InvalidOperationException("Back lost the live search or left the desk");
   field.text=sample.title;
   if(!PoolButtons().Any(b=>b.name=="Library "+sample.code))throw new System.InvalidOperationException("Name search failed");
   if(!string.IsNullOrEmpty(sample.clubText)){
    field.text=sample.clubText.Substring(0,System.Math.Min(60,sample.clubText.Length));
    if(!PoolButtons().Any(b=>b.name=="Library "+sample.code))throw new System.InvalidOperationException("Effect search failed");
   }
   field.text="__no_such_card__";
   if(PoolButtons().Length!=0)throw new System.InvalidOperationException("Empty search yielded cards");
   field.transform.Find("Clear search").GetComponent<Button>().onClick.Invoke();
   if(shelfPage!=1||PoolButtons().Length!=8||field.text!=""||!originalBand.isActiveAndEnabled||!originalDeck.SequenceEqual(decks[side]))
    throw new System.InvalidOperationException("Clearing search changed deck or lost results");
   root.GetComponentsInChildren<Button>().Single(b=>b.name=="FILTER").onClick.Invoke();
   filterPopup.Find("Filter 0").GetComponent<Button>().onClick.Invoke();
   filterPopup.GetComponent<Button>().onClick.Invoke();
   if(filterPopup||shade!=4)throw new System.InvalidOperationException("Dismissed filter changed card pool");
   void ApplyFilter(string key){
    root.GetComponentsInChildren<Button>().Single(b=>b.name=="FILTER").onClick.Invoke();
    filterPopup.Find(key).GetComponent<Button>().onClick.Invoke();
    filterPopup.Find("APPLY").GetComponent<Button>().onClick.Invoke();
   }
   ApplyFilter("Filter 0");
   if(filterPopup||shade!=0||PoolButtons().Length==0||PoolButtons().Any(b=>!db.cards.Any(c=>c.side==0&&b.name=="Library "+c.code)))
    throw new System.InvalidOperationException("Color filter not applied");
   var chip=root.Find("Deck chips/Chip Color");
   if(!chip||!chip.gameObject.activeInHierarchy)throw new System.InvalidOperationException("Active color chip missing");
   chip.GetComponent<Button>().onClick.Invoke();
   if(shade!=4||PoolButtons().Length!=8)throw new System.InvalidOperationException("Color chip did not clear selection");
   ApplyFilter("Filter 0");
   ApplyFilter("RESET");
   if(shade!=4||PoolButtons().Length!=8)throw new System.InvalidOperationException("Filter reset failed");
   if(originalDeck.Count(n=>n>0)>9){
    wheel.scrollDelta=Vector2.up;
    originalBand.OnScroll(wheel);
    if(deskPage!=0)throw new System.InvalidOperationException("Deck wrapped at start");
    wheel.scrollDelta=Vector2.down;
    originalBand.OnScroll(wheel);
    if(deskPage!=1||shelfPage!=0)throw new System.InvalidOperationException("Deck scroll leaked to pool");
    wheel.scrollDelta=new Vector2(0,1);
    root.GetComponentsInChildren<Pulse>().Single(p=>p.name=="Active Deck").OnScroll(wheel);
    if(deskPage!=0)throw new System.InvalidOperationException("Deck scroll did not return");
   }
   int lastDeck=Mathf.Max(0,originalDeck.Count(n=>n>0)-9);
   if(!poolSlider.interactable||poolSlider.maxValue!=db.cards.Length-8||
      deckSlider.maxValue!=lastDeck||deckSlider.interactable!=(lastDeck>0))
    throw new System.InvalidOperationException("Incorrect deck track range after filter reset");
   // Exercise both ends and preserve the handle that owns the drag between row redraws.
   poolSlider.value=poolSlider.maxValue;
   if(shelfPage!=db.cards.Length-8||deskPage!=0||PoolButtons().Length!=8)
    throw new System.InvalidOperationException("Collection track failed to reach last page");
   deckSlider.value=lastDeck;
   if(deskPage!=lastDeck||shelfPage!=db.cards.Length-8)
    throw new System.InvalidOperationException("Deck track changed the collection");
   poolSlider.value=0;
   if(deskPage!=lastDeck||shelfPage!=0)
    throw new System.InvalidOperationException("Collection track changed the deck");
   deckSlider.value=0;
   if(deskPage!=0||!poolSlider.isActiveAndEnabled||!deckSlider.isActiveAndEnabled||
      !originalDeck.SequenceEqual(decks[side]))
    throw new System.InvalidOperationException("Track round trip lost controls or edited deck");
  }
  void CheckInvalidHover(){
   var status=root.Find("Deck status");
   var warning=root.Find("Deck warning");
   if(!status||!warning||warning.gameObject.activeSelf||!status.GetComponent<Text>().text.Contains("INVALID"))
    throw new System.InvalidOperationException("Expected a 39-card invalid deck");
   var hover=status.GetComponent<Pulse>();
   var pointer=new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current);
   hover.OnPointerEnter(pointer);
   if(!warning.gameObject.activeInHierarchy||!warning.GetComponentInChildren<Text>().text.Contains("1 card"))
    throw new System.InvalidOperationException("Invalid deck hint did not explain the missing card");
   hover.OnPointerExit(pointer);
   if(warning.gameObject.activeSelf)throw new System.InvalidOperationException("Deck hint did not dismiss");
  }
  void CheckPrintScroll(){
   var box=root.Find("DeckPrint/Deck rules");
   if(!box||!box.TryGetComponent<ScrollRect>(out var scroll)||!scroll.content||scroll.viewport!=box||
      !scroll.vertical||scroll.horizontal||scroll.movementType!=ScrollRect.MovementType.Clamped)
    throw new System.InvalidOperationException("Deck rules scroll missing or misconfigured");
   var body=scroll.content;
   var size=body.sizeDelta;
   var start=body.anchoredPosition;
   int pool=shelfPage,deck=deskPage,id=pick;
   // Give short starter descriptions one additional page during this test only.
   try{
    body.sizeDelta=new Vector2(size.x,Mathf.Max(size.y,scroll.viewport.rect.height*2));
    Canvas.ForceUpdateCanvases();
    scroll.verticalNormalizedPosition=1;
    float top=body.anchoredPosition.y;
    var wheel=new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current);
    wheel.scrollDelta=Vector2.down;
    scroll.OnScroll(wheel);
    if(body.anchoredPosition.y<=top)throw new System.InvalidOperationException("Deck rules wheel did not scroll");
    scroll.verticalNormalizedPosition=0;
    scroll.verticalNormalizedPosition=1;
    if(Mathf.Abs(body.anchoredPosition.y-top)>.5f||pool!=shelfPage||deck!=deskPage||id!=pick)
     throw new System.InvalidOperationException("Rules paging leaked to deck or lost print position");
   }finally{
    scroll.StopMovement();body.sizeDelta=size;body.anchoredPosition=start;
   }
  }
  Piece smokeSummon;
  PrintReader smokeReader;
  RectTransform smokePanel;
  int smokeTicks;
  void BeginLiveReaderCheck(){
   // Isolate a legal, deterministic bot hand. The actual dispatcher must summon,
   // attack, pass through empty Flash windows and wait for the human blocker.
   const string code="26RBS02-002";
   var setup=new Challenge{key="live",goal="Block",step="main",allies=new[]{code},
    guards=new string[0],hand=new string[0],life=5,reserve=2};
   ClearEffects();quiz=null;matchLog=null;skipScene=false;
   duel=setup.Create(db);duel.End();
   int id=System.Array.FindIndex(db.cards,c=>c.code==code);
   smokeSummon=new Piece{id=id,card=db.cards[id]};
   duel.bot.hand.Clear();duel.bot.hand.Add(smokeSummon);
   duel.bot.stock=duel.bot.reserve=3;
   myLife=duel.me.life;theirLife=duel.bot.life;
   next=0;smokeTicks=0;Open("Battle");
   if(!duel.AwaitingBot||!duel.CanPlay(smokeSummon))
    throw new System.InvalidOperationException("Invalid live reader fixture");
   Pause();TickDuel();
   if(!modal||!duel.bot.hand.Contains(smokeSummon))throw new System.InvalidOperationException("Pause advanced AI");
   Close();ToggleTimeline();ReadPrint(id);
   smokePanel=detailView;
   if(!ReadingCard||!smokePanel.Find("Print viewport").TryGetComponent<PrintReader>(out smokeReader))
    throw new System.InvalidOperationException("Live reader failed to open");
   ProbeClick(smokePanel,"RULE / INFO");
   var glossary=smokePanel.Find("Battle glossary");
   if(!glossary||!glossary.gameObject.activeSelf)throw new System.InvalidOperationException("No battle rulebook");
   ProbeClick(smokePanel,"RULE / INFO");
   if(glossary.gameObject.activeSelf||modal!=smokePanel)throw new System.InvalidOperationException("Rulebook lost reader");
   smokeReader.SetZoom(2);
  }
  bool CheckLiveReaderTick(){
   if(++smokeTicks>16)throw new System.InvalidOperationException("Live reader stalled AI");
   next=0;TickDuel();
   if(!ReadingCard||!timelineOpen||!smokePanel||modal!=smokePanel||!smokeReader||
      !smokeReader.isActiveAndEnabled||!smokeReader.paper||smokeReader.source!=CardImage(smokeSummon.id)||
      !duel.bot.field.Contains(smokeSummon)||duel.bot.hand.Contains(smokeSummon))
    throw new System.InvalidOperationException("Reading interrupted summon or lost its print");
   if(duel.window!=2)return false;
   if(!responseBadge||badgeText!="ACTION NEEDED   /   BLOCK"||!duel.AwaitingPlayer||duel.pending!=smokeSummon||
      !responseBadge.TryGetComponent<Button>(out var respond)||!respond.IsInteractable())
    throw new System.InvalidOperationException("Missing live block response");
   TickDuel();
   if(duel.window!=2||!ReadingCard)throw new System.InvalidOperationException("Block was consumed automatically");
   respond.onClick.Invoke();
   if(modal||timelineOpen||responseBadge||detailView||
      (smokePanel&&smokePanel.gameObject.activeInHierarchy&&
       (!smokePanel.TryGetComponent<CanvasGroup>(out var old)||old.blocksRaycasts)))
    throw new System.InvalidOperationException("Live response retained a raycast blocker");
   var beam=root.Find("Attack path");
   if(!beam||!beam.TryGetComponent<AttackPath>(out var incoming)||incoming.guarded||incoming.raycastTarget||
      !incoming.hue.Equals(AttackPath.BeamColor(false))||incoming.hue.r<=incoming.hue.g||
      incoming.source!=locations[smokeSummon]||incoming.destination!=TargetPoint(null,false))
    throw new System.InvalidOperationException("Incoming attack misses player or has wrong owner color");
   ProbeClick(root,"CONFIRM BLOCK");
   if(duel.window!=3||duel.blocker!=duel.me.field.Single())
    throw new System.InvalidOperationException("Response failed to commit block");
   var redirected=root.Find("Attack path");
   if(!redirected||!redirected.TryGetComponent<AttackPath>(out var guard)||!guard.guarded||guard.raycastTarget||
      !guard.hue.Equals(AttackPath.BeamColor(false))||guard.source!=locations[smokeSummon]||
      guard.destination!=locations[duel.blocker]||guard.destination==TargetPoint(null,false))
    throw new System.InvalidOperationException("Incoming attack did not redirect to the confirmed blocker");
   smokePanel=null;smokeReader=null;smokeSummon=null;
   Debug.Log("BSC_SMOKE_LIVE_READER_PASS");return true;
  }
  void CheckGuardedZoom(Challenge exercise){
   StartQuiz(exercise);
   if(busy||modal||projectionLayer||locations.Count==0||fieldArt.Count!=locations.Count)
    throw new System.InvalidOperationException("Field arrival blocked the reaction");
   foreach(var unit in locations.Keys){
    if(!fieldArt.TryGetValue(unit,out var art)||!art||!art.TryGetComponent<RawImage>(out var face)||
       !face.enabled||!face.texture||face.texture==Texture2D.whiteTexture)
     throw new System.InvalidOperationException("Missing board print "+unit.card.code);
   }
   var card=duel.me.hand.Single();
   var opener=root.Find("Reaction Zoom");
   if(!opener||!opener.TryGetComponent<Button>(out var button)||!button.IsInteractable())
    throw new System.InvalidOperationException("Missing Reaction Zoom button");
   button.onClick.Invoke();
   if(!modal||modal!=detailView)throw new System.InvalidOperationException("Reaction Zoom did not open");
   var view=modal.Find("Print viewport");
   var back=modal.Find("BACK");
   if(!view||!view.TryGetComponent<PrintReader>(out var reader)||!reader.paper||reader.source!=CardImage(card.id)||
      !back||!back.TryGetComponent<Button>(out var exit))
    throw new System.InvalidOperationException("Wrong reaction print or missing BACK");
   exit.onClick.Invoke();
   if(modal||detailView||!button||!button.isActiveAndEnabled||!duel.flash||duel.Actor!=duel.me||
      duel.me.hand.Single()!=card)throw new System.InvalidOperationException("Zoom consumed the Flash response");
   button.onClick.Invoke();
   var reopened=modal;
   if(!reopened||!reopened.Find("Print viewport"))throw new System.InvalidOperationException("Could not reopen reaction");
   Back();
   if(modal||detailView||!duel.flash||duel.Actor!=duel.me||duel.me.hand.Single()!=card||
      (reopened&&reopened.gameObject.activeInHierarchy&&(!reopened.TryGetComponent<CanvasGroup>(out var group)||group.blocksRaycasts)))
    throw new System.InvalidOperationException("Back left a blocking reader or changed Flash priority");
   duel.Pass();
   var defender=duel.bot.field.Single();
   if(!duel.Defend(defender))throw new System.InvalidOperationException("Practice block failed");
   Refresh();
   var path=root.Find("Attack path");
   if(!path||!path.TryGetComponent<AttackPath>(out var ray)||!ray.guarded||
      ray.raycastTarget||!ray.hue.Equals(AttackPath.BeamColor(true))||ray.hue.g<=ray.hue.r||
      ray.source!=locations[duel.pending]||ray.destination!=locations[defender]||ray.destination==TargetPoint(null,true))
    throw new System.InvalidOperationException("Guarded attack misses blocker");
   duel.Pass();duel.Pass();duel.Resolve();Refresh();
   if(duel.pending!=null||root.Find("Attack path")||path.gameObject.activeInHierarchy)
    throw new System.InvalidOperationException("Blocked attack path survived resolution");
  }
  void CheckDeckPreview(){
   CheckPrintScroll();
   // Labels reuse the Pause title template. They must not create a full panel over a card.
   if(root.GetComponentsInChildren<RawImage>().Any(image=>image.name=="Utility frame"))
    throw new System.InvalidOperationException("Unexpected utility overlay in Deck Edit");
   var pointer=new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current);
   var tooltip=root.Find("Cost tooltip");
   for(int cost=0;cost<=8;cost++){
    var slot=root.Find("Cost slot "+cost).GetComponent<Pulse>();
    slot.OnPointerEnter(pointer);
    int total=Enumerable.Range(0,db.cards.Length).Where(i=>Mathf.Min(8,db.cards[i].cost)==cost).Sum(i=>decks[side][i]);
    string expected="COST"+(cost==8?"8+":cost.ToString())+"/"+total+(total==1?"CARD":"CARDS");
    if(!tooltip||!tooltip.gameObject.activeInHierarchy||
       tooltip.Find("Cost summary").GetComponent<Text>().text.Replace(" ","")!=expected)
     throw new System.InvalidOperationException("Cost tooltip mismatch at "+cost);
    slot.OnPointerExit(pointer);
    if(tooltip.gameObject.activeSelf)throw new System.InvalidOperationException("Cost tooltip did not close");
   }
   root.Find("DeckPrint/ArtMask").GetComponent<Button>().onClick.Invoke();
   if(!modal||modal!=detailView)throw new System.InvalidOperationException("Preview did not open the inspector");
   var panel=modal;
   var groups=panel.GetComponents<CanvasGroup>();
   if(groups.Length!=1||!groups[0].blocksRaycasts||!groups[0].interactable)
    throw new System.InvalidOperationException("Inspector needs one interactive CanvasGroup");
   var picture=panel.Find("InspectorCardView/ArtMask/PrintedFace/Illustration");
   CleanPicture(pick,false,out var restored);
   if(!picture||!picture.GetComponent<RawImage>().texture||(restored&&!picture.GetComponent<RestoredZoom>()))
    throw new System.InvalidOperationException("Missing inspector illustration or zoom loader");
   var preview=root.Find("DeckPrint/ArtMask") as RectTransform;
   if(!preview||preview.rect.width<410||preview.rect.height<600)
    throw new System.InvalidOperationException("Deck print did not fill the preview column");
   var print=picture.parent;
   var card=db.cards[pick];
   string ReadSlot(string path){
    var slot=print.Find(path);
    if(!slot||!slot.gameObject.activeInHierarchy)return null;
    var tmp=slot.GetComponent<TMPro.TextMeshProUGUI>();
    if(tmp)return tmp.text;
    return slot.TryGetComponent<Text>(out var label)?label.text:null;
   }
   if(ReadSlot("Title")?.Replace('\n',' ')!=card.title||ReadSlot("SuitName")!=printSuitNames[card.side])
    throw new System.InvalidOperationException("Wrong printed title or suit on "+card.code);
   if(ReadSlot("Grade")!=StyleFor(card).rarity||ReadSlot("CostValue")!=card.cost.ToString())
    throw new System.InvalidOperationException("Wrong cost or grade on "+card.code);
   for(int j=0;j<4;j++){
    bool visible=j<card.reduce;
    if(print.Find("Socket"+j).gameObject.activeSelf!=visible||print.Find("Reduction"+j).gameObject.activeSelf!=visible)
     throw new System.InvalidOperationException("Reduction socket mismatch on "+card.code);
   }
   for(int i=0;i<3;i++){
    bool visible=card.kind!="Magic"&&(i<2||card.HasLv3);
    string row="Level"+i;
    int cores=i==0?card.Minimum:i==1?card.level:card.lv3Cores;
    if(print.Find(row).gameObject.activeSelf!=visible||visible&&ReadSlot(row+"/Cores")!=cores.ToString())
     throw new System.InvalidOperationException("Wrong level or Core cost on "+card.code+" "+row);
   }
   var reader=panel.Find("InspectorCardView").GetComponent<PrintReader>();
   reader.SetZoom(2);
   if(reader.paper.localScale.x!=2||!reader.caption||!reader.caption.text.StartsWith("200%"))
    throw new System.InvalidOperationException("Inspector zoom indicator failed");
   reader.paper.anchoredPosition=new Vector2(20,20);
   pointer.button=UnityEngine.EventSystems.PointerEventData.InputButton.Left;
   pointer.clickCount=2;
   reader.OnPointerClick(pointer);
   if(reader.paper.localScale.x!=1||reader.paper.anchoredPosition!=Vector2.zero||!reader.caption.text.StartsWith("100%"))
    throw new System.InvalidOperationException("Double click did not restore print");
   panel.Find("Box").GetComponent<Button>().onClick.Invoke();
   if(modal||detailView||groups[0].blocksRaycasts||groups[0].interactable)
    throw new System.InvalidOperationException("Dismissed inspector still captures the mouse");
   // Reopen before the old fade has finished, then close through BACK.
   Inspect(pick);
   if(panel.gameObject.activeSelf||!modal||modal==panel||!modal.TryGetComponent<CanvasGroup>(out var reopened)||
      !reopened.blocksRaycasts||!reopened.interactable)
    throw new System.InvalidOperationException("Rapid reopen lost inspector input");
   modal.Find("BACK").GetComponent<Button>().onClick.Invoke();
   if(modal||detailView||reopened.blocksRaycasts||reopened.interactable)
    throw new System.InvalidOperationException("Reopened inspector did not release input");
  }
  void CheckDuplicateRefund(){
   int id=0,before=gold,owned=acquired[id];
   try{
    acquired[id]=3;
    if(!GrantPackCard(id).Contains("+30 G")||gold!=before+30||acquired[id]!=3)
     throw new System.InvalidOperationException("Duplicate did not refund 30 G at the copy cap");
   }finally{acquired[id]=owned;Set("gold",before);}
  }
  void CheckPaymentGuard(Piece card){
   var owner=duel.me;
   int reserve=owner.reserve;
   var unit=owner.field.Single();
   int cores=unit.cores;
   void Press(string label)=>modal.GetComponentsInChildren<Button>().Single(b=>b.name==label).onClick.Invoke();
   if(!modal.Find("Soul confirmation")||modal.Find("Core loss warning"))
    throw new System.InvalidOperationException("Practice did not start with a safe Soul proposal");
   Press("+");
   var warning=modal.Find("Core loss warning");
   if(!warning||!warning.GetComponent<Text>().text.Contains("TO TRASH")||
      !modal.Find("Core source 0").GetComponent<Text>().text.Contains("LAST CORE"))
    throw new System.InvalidOperationException("Last core withdrawal did not warn of Spirit loss");
   Press("-");
   if(modal.Find("Core loss warning"))throw new System.InvalidOperationException("Stale depletion warning");
   Press("CONFIRM");
   if(!modal.Find("PAY WITH SOUL CORE")||!modal.Find("REVIEW"))
    throw new System.InvalidOperationException("Suggested Soul payment skipped acknowledgment");
   Press("REVIEW");
   if(!modal.Find("Soul confirmation")||!owner.soul||owner.reserve!=reserve||owner.Prepared(card)||
      unit.cores!=cores||!owner.field.Contains(unit)||!owner.hand.Contains(card))
    throw new System.InvalidOperationException("Review staged or spent cores before authorization");
  }
  void CheckSummonPulse(){
   int id=System.Array.FindIndex(db.cards,c=>c.code=="26RCB01-043");
   if(id<0)throw new System.InvalidOperationException("Missing Snipe smoke card");
   var tile=Mini(root,id,800,450,90);
   var art=tile.Find(IllustrationPath);
   if(!art||!art.TryGetComponent<RawImage>(out var image)||!image.texture||image.texture==Texture2D.whiteTexture)
    throw new System.InvalidOperationException("Missing layered field illustration");
   var original=image.texture;
   var pulse=PulseIllustration(art,Hue(id),.41f);
   try{
    if(!pulse.MoveNext()||busy||modal||projectionLayer)
     throw new System.InvalidOperationException("Summon blocked play");
    var light=art.Find("Arrival light");
    if(!light||!light.TryGetComponent<RawImage>(out var overlay)||overlay.raycastTarget||
       !glow||overlay.texture!=glow||image.texture!=original||!image.enabled)
     throw new System.InvalidOperationException("Summon obscured the print");
   }finally{
    (pulse as System.IDisposable)?.Dispose();
    tile.gameObject.SetActive(false);Destroy(tile.gameObject);
   }
  }
  // These probes do not advance the visual-review phase and never write player settings.
  void ProbeClick(Transform scope,string label){
   var b=scope.GetComponentsInChildren<Button>().SingleOrDefault(key=>key.name==label);
   if(!b||!b.IsInteractable())throw new System.InvalidOperationException("Unavailable probe button "+label);
   b.onClick.Invoke();
  }
  void CheckFinishLayers(){
   // Exercise both states on a hidden clone. No collection or deck edits.
   int id=System.Array.FindIndex(db.cards,c=>!Rare(c));
   if(id<0||!cardTemplate||!foilBevel)throw new System.InvalidOperationException("Missing foil test assets");
   var tile=Instantiate(cardTemplate,root,false);
   tile.gameObject.SetActive(false);
   try{
    FinishArt(tile,id,true,true);
    var rim=tile.Find("ArtMask/FoilRim");
    var strip=tile.Find("Prism");
    if(!rim||!rim.gameObject.activeSelf||!rim.TryGetComponent<RawImage>(out var bevel)||
       bevel.raycastTarget||bevel.texture!=foilBevel||!strip||!strip.gameObject.activeSelf||
       !strip.TryGetComponent<Prism>(out var sheen)||sheen.raycastTarget)
     throw new System.InvalidOperationException("Foil layers missing or blocking input");
    FinishArt(tile,id,false);
    if(rim.gameObject.activeSelf)throw new System.InvalidOperationException("Reused tile retained foil");
   }finally{Destroy(tile.gameObject);}
  }
  void CheckGalleryLayout(){
   var light=modal.Find("Img_glow");
   var title=modal.Find("Txt_CARD_EFFECTS") as RectTransform;
   var toggle=modal.Find("FOIL");
   if(!light||!light.TryGetComponent<RawImage>(out var lamp)||lamp.raycastTarget||!lamp.texture||
      !title||title.anchoredPosition.x-title.sizeDelta.x*.5f<450||
      !toggle||!toggle.gameObject.activeInHierarchy)
    throw new System.InvalidOperationException("Collection light, heading or filter unavailable");
  }
  void CheckRoundTenData(){
   if(!ResolvePrintAsset("26RBS03-022"))throw new System.InvalidOperationException("Missing illustration fallback");
   // The static check covers all prints. Avoid keeping all 61 native textures
   // alive together during the first frame of a build on integrated graphics.
   int seenSides=0;
   for(int i=0;i<db.cards.Length;i++){
    int bit=1<<db.cards[i].side;
    if((seenSides&bit)!=0)continue;
    seenSides|=bit;
    var art=CardImage(i);
    if(!art||art==Texture2D.whiteTexture||fallbackPrints.Contains(i))
     throw new System.InvalidOperationException("Missing shipped print "+db.cards[i].code);
   }
   string error=DecodeExchange(EncodeExchange(),out int[] list,out int key);
   if(error!=""||!list.SequenceEqual(decks[side])||key!=Key())
    throw new System.InvalidOperationException("Recipe round trip failed "+error);
   int unlocked=testUnlocked,claimed=testClaimed,credits=testCredits;
   try{
    testUnlocked=testClaimed=testCredits=0;
    UnlockMilestone(0);
    if(PendingMedals!=1||ClaimMedals()!=1||testCredits!=20||Claimed!=1)
     throw new System.InvalidOperationException("Claim was not recorded");
    UnlockMilestone(0);
    if(PendingMedals!=0||ClaimMedals()!=0||testCredits!=20)
     throw new System.InvalidOperationException("Duplicate reward");
   }finally{testUnlocked=unlocked;testClaimed=claimed;testCredits=credits;}
  }
  void CheckBattleExtras(){
   var vs=VersusIntro();
   if(!vs.MoveNext()||!busy||!versusLayer)throw new System.InvalidOperationException("Missing VS splash");
   skipScene=true;
   if(vs.MoveNext()||skipScene||busy||versusLayer)throw new System.InvalidOperationException("VS skip failed");
   var sample=db.cards[0];
   duel.history.Add(sample.title+"   /   Spirit");
   try{
    ProbeClick(root,"ACTION LOG");
    ProbeClick(timelinePanel,"Log "+sample.code);
    if(!modal||!modal.Find("Print viewport"))throw new System.InvalidOperationException("Timeline inspection failed");
    Back();
    if(modal||!timelineOpen)throw new System.InvalidOperationException("Back consumed timeline");
    Back();
    if(timelineOpen||timelinePanel||modal)throw new System.InvalidOperationException("Timeline blocked field");
   }finally{duel.history.RemoveAt(duel.history.Count-1);}
  }
  void CheckReplayTransport(){
   ProbeClick(root,"PLAY");
   if(!playing)throw new System.InvalidOperationException("Replay did not play");
   ProbeClick(root,"PAUSE");
   foreach(int speed in new[]{1,2,4}){
    if(playing||replaySpeed!=speed)throw new System.InvalidOperationException("Replay speed mismatch");
    ProbeClick(root,speed+"x");
   }
   ProbeClick(root,"NEXT");
   if(frameIndex!=1)throw new System.InvalidOperationException("Replay step failed");
   ProbeClick(root,"PREV");
   if(frameIndex!=0)throw new System.InvalidOperationException("Replay rewind failed");
   void CheckMarker(System.Collections.Generic.List<int> frames,string name){
    if(frames.Count==0)return;
    int destination=frames[0];
    ProbeClick(root,name+"   >   "+(destination+1));
    if(frameIndex!=destination||playing)throw new System.InvalidOperationException("Replay marker failed "+name);
    Jump(0);
   }
   CheckMarker(lifeFrames,"LIFE BREAK");CheckMarker(rareFrames,"X-RARE");
  }
  System.Collections.IEnumerator CheckRcCycles(){
   var pointer=new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current){
    pressPosition=new Vector2(120,120),position=new Vector2(350,360)
   };
   foreach(int count in new[]{1,2,4,8,10}){
    var holder=new GameObject("Smoke fan",typeof(RectTransform));
    holder.transform.SetParent(root,false);
    var fan=new HandDrag.Fan{canHover=()=>true};
    var pulses=new Pulse[count];
    var cards=new HandDrag[count];
    Vector2 Home(int i)=>new Vector2(1062+382f*i/Mathf.Max(1,count-1),0);
    try{
     for(int i=0;i<count;i++){
      var r=(RectTransform)new GameObject("Seat",typeof(RectTransform)).transform;
      r.SetParent(holder.transform,false);r.anchoredPosition=Home(i);r.localRotation=Quaternion.Euler(0,0,6);
      var rim=r.gameObject.AddComponent<Image>();rim.raycastTarget=false;
      var pulse=pulses[i]=r.gameObject.AddComponent<Pulse>();pulse.rim=rim;
      var drag=cards[i]=r.gameObject.AddComponent<HandDrag>();drag.zone=root;drag.allowed=()=>true;
      drag.Arrange(fan,i,pulse);
     }
     fan.cursor=Tile(holder.transform,0,0,106,152,Gold,tileHighlight);
     fan.cursor.enabled=false;
     for(int i=0;i<count;i++){
      pulses[i].OnPointerEnter(pointer);
      if(i>0)pulses[i-1].OnPointerExit(pointer);
      if(fan.selected!=i||fan.owner!=cards[i]||!fan.cursor.isActiveAndEnabled||fan.cursor.raycastTarget||
         fan.cursor.transform.GetSiblingIndex()!=count||i==0&&fan.cursor.rectTransform.anchoredPosition!=Home(i))
       throw new System.InvalidOperationException("Hand sweep lost focus at seat "+i);
      yield return null;
     }
     pulses[count-1].OnPointerExit(pointer);
     if(fan.selected!=-1||fan.owner||fan.cursor.enabled)throw new System.InvalidOperationException("Hand exit retained selection");
     pulses[0].OnPointerEnter(pointer);
     yield return null;
     cards[0].OnBeginDrag(pointer);cards[0].OnDrag(pointer);
     if(!fan.dragging||fan.cursor.enabled||fan.owner)throw new System.InvalidOperationException("Drag failed to take focus");
     bool dropped=false;
     cards[0].drop=_=>dropped=true;
     pointer.position=new Vector2(Screen.width-1,1);
     cards[0].OnDrag(pointer);
     if(!HandDrag.CancelActive()||HandDrag.DragActive||HandDrag.CancelActive())
      throw new System.InvalidOperationException("Hand capture did not release exactly once");
     cards[0].OnEndDrag(pointer);
     if(dropped||fan.dragging||fan.cursor.enabled||fan.selected!=-1)throw new System.InvalidOperationException("Cancelled edge release dispatched a drop");
     pointer.position=new Vector2(350,360);
     pulses[0].OnPointerExit(pointer);
     yield return new WaitForSecondsRealtime(.7f);
     for(int i=0;i<count;i++){
      var r=(RectTransform)cards[i].transform;
      if(fan.dragging||fan.owner||fan.selected!=-1||r.GetSiblingIndex()!=i||r.anchoredPosition!=Home(i)||
         r.localRotation!=Quaternion.Euler(0,0,6)||pulses[i].rim.raycastPadding!=Vector4.zero)
       throw new System.InvalidOperationException("Fan failed to reset "+count+" seat "+i);
     }
     // Refresh deactivates Battle synchronously inside the card click.
     // Exercise both the raised and dragging paths, then reuse the same hand.
     if(count==4)foreach(bool dragInProgress in new[]{false,true}){
      pulses[0].OnPointerEnter(pointer);
      if(dragInProgress)cards[0].OnBeginDrag(pointer);
      var seat=cards[0].transform;
      // A raised seat sits below the outline. A dragged seat moves above it.
      int top=dragInProgress?count:count-1;
      if(seat.GetSiblingIndex()!=top||fan.dragging!=dragInProgress||fan.cursor.enabled==dragInProgress)
       throw new System.InvalidOperationException("Hand disable setup failed");
      holder.SetActive(false);
      if(fan.dragging||fan.owner||fan.selected!=-1||fan.cursor.enabled||seat.GetSiblingIndex()!=top||
         pulses[0].rim.raycastPadding!=Vector4.zero)
       throw new System.InvalidOperationException("Hand disable changed hierarchy or retained input");
      holder.SetActive(true);
      yield return null;
      yield return null;
      if(seat.GetSiblingIndex()!=0||((RectTransform)seat).anchoredPosition!=Home(0)||
         seat.localRotation!=Quaternion.Euler(0,0,6))
       throw new System.InvalidOperationException("Reactivated hand lost original seat");
     }
    }finally{Destroy(holder);}
   }
   // Same card, same screen. Warm caches and wait for fades and deferred Destroy.
   int id=galleryIndex,warm=0;
   var observed=new System.Collections.Generic.List<Texture2D>();
   void ObservePanel(){
    foreach(var view in modal.GetComponentsInChildren<RawImage>())
     if(view.texture is Texture2D texture&&texture&&!observed.Contains(texture))observed.Add(texture);
   }
   for(int cycle=1;cycle<=55;cycle++){
    Inspect(id);
    if(!modal||modal!=detailView)throw new System.InvalidOperationException("Missing inspector");
    if(cycle%5==0)yield return new WaitForSecondsRealtime(.45f);
    else yield return null;
    ObservePanel();Back();
    if(detailView||modal)throw new System.InvalidOperationException("Inspector stuck");
    GalleryCard(id);
    yield return null;
    CheckGalleryLayout();ObservePanel();Close();
    if(modal||projectionLayer)throw new System.InvalidOperationException("Collection stuck");
    if(cycle!=5&&cycle!=55)continue;
    yield return new WaitForSecondsRealtime(.5f);
    yield return null;
    int live=observed.Count(texture=>texture);
    Debug.Log("BSC_SMOKE_TEXTURES cycle="+cycle+" panel="+live+" global="+Resources.FindObjectsOfTypeAll<Texture2D>().Length);
    if(cycle==5)warm=live;
    else if(live>warm)throw new System.InvalidOperationException("Texture count grew "+warm+" to "+live);
   }
   smokeMotion=true;
   try{
    foreach(string screen in new[]{"Story","Shop","Story","Ranked"}){
     var prior=root;
     Open(screen);
     if(!transitioning||outgoing!=prior||!outgoingGroup||outgoingGroup.blocksRaycasts||outgoingGroup.interactable)
      throw new System.InvalidOperationException("Outgoing page retained input on "+screen);
     smokeMuted=screen=="Shop"||screen=="Ranked";
     Mix();
     if(smokeMuted&&(audioOut.volume>0||speaker&&speaker.volume>0||
        output.Any(src=>src&&src.volume>0)||voices.Any(src=>src&&src.volume>0)))
      throw new System.InvalidOperationException("Audible source under master mute");
     yield return null;
    }
   }finally{smokeMotion=smokeMuted=false;}
   float until=Time.realtimeSinceStartup+6;
   while((transitioning||!MixRecovered())&&Time.realtimeSinceStartup<until)yield return null;
   int song=ScoreForPage();
   if(transitioning||outgoing||!MixRecovered()||current>=0&&current!=(tracks[song]?song:defaults[song])||
      !root.TryGetComponent<CanvasGroup>(out var group)||group.alpha!=1||root.anchoredPosition!=pageHome)
    throw new System.InvalidOperationException("Rapid switch failed to restore page or mix");
   Debug.Log("BSC_SMOKE_CROSSFADE_PASS");
   phase=42;frames=0;
  }
  void CheckDisplayGuard(){
   ProbeClick(root,"DISPLAY");
   ProbeClick(modal,"RESOLUTION");
   Back();
   if(!displayPanel||modal!=displayPanel||resolutionList)throw new System.InvalidOperationException("Resolution list did not close");
   ProbeClick(modal,"VSYNC");
   ProbeClick(modal,"APPLY");
   if(!displayPending||trialDisplay.sync==baseline.sync)throw new System.InvalidOperationException("Display preview failed");
   Close();
   if(displayPending||revertAt!=0||displayPanel||trialDisplay.sync!=baseline.sync)
    throw new System.InvalidOperationException("Closed display retained preview timer");
   ProbeClick(root,"DISPLAY");ProbeClick(modal,"VSYNC");ProbeClick(modal,"APPLY");
   if(!displayPending||revertAt<=Time.realtimeSinceStartup)throw new System.InvalidOperationException("Preview did not rearm");
   revertAt=Time.realtimeSinceStartup-1;TickDisplay();
   if(displayPending||revertAt!=0||modal||trialDisplay.sync!=baseline.sync)throw new System.InvalidOperationException("Display rollback failed");
  }
  void CheckPauseLayers(){
   Pause();
   modal.GetComponentsInChildren<Button>().Single(b=>b.name=="GUIDE").onClick.Invoke();
   for(int n=1;n<=4;n++)
    if(!modal.GetComponentsInChildren<Text>().Any(t=>t.text==n+" / 4"))
     throw new System.InvalidOperationException("Missing Guide step "+n);
   Back();
   if(!modal||!modal.GetComponentsInChildren<Button>().Any(b=>b.name=="RESUME"))
    throw new System.InvalidOperationException("Guide did not return to Pause");
   Back();
   if(modal||page!="Battle")throw new System.InvalidOperationException("Pause did not return to Battle");
  }
  void CheckSettledTable(){
   if(!coreSparks||coreSparks.enabled||coreSparks.raycastTarget||arcCount!=0||stacks.Any(s=>s.waiting!=0||s.inbound!=0)||
      flights.Any(f=>f.piece!=null||f.body&&f.body.gameObject.activeSelf||f.shadow&&f.shadow.gameObject.activeSelf)||
      coreArcs.Any(a=>a.source!=null||a.target!=null||a.icon&&a.icon.gameObject.activeSelf||a.trail&&a.trail.gameObject.activeSelf)||
      upgrades.Any(m=>m.piece!=null||m.edge&&m.edge.gameObject.activeSelf||m.arrow&&m.arrow.gameObject.activeSelf))
    throw new System.InvalidOperationException("Table proxies or delayed counters survived reset");
  }
  void CheckOpening(){
   var initial=surface.rectTransform.localScale;
   var sequence=GateOpen();
   if(!sequence.MoveNext()||!busy)throw new System.InvalidOperationException("Gate did not start");
   var veil=fx.Find("Gate sequence");
   SkipAt(Vector2.zero);
   if(skipScene||!veil||veil.Find("Skip hint"))throw new System.InvalidOperationException("Invalid gate skip region or hint");
   SkipAt(new Vector2(800,450));
   if(!skipScene||sequence.MoveNext()||busy||skipScene||veil.gameObject.activeSelf||
      root.localScale!=Vector3.one||surface.rectTransform.localScale!=initial)
    throw new System.InvalidOperationException("Gate skip left overlays or zoom active");
   for(int i=0;i<2;i++){
    var start=new Vector2(135,i==1?157:728);
    var reserve=(i==1?farCores:nearCores).reserve;
    foreach(bool gold in new[]{false,true}){
     var end=reserve.Socket(reserve.at,gold);
     if(CorePoint(start,end,0)!=start||CorePoint(start,end,1)!=end)
      throw new System.InvalidOperationException("Opening Core missed reserve socket "+i);
    }
    var portrait=heads[i].rectTransform.anchoredPosition;
    if(portrait!=new Vector2(800,i==1?-80:-772)||TargetPoint(null,i==1)!=new Vector2(portrait.x,-portrait.y))
     throw new System.InvalidOperationException("Direct attack misses portrait "+i);
    if(!soulHalo[i]||!soulHalo[i].enabled)throw new System.InvalidOperationException("Opening Soul Core hidden");
    bool actual=charged[i];
    charged[i]=false;
    float idle=SoulScale(i,0);
    charged[i]=true;
    float peak=SoulScale(i,Mathf.PI/12);
    charged[i]=actual;
    if(peak<=idle)throw new System.InvalidOperationException("Soul Core failed to pulse");
   }
   BreakLife(true,true);
   if(duckUntil<=Time.unscaledTime)throw new System.InvalidOperationException("Life break did not duck music");
   var projection=Cinema();
   Signature(0,new Vector2(800,450),false,.5f);
   Mix();
   if(duckMix<=0)throw new System.InvalidOperationException("Duck never engaged");
   float recovery=duckUntil;
   QueueFlight(0,duel.me.hand[0],DeckSeat(0),new CardSeat(CardZone.Hand,1425,772,96,0),null,0);
   QueueFlight(1,duel.bot.hand[0],DeckSeat(1),new CardSeat(CardZone.Hand,610,40,96,0),null,.14f);
   DealOpeningCores();
   if(!flights.Any(f=>f.piece!=null&&f.side==1&&f.hidden&&!f.flip)||
      !flights.Any(f=>f.piece!=null&&f.side==0&&f.flip)||(!ReducedMotion&&arcCount==0))
    throw new System.InvalidOperationException("Opening proxy privacy or core staging failed");
   // Sample the real wake at a fixed point, independent of frame time and quality preset.
   var launch=new Vector2(135,728);
   var socket=nearCores.reserve.Socket(nearCores.reserve.at,false);
   coreSparks.BeginFrame();
   TraceCores(launch,socket,CorePoint(launch,socket,.8f),.8f,0,false,0);
   coreSparks.Present();
   if(!coreSparks.enabled||!coreSparks.mainTexture||coreSparks.raycastTarget)
    throw new System.InvalidOperationException("Core wake missing or intercepting input");
   // Force a mid-flight skip even when the smoke run fits in one frame.
   if(arcCount>0){
    coreArcs[0].trail.gameObject.SetActive(true);
    UpgradeAt(duel.me.hand[0]);
    if(!upgrades.Any(m=>m.piece==duel.me.hand[0]&&m.edge.gameObject.activeSelf&&m.arrow.gameObject.activeSelf))
     throw new System.InvalidOperationException("Upgrade crest did not enter the pool");
   }
   SkipCinematics();
   CheckSettledTable();
   if(projectionLayer||projection.gameObject.activeSelf||combatOverlays.Count!=0||
      fragmentCount!=0||effects.HasShots||signatures.HasCues||duckUntil!=recovery)
    throw new System.InvalidOperationException("Skip left effects active or disrupted audio recovery");
  }
  void CheckKeyMesh(){
   var tile=Mini(root,Key(),800,450,120);
   try{
    DressTile(tile,Key(),1,true);
    var star=tile.Find("KeyStar");
    if(!star||!star.gameObject.activeInHierarchy||!star.TryGetComponent<KeyStarMesh>(out var mesh)||
       !mesh.isActiveAndEnabled||!star.TryGetComponent<RawImage>(out var art)||art.raycastTarget)
     throw new System.InvalidOperationException("Missing or interactive KEY star");
    using(var vertices=new VertexHelper()){
     foreach(float scale in new[]{1f,1.2f,1.6f,2.4f}){
      star.localScale=Vector3.one*(scale/star.parent.lossyScale.x);
      mesh.ModifyMesh(vertices);
      if(vertices.currentVertCount!=31||vertices.currentIndexCount!=150)
       throw new System.InvalidOperationException("Incomplete KEY mesh at "+scale);
      UIVertex tip=default,inner=default;
      vertices.PopulateUIVertex(ref tip,3);vertices.PopulateUIVertex(ref inner,2);
      var bounds=art.rectTransform.rect;
      float radius=.49f*Mathf.Min(bounds.width,bounds.height);
      float fringe=(tip.position.y-inner.position.y)*star.lossyScale.x;
      if(tip.color.a!=0||inner.color.a!=255||radius<=0||
         !Mathf.Approximately(tip.position.y,bounds.center.y+radius)||
         Mathf.Abs(fringe-Mathf.Min(2.35f,.26f*radius*scale))>.01f)
       throw new System.InvalidOperationException("Invalid KEY edge at "+scale);
     }
    }
    DressTile(tile,Key(),1,false);
    if(star.gameObject.activeSelf)throw new System.InvalidOperationException("Recycled KEY retained its star");
   }finally{tile.gameObject.SetActive(false);Destroy(tile.gameObject);}
  }
  void CheckOrderAndRhythm(){
   if(GetAISpeed()!=AISpeedMode.SMOKE_FAST||default(AISpeedMode)!=AISpeedMode.NORMAL)
    throw new System.InvalidOperationException("Player and smoke speed defaults");
   for(int i=0;i<6;i++){
    var style=Profile(i);
    int count=0;
    double total=0;
    for(int j=0;j<16;j++){
     var test=new Duel(db,db.Recipe(j%4),db.Recipe(j/4),82100+j);
     var fifth=test.me.hand[4];
     if(!test.ChooseOpener(false)||test.ChooseOpener(true)||!test.AwaitingBot||
        test.me.hand.Count!=4||test.me.deck[0]!=fifth||test.bot.hand.Count!=5)
      throw new System.InvalidOperationException("Rival opening draw");
     for(int step=0;!test.over&&step<3000;step++){
      if(test.AwaitingBot){
       float normal=ClubBot.DecisionDelay(test,style,AISpeedMode.NORMAL,0);
       if(Mathf.Abs(ClubBot.DecisionDelay(test,style,GetAISpeed(),0)-normal*AIScale)>.0001f)
        throw new System.InvalidOperationException("Smoke pace multiplier");
       count++;total+=normal;
      }
      ClubBot.Act(test,test.Actor==test.bot?style:null);
     }
     if(!test.over)throw new System.InvalidOperationException("Rival opening timed out");
    }
    if(count==0||total/count<.95||total/count>1.45)
     throw new System.InvalidOperationException("Normal cadence out of bounds "+style.name);
   }
   Debug.Log("BSC_SMOKE_RHYTHM_PASS");
  }
  void CheckResultStyle(bool win){
   var titles=root.GetComponentsInChildren<Text>().Where(t=>t.text=="VICTORY"||t.text=="LOSE").ToArray();
   if(titles.Length!=1||titles[0].text!=(win?"VICTORY":"LOSE"))
    throw new System.InvalidOperationException("Stale or missing result title");
   var caption=root.Find("REMATCH/Caption");
   if(!caption||!caption.TryGetComponent<Text>(out var label)||label.text!="REMATCH"||
      !root.Find("EDIT DECK")||(win?root.Find("Defeat crest")!=null:!root.Find("Defeat crest")))
    throw new System.InvalidOperationException("Result actions or crest inconsistent with outcome");
  }
  System.Collections.IEnumerator ReviewMore(){
   // Only render fixtures after the live reader test. Never call Finish or modify a save.
   if(reviewFolder!=null){
    // Capture real-time accents rather than sampling after the accelerated effect has ended.
    SetAISpeed(AISpeedMode.NORMAL);
    int rare=System.Array.FindIndex(db.cards,c=>c.kind=="Spirit"&&Rare(c));
    var guest=new Piece{id=rare,card=db.cards[rare],cores=db.cards[rare].Minimum};
    StartCoroutine(ShowMove(guest,true,duel.blocker));
    yield return RecordFrame("CutIn",.10f);
    yield return new WaitForSecondsRealtime(.85f);
    StartCoroutine(Impact(locations[duel.blocker],true,true,Teal,duel.Defense));
    yield return RecordFrame("Impact",.08f);
    yield return new WaitForSecondsRealtime(.40f);
    chapter=0;story=true;
    StartCoroutine(VersusIntro());
    yield return RecordFrame("ShopBattle");
    skipScene=true;
    while(busy)yield return null;
    skipScene=false;story=false;SetAISpeed(AISpeedMode.SMOKE_FAST);
   }
   duel=previousMatch;
   won=true;Open("Result");CheckResultStyle(true);
   if(reviewFolder!=null)yield return RecordFrame("Victory");
   won=false;Open("Result");CheckResultStyle(false);
   if(reviewFolder!=null)yield return RecordFrame("Defeat");
   shopTab=0;Open("Shop");ProbeClick(root,"COSMETICS");
   var shelf=root.Find("Prism shelf");
   if(!shelf)throw new System.InvalidOperationException("Missing cosmetic shelf");
   foreach(string name in new[]{"Playmat swatch","Sleeve preview"}){
    var item=shelf.Find(name);
    if(!item||!item.TryGetComponent<RawImage>(out var picture)||!picture.texture)
     throw new System.InvalidOperationException("Missing "+name);
   }
   foreach(string name in new[]{"Playmat status","Sleeve status"}){
    var item=shelf.Find(name);
    if(!item||!item.TryGetComponent<Text>(out var status)||string.IsNullOrWhiteSpace(status.text))
     throw new System.InvalidOperationException("Missing "+name);
   }
   if(reviewFolder!=null)yield return RecordFrame("Shelf");
   Open("Ranked");
   if(reviewFolder!=null)yield return RecordFrame("League");
   Open("Story");
   if(reviewFolder!=null)yield return RecordFrame("Story");
   Guide();var guide=modal;
   ProbeClick(guide,"VICTORY CONDITIONS");
   var panel=guide.Find("Victory conditions");
   if(!panel||!panel.gameObject.activeInHierarchy||!panel.GetComponentsInChildren<Text>().Any(t=>t.text=="REDUCE LIFE TO 0")||
      !panel.GetComponentsInChildren<Text>().Any(t=>t.text=="OPPONENT DECK OUT"))
    throw new System.InvalidOperationException("Incomplete victory conditions");
   if(reviewFolder!=null)yield return RecordFrame("Conditions");
   ProbeClick(panel,"RETURN TO GUIDE");
   if(modal!=guide||panel&&panel.gameObject.activeSelf)throw new System.InvalidOperationException("Victory guide failed to close");
   Close();
   if(reviewFolder!=null){
    var book=files.Json<Challenges>("Puzzle/CardEffect/Challenges.json");
    for(int i=0;i<2;i++){
     LessonMenu(true);ProbeClick(modal,book.lessons[i].goal);
     yield return RecordFrame(i==0?"LessonOne":"LessonTwo");
     Close();
    }
   }
   Debug.Log("BSC_SMOKE_PARITY_PASS");
   phase=59;frames=0;
  }
  void SmokeStep(){
   if(smokeFailed||smokePassed)return;
   if(reportedPhase!=phase){
    reportedPhase=phase;
    Debug.Log("BSC_SMOKE_STAGE phase="+phase+" page="+page);
   }
   if(Time.realtimeSinceStartup>deadline){Debug.LogError("Smoke timeout "+page);return;}
   if(busy||transitioning||recordingFrame||++frames<10)return;
   if(reviewFolder!=null){
    string label=ReviewLabel();
    if(label!=null&&reviewFrame!=label){
     reviewFrame=label;
     StartCoroutine(RecordFrame(label));
     return;
    }
   }
   switch(phase){
    case 0:
     if(!prism||!chime||cardRig==null||wallpaperRig==null||!paletteLoaded){
      if(Time.realtimeSinceStartup-startedSmoke>40)Debug.LogError("Addressables or Spine failed to initialize");
      return;
     }
     if(!Catalog.ValidCatalog(files.Json<Catalog>("Data/pack/Catalog.json"))){
      Debug.LogError("Catalog backup invalid");return;
     }
     if(System.Array.Exists(db.cards,c=>c.model&&!SpiritFigure.Ready(c.code))){
      Debug.LogError("A shipping Spirit failed validation");return;
     }
     CheckOrderAndRhythm();CheckRoundTenData();CheckSummonPulse();CheckFinishLayers();CheckKeyMesh();
     ClickTest("DECK BUILDER");break;
    case 1:
     ProbeClick(root,"TAG");
     ProbeClick(root,"SINGLE");
     ProbeClick(root,"VIEW DECK");
     foreach(string sort in new[]{"COST","RARITY","COLOR"}){
      if(!modal||!modal.Find("InspectorCardView"))throw new System.InvalidOperationException("Deck preview missing");
      ProbeClick(modal,"SORT    /    "+sort+"    >");
     }
     Close();TrialRoom();phase=60;break;
    case 60:
     if(!modal)throw new System.InvalidOperationException("Bot Lab closed early");
     var lab=modal.GetComponentsInChildren<Text>();
     if(lab.Any(t=>t.text=="Stopped at action limit"))throw new System.InvalidOperationException("Bot Lab stalled");
     if(!lab.Any(t=>t.text.StartsWith("MATCHES   100 / 100")))return;
     var rows=lab.Where(t=>t.name=="Txt").ToArray();
     var bars=modal.GetComponentsInChildren<RawImage>().Where(t=>t.name=="Box__2").ToArray();
     if(rows.Length!=4||bars.Length!=4)throw new System.InvalidOperationException("Missing Bot Lab row");
     for(int i=0;i<4;i++){
      int wins=int.Parse(rows[i].text.Split(' ')[0]);
      if(rows[i].text!=wins+" W   /   "+(25-wins)+" L"||!Mathf.Approximately(bars[i].transform.localScale.x,wins/25f))
       throw new System.InvalidOperationException("Incorrect Bot Lab bar "+i);
     }
     Close();phase=1;ClickTest("EDIT DECK");break;
    case 2:
     int savedKey=draftKey;
     var savedDeck=decks[side].ToArray();
     if(ApplyRecipe("{")||draftKey!=savedKey||!savedDeck.SequenceEqual(decks[side]))
      throw new System.InvalidOperationException("Malformed recipe changed draft");
     CheckDeckSearch();
     CheckDeckPreview();
     if(page!="Edit"||!CardImage(pick)||CardImage(pick)==Texture2D.whiteTexture){
      Debug.LogError("Deck art missing");return;
     }
     var pane=root.Find("DeckPrint");
     var full=pane?pane.Find("ArtMask"):null;
     var body=full?full.Find("PrintedFace/Effects/Body"):null;
     if(!full||!LiveArtReady(pane)||!full.transform.Find("PrintedFace/Filigree")||
        !body||!body.gameObject.activeInHierarchy){
      Debug.LogError("Missing visible print layers");return;
     }
     var first=root.GetComponentsInChildren<Button>().FirstOrDefault(button=>{
      if(!button.name.StartsWith("Deck "))return false;
      int index=System.Array.FindIndex(db.cards,row=>row.code==button.name.Substring(5));
      return index>=0&&decks[side][index]>1;
     });
     if(!first){Debug.LogError("No repeated starter card in grid");return;}
     var original=(int[])decks[side].Clone();
     Debug.Log("SMOKE click "+first.name);
     var pulse=first.GetComponent<Pulse>();
     if(!pulse||pulse.right==null){Debug.LogError("Missing deck right-click");return;}
     int startDeck=deskPage,startPool=shelfPage;
     pulse.right();
     CheckInvalidHover();
     int removed=pick;
     if(decks[side][removed]!=original[removed]-1){Debug.LogError("Right click failed");return;}
     var fromDeck=root.GetComponentsInChildren<Button>().Single(b=>b.name=="Deck "+db.cards[removed].code);
     fromDeck.onClick.Invoke();
     if(deskPage!=startDeck||shelfPage!=startPool||!original.SequenceEqual(decks[side])||!root.Find("Quantity/+")){
      Debug.LogError("Deck mouse edits did not round trip");return;
     }
     int chosen=pick;
     var inline=root.Find("Active Deck/Quantity");
     var readout=root.Find("Active Deck/Card readout");
     if(!inline||!inline.Find("+")||!inline.Find("-")||!readout||
        !readout.GetComponent<Text>().text.Contains(db.cards[chosen].code)||
        inline.Find("+").GetComponent<Button>().IsInteractable()!=MayChange(chosen,1))
      throw new System.InvalidOperationException("Inline deck controls do not match selected card");
     var minus=root.Find("Quantity/-");
     if(!minus||!minus.GetComponent<Button>()||!minus.GetComponent<Button>().IsInteractable()){
      Debug.LogError("Minus unavailable for "+db.cards[chosen].code);return;
     }
     Debug.Log("SMOKE click minus "+db.cards[chosen].code);
     minus.GetComponent<Button>().onClick.Invoke();
     if(decks[side][chosen]!=original[chosen]-1){Debug.LogError("Minus failed");return;}
     var plus=root.Find("Active Deck/Quantity/+");
     if(!plus||!plus.GetComponent<Button>().IsInteractable()){Debug.LogError("Missing plus");return;}
     Debug.Log("SMOKE click plus "+db.cards[chosen].code);
     plus.GetComponent<Button>().onClick.Invoke();
     if(!original.SequenceEqual(decks[side])){Debug.LogError("Plus failed");return;}
     UndoEdit();UndoEdit();
     if(!original.SequenceEqual(decks[side])){Debug.LogError("Quantity undo failed");return;}
     ClickTest("DETAILS");phase=27;break;
    case 27:
     var inspector=modal.Find("InspectorCardView");
     if(!inspector||!inspector.Find("ArtMask/PrintedFace/Effects/Body")||!LiveArtReady(inspector)){
      Debug.LogError("Missing readable card details");return;
     }
     modal.GetComponentsInChildren<Button>().Single(b=>b.name=="VIEW ORIGINAL PRINT").onClick.Invoke();
     if(!modal||!modal.Find("Print viewport"))throw new System.InvalidOperationException("Original print not opened");
     Back();
     if(!modal||!modal.Find("InspectorCardView")||page!="Edit")throw new System.InvalidOperationException("Print lost inspector");
     var backButton=modal.Find("BACK").GetComponent<Button>();
     backButton.onClick.Invoke();
     if(modal||detailView)throw new System.InvalidOperationException("Inspector BACK failed");
     ClickTest("RAILS");break;
    case 28:
     var rails=root.GetComponentsInChildren<CardRail>();
     if(!classic||rails.Length!=2||rails.Any(row=>row.ids==null||row.ids.Length==0||
         row.slots.Count(slot=>slot&&slot.gameObject.activeInHierarchy)!=Mathf.Min(7,row.ids.Length)||
         !row.slots[3].Find("Quantity/+")||!row.slots[3].Find("Quantity/-"))){
      Debug.LogError("Deck carousel missing cards or centered quantity controls");return;
     }
     ClickTest("GRID");break;
    case 29:
     ClickTest("TEST HAND");phase=21;break;
    case 21: ClickTest("REDRAW");break;
    case 22: Close();ClickTest("DECK STYLE");break;
    case 23: ClickTest("PLAYMATS");break;
    case 24:
     if(!modal||!backgroundFrame||!backgroundFrame.IsCreated()){Debug.LogError("Deck preview unavailable");return;}
     Close();ClickTest("SIGNATURE PREVIEW");break;
    case 25: ClickTest("REPLAY");break;
    case 26: Close();Open("Main");phase=3;frames=0;break;
    case 3:
     if(page!="Main"||!surface.enabled){Debug.LogError("Main or live shader unavailable");return;}
     ClickTest("FREE BATTLE");break;
    case 4: ClickTest("START BATTLE");phase=50;break;
    case 50:
     CheckBattleExtras();CheckPauseLayers();CheckOpening();phase=51;frames=0;break;
    case 51:
     if(Time.unscaledTime<duckUntil+.65f)return;
     if(!MixRecovered()){
      if(Time.unscaledTime>duckUntil+2f)Debug.LogError("Life break mix failed to recover");
      return;
     }
     phase=5;frames=0;break;
    case 5:
     if(page=="Result"){
      previousMatch=duel;
      Debug.Log(won?"SMOKE victory":"SMOKE defeat");
      ClickTest("REMATCH");break;
     }
     if(page!="Battle"){Debug.LogError("Unexpected page "+page);return;}
     if(duel.over||duel.window==4||duel.Actor==duel.bot){BotTick();return;}
     ClubBot.Act(duel);Refresh();break;
    case 6:
     if(page!="Battle"||duel==previousMatch||duel.over){Debug.LogError("Rematch failed");return;}
     CheckSettledTable();
     if(gateVeil||gatePlaying||projectionLayer||skipScene||choosing||modal||
        responseBadge||detailView||timelineOpen||HandDrag.DragActive||fragmentCount!=0||effects.HasShots||signatures.HasCues||
        undoCost!=null||combatOverlays.Count>0||duckUntil>Time.unscaledTime||!heads[0]||!heads[1])
      throw new System.InvalidOperationException("Rematch retained a cinematic, pending action or stale HUD");
     var demo=files.Json<MatchLog>("replay/Demo.json");
     if(demo?.frames==null||demo.version!=2||demo.frames.Count<2){Debug.LogError("Invalid demo");return;}
     lastEnemy=enemy;enemy=demo.rival;ClearEffects();viewing=demo;
     frameIndex=0;playing=false;replaySpeed=1;offset=0;Jump(0);
     phase++;frames=0;break;
    case 7: CheckReplayTransport();Jump(1);phase++;frames=0;break;
    case 8:
     if(frameIndex!=1||viewing==null){Debug.LogError("Replay failed");return;}
     ExitReplay();phase++;frames=0;break;
    case 9: ClickTest("CUSTOMIZATION");break;
    case 10:
     for(int i=0;i<bank.Length;i++)
      if(!bank[i]||bank[i].length<.08f||bank[i].channels!=1){Debug.LogError("Invalid SFX "+(ClubCue)i);return;}
     if(bank.Distinct().Count()!=bank.Length){Debug.LogError("Duplicate audio clips");return;}
     if(page!="Customization"){Debug.LogError("Customization failed");return;}
     CheckDisplayGuard();ClickTest("SOUND TEST");phase=30;break;
    case 30:
     foreach(string key in new[]{"HOVER","CLICK","DRAW","PLACE","CORE","FLASH","BP CLASH","SPIRIT BREAK","LIFE BREAK"})
      ClickTest(key);
     phase=31;break;
    case 31:
     Close();Open("Main");phase=11;frames=0;break;
    case 11: ClickTest("CARD SHOP");break;
    case 12: CheckDuplicateRefund();ClickTest("x1   /   300 G");break;
    case 13: ClickTest("TEAR OPEN");break;
    case 14:
     if(!root.GetComponentsInChildren<Button>().Any(b=>b.name=="REVEAL ALL"))return;
     ClickTest("REVEAL ALL");break;
    case 15: ClickTest("DONE");break;
    case 16: foilGallery=false;galleryMode=0;ClickTest("COLLECTION");phase=40;break;
    case 40: ClickTest("NORMAL");break;
    case 41:
     if(!foilGallery||!modal){Debug.LogError("Foil filter failed");return;}
     CheckGalleryLayout();
     Close();phase=55;StartCoroutine(CheckRcCycles());break;
    case 55:return;
    case 42:
     if(profiles==null||profiles.Length!=6){Debug.LogError("League profiles missing");return;}
     // Replay released the active duel. Reuse the completed match for the partner result UI.
     duel=previousMatch;
     relayLead=side;relayPartner=(side+1)%decks.Length;side=relayPartner;relayLeg=2;
     Open("Result");phase=43;frames=0;break;
    case 43: ClickTest("EDIT DECK");break;
    case 44:
     if(page!="Edit"||relayLeg!=0||side!=relayLead||draftKey!=Key()||pick!=Key()){
      Debug.LogError("Partner deck leaked into lead editor");return;
     }
     duel=null;
     Open("Story");phase=17;frames=0;break;
    case 17: ClickTest("BATTLE SUKI QUIZ");break;
    case 18:
     var item=files.Json<Challenges>("Puzzle/CardEffect/Challenges.json");
     if(item?.challenges==null||item.challenges.Length!=12||item.lessons?.Length!=4){Debug.LogError("Training data missing");return;}
     StartQuiz(item.challenges[0]);phase++;frames=0;break;
    case 19:
     Choose(duel.me.field.Single());
     phase=52;frames=0;break;
    case 52:
     if(focus!=duel.me.field.Single()||!LiveArtReady(root.Find("Inspection/InspectorCardView"))){
      Debug.LogError("Field inspection lost its selected Spirit or artwork");return;
     }
     ClickTest("GLOSSARY");break;
    case 53:
     if(!showTerms||focus!=duel.me.field.Single()){
      Debug.LogError("Glossary lost field selection");return;
     }
     ClickTest("CLOSE");
     if(root.Find("Inspection")||focus!=null||showTerms){
      Debug.LogError("Field inspection failed to dismiss");return;
     }
     break;
    case 54: ClickTest("RESET");phase=20;break;
    case 20:
     if(quiz==null||duel.me.field.Count!=1||duel.bot.life!=1){Debug.LogError("Quiz reset failed");return;}
     var practice=files.Json<Challenges>("Puzzle/CardEffect/Challenges.json");
     foreach(var exercise in new[]{practice.lessons[0],practice.lessons[3]}){
      StartQuiz(exercise);
      var card=duel.me.hand.Single();
      AskEffect(card,duel.flash);
      if(!modal||!modal.GetComponentsInChildren<Button>().Any(b=>b.name=="CONFIRM")){
       Debug.LogError("Practice payment missing "+exercise.key);return;
      }
      if(exercise.key=="pay")CheckPaymentGuard(card);
      CancelPayment();Close();
     }
     Canvas.ForceUpdateCanvases();
     CheckGuardedZoom(practice.lessons.Single(itemRow=>itemRow.key=="window"));
     phase=56;frames=0;break;
    case 56:
     BeginLiveReaderCheck();phase=57;frames=0;break;
    case 57:
     if(!CheckLiveReaderTick())return;
     phase=58;frames=0;StartCoroutine(ReviewMore());return;
    case 58:return;
    case 59:
     var elapsed=Time.realtimeSinceStartup-startedSmoke;
     Debug.Log("CLUB_SMOKE_AVG_FPS "+((Time.frameCount-startFrame)/elapsed).ToString("F2",System.Globalization.CultureInfo.InvariantCulture));
     // Editor exit is deferred. Phase 21 belongs to Test Hand, not shutdown.
     if(smokeFailed)return;
     smokePassed=true;
     Debug.Log("CLUB_SMOKE_PASS");
     Application.Quit(0);return;
   }
  }
 }
}
