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
  RectTransform pushMat,shakeBoard,lifeCut;
  Vector2 shakeHome;
  Vector3 pushHome;
  float pushAt;
  void PushField(){
   if(page!="Battle"||modal||gatePlaying||!surface||effects.light||detail==0||skipScene||smoke||viewing!=null)return;
   if(!pushMat){pushMat=surface.rectTransform;pushHome=pushMat.localScale;}
   pushAt=Time.unscaledTime;
  }
  void ResetImpulse(){
   if(pushMat)pushMat.localScale=pushHome;
   pushMat=null;
   if(shakeBoard)shakeBoard.anchoredPosition=shakeHome;
   shakeBoard=null;
   if(lifeCut){lifeCut.gameObject.SetActive(false);Destroy(lifeCut.gameObject);}
   lifeCut=null;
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
    PushField();
    PlayCue(ClubCue.Core,.82f,state==2?1.36f:.74f,screenX:x);
    PlayCue(ClubCue.Flash,.38f,state==2?1.72f:1.22f);
    Emit(DuelCue.Buff,new Vector2(x,y),amber);
   }
   light.color=new Color(1,.48f,.08f,charged[i]?.95f:.62f);
   soulState[i]=state;
  }
  float SoulScale(int i,float now){
   if(detail==0||!effects||effects.light)return charged[i]?1.18f:.88f;
   return charged[i]?1.18f+.22f*Mathf.Sin(now*6):.90f+.09f*Mathf.Sin(now*3);
  }
  void PerformanceTick(){
   if(page!="Battle"||duel==null)return;
   float now=Time.unscaledTime;
   if(pushMat){
    float elapsed=(now-pushAt)/.18f;
    if(elapsed>=1||modal||gatePlaying){pushMat.localScale=pushHome;pushMat=null;}
    else pushMat.localScale=pushHome*(1+.048f*Mathf.Sin(elapsed*Mathf.PI));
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
   StartCoroutine(Recoil(root,mine));
  }
  IEnumerator Recoil(RectTransform board,bool mine){
   ResetImpulse();
   shakeBoard=board;shakeHome=board.anchoredPosition;
   var home=shakeHome;
   var cut=Tile(board,800,416,855,74,ThemeColor(mine?Mathf.Clamp(Look("banner",5),0,11):RivalMat)).rectTransform;
   lifeCut=cut;
   cut.localRotation=Quaternion.Euler(0,0,5);
   Tile(cut,428,37,855,68,Footer);
   Tile(cut,157,32,279,106,White,ExpressionFor(mine?avatar:enemy,FaceMood.Pressed)).uvRect=new Rect(.15f,.69f,.70f,.27f);
   BannerInk(Label(cut,"L I F E    B R E A K",558,37,490,62,White,28,true));
   var center=cut.anchoredPosition;
   for(float t=0;board&&cut&&lifeCut==cut&&t<1;t+=Time.unscaledDeltaTime*2.65f){
    cut.SetAsLastSibling();
    float slide=Mathf.SmoothStep(0,1,t/.24f)-Mathf.SmoothStep(0,1,(t-.72f)/.28f);
    cut.anchoredPosition=center+Vector2.left*((mine?1:-1)*1300*(1-slide));
    if(!effects.light&&t>.16f)
     board.anchoredPosition=home+new Vector2(Mathf.Sin(t*47),Mathf.Cos(t*38))*7*(1-t);
    yield return null;
   }
   if(lifeCut==cut)ResetImpulse();
  }
  IEnumerator GateOpen(){
   var epoch=++gateEpoch;
   gatePlaying=busy=true;
   while(transitioning&&epoch==gateEpoch&&!skipScene)yield return null;
   if(epoch!=gateEpoch)yield break;
   if(!root||!surface||page!="Battle"||skipScene){
    if(skipScene)SkipCinematics();
    gatePlaying=busy=skipScene=false;yield break;
   }
   if(league||practiceRound)SetPlaymat(RivalMat,true);
   var board=root;var mat=surface.rectTransform;
   var veil=Tile(fx,800,450,1600,900,new Color(.01f,.02f,.08f,.45f));
   gateVeil=veil;gateHome=mat.localScale;
   veil.name="Gate sequence";veil.raycastTarget=true;var panel=veil.rectTransform;
   var fade=EnsureUI<CanvasGroup>(veil);
   var faces=new RectTransform[2];
   for(int i=0;i<2;i++){
    int actor=i==0?avatar:enemy;
    int banner=i==0?Mathf.Clamp(Look("banner",5),0,11):RivalMat;
    var tone=ThemeColor(banner);
    var plate=Tile(panel,0,0,635,116,tone).rectTransform;
    faces[i]=plate;plate.localRotation=Quaternion.Euler(0,0,6);
    Tile(plate,318,58,635,110,Ink);
    Tile(plate,318,5,626,2,new Color(1,1,1,.77f));
    Tile(plate,318,111,626,2,Gold);
    int sign=i==0?1:-1;
    int face=318-sign*138,caption=318+sign*161;
    var eyes=Tile(plate,face,49,349,151,White,ExpressionFor(actor,FaceMood.Confident));
    eyes.uvRect=new Rect(.17f,.62f,.66f,.38f);
    eyes.gameObject.AddComponent<PortraitBlend>();
    for(int k=0;k<3;k++){
     var slash=Tile(plate,318+sign*(15+k*10),58,k==0?6:3,131,k==0?White:tone);
     slash.rectTransform.localRotation=Quaternion.Euler(0,0,-19);
    }
    Label(plate,names[actor],caption,39,235,53,White,32,true);
    Tile(plate,caption,69,208,2,tone);
    Label(plate,ThemeNames[banner],caption,89,215,32,White,16);
   }
   var blade=Tile(panel,800,448,628,76,Gold,plate).rectTransform;
   Tile(blade,314,38,619,70,Ink,plate);
   for(int sign=-1;sign<=1;sign+=2){
    for(int i=0;i<3;i++){
     var slash=Tile(blade,314+sign*(321+i*12),38,i==0?7:3,73,i==0?White:Gold);
     slash.rectTransform.localRotation=Quaternion.Euler(0,0,-19);
    }
   }
   MediaLabel(panel,"G A T E    O P E N",800,448,552,65,Gold).resizeTextMaxSize=50;
   EnsureHudGems();
   var gems=new RectTransform[18];
   var targets=new Vector2[gems.Length];
   for(int i=0;i<18;i++){
    bool top=i%2==1;int j=i/2;
    var gem=Tile(panel,800,450,19,19,j==8?amber:White,j==8?null:coreFacet).rectTransform;
    if(j==8)gem.localRotation=Quaternion.Euler(0,0,45);
    gems[i]=gem;
    Tile(gem,9,9,48,48,j==8?amber:Teal,glow);
    var dest=j<5?Crystal(top,j):new Vector2(j==8?152:111,top?70:810);
    targets[i]=new Vector2(dest.x,-dest.y);
   }
   if(story)MediaLabel(panel,new[]{"SHOP BATTLE","CLUB QUALIFIER","CROSS GRAND PRIX"}[chapter],800,677,740,50,Teal);
   if(!smoke&&!skipScene&&!versusAnnounced)SpeakPack(enemy,"start",false);
   int played=-1;
   var initial=mat.localScale;
   for(float t=0;t<1.62f&&!skipScene&&epoch==gateEpoch&&board&&mat&&veil&&fade;t+=Time.unscaledDeltaTime){
    float zoom=Mathf.SmoothStep(0,1,t/.8f);
    mat.localScale=initial*(1.19f-.19f*zoom);
    board.localScale=Vector3.one*(.83f+.17f*zoom);
    float enter=Mathf.SmoothStep(0,1,t/.45f);
    float exit=Mathf.Clamp01((t-1.03f)/.42f);
    fade.alpha=1-Mathf.SmoothStep(0,1,(t-1.38f)/.24f);
    var hold=new Vector2(378,131);
    var offset=Vector2.Lerp(new Vector2(1340,386),hold,enter)+new Vector2(936,306)*(exit*exit);
    for(int i=0;i<2;i++)faces[i].anchoredPosition=new Vector2(800,-450)+offset*(i==0?-1:1);
    for(int i=0;i<18;i++){
     int j=i/2;float v=Mathf.Clamp01((t-.34f-j*.079f)/.47f);
     float progress=Mathf.SmoothStep(0,1,v);
     float arc=4*progress*(1-progress);
     gems[i].localScale=Vector3.one*Mathf.Clamp01(v*7)*(1+.42f*arc);
     gems[i].anchoredPosition=Vector2.Lerp(new Vector2(800,i%2==0?-495:-401),targets[i],progress)+new Vector2(-55-j*9,92+j*6)*((i%2==0?1:-1)*arc);
     if(v>=1&&j>played){played=j;PlayCue(ClubCue.Core,.56f,.78f+j*.109f,screenX:targets[i].x);}
    }
    yield return null;
   }
   if(epoch!=gateEpoch)yield break;
   if(league||practiceRound)SetPlaymat(Look("mat"),true);
   if(board)board.localScale=Vector3.one;
   ClearGate();
   if(skipScene)SkipCinematics();
   gatePlaying=busy=skipScene=false;next=Time.unscaledTime+.2f;
  }
 }
}
