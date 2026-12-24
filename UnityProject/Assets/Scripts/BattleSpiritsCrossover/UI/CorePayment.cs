using UnityEngine.UI;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
namespace BattleSpiritsCrossover {
 // One reusable UI mesh for every flight. The pool holds the maximum of
 // 48 simultaneous transfers with 32 samples each.
 [RequireComponent(typeof(CanvasRenderer))]
 public sealed class CoreSparkCloud:MaskableGraphic {
  struct Spark {public Vector2 center;public float radius;public Color32 tint;}
  readonly Spark[] sparks=new Spark[48*32];
  int count;
  public Texture sprite;
  public override Texture mainTexture=>sprite;
  public void BeginFrame(){count=0;}
  public void Add(Vector2 at,float radius,Color color){
   if(count>=sparks.Length)return;
   sparks[count++]=new Spark{center=new Vector2(at.x-800,450-at.y),radius=radius,tint=color};
  }
  public void Present(){
   if(enabled!=(count>0))enabled=count>0;
   if(count>0)SetVerticesDirty();
  }
  protected override void OnPopulateMesh(VertexHelper vh){
   vh.Clear();
   for(int j=0;j<count;j++){
    var s=sparks[j];float r=s.radius;
    int k=vh.currentVertCount;
    vh.AddVert(s.center+new Vector2(-r,-r),s.tint,Vector2.zero);
    vh.AddVert(s.center+new Vector2(-r,r),s.tint,Vector2.up);
    vh.AddVert(s.center+new Vector2(r,r),s.tint,Vector2.one);
    vh.AddVert(s.center+new Vector2(r,-r),s.tint,Vector2.right);
    vh.AddTriangle(k,k+1,k+2);vh.AddTriangle(k,k+2,k+3);
   }
  }
 }
 public sealed partial class Arena {
  bool skipClub,choosing;
  // Only the pure duel action can be retried. Never replay animation or bot UI callbacks.
  void ResolveInput(System.Action operation,System.Action finished){
   var owner=duel;
   if(owner==null||owner.PendingChoice||choosing)return;
   CaptureEnemyBefore();ResetFieldEvents();
   var command=owner.Interactive(operation);
   // Only the unattended CPU match has no operator to answer nested prompts.
   if(smoke&&phase==5){
    for(int answers=0;!command.Done;answers++){
     if(answers>=256)throw new System.InvalidOperationException("Smoke match exceeded 256 nested decisions");
     var request=command.Prompt;
     CaptureEnemyBefore();ResetFieldEvents();
     if(!command.Answer(request.cards.Take(request.max).ToArray()))
      throw new System.InvalidOperationException("Invalid smoke match choice: "+request.title);
    }
   }
   // Only the live options in this timing frame count. Preserve parent frames
   // across nested decisions, never count redraws, pages or target selections.
   var frames=new List<(Duel.Decision prompt,int step)>();
   void Show(){
    if(owner!=duel||page!="Battle")return;
    if(command.Done){choosing=false;ShowEnemyAfter();finished();return;}
    PendingStamps();
    // The transaction owns priority while the reader is up. Resume this exact
    // prompt once, before counting its trigger frame or creating any controls.
    if(DeferForReader(Show))return;
    choosing=true;
    var request=command.Prompt;
    int step=0;
    if(request.trigger){
     int parent=frames.FindLastIndex(frame=>frame.prompt.title==request.title&&
      frame.prompt.cards.Intersect(request.cards).Any());
     if(parent>=0){
      step=frames[parent].step;
      frames.RemoveRange(parent,frames.Count-parent);
     }
     frames.Add((request,++step));
    }
    var selection=new List<Piece>();
    void Submit(){
     if(owner!=duel||page!="Battle"||command.Done||command.Prompt!=request)return;
     Close();
     CaptureEnemyBefore();ResetFieldEvents();
     if(!command.Answer(selection.ToArray()))throw new System.InvalidOperationException("Invalid effect choice");
     Show();
    }
    if(request.yes!=null){
     Close();var p=Panel();var unit=request.cards[0];
     MediaLabel(p,request.title,800,142,1300,78,Gold);
     Mini(p,unit.id,800,390,224);
     PendingChoiceTag(p,unit,800,248);
     MediaLabel(p,unit.card.title+"   /   "+request.labels[0],800,601,1240,62,White);
     ActionKey(p,request.yes,570,712,410,()=>{selection.Add(unit);Submit();},true);
     ActionKey(p,request.no,1030,712,410,Submit);
    }else SelectCards(request.title,(request.display??request.cards).ToList(),selection,request.max,request.min,0,Submit,request,step);
   }
   Show();
  }
  bool FlashPayable(Piece u)=>duel.flash&&duel.priority==duel.me&&u.card.kind=="Magic"&&duel.me.Affordable(u);
  bool Payable(Piece u)=>!duel.over&&!duel.attack&&duel.active==duel.me&&
    (u.card.kind=="Magic"||duel.me.field.Count<20)&&duel.me.Affordable(u);
  void AskEffect(Piece source,bool quick){
   if(quiz!=null&&(duel.turn!=3||duel.over))return;
   if(!duel.AwaitingPlayer||duel.PendingChoice||!duel.me.hand.Contains(source))return;
   if(!(quick?FlashPayable(source):Payable(source))){Choose(source);return;}
   var pool=duel.me.Candidates(source).ToList();
   if(pool.Count>0){
    var chosen=duel.me.Suggested(source).ToList();
    SelectCards("SUCCESSION    /    Choose EX cards to remove",pool,chosen,source.card.reduce,0,0,()=>{
     if(duel.me.SelectEx(source,chosen))ConfirmCost(source,quick);
    });
   }else ConfirmCost(source,quick);
  }
  void PendingChoiceTag(RectTransform panel,Piece unit,int x,int y){
   if(!fieldVictims.Contains(unit))return;
   Tile(panel,x,y,193,29,new Color(.58f,.032f,.06f,.95f),plate);
   Label(panel,"PENDING DESTROY",x,y,177,27,White,16,true);
  }
  // Keep physical copies separate even when two cards have the same code.
  void SelectCards(string title,List<Piece> pool,List<Piece> chosen,int max,int min,int offset,System.Action done,Duel.Decision request=null,int step=0){
   Close();var p=Panel();
   TargetBanner(p,title);
   if(step>0){
    int total=step-1+request.cards.Length;
    Tile(p,1428,101,211,50,Footer,plate);
    Tile(p,1428,123,188,3,Border);
    int progress=188*step/Mathf.Max(1,total);
    Tile(p,1334+progress/2,123,progress,3,Gold);
    Label(p,"EFFECT "+step+" / "+total,1428,99,192,40,Gold,20,true).name="Trigger progress";
   }
   MediaLabel(p,(request?.trigger==true?"EFFECT ORDER    ":request?.ordered==true?"DRAW ORDER    ":"SELECTED    ")+chosen.Count+" / "+max+"      PAGE    "+(1+offset/6)+" / "+((pool.Count+5)/6),800,196,920,54,Teal);
   void Redraw(int first)=>SelectCards(title,pool,chosen,max,min,first,done,request,step);
   for(int i=offset;i<Mathf.Min(offset+6,pool.Count);i++){
    int x=800+(i-offset)*232-(Mathf.Min(6,pool.Count-offset)-1)*116;
    var unit=pool[i];
    bool on=chosen.Contains(unit);
    bool legal=request==null||request.cards.Contains(unit);
    void Toggle(){
     if(!legal||!p||modal!=p)return;
     if(!chosen.Remove(unit)){
      if(max==1)chosen.Clear();
      if(chosen.Count<max)chosen.Add(unit);
     }
     Redraw(offset);
    }
    if(legal)Tile(p,x,391,202,288,on?Gold:Border);
    var face=Face(p,unit.id,U("TargetPicker/Face"),false,legal?(System.Action)Toggle:null);
    if(!legal){
     var locked=EnsureUI<CanvasGroup>(face);
     locked.alpha=.38f;locked.blocksRaycasts=locked.interactable=false;
    }
    PlaceUI(face,x,391,196,282);
    if(request!=null)PendingChoiceTag(p,unit,x,261);
    string side=duel.bot.field.Contains(unit)?"FOE":duel.me.field.Contains(unit)?"ALLY":duel.me.hand.Contains(unit)?"HAND":"TRASH";
    if(request!=null)side=request.labels[i];
    else if(side=="ALLY"||side=="FOE"){
     var owner=side=="ALLY"?duel.me:duel.bot;
     side+=" #"+(owner.field.IndexOf(unit)+1)+"   "+unit.cores+"C"+(owner.soulHost==unit?" (S)":"");
    }else if(side=="TRASH")side+=" #"+(duel.me.trash.IndexOf(unit)+1);
    MediaLabel(p,side+(request?.trigger==true?"\n":"   ")+unit.card.title,x,574,211,70,White);
    if(!legal)MediaLabel(p,"INELIGIBLE",x,655,196,48,Color.gray);
    else ActionKey(p,on?"#"+(chosen.IndexOf(unit)+1)+"   UNDO":"CHOOSE",x,655,200,Toggle,on);
   }
   if(offset>0)ActionKey(p,"PREVIOUS",320,759,260,()=>Redraw(offset-6));
   if(offset+6<pool.Count)ActionKey(p,"NEXT",1280,759,260,()=>Redraw(offset+6));
   if(chosen.Count>=min)ActionKey(p,chosen.Count==0&&max>0?"SKIP":request?.trigger==true?"RESOLVE NEXT":"DONE",800,759,382,()=>{if(p&&modal==p)done();},true);
  }
  void PickOne(string title,IEnumerable<Piece> pool,System.Action<Piece> done){
   var chosen=new List<Piece>();
   SelectCards(title,pool.ToList(),chosen,1,1,0,()=>{Close();done(chosen[0]);});
  }
  void CoreOptions(Piece unit){
   if(!duel.me.soul){duel.Core(unit,1);Refresh();return;}
   var p=Panel();
   MediaLabel(p,"PLACE CORE    /    "+unit.card.title,800,300,1100,62,Gold);
   if(duel.me.reserve>1)ActionKey(p,"NORMAL CORE",800,426,460,()=>{Close();duel.Core(unit,1);Refresh();});
   ActionKey(p,unit.card.releaseLv2?"SOUL CORE    /    LV2":"SOUL CORE",800,538,460,()=>{Close();duel.PlaceSoul(unit);Refresh();},true);
  }
  System.Action undoCost;
  void ConfirmCost(Piece u,bool quick){
   var me=duel.me;
   var take=new int[me.field.Count];
   var mode=SoulUse.Keep;
   int place=u.card.Minimum;
   if((me.soul||me.soulHost!=null)&&me.Price(u,mode)+place>=me.Available)
    mode=me.Price(u,mode)>0?SoulUse.Pay:SoulUse.Place;
   // Practice recommends reserve-only payments. Require an explicit
   // decision on any suggested Soul use before staging the transaction.
   if(quiz!=null)mode=quiz.Suggest(me,u);
   bool acknowledgeSoul=mode!=SoulUse.Keep;
   bool Depletes(int i){
    var v=me.field[i];
    return v.cores-take[i]-(me.soulHost==v&&mode!=SoulUse.Keep?1:0)<v.card.Minimum;
   }
   void Draw(int offset){
    Close();var p=Panel();
    int fee=me.Price(u,mode);
    int taken=take.Sum();
    int remaining=fee+place-taken-(mode==SoulUse.Keep?0:1);
    int regular=me.reserve-(me.soul?1:0);
    bool legal=remaining>=0&&remaining<=regular&&(mode!=SoulUse.Pay||fee>0)&&(mode!=SoulUse.Place||place>0);
    MediaLabel(p,u.card.title,800,94,1260,64,Gold);
    string bonus=u.card.inherit?"   EX "+me.ExCount(u):"";
    if(u.skill=="ritenia")bonus+="   /   MAX "+me.RiteniaLimit(u)+" BP";
    MediaLabel(p,"COST "+u.card.cost+" > "+fee+"    PLACE "+place+bonus,800,159,1240,48,White);
    Glass(p,800,213,1032,46);
    bool safe=legal&&taken==0&&mode==SoulUse.Keep;
    Tile(p,291,213,4,40,safe?Teal:legal?Border:Red);
    Tile(p,704,213,1,26,Border);
    Tile(p,895,213,1,26,Border);
    Label(p,"RESERVE   "+Mathf.Clamp(remaining,0,regular)+" / "+regular+"   NORMAL",496,213,397,39,safe?Teal:White,18,true).name="Core budget";
    Label(p,"FIELD   "+taken,798,213,170,39,taken>0?Gold:White,18,true);
    // Compare requested normal cores with the reserve, separately from Soul use.
    Tile(p,496,234,374,4,Border);
    if(regular>0&&remaining>0){
     int used=Mathf.Max(1,374*Mathf.Min(remaining,regular)/regular);
     Tile(p,309+used/2,234,used,4,remaining>regular?Red:Teal);
    }
    string advice=remaining<0?"RETURN "+(-remaining)+" EXCESS":remaining>regular?"NEED "+(remaining-regular)+" MORE":!legal?"ADJUST SOUL":safe?"RESERVE ONLY":acknowledgeSoul?"REVIEW SOUL CORE":mode!=SoulUse.Keep?"SOUL SELECTED":"FIELD PAYMENT";
    Label(p,advice,1095,213,372,39,!legal?Red:safe?Teal:mode==SoulUse.Keep?Sky:Gold,17,true);
    if(me.soul||me.soulHost!=null){
     string host=me.soul?"RESERVE":"FIELD #"+(me.field.IndexOf(me.soulHost)+1);
     Tile(p,325,286,330,45,Footer);
     Tile(p,164,286,4,45,mode==SoulUse.Keep?Border:Gold);
     Label(p,"SOUL CORE   /   "+host,325,286,315,45,mode==SoulUse.Keep?White:Gold,18,true);
     void Mode(string name,int x,SoulUse value)=>ActionKey(p,name,x,286,268,()=>{mode=value;acknowledgeSoul=false;Draw(offset);},mode==value);
     Mode("KEEP",655,SoulUse.Keep);
     if(me.Price(u,SoulUse.Pay)>0)Mode("PAY COST",953,SoulUse.Pay);
     if(u.card.kind!="Magic")Mode("PLACE",1251,SoulUse.Place);
    }
    if(u.card.kind!="Magic"){
     if(place>u.card.Minimum)ActionKey(p,"- PLACE",542,359,228,()=>{place--;Draw(offset);});
     MediaLabel(p,"ON CARD   "+place,800,359,230,52,White);
     if(place<me.Available)ActionKey(p,"+ PLACE",1058,359,228,()=>{place++;Draw(offset);});
    }
    int count=Mathf.Min(4,me.field.Count-offset);
    for(int j=0;j<count;j++){
     int i=offset+j;var v=me.field[i];int x=800+(2*j-count+1)*170;
     int available=v.cores-(me.soulHost==v?1:0);
     bool depleted=Depletes(i);
     if(depleted)Tile(p,x,483,106,152,Red);
     Mini(p,v.id,x,483,100);
     MediaLabel(p,"#"+(i+1)+"  "+v.card.title,x,581,320,54,White);
     if(depleted)Tile(p,x,630,310,35,new Color(.23f,.025f,.055f,.96f));
     var state=Label(p,"TAKE "+take[i]+" / "+available+(depleted?"   LAST CORE":""),x,630,316,44,depleted?Red:Teal,17,true);
     state.name="Core source "+i;
     if(depleted)StartCoroutine(Blink(state));
     if(take[i]>0)ActionKey(p,"-",x-64,691,115,()=>{take[i]--;Draw(offset);});
     if(take[i]<available)ActionKey(p,"+",x+64,691,115,()=>{take[i]++;Draw(offset);});
    }
    if(me.field.Count>4)Label(p,"FIELD   "+(offset/4+1)+" / "+((me.field.Count+3)/4),800,398,280,20,Teal,14,true);
    if(offset>0)ActionKey(p,"PREVIOUS",270,777,244,()=>Draw(offset-4));
    if(offset+4<me.field.Count)ActionKey(p,"NEXT",1300,777,244,()=>Draw(offset+4));
    var lost=Enumerable.Range(0,me.field.Count).Where(Depletes).Select(i=>"#"+(i+1)).ToArray();
    string soul=mode==SoulUse.Keep?"KEEP SOUL":mode==SoulUse.Pay?"PAY WITH SOUL CORE":"PLACE SOUL CORE";
    if(lost.Length>0){
     Tile(p,763,844,1110,43,Footer);
     Tile(p,211,844,4,43,Red);
     Tile(p,910,844,1,29,Border);
     var warning=Label(p,"DEPLETES   "+string.Join(", ",lost)+"   >   TO TRASH",560,844,675,43,Red,17,true);
     Label(p,soul,1114,844,388,43,mode==SoulUse.Keep?White:Gold,17,true);
     warning.name="Core loss warning";
     StartCoroutine(Blink(warning));
    }else if(mode!=SoulUse.Keep)Label(p,(acknowledgeSoul?"REVIEW   /   ":"")+soul,800,844,740,43,Gold,17,true);
    if(acknowledgeSoul&&legal)Label(p,"SOUL CONFIRMATION REQUIRED",800,732,540,26,Gold,15,true).name="Soul confirmation";
    if(legal)ActionKey(p,"CONFIRM",800,777,390,()=>{
     if(acknowledgeSoul){
      acknowledgeSoul=false;
      Close();var confirm=Panel();
      Heading(confirm,soul+"?",800,337,760);
      Label(confirm,lost.Length==0?u.card.title:"Send to Trash   "+string.Join(", ",lost),800,415,1180,55,lost.Length==0?White:Red,20,true);
      ActionKey(confirm,"REVIEW",547,530,380,()=>{acknowledgeSoul=true;Draw(offset);});
      ActionKey(confirm,soul,1053,530,470,Commit,true);
      return;
     }
     Commit();
    },true);
    else ActionKey(p,"RESET",800,777,390,()=>ConfirmCost(u,quick));
    void Commit(){
     if(page!="Battle"||duel==null||duel.me!=me||!duel.AwaitingPlayer||duel.PendingChoice||choosing||undoCost!=null||!me.hand.Contains(u))return;
     if(!me.StageCost(u,take,place,mode,out var rollback))return;
     undoCost=rollback;
     Close();skipClub=false;SelectEffect(u,quick);
    }
   }
   Draw(0);
  }
  void SelectEffect(Piece u,bool quick){
    var pool=quick?null:duel.GroupPool(u);
    if(pool!=null&&pool.Count>0){
     var chosen=new List<Piece>();
     int limit=u.skill=="genm"||u.skill=="nest"?2:3;
     int required=u.skill=="despair"?Mathf.Min(3,pool.Count):0;
     string purpose=u.skill=="genm"?"Return to deck bottom in selection order":u.skill=="nest"?"+3000 BP this turn":"Return one core per Spirit";
     SelectCards(purpose,pool,chosen,limit,required,0,()=>ApplyEffect(u,false,null,chosen.ToArray()));return;
    }
    if(u.skill=="shark"){
     Close();var panel=Panel();
     MediaLabel(panel,"PLACE THE CORE FROM THE VOID",800,315,1100,62,Gold);
     ActionKey(panel,"ON THIS SPIRIT",800,435,450,()=>ApplyEffect(u,false,u),true);
     ActionKey(panel,"IN RESERVE",800,545,450,()=>ApplyEffect(u,false,null));return;
    }
    if(u.skill=="storm"){ApplyEffect(u,quick,null);return;}
    var choices=duel.Choices(u,quick);
    if(duel.me.keepSoul&&u.skill=="lum")choices.RemoveAll(x=>duel.bot.BP(x)>3000);
    if(u.skill=="aster"){
     Close();var panel=Panel();
     ActionKey(panel,"REVEAL THREE",800,403,452,()=>ApplyEffect(u,false,null),true);
     ActionKey(panel,"SKIP REVEAL",800,503,452,()=>{skipClub=true;ApplyEffect(u,false,null);});return;
    }
    bool optional=!quick&&(u.skill=="revive"||u.skill=="rush"||duel.clubPlus&&!string.IsNullOrEmpty(u.card.clubSkill))&&choices.Count>0;
    if(choices.Count>1||optional){TargetPage(u,quick,choices,0);return;}
    ApplyEffect(u,quick,choices.Count==1?choices[0]:null);
  }
  void CancelPayment(){
   var rollback=undoCost;undoCost=null;skipClub=false;
   rollback?.Invoke();
   duel?.me?.ClearEx();
  }

