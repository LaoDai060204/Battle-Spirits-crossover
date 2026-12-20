using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace BattleSpiritsCrossover {
 public sealed partial class Arena {
  float duckUntil,freezeUntil,reactionReady;
  readonly float[] expressionUntil=new float[2];
  readonly RawImage[] heads=new RawImage[2],soulHalo=new RawImage[2];
  readonly int[] soulState={-1,-1};
  readonly bool[] charged=new bool[2];
  int RivalSkin=>viewing==null&&(league||practiceRound)?new[]{5,1,2,6,3,4}[enemy]:0;
  int RivalMat=>new[]{8,1,4,2,11,7}[enemy];
  static readonly Color amber=new Color(1,.35f,.07f);
  void ResetPerformance(){
   duckUntil=freezeUntil=reactionReady=0;
   for(int i=0;i<2;i++){
    expressionUntil[i]=0;soulState[i]=-1;heads[i]=soulHalo[i]=null;
   }
  }
  void SoulBadge(Player player,bool top){
   int i=top?1:0,y=top?43:790;
   int state=player.soul?1:player.soulHost!=null?2:0;
   int x=top?479:1563;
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
    PlayCue(ClubCue.Core,.82f,state==2?1.36f:.74f);
    PlayCue(ClubCue.Flash,.38f,state==2?1.72f:1.22f);
    Emit(DuelCue.Buff,new Vector2(x,y),amber);
   }
   soulState[i]=state;
  }
  void PerformanceTick(){
   if(page!="Battle"||duel==null)return;
   float now=Time.unscaledTime;
   for(int i=0;i<2;i++){
    if(soulHalo[i])soulHalo[i].rectTransform.localScale=Vector3.one*(charged[i]?1.18f+.22f*Mathf.Sin(now*6):.88f);
    var portrait=heads[i];if(!portrait)continue;
    bool danger=(i==0?duel.me:duel.bot).life<=2;
    if(lowLifeEdge[i])lowLifeEdge[i].color=danger?Color.Lerp(Border,Red,.65f+.35f*Mathf.Sin(now*Mathf.PI*2/1.5f)):Border;
    float accent=Mathf.Clamp01((expressionUntil[i]-now)*2);
    portrait.uvRect=new Rect(.285f+.037f*accent,.67f+.027f*accent,.43f-.074f*accent,.29f-.05f*accent);
    portrait.color=Color.Lerp(danger?new Color(1,.72f,.72f):White,Gold,accent*.38f);
   }
  }
  void BreakLife(bool mine){
   Emit(DuelCue.Life,Crystal(!mine,Mathf.Clamp((mine?duel.me:duel.bot).life,0,4)),Red);
   if(smoke||viewing!=null)return;
   float now=Time.unscaledTime;
   if(now<freezeUntil)return;
   duckUntil=now+.30f;freezeUntil=now+.06f;
   expressionUntil[mine?0:1]=now+.65f;
   if(now>=reactionReady){
    reactionReady=now+2.3f;
    Speak(mine?avatar:enemy,"guard",mine);
   }
   StartCoroutine(Recoil(root,mine));
  }
  IEnumerator Recoil(RectTransform board,bool mine){
   var home=board.anchoredPosition;
   var cut=Tile(board,800,416,855,74,ThemeColor(mine?Mathf.Clamp(Look("banner",5),0,11):RivalMat)).rectTransform;
   cut.localRotation=Quaternion.Euler(0,0,5);
   Tile(cut,428,37,855,68,Footer);
   Tile(cut,157,32,279,106,White,actors[mine?avatar:enemy]).uvRect=new Rect(.15f,.69f,.70f,.27f);
   Label(cut,"L I F E    B R E A K",558,37,490,62,White,28,true);
   var center=cut.anchoredPosition;
   for(float t=0;board&&cut&&t<1;t+=Time.unscaledDeltaTime*2.65f){
    cut.SetAsLastSibling();
    float slide=Mathf.SmoothStep(0,1,t/.24f)-Mathf.SmoothStep(0,1,(t-.72f)/.28f);
    cut.anchoredPosition=center+Vector2.left*((mine?1:-1)*1300*(1-slide));
    if(!effects.light&&t>.16f)
     board.anchoredPosition=home+new Vector2(Mathf.Sin(t*47),Mathf.Cos(t*38))*7*(1-t);
    yield return null;
   }
   if(cut)Destroy(cut.gameObject);
   if(board)board.anchoredPosition=home;
  }
  IEnumerator GateOpen(){
   busy=true;
   while(transitioning)yield return null;
   if(league||practiceRound)SetPlaymat(RivalMat,true);
   var board=root;var mat=surface.rectTransform;
   var veil=Tile(fx,800,450,1600,900,new Color(.01f,.02f,.08f,.45f));
   veil.raycastTarget=true;var panel=veil.rectTransform;
   var faces=new RectTransform[2];
   for(int i=0;i<2;i++){
    int actor=i==0?avatar:enemy;
    var plate=Tile(panel,0,0,635,116,ThemeColor(i==0?Mathf.Clamp(Look("banner",5),0,11):RivalMat)).rectTransform;
    faces[i]=plate;plate.localRotation=Quaternion.Euler(0,0,5);
    Tile(plate,318,58,635,110,Ink);
    Tile(plate,318,42,546,145,White,actors[actor]).uvRect=new Rect(.09f,.69f,.82f,.27f);
    Label(plate,names[actor]+"    /    "+ThemeNames[i==0?Look("mat"):RivalMat],318,95,540,34,White,19,true);
   }
   MediaLabel(panel,"G A T E    O P E N",800,448,660,65,Gold).resizeTextMaxSize=50;
   var gems=new RectTransform[18];
   var targets=new Vector2[gems.Length];
   for(int i=0;i<18;i++){
    bool top=i%2==1;int j=i/2;
    var gem=Tile(panel,800,450,17,17,j==8?amber:j<5?White:Teal).rectTransform;
    gem.localRotation=Quaternion.Euler(0,0,45);gems[i]=gem;
    Tile(gem,9,9,48,48,j==8?amber:Teal,glow);
    var dest=j<5?Crystal(top,j):new Vector2((top?272:1356)+(j==8?207:72+(j-5)*26),top?43:790);
    targets[i]=new Vector2(dest.x,-dest.y);
   }
   if(story)MediaLabel(panel,new[]{"SHOP BATTLE","CLUB QUALIFIER","CROSS GRAND PRIX"}[chapter],800,745,740,50,Teal);
   Speak(enemy,"start",false);
   int played=-1;
   var initial=mat.localScale;
   for(float t=0;t<1.68f&&!skipScene;t+=Time.unscaledDeltaTime){
    float zoom=Mathf.SmoothStep(0,1,t/.8f);
    mat.localScale=initial*(1.19f-.19f*zoom);
    board.localScale=Vector3.one*(.83f+.17f*zoom);
    float slide=Mathf.SmoothStep(0,1,t/.48f)-Mathf.SmoothStep(0,1,(t-1.06f)/.46f);
    for(int i=0;i<2;i++)faces[i].anchoredPosition=new Vector2(800,-450)+new Vector2(1340-962*slide,386-255*slide)*(i==0?-1:1);
    for(int i=0;i<18;i++){
     int j=i/2;float v=Mathf.Clamp01((t-.43f-j*.084f)/.49f);
     gems[i].localScale=Vector3.one*Mathf.Clamp01(v*7);
     gems[i].anchoredPosition=Vector2.Lerp(new Vector2(800,-450),targets[i],v*v)+Vector2.up*((i%2==0?-1:1)*112*Mathf.Sin(v*Mathf.PI));
     if(v>=1&&j>played){played=j;PlayCue(ClubCue.Core,.56f,.78f+j*.109f);}
    }
    yield return null;
   }
   if(league||practiceRound)SetPlaymat(Look("mat"),true);
   mat.localScale=initial;board.localScale=Vector3.one;Destroy(veil.gameObject);
   busy=skipScene=false;next=Time.unscaledTime+.2f;
  }
 }
}
