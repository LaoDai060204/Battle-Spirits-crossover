using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace BattleSpiritsCrossover {
 public sealed partial class Arena {
  float duckUntil,freezeUntil,reactionReady;
  readonly float[] expressionUntil=new float[2],confidence=new float[2],pressure=new float[2];
  readonly RawImage[] heads=new RawImage[2],soulHalo=new RawImage[2];
  readonly int[] soulState={-1,-1};
  readonly bool[] charged=new bool[2];
  static readonly int[] rivalSleeves={5,1,2,6,3,4},rivalMats={8,1,4,2,11,7};
  int RivalSkin=>viewing==null&&(league||practiceRound)?rivalSleeves[enemy]:0;
  int RivalMat=>rivalMats[enemy];
  static readonly Color amber=new Color(1,.35f,.07f);
  int gateEpoch;
  bool gatePlaying;
  RawImage gateVeil;
  Vector3 gateHome;
  void ClearGate(){
   if(!gateVeil)return;
   if(surface)surface.rectTransform.localScale=gateHome;
   gateVeil.gameObject.SetActive(false);
   Destroy(gateVeil.gameObject);gateVeil=null;
  }
  void ResetPerformance(){
   gateEpoch++;ClearGate();
   if(gatePlaying){PoseLife(1);if(root)root.localScale=Vector3.one;}
   if(versusLayer){
    versusLayer.gameObject.SetActive(false);Destroy(versusLayer.gameObject);
    versusLayer=null;busy=skipScene=false;
   }
   if(gatePlaying)gatePlaying=busy=skipScene=false;
   // Invalidate even identical mat/quality IDs on back-to-back matches.
   if(inDuel){
    theme=-1;tension=0;
    if(edgeShade)edgeShade.enabled=false;
    if(motes)motes.ResetCloud();
   }
   duckUntil=freezeUntil=reactionReady=0;
   for(int i=0;i<2;i++){
    expressionUntil[i]=confidence[i]=pressure[i]=0;charged[i]=false;lowLifeEdge[i]=null;soulState[i]=-1;heads[i]=soulHalo[i]=null;
   }
  }
  RectTransform pushMat;
  Vector3 pushHome;
  float pushAt;
  void PushField(){
   if(page!="Battle"||modal||gatePlaying||ReducedMotion||!surface||effects.light||detail==0||skipScene||smoke||viewing!=null)return;
   if(!pushMat){pushMat=surface.rectTransform;pushHome=pushMat.localScale;}
   pushAt=Time.unscaledTime;
  }
  void ResetImpulse(){
   if(pushMat)pushMat.localScale=pushHome;
   pushMat=null;
  }
  void SoulBadge(Player player,bool top){
   int i=top?1:0,y=top?70:810;
   int state=player.soul?1:player.soulHost!=null?2:0;
   int x=152;
   var light=Tile(root,x,y,59,59,amber,glow);
   soulHalo[i]=light;
   var gem=Tile(root,x,y,21,21,state==0?Silver:amber);
   gem.rectTransform.localRotation=Quaternion.Euler(0,0,45);
   Tile(root,x,y,12,12,state==0?Ink:Gold).rectTransform.localRotation=gem.rectTransform.localRotation;
   light.enabled=state!=0;
   charged[i]=!top&&state!=0&&player.hand.Any(u=>
    (u.card.SoulMagic&&player.field.Any(v=>v.card.side==u.card.side)||u.card.releaseLv2&&player.soul)
    &&duel.Actor==player&&(duel.flash?FlashPayable(u):Payable(u)));
   if(viewing==null&&soulState[i]>0&&state!=soulState[i]){
    StampAt(DuelEffectLayer.Stamp.Arrival,new Vector2(x,y),5,57);
    Emit(DuelCue.Buff,new Vector2(x,y),amber);
   }
   light.color=new Color(1,.48f,.08f,charged[i]?.95f:.62f);
   soulState[i]=state;
  }
  float SoulScale(int i,float now){
   if(detail==0||!effects||effects.light)return charged[i]?1.18f:.88f;
   return charged[i]?1.18f+.22f*Mathf.Sin(now*6):.90f+.09f*Mathf.Sin(now*3);
  }
  bool OpeningEscape(){
   if(smoke)return false;
#if ENABLE_INPUT_SYSTEM
   var keyboard=UnityEngine.InputSystem.Keyboard.current;
   return keyboard!=null&&keyboard.escapeKey.wasPressedThisFrame;
#else
   return Input.GetKeyDown(KeyCode.Escape);
#endif
  }
  void PerformanceTick(){
   if(page!="Battle"||duel==null)return;
   if(gatePlaying&&OpeningEscape())skipScene=true;
   float now=Time.unscaledTime;
   if(pushMat){
    float elapsed=(now-pushAt)/.18f;
    if(elapsed>=1||modal||gatePlaying){pushMat.localScale=pushHome;pushMat=null;}
    else pushMat.localScale=pushHome*(1+.014f*Mathf.Sin(elapsed*Mathf.PI));
   }
   for(int i=0;i<2;i++){
    if(soulHalo[i])soulHalo[i].rectTransform.localScale=Vector3.one*SoulScale(i,now);
    var portrait=heads[i];if(!portrait)continue;
    bool danger=(i==0?duel.me:duel.bot).life<=2;
    // A key play briefly takes priority even when a player is under pressure.
    float dt=Time.unscaledDeltaTime;
    confidence[i]=Mathf.MoveTowards(confidence[i],now<expressionUntil[i]?1:0,dt*(now<expressionUntil[i]?7:3.5f));
    pressure[i]=Mathf.MoveTowards(pressure[i],danger?1:0,dt*4);
    float accent=Mathf.SmoothStep(0,1,confidence[i]);
    float tense=Mathf.SmoothStep(0,1,pressure[i])*(1-accent);
    float pulse=.65f+.35f*Mathf.Sin(now*Mathf.PI*2/1.5f);
    if(lowLifeEdge[i])lowLifeEdge[i].color=Color.Lerp(Color.Lerp(i==1?new Color(1,.32f,.24f):Teal,Red,tense*pulse),Gold,accent);
    UpdateExpression(portrait,i,accent,tense);
    PortraitBlend.Frame(portrait,detail==0?0:now+i*2,accent,tense);
   }
  }
  void BreakLife(bool mine,bool preview=false){
   var lifeAt=Crystal(!mine,Mathf.Clamp((mine?duel.me:duel.bot).life,0,4));
   StampAt(DuelEffectLayer.Stamp.Crystal,lifeAt,mine?3:0,95);
   Emit(DuelCue.Life,lifeAt,Red);
   if((smoke&&!preview)||viewing!=null)return;
   float now=Time.unscaledTime;
   if(now<freezeUntil)return;
   duckUntil=now+.30f;freezeUntil=now+.06f;
   expressionUntil[mine?0:1]=0;
   if(preview)return;
   if(now>=reactionReady){
    reactionReady=now+2.3f;
    SpeakPack(mine?avatar:enemy,"guard",mine);
   }
  }

  // The opening uses the same objects as the Life readout. There is no
  // second set of crystals behind the falling ones, even when skipped.
  readonly RectTransform[] lifeGems=new RectTransform[10],lifeGlints=new RectTransform[10];
  void RegisterLifeGem(bool top,int j,RawImage gem,RawImage glint){
   int i=(top?5:0)+j;
   lifeGems[i]=gem?gem.rectTransform:null;
   lifeGlints[i]=glint?glint.rectTransform:null;
  }
  void PoseLife(float elapsed){
   for(int i=0;i<10;i++){
    var gem=lifeGems[i];if(!gem)continue;
    int j=i%5;
    var pos=Crystal(i>=5,j);
    float t=Mathf.Clamp01((elapsed-.055f*j)/.39f);
    float arc=4*t*(1-t);
    var scale=Vector3.one*(Mathf.Clamp01(t*5)*(1+.32f*arc));
    gem.localScale=scale;
    gem.anchoredPosition=new Vector2(pos.x+86*(1-t)*(1-t),-pos.y+48*(1-t*t)+16*arc);
    if(!lifeGlints[i])continue;
    lifeGlints[i].anchoredPosition=gem.anchoredPosition+new Vector2(-3,3);
    lifeGlints[i].localScale=scale;
   }
  }
  IEnumerator GateOpen(){
   var epoch=++gateEpoch;
   gatePlaying=busy=true;
   while(transitioning&&epoch==gateEpoch&&!skipScene)yield return null;
   if(epoch!=gateEpoch)yield break;
   if(!root||!surface||page!="Battle"||skipScene){
    DealOpening();
    if(skipScene)SkipCinematics();
    gatePlaying=busy=skipScene=false;yield break;
   }
   var board=root;var mat=surface.rectTransform;
   bool reduced=ReducedMotion;
   bool showGate=smoke||!reduced&&Get("pace",1)!=2&&!effects.light;
   if(!reduced)PoseLife(0);
   if(showGate){
    var veil=Tile(fx,800,450,1600,900,new Color(.01f,.15f,.15f,.22f));
    gateVeil=veil;gateHome=mat.localScale;
    veil.name="Gate sequence";veil.raycastTarget=true;var panel=veil.rectTransform;
    var fade=EnsureUI<CanvasGroup>(veil);
    var crest=Tile(panel,800,450,96,96,Gold).rectTransform;
    Tile(crest,48,48,91,91,Ink);
    Tile(crest,48,48,68,68,Teal);
    Tile(crest,48,48,54,54,Ink);
    Tile(crest,48,48,24,24,White);
    var ring=Tile(panel,800,450,900,900,Teal,Gate()).rectTransform;
    var inner=Tile(panel,800,450,684,684,White,Gate()).rectTransform;
    var blade=Tile(panel,800,450,622,86,Gold,plate).rectTransform;
    Tile(blade,311,43,618,81,new Color(.01f,.19f,.18f),plate);
    Label(blade,"GATE OPEN",311,43,556,74,White,51,true);
    if(story)MediaLabel(panel,new[]{"SHOP BATTLE","CLUB QUALIFIER","CROSS GRAND PRIX"}[chapter],800,677,740,50,Teal);
    if(!smoke&&!skipScene&&!versusAnnounced)SpeakPack(enemy,"start",false);
    var initial=mat.localScale;
    for(float t=0;t<1.04f&&!skipScene&&epoch==gateEpoch&&board&&mat&&veil&&fade;t+=Time.unscaledDeltaTime/AIScale){
     float zoom=Mathf.SmoothStep(0,1,t/.72f);
     mat.localScale=initial*(1.035f-.035f*zoom);
     board.localScale=Vector3.one*(.98f+.02f*zoom);
     fade.alpha=1-Mathf.SmoothStep(0,1,(t-.81f)/.23f);
     crest.localRotation=Quaternion.Euler(0,0,45+360*t);
     crest.localScale=Vector3.one*(1-Mathf.SmoothStep(0,1,(t-.19f)/.11f));
     float progressRing=Mathf.Clamp01((t-.17f)/.86f);
     ring.localScale=Vector3.one*(progressRing*(2.65f-progressRing));
     inner.localScale=ring.localScale;
     ring.localRotation=Quaternion.Euler(0,0,65*t);
     inner.localRotation=Quaternion.Euler(0,0,-90*t);
     blade.localScale=Vector3.one*Mathf.SmoothStep(0,1,(t-.21f)/.14f);
     yield return null;
    }
    if(epoch!=gateEpoch)yield break;

    if(board)board.localScale=Vector3.one;
    ClearGate();
   }
   DealOpening();
   DealOpeningCores();
   for(float t=0;t<(reduced?.26f:.90f)&&!skipScene&&epoch==gateEpoch&&board;t+=Time.unscaledDeltaTime/AIScale){
    if(!reduced)PoseLife(t);
    yield return null;
   }
   if(epoch!=gateEpoch)yield break;
   PoseLife(1);
   if(skipScene)SkipCinematics();
   gatePlaying=busy=skipScene=false;PaceNext(.75f);
  }
 }
}
