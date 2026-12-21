using UnityEngine.UI;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace BattleSpiritsCrossover {
 public sealed partial class Arena {
  readonly Dictionary<Piece,Vector2> locations=new Dictionary<Piece,Vector2>();
  bool flipped,showTerms,symbols,hideTray;
  int candidate;
  static readonly Color Silver=new Color(.8f,.86f,.9f,.32f);
  readonly List<System.Action> hudPass=new List<System.Action>();
  readonly List<RectTransform> raisedLayer=new List<RectTransform>();
  readonly List<RectTransform> combatOverlays=new List<RectTransform>();
  void BindFieldHint(Pulse pulse,Piece unit,float x,float y){
   if(!pulse||unit.card.bp<=0||viewing!=null)return;
   bool attack=duel.Actor==duel.me&&duel.CanAttack(unit);
   bool guard=duel.Actor==duel.me&&duel.window==2&&duel.me.field.Contains(unit)&&duel.Ready(unit);
   string posture=attack?"CAN ATTACK":guard?"CAN BLOCK":unit.tired?"EXHAUSTED":"ACTIVE";
   string nextLevel=unit.ToNext>0?"+"+unit.ToNext+" CORE  >  Lv"+(unit.Level+1)+"   "+Mathf.Max(0,unit.NextBP+unit.boost)+" BP":"MAX LEVEL";
   int cx=Mathf.Clamp((int)x,193,1248);
   var tip=Tile(root,cx,(int)y-91,369,34,Footer);
   // Preview the route only during the attack decision, never while a block is resolving.
   AttackPath preview=null;
   if(attack){
    preview=Node(root,"Attack preview",U("Battle/Node_Attack_path")).GetComponent<AttackPath>();
    preview.raycastTarget=false;preview.tracking=true;preview.hue=Teal;
    preview.source=new Vector2(x,y);preview.destination=TargetPoint(null,true);
    preview.gameObject.SetActive(false);
   }
   Tile(tip.transform,3,17,3,26,unit.tired?Border:Teal);
   Label(tip.transform,posture,66,17,114,30,unit.tired?White:Teal,15,true);
   Label(tip.transform,nextLevel,246,17,237,30,White,16,true);
   tip.gameObject.SetActive(false);
   pulse.onHover+=()=>{
    if(!tip||busy||modal||transitioning)return;
    if(preview)preview.gameObject.SetActive(true);
    tip.transform.SetAsLastSibling();tip.gameObject.SetActive(true);
   };
   pulse.leave+=()=>{if(tip)tip.gameObject.SetActive(false);if(preview)preview.gameObject.SetActive(false);};
  }
  System.Collections.IEnumerator DriftDelta(RectTransform item,CanvasGroup group){
   Vector2 origin=item.anchoredPosition;
   for(float t=0;item&&item.gameObject.activeSelf&&t<1;t+=Time.unscaledDeltaTime/.65f){
    item.anchoredPosition=origin+Vector2.up*(34*t*(2-t));
    group.alpha=Mathf.Clamp01((1-t)*3);
    yield return null;
   }
   combatOverlays.Remove(item);
   if(item)Destroy(item.gameObject);
  }
  void CombatDelta(int x,int y,string text,Color tint,int width=136){
   if(smoke||viewing!=null||skipScene)return;
   var tag=Tile(fx,x,y,width,29,Ink).rectTransform;
   tag.name="Combat delta";
   var group=tag.gameObject.AddComponent<CanvasGroup>();
   group.interactable=group.blocksRaycasts=false;
   Label(tag,text,width/2,14,width-5,27,tint,16,true);
   combatOverlays.Add(tag);
   StartCoroutine(DriftDelta(tag,group));
  }
  // Compare against the same immutable snapshot that ObserveBoard updates once per draw.
  void FieldDelta(Piece u,int bp,float x,float y,float gap){
   if(!marks.TryGetValue(u,out var old)||u.card.bp<=0)return;
   int delta=bp-old.bp;
   bool changed=(old.rotation!=0)!=u.tired;
   int width=Mathf.Min(140,(int)gap-3);
   int top=(int)y-48;
   if(delta!=0)CombatDelta((int)x,top,(delta>0?"+":"")+delta+" BP",delta>0?Teal:Red,width);
   if(changed)CombatDelta((int)x,top-(delta==0?0:30),u.tired?"EXHAUSTED":"REFRESHED",u.tired?White:Sky,width);
  }
  void Board(){
   hudPass.Clear();raisedLayer.Clear();
   var d=duel;
   bool mine=d.active==d.me,control=d.Actor==d.me,blocking=control&&d.window==2;
   string step=d.flash?"FLASH "+(d.window==1?"I":"II"):d.window==2?"BLOCK":d.attack?"ATTACK":"MAIN";
   Box(root,U("Battle/Box"),new Color(.105f,.105f,.112f,.48f));
   Img(root,glow,U("Battle/Img_glow"),new Color(.62f,.61f,.58f,.32f));
   var seal=Node(root,"Playmat",U("Battle/Node_Playmat")).gameObject.GetComponent<FieldSigil>();
   seal.raycastTarget=false;seal.style=Look("mat");seal.tint=Silver;seal.quality=detail;
   seal.danger=d.me.life<=2?1:d.bot.life<=2?0:-1;
   var edges=Node(root,"Duel perimeter",U("Battle/Lights")).GetComponent<StageLines>();
   edges.frozen=Get("backgroundQuality",1)==0;edges.enemyTurn=!mine;edges.attacking=d.attack;
   for(int k=0;k<3;k++){
    int y=129+285*k;
    Box(root,U("Battle/Box__2",y:y),Silver);
    foreach(int x in new[]{170,800,1400})Box(root,U("Battle/Box__3",x:x-4,y:y-4),Silver).rectTransform.localRotation=Quaternion.Euler(0,0,45);
   }
   int hidden=Mathf.Min(8,d.bot.hand.Count);
   for(int i=0;i<hidden;i++)
    SleeveIcon(root,704+38*i-19*(hidden-1),33,51,RivalSkin);
   Label(root,"HAND   "+d.bot.hand.Count,924,35,96,36,White,16,true);
   Color turnTone=mine?Teal:Sky;
   Tile(root,1214,28,435,39,Ink,plate);
   Tile(root,1120,47,195,2,turnTone);
   Label(root,(mine?"PLAYER":"ENEMY")+" TURN   "+d.turn,1120,28,192,36,White,19,true);
   Tile(root,1229,28,2,24,Border).rectTransform.localRotation=Quaternion.Euler(0,0,-15);
   Label(root,step,1323,28,165,36,d.flash?Gold:turnTone,19,true);
   Label(root,(d.clubPlus?"CLUB+   /   ":"")+d.log,1191,68,470,39,White,15);
   locations.Clear();
   for(int i=0;i<2;i++){
    var p=i==0?d.bot:d.me;
    SideHud(p,i==0);
    for(int lane=0;lane<2;lane++){
     bool rear=lane==1;
     var row=p.field.Where(v=>(v.card.bp==0)==rear).ToArray();
     float gap=Mathf.Min(205,1200f/Mathf.Max(1,row.Length));
     for(int j=0;j<row.Length;j++){
      Piece u=row[j];
      float x=776+(j-(row.Length-1)*.5f)*gap;
      float y=i==0?(rear?197:337):(rear?628:491);
      locations[u]=new Vector2(x,y);
      int bp=u==d.pending?d.Power:u==d.blocker?d.Defense:p.BP(u);
      bool marked=u==focus||u==d.pending||u==d.blocker||blocking&&p==d.me&&d.Ready(u);
      float w=Mathf.Min(rear?83:92,(gap-9)/1.46f);
      FieldUnit(u,x,y,w,Mathf.Min(188,gap-4),bp,marked);
      FieldDelta(u,bp,x,y,gap);
     }
    }
   }
   if(d.pending!=null&&locations.TryGetValue(d.pending,out var from)){
    var target=TargetPoint(d.blocker,mine);
    var ray=Node(root,"Attack path",U("Battle/Node_Attack_path")).gameObject.GetComponent<AttackPath>();
    ray.raycastTarget=false;ray.source=from;ray.destination=target;ray.hue=mine?Teal:Red;ray.guarded=d.blocker!=null;
   }
   // Field input remains below presentation. Restore stat labels last.
   foreach(var model in raisedLayer){
    var pass=model.GetComponent<CanvasGroup>();
    if(pass)pass.blocksRaycasts=pass.interactable=false;
    model.SetAsLastSibling();
   }
   raisedLayer.Clear();
   foreach(var draw in hudPass)draw();hudPass.Clear();
   if(viewing!=null){HandFan();ReplayControls();return;}
   if(myLife>d.me.life)CombatDelta(1373,733,"-"+(myLife-d.me.life)+" LIFE",Red);
   if(theirLife>d.bot.life)CombatDelta(273,122,"-"+(theirLife-d.bot.life)+" LIFE",Red);
   RecordBoard();ObserveBoard();
   bool prompt=control&&(blocking||d.flash);
   if(!prompt)hideTray=false;
   if(d.flash&&!hideTray){
    Tile(root,800,450,1600,900,new Color(0,0,.04f,.45f));
    string action=control?"YOUR FLASH    /    Select a highlighted card or pass":"OPPONENT FLASH    /    Waiting for a response";
    Tile(root,800,103,746,35,Ink);
    Label(root,action,800,103,725,33,Gold,17,true);
   }
   if(prompt&&!hideTray)Reactions(blocking);
   else HandFan();
   if(focus!=null)InPlayPrint(focus);
   else if(d.pending!=null)EffectPanel();
   PhaseRail(d);
   Commands(control,blocking,prompt);
   if(quiz!=null){
    MediaLabel(root,LessonHint(),800,137,860,42,Gold);
    ActionKey(root,"RESET",1377,140,200,()=>StartQuiz(quiz));
   }
  }
  Vector2 TargetPoint(Piece block,bool mine){
   if(block!=null&&locations.TryGetValue(block,out var pt))return pt;
   return mine?new Vector2(87,43):new Vector2(1171,790);
  }
  readonly RawImage[] lowLifeEdge=new RawImage[2];
  static Vector2 Crystal(bool top,int j)=>new Vector2((top?148:1232)+j*25,top?43:790);
  void SideHud(Player p,bool top){
   int slot=top?1:0,x=top?272:1356,y=top?43:790;
   var edge=Tile(root,x,y,469,64,Border);lowLifeEdge[slot]=edge;
   Tile(root,x,y,466,61,Footer);
   int banner=top?RivalMat:Mathf.Clamp(Look("banner",5),0,11);
   Tile(root,x-231,y,5,62,ThemeColor(banner));
   Color hue=top?Sky:Teal;
   Tile(root,x-185,y,84,58,hue);
   heads[slot]=Tile(root,x-185,y,80,54,White,actors[top?enemy:(viewing?.hero??avatar)]);
   heads[slot].uvRect=new Rect(.285f,.67f,.43f,.29f);
   Label(root,"LIFE",x-74,y-19,109,17,p.life<=2?Red:hue,12,true);
   Tile(root,x-74,y+17,112,1,Border);
   for(int j=0;j<5;j++){
    var pos=Crystal(top,j);bool live=j<p.life;
    var crystal=Tile(root,(int)pos.x,y,16,16,live?White:Border).rectTransform;
    crystal.localRotation=Quaternion.Euler(0,0,45);
    Tile(crystal,8,8,14,14,live?hue:Footer);
    if(live)Tile(crystal,5,6,12,12,White,glow);
   }
   Tile(root,x+6,y,30,30,p.life<=2?Red:hue).rectTransform.localRotation=Quaternion.Euler(0,0,45);
   Tile(root,x+6,y,27,27,Footer).rectTransform.localRotation=Quaternion.Euler(0,0,45);
   Label(root,p.life.ToString(),x+6,y,33,33,p.life<=2?Red:White,22,true);
   Label(root,"RESERVE "+p.reserve+"    SPENT "+p.Spent,x+108,y-12,160,24,White,14,true);
   Label(root,"DECK "+p.deck.Count+"    TRASH "+p.trash.Count+(p.removed.Count>0?"    OUT "+p.removed.Count:""),x+108,y+12,168,25,White,14);
   SoulBadge(p,top);
   int pileX=top?32:1566,pileY=top?131:703;
   if(p.deck.Count>0){
    int shift=top?1:-1;
    Tile(root,pileX+4*shift,pileY+4,43,61,Border);
    Tile(root,pileX+2*shift,pileY+2,43,61,Footer);
    SleeveIcon(root,pileX,pileY,41,top?RivalSkin:Look("skin"));
   }else Glass(root,pileX,pileY,43,61);
   Tile(root,pileX,pileY+24,41,20,Footer);
   Label(root,p.deck.Count.ToString(),pileX,pileY+24,41,21,p.deck.Count==0?Red:White,15,true);
   if(p.trash.Count>0){
    var last=p.trash.Last();
    Mini(root,last.id,top?87:1511,pileY,41,()=>Choose(last));
   }
  }
  void PhaseRail(Duel d){
   int current=d.over?6:d.attack?5:4;
   Glass(root,1515,391,147,292);
   string[] sequence={"START","CORE","DRAW","REFRESH","MAIN","ATTACK","END"};
   for(int i=0;i<sequence.Length;i++){
    int y=274+39*i;
    var tint=i==current?Gold:i<current?new Color(1,1,1,.35f):White;
    if(i==current)Tile(root,1518,y,128,32,new Color(1,.83f,.23f,.10f),plate);
    Label(root,sequence[i],1518,y,132,34,tint,15,i==current);
    if(i<current)Tile(root,1456,y,5,5,new Color(1,1,1,.35f));
    if(i==current)Tile(root,1456,y,8,8,Gold).rectTransform.localRotation=Quaternion.Euler(0,0,45);
    if(i==current)Tile(root,1447,y,3,29,Gold);
   }
  }
  void HandFan(){
   var d=duel;int n=d.me.hand.Count,limit=Mathf.Min(n,8);
   offset=n>8?CardRail.Index(offset,n):0;
   bool inspecting=focus!=null&&viewing==null;
   if(n>8){
    var previous=Btn("<",U("HandFan/Btn"),()=>{offset--;Refresh();});
    if(inspecting)PlaceUI(previous,562,782,38,43);
    Btn(">",U("HandFan/Btn__2"),()=>{offset++;Refresh();});
   }
   if(!inspecting)Txt(root,"HAND   "+n,U("HandFan/Txt_HAND"));
   // Leave room for the previous button when inspection covers its default slot.
   bool compact=inspecting&&n>8;
   float span=compact?300:inspecting?346:422;
   float inc=Mathf.Min(106,span/Mathf.Max(1,limit-1));
   RectTransform picked=null;
   for(int i=0;i<limit;i++){
    var u=d.me.hand[(offset+i)%n];
    float a=i-(limit-1)*.5f;
    float x=(compact?761:inspecting?738:699)+a*inc;
    float y=u==focus?645:695+a*a*1.65f;
    if(viewing==null&&d.Actor==d.me&&(FlashPayable(u)||Payable(u)))Img(root,glow,U("HandFan/Img_glow",x:x-54,y:y-60),Teal);
    var card=Face(root,u.id,U("HandFan/Face",x:x,y:y),false,()=>Choose(u));
    if(viewing==null&&(u.id==Key()||u==focus)){
     var edge=Layer(card,"FrameBorder");edge.color=Gold;
     card.GetComponent<Pulse>().idle=Gold;
     Tile(card,card.rect.width>0?(int)card.rect.width/2:50,3,(int)card.rect.width,5,Gold);
    }
    if(viewing==null&&!smoke){
     var pulse=card.GetComponent<Pulse>();
     int fee=d.me.Quote(u,d.flash).fee;
     string cost="COST "+u.card.cost+"  >  "+fee+(u.card.Minimum>0?"   + "+u.card.Minimum+" CORE":"");
     var hint=Tile(root,Mathf.Max(inspecting?660:120,(int)x+60),(int)y-52,230,33,Footer);
     Tile(hint.transform,115,32,184,1,Teal);
     Label(hint.transform,cost,115,16,224,31,White,16,true);
     hint.gameObject.SetActive(false);
     pulse.onHover+=()=>{if(!hint||busy)return;hint.gameObject.SetActive(true);hint.transform.SetAsLastSibling();};
     pulse.leave+=()=>{if(hint)hint.gameObject.SetActive(false);};
     pulse.liftHand=true;
     pulse.right=()=>{if(!modal&&!busy&&!transitioning)Inspect(u.id);};
     pulse.wheel=step=>{if(!busy&&!modal&&n>8){offset+=step;Refresh();}};
    }
    if(focus==u)picked=card;
    card.localRotation=Quaternion.Euler(0,0,u==focus?0:-a*4);
    bool dealing=Time.unscaledTime-born<.035f&&!smoke;
    if(dealing)StartCoroutine(Deal(card,i*.12f));
    if(viewing!=null)continue;
    var drag=card.GetComponent<HandDrag>();drag.enabled=true;
    drag.zone=root;drag.allowed=()=>!busy&&!transitioning&&(!dealing||Time.unscaledTime-born>.58f)&&modal==null&&d.Actor==d.me;
    drag.drop=direction=>{
     if(direction!=0){if(n>8){offset+=direction;Refresh();}return;}
     AskEffect(u,d.flash);
    };
   }
   if(picked!=null)picked.SetAsLastSibling();
  }
 }
}
