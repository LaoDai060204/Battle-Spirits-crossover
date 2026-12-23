using System.Linq;
using System.Collections.Generic;
using UnityEngine;
namespace BattleSpiritsCrossover {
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
 }
}
