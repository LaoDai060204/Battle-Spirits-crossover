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
   int i=top?1:0,y=top?196:705;
   int state=player.soul?1:player.soulHost!=null?2:0;
   int x=109;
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
    float accent=Mathf.Clamp01((expressionUntil[i]-now)*2);
    portrait.uvRect=new Rect(.285f+.037f*accent,.67f+.027f*accent,.43f-.074f*accent,.29f-.05f*accent);
    portrait.color=Color.Lerp(danger?new Color(1,.72f,.72f):White,Gold,accent*.38f);
   }
  }
  void BreakLife(bool mine){
   Emit(DuelCue.Life,new Vector2(48,mine?733:158),Red);
   if(smoke||viewing!=null)return;
   float now=Time.unscaledTime;
   if(now<freezeUntil)return;
   duckUntil=now+.30f;freezeUntil=now+.06f;
   expressionUntil[mine?0:1]=now+.65f;
   if(now>=reactionReady){
    reactionReady=now+2.3f;
    Speak(mine?avatar:enemy,"guard",mine);
   }
   StartCoroutine(Recoil(root));
  }
  IEnumerator Recoil(RectTransform board){
   var home=board.anchoredPosition;
   yield return new WaitForSecondsRealtime(.06f);
   if(!effects.light){
    for(float t=0;board&&t<1;t+=Time.unscaledDeltaTime*6){
     board.anchoredPosition=home+new Vector2(Mathf.Sin(t*31),Mathf.Cos(t*24))*7*(1-t);
     yield return null;
    }
   }
   if(board)board.anchoredPosition=home;
  }
  IEnumerator GateOpen(){
   busy=true;
   while(transitioning)yield return null;
   if(league||practiceRound)SetPlaymat(RivalMat,true);
   var board=root;var mat=surface.rectTransform;
   var veil=Tile(fx,800,450,1600,900,new Color(.01f,.02f,.08f,.74f));
   veil.raycastTarget=true;var panel=veil.rectTransform;
   var faces=new RectTransform[2];
   for(int i=0;i<2;i++){
    int actor=i==0?avatar:enemy;
    var plate=Tile(panel,0,0,528,214,i==0?Teal:Red).rectTransform;
    faces[i]=plate;Tile(plate,264,107,520,206,Ink);
    Tile(plate,264,83,520,157,White,actors[actor]).uvRect=new Rect(.10f,.695f,.80f,.26f);
    MediaLabel(plate,names[actor]+"    /    "+ThemeNames[i==0?Look("mat"):RivalMat],264,186,502,41,White);
   }
   MediaLabel(panel,"G A T E    O P E N",800,448,660,65,Gold).resizeTextMaxSize=50;
   var gems=new RectTransform[18];
   var targets=new Vector2[gems.Length];
   for(int i=0;i<18;i++){
    bool top=i%2==1;int j=i/2;
    var gem=Tile(panel,800,450,17,17,j==8?amber:j<5?White:Teal).rectTransform;
    gem.localRotation=Quaternion.Euler(0,0,45);gems[i]=gem;
    Tile(gem,9,9,48,48,j==8?amber:Teal,glow);
    targets[i]=j<5?new Vector2(71+j%3*24,top?-105-j/3*21:-772+j/3*21):
     j==8?new Vector2(109,top?-196:-705):new Vector2(58+(j-5)*24,top?-69:-807);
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