  // A board rebuild replaces the HUD, but the balances belong to the duel.
  // Compare committed values only. Never mutate Piece to preview a level.
  sealed class CoreSeat {
   public Piece piece;
   public Text label,level;
   public RawImage gem;
   public Vector2 at,prior;
   public int count,next,delta,pending,waiting;
   public bool soul,nextSoul,pendingSoul,waitingSoul,spent,reserve;
   public Vector2 Socket(Vector2 pos,bool gold)=>gold&&reserve?new Vector2(152,pos.y):pos;
   public void ClearFlights(){
    pending=waiting=0;pendingSoul=waitingSoul=false;
   }
   public void Read(int total,bool gold){
    next=total;nextSoul=gold;
    delta=next-count+(soul?1:0)-(gold?1:0);
   }
   public bool Changed=>count!=next||soul!=nextSoul;
   public void Commit(){
    count=next;soul=nextSoul;prior=at;
   }
  }
  sealed class CoreLedger {
   public readonly CoreSeat reserve=new CoreSeat{reserve=true},spent=new CoreSeat{spent=true};
   public readonly List<CoreSeat> seats=new List<CoreSeat>(48);
   public int life;
   public CoreLedger(){seats.Add(spent);seats.Add(reserve);}
   public void Reset(bool top,bool clear){
    if(clear){
     seats.RemoveRange(2,seats.Count-2);
     reserve.ClearFlights();spent.ClearFlights();
    }
    reserve.at=new Vector2(111,top?70:810);
    spent.at=new Vector2(1548,top?110:610);
    for(int i=2;i<seats.Count;i++){
     var s=seats[i];
     s.label=s.level=null;s.gem=null;s.Read(0,false);
    }
   }
  }
  enum CoreBeat { Now,Gain,Sweep }
  struct CoreArc {
   public RawImage icon,halo,trail,glint;
   public CoreSeat target,source;
   public Vector2 start;
   public float age,span;
   public bool gold,landed;
   public CoreBeat beat;
  }
  readonly CoreLedger nearCores=new CoreLedger(),farCores=new CoreLedger();
  readonly List<CoreSeat> coreRows=new List<CoreSeat>(80);
  // One shared crest per receiving card, never one label per token.
  struct UpgradeCrest {
   public RawImage edge,arrow;
   public Piece piece;
   public float age;
  }
  readonly UpgradeCrest[] upgrades=new UpgradeCrest[8];
  readonly CoreArc[] coreArcs=new CoreArc[48];
  string[] coreDigits=new string[128],spentDigits=new string[128];
  Texture2D soulFacet;
  CoreSparkCloud coreSparks;
  Duel coreOwner;
  int arcCount,coreTurn,coreGeneration;
  CoreLedger CoreBank(Player p)=>p==duel.me?nearCores:farCores;
  void StartCoreBoard(){
   bool clear=coreOwner!=duel||viewing!=null;
   if(clear)SettleCores();
   coreRows.Clear();
   nearCores.Reset(false,clear);farCores.Reset(true,clear);
   int needed=1+Mathf.Max(duel.me.stock,duel.bot.stock);
   int first=soulFacet?coreDigits.Length:0;
   if(needed>coreDigits.Length){
    System.Array.Resize(ref coreDigits,needed*2);
    System.Array.Resize(ref spentDigits,needed*2);
   }
   for(int i=first;i<coreDigits.Length;i++){coreDigits[i]=i.ToString();spentDigits[i]="SPENT "+i;}
   if(soulFacet)return;
   soulFacet=Paint(112,112,(u,v)=>{
    float x=u*2-1,y=v*2-1,a=Mathf.Atan2(y,x);
    float d=Mathf.Sqrt(x*x+y*y)*(.977f+.023f*Mathf.Cos(10*a));
    float light=.45f+.27f*(y-x)+.23f*Mathf.Cos(10*a+d*2);
    var c=Color.Lerp(new Color(.24f,.024f,.43f),new Color(1,.14f,.053f),light);
    if(d>.72f)c=Color.Lerp(new Color(.75f,.16f,.01f),new Color(1,.96f,.62f),light+.22f);
    if(d>.92f)c=Ink;
    float fire=Mathf.Abs(x)*1.85f+Mathf.Abs(y);
    c=Color.Lerp(c,new Color(1,.76f,.15f),Mathf.Clamp01((.64f-fire)*12));
    c=Color.Lerp(c,White,Mathf.Clamp01(1-5*(Mathf.Abs(x+.3f)+Mathf.Abs(y-.45f))));
    c.a=Mathf.Clamp01((1-d)*45);return c;
   });
   decodedPrints.Add(soulFacet);
   var star=Paint(72,72,(u,v)=>{
    float x=Mathf.Abs(2*u-1),y=Mathf.Abs(2*v-1);
    float shine=Mathf.Clamp01(1-x-y-24*x*y);
    return new Color(1,1,1,shine);
   });
   decodedPrints.Add(star);
   var spark=Paint(48,48,(u,v)=>{
    float x=2*u-1,y=2*v-1,d=Mathf.Sqrt(x*x+y*y);
    float rim=Mathf.Clamp01(1-d);
    float pin=Mathf.Clamp01(1.8f-7*d);
    return new Color(1,1,1,Mathf.Clamp01(pin+rim*rim*.85f));
   });
   decodedPrints.Add(spark);
   var cloud=new GameObject("Core sparks",typeof(RectTransform),typeof(CanvasRenderer));
   cloud.transform.SetParent(fx,false);
   coreSparks=cloud.AddComponent<CoreSparkCloud>();
   coreSparks.sprite=spark;coreSparks.raycastTarget=false;coreSparks.enabled=false;
   PlaceUI(coreSparks.rectTransform,800,450,1600,900);
   var streak=Paint(128,24,(u,v)=>{
    float width=Mathf.Clamp01(1-Mathf.Abs(2*v-1)/(.12f+.88f*u));
    return new Color(1,1,1,u*width*width);
   });
   decodedPrints.Add(streak);
   var chevron=Paint(96,64,(u,v)=>{
    float d=v-1+Mathf.Abs(u*2-1)*.6f;
    return new Color(1,1,1,Mathf.Clamp01(40*Mathf.Min(-d,d+.35f)));
   });
   decodedPrints.Add(chevron);
   for(int i=0;i<upgrades.Length;i++){
    ref var mark=ref upgrades[i];
    mark.edge=Tile(fx,0,0,100,146,Gold,tileHighlight);
    mark.arrow=Tile(fx,0,0,52,32,Gold,chevron);
    mark.edge.gameObject.SetActive(false);mark.arrow.gameObject.SetActive(false);
   }
   for(int i=0;i<coreArcs.Length;i++){
    ref var arc=ref coreArcs[i];
    arc.trail=Tile(fx,0,0,100,19,White,streak);
    arc.trail.rectTransform.pivot=new Vector2(1,.5f);
    arc.trail.gameObject.SetActive(false);
    var icon=Tile(fx,0,0,30,30,White,coreFacet);
    icon.name="Core in flight";
    var halo=Tile(icon.transform,15,15,54,54,White,glow);
    icon.gameObject.SetActive(false);
    arc.glint=Tile(icon.transform,9,8,32,32,White,star);
    arc.icon=icon;arc.halo=halo;
   }
  }
  CoreSeat CoreField(Player p,Piece u){
   var seats=CoreBank(p).seats;
   CoreSeat found=null;
   for(int i=2;i<seats.Count;i++)if(seats[i].piece==u){found=seats[i];break;}
   if(found==null){found=new CoreSeat{piece=u};seats.Add(found);}
   found.Read(u.cores,p.soulHost==u);
   found.at=locations[u];
   return found;
  }
  // SpiritStand emits the two stat rows in its deferred HUD pass. Capture
  // their actual transform (including the lateral shift on Exhaust).
  void BindCorePill(CoreSeat seat,int first){
   for(int i=root.childCount-1;i>=first;i--){
    var pill=root.GetChild(i);
    if(pill.childCount<5||!pill.GetChild(2).TryGetComponent<Text>(out var lv)||
      !pill.GetChild(3).TryGetComponent<Text>(out var number)||!lv.text.StartsWith("Lv",System.StringComparison.Ordinal))continue;
    seat.label=number;seat.level=lv;seat.gem=pill.GetChild(1).GetComponent<RawImage>();
    var panel=(RectTransform)pill;
    var pos=panel.anchoredPosition+seat.gem.rectTransform.anchoredPosition;
    seat.at=new Vector2(pos.x,-pos.y)-panel.sizeDelta*.5f;
    return;
   }
  }
  static int VisibleCores(CoreSeat s)=>Mathf.Max(0,s.count-s.pending+s.waiting);
  static bool VisibleSoul(CoreSeat s)=>s.waitingSoul||(s.soul&&!s.pendingSoul);
  static int VisibleLevel(CoreSeat s){
   if(s.piece==null)return 0;
   var c=s.piece.card;
   int n=VisibleCores(s);
   return c.HasLv3&&n>=c.lv3Cores?3:n>=c.level||VisibleSoul(s)&&c.releaseLv2?2:1;
  }
  void UpgradeAt(Piece piece,float age=0){
   int slot=-1;
   for(int i=0;i<upgrades.Length;i++){
    if(upgrades[i].piece==piece){slot=i;break;}
    if(slot<0&&upgrades[i].piece==null)slot=i;
   }
   if(slot<0)return;
   ref var mark=ref upgrades[slot];
   mark.age=age;mark.piece=piece;
   mark.edge.gameObject.SetActive(true);mark.arrow.gameObject.SetActive(true);
  }
  static void HideUpgrade(ref UpgradeCrest mark){
   if(mark.piece==null)return;
   mark.piece=null;mark.edge.gameObject.SetActive(false);mark.arrow.gameObject.SetActive(false);
  }
  bool TickUpgrades(float dt){
   bool live=false;
   for(int i=0;i<upgrades.Length;i++){
    ref var mark=ref upgrades[i];
    if(mark.piece==null)continue;
    mark.age+=dt;
    float t=Mathf.Clamp01(mark.age/.32f);
    if(t>=1||!locations.TryGetValue(mark.piece,out var pos)||!seats.TryGetValue(mark.piece,out var seat)){
     HideUpgrade(ref mark);continue;
    }
    live=true;
    float fade=1-t*t;
    var tint=new Color(1,.85f,.23f,fade);
    var edge=mark.edge.rectTransform;
    edge.anchoredPosition=new Vector2(pos.x,-pos.y);
    edge.localRotation=Quaternion.Euler(0,0,seat.angle);
    edge.localScale=Vector3.one*((seat.width+5+4*t)*.01f);
    mark.edge.color=tint;
    float half=seat.width*(mark.piece.exhaustion==1?.5f:.73f);
    mark.arrow.rectTransform.anchoredPosition=new Vector2(pos.x,-pos.y+half-14+19*t);
    mark.arrow.rectTransform.localScale=Vector3.one*Mathf.Min(1,seat.width/65);
    mark.arrow.color=tint;
   }
   return live;
  }
  void PaintBalance(CoreSeat s){
   if(!s.label)return;
   int n=VisibleCores(s);
   s.label.text=s.spent?spentDigits[n]:coreDigits[n];
   if(!s.level)return;
   bool soul=VisibleSoul(s);
   int lv=VisibleLevel(s);
   s.level.text=lv==3?"Lv3":lv==2?"Lv2":"Lv1";
   s.level.color=lv==3?new Color32(255,151,104,255):lv==2?new Color32(255,211,107,255):new Color32(105,220,255,255);
   if(s.gem){s.gem.texture=soul?soulFacet:coreFacet;s.gem.color=White;}
   s.label.color=White;
  }
  void QueueCore(CoreSeat from,Vector2 at,CoreSeat to,bool gold,CoreBeat beat,float delay,float span){
   if(arcCount>=coreArcs.Length)return; // Excess is already reflected by the rules HUD.
   if(arcCount==0)coreSparks.transform.SetAsLastSibling();
   ref var a=ref coreArcs[arcCount++];
   a.start=from==null?at:from.Socket(at,gold);a.source=from;a.target=to;a.gold=gold;a.beat=beat;a.age=-delay;a.span=span;a.landed=false;
   to.pending++;to.pendingSoul|=gold;
   // Outgoing and incoming can overlap (e.g. exchanging Soul for a normal core).
   if(from!=null){from.waiting++;from.waitingSoul|=gold;}
   a.trail.color=gold?new Color(1,.52f,.12f,.77f):new Color(.17f,.87f,1,.72f);
   a.icon.texture=gold?soulFacet:coreFacet;
  }
  void BeginCoreStep(string title){
   CoreBeat beat=title=="CORE STEP"?CoreBeat.Gain:title=="REFRESH STEP"?CoreBeat.Sweep:CoreBeat.Now;
   if(beat==CoreBeat.Now)return;
   for(int i=0;i<arcCount;i++)if(coreArcs[i].beat==beat)coreArcs[i].beat=CoreBeat.Now;
  }
  void ResetCoreMotion()=>SettleCores();
  void SettleCores(){
   if(coreSparks){coreSparks.BeginFrame();coreSparks.Present();}
   for(int i=0;i<upgrades.Length;i++)HideUpgrade(ref upgrades[i]);
   for(int i=0;i<arcCount;i++){
    ref var a=ref coreArcs[i];
    a.icon.gameObject.SetActive(false);
    a.trail.gameObject.SetActive(false);
    if(a.source!=null){a.source.ClearFlights();PaintBalance(a.source);}
    a.target.ClearFlights();PaintBalance(a.target);
    a.source=a.target=null;
   }
   arcCount=0;
  }
  bool ReadCores(Player p){
   var b=CoreBank(p);
   b.reserve.Read(p.reserve,p.soul);b.spent.Read(p.Spent,!p.soul&&p.soulHost==null);
   foreach(var s in b.seats)if(s.Changed)return true;
   return false;
  }
  void RouteCores(Player p,bool animate,bool turn){
   var b=CoreBank(p);
   bool top=p==duel.bot;
   if(animate){
    CoreSeat oldSoul=null,newSoul=null;
    int swept=0,paid=0;
    foreach(var s in b.seats){if(s.soul)oldSoul=s;if(s.nextSoul)newSoul=s;}
    if(oldSoul!=null&&newSoul!=null&&oldSoul!=newSoul){
     bool sweep=turn&&oldSoul==b.spent;
     QueueCore(oldSoul,oldSoul.prior,newSoul,true,sweep?CoreBeat.Sweep:CoreBeat.Now,0,.32f);
     if(sweep)swept++;else paid++;
    }
    // Paid ordinary cores flow to Trash first. A removed host retains its
    // last known position, even when another card now occupies that seat.
    foreach(var dest in b.seats){
     if(dest.delta<=0)continue;
     foreach(var src in b.seats){
      while(dest.delta>0&&src.delta<0){
       bool sweep=turn&&src==b.spent&&dest==b.reserve;
       QueueCore(src,src.prior,dest,false,sweep?CoreBeat.Sweep:CoreBeat.Now,
        sweep?swept++*.05f:paid++*.052f,.32f);
       dest.delta--;src.delta++;
      }
     }
    }
    int life=Mathf.Max(0,b.life-p.life);
    foreach(var dest in b.seats){
     int gain=Mathf.Min(dest.delta,coreArcs.Length);
     for(int j=0;j<gain;j++){
      bool hit=life>0;
      Vector2 origin=hit?Crystal(top,Mathf.Clamp(p.life+--life,0,4)):new Vector2(135,top?157:728);
      QueueCore(null,origin,dest,false,turn&&!hit?CoreBeat.Gain:CoreBeat.Now,j*.05f,.38f);
     }
    }
   }
   b.life=p.life;
   for(int i=b.seats.Count-1;i>=0;i--){
    var s=b.seats[i];s.Commit();PaintBalance(s);
    if(i>=2&&!locations.ContainsKey(s.piece))b.seats.RemoveAt(i);
   }
  }
  void ObserveCoreMotion(){
   if(viewing!=null){coreOwner=null;return;}
   bool fresh=coreOwner!=duel,turn=!fresh&&coreTurn!=duel.turn;
   bool changed=ReadCores(duel.me)|ReadCores(duel.bot);
   if(fresh||changed||turn||coreGeneration!=coreSequence)SettleCores();
   coreGeneration=coreSequence;coreOwner=duel;coreTurn=duel.turn;
   bool animate=!fresh&&changed&&!skipScene&&!ReducedMotion;
   bool steps=turn&&!smoke&&quiz==null&&!duel.over;
   RouteCores(duel.me,animate,steps&&duel.active==duel.me);
   RouteCores(duel.bot,animate,steps&&duel.active==duel.bot);
  }
  void DealOpeningCores(){
   if(duel==null||coreOwner!=duel||ReducedMotion||skipScene)return;
   SettleCores();
   for(int i=0;i<2;i++){
    bool top=i==1;
    var bank=top?farCores:nearCores;
    for(int j=0;j<bank.reserve.count;j++)
     QueueCore(null,new Vector2(135,top?157:728),bank.reserve,bank.reserve.soul&&j==bank.reserve.count-1,CoreBeat.Now,j*.065f,.33f);
    PaintBalance(bank.reserve);
   }
  }
  // The head, streak and particles all use the same eased trajectory.
  static Vector2 CorePoint(Vector2 start,Vector2 end,float t){
   float lift=4*t*(1-t);
   var pos=Vector2.Lerp(start,end,t*t*(3-2*t));
   float dx=end.x-start.x;
   float height=Mathf.Min(115,30+.10f*Mathf.Abs(dx));
   pos.y+=(end.y<195?1:-1)*height*lift;
   pos.x+=lift*Mathf.Clamp(dx*.14f,-32,32);
   return pos;
  }
  // Walk back by distance along the trajectory, independent of frame rate.
  // Short trips get tighter spacing. During impact the wake closes on the socket.
  void TraceCores(Vector2 start,Vector2 end,Vector2 head,float t,float settle,bool gold,int seed){
   float stride=Mathf.Clamp((end-start).magnitude*.03f,8,21);
   int limit=detail==1?16:32;
   if(limit==16)stride*=1.6f;
   float gap=13,depth=0;
   var last=head;
   int index=0;
   for(int k=1;k<=48&&index<limit;k++){
    float u=Mathf.Max(0,t-k/48f);
    var back=CorePoint(start,end,u);
    var delta=back-last;
    float len=delta.magnitude;
    while(len>=gap&&index<limit){
     depth+=gap;
     var tangent=delta/len;
     last+=tangent*gap;
     len-=gap;
     delta=back-last;
     float age=depth/(stride*limit);
     float phase=seed*2.4f+index*4.73f;
     float wave=Mathf.Sin(phase+7*t);
     float spread=(3+17*age)*Mathf.Sin(phase*1.7f)*(1-settle);
     var at=last+new Vector2(-tangent.y,tangent.x)*spread;
     float opacity=Mathf.Clamp01(1-age-settle)*(.84f+.16f*wave);
     if(opacity<=0)return;
     Color hue=gold?new Color(1,.59f,.12f):new Color(.19f,1,.96f);
     hue=Color.Lerp(hue,Color.white,index%4==0?.8f:.12f);
     hue.a=opacity;
     coreSparks.Add(at,(13+5*wave)*(1-.45f*age),hue);
     gap=stride*(1+.26f*wave);
     index++;
    }
    gap-=len;depth+=len;
    if(u<=0)break;
    last=back;
   }
  }
  void TickCoreMotion(){
   if(arcCount==0)return;
   if(coreOwner!=duel||page!="Battle"||viewing!=null||skipScene||coreSequence!=coreGeneration||modal&&!ReadingCard){
    SettleCores();return;
   }
   float dt=Time.unscaledDeltaTime/AIScale;
   coreSparks.BeginFrame();
   bool particles=detail!=0&&effects&&!effects.light;
   bool live=false;
   for(int i=0;i<arcCount;i++){
    ref var a=ref coreArcs[i];
    if(a.beat!=CoreBeat.Now){
     if(FieldBeatRemaining>0){live=true;continue;}
     a.beat=CoreBeat.Now;
    }
    a.age+=dt;
    if(a.age<0){live=true;continue;}
    if(a.source!=null){
     a.source.waiting--;
     if(a.gold)a.source.waitingSoul=false;
     PaintBalance(a.source);a.source=null;
    }
    Vector2 end=a.target.Socket(a.target.at,a.gold);
    float t=Mathf.Clamp01(a.age/a.span);
    if(t>=1&&!a.landed){
     int priorLevel=VisibleLevel(a.target);
     a.landed=true;a.target.pending--;
     if(a.gold)a.target.pendingSoul=false;
     // TickUpgrades advances this frame too. Only carry time past impact.
     if(VisibleLevel(a.target)>priorLevel)UpgradeAt(a.target.piece,a.age-a.span-dt);
     PaintBalance(a.target);TableCue(ClubCue.Core,end.x);
    }
    float settle=Mathf.Clamp01((a.age-a.span)/.105f);
    if(settle>=1){
     if(a.icon.gameObject.activeSelf)a.icon.gameObject.SetActive(false);
     if(a.trail.gameObject.activeSelf)a.trail.gameObject.SetActive(false);
     continue;
    }
    live=true;
    var r=a.icon.rectTransform;
    var trail=a.trail.rectTransform;
    if(!a.icon.gameObject.activeSelf){
     trail.SetAsLastSibling();r.SetAsLastSibling();a.icon.gameObject.SetActive(true);
    }
    float lift=4*t*(1-t),pulse=Mathf.Sin(settle*Mathf.PI);
    var pos=CorePoint(a.start,end,t);
    if(particles)TraceCores(a.start,end,pos,t,settle,a.gold,i);
    r.anchoredPosition=new Vector2(pos.x,-pos.y);
    var wake=pos-CorePoint(a.start,end,Mathf.Max(0,t-.14f));
    float length=Mathf.Min(150,wake.magnitude);
    bool show=!a.landed&&length>5&&detail!=0;
    if(show!=a.trail.gameObject.activeSelf)a.trail.gameObject.SetActive(show);
    if(show){
     trail.anchoredPosition=r.anchoredPosition;
     trail.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(-wake.y,wake.x)*Mathf.Rad2Deg);
     trail.localScale=new Vector3(length*.01f,.64f+.5f*lift,1);
    }
    r.localRotation=Quaternion.Euler(0,0,(a.gold?-1:1)*120*t);
    r.localScale=Vector3.one*(.82f+.46f*lift+.16f*pulse-.62f*settle);
    a.halo.rectTransform.localScale=Vector3.one*(1+1.6f*settle);
    a.glint.rectTransform.localScale=Vector3.one*(.58f+lift+2.5f*pulse);
    a.glint.color=new Color(1,1,1,1-settle);
    a.halo.color=a.gold?new Color(1,.42f,.06f,(.34f+.36f*pulse)*(1-settle)):
     new Color(.1f,.88f,1,(.27f+.32f*pulse)*(1-settle));
    a.icon.color=new Color(1,1,1,1-settle);
   }
   coreSparks.Present();
   if(!TickUpgrades(dt)&&!live)SettleCores();
  }
 }
}
