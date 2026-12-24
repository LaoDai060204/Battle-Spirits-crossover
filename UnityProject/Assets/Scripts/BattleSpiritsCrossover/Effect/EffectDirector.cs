using System.Collections.Generic;
using UnityEngine;
namespace BattleSpiritsCrossover {
 public sealed partial class Arena {
  DuelEffectLayer effects;
  readonly Dictionary<DuelCue,AudioClip> effectSounds=new Dictionary<DuelCue,AudioClip>();
  readonly Dictionary<Piece,FieldMark> marks=new Dictionary<Piece,FieldMark>();
  readonly List<Piece> departed=new List<Piece>();
  struct FieldMark {public Vector2 at;public bool mine;public int cores,boost,rotation,bp;}
  Piece aimed,guarding,highlight;
  int myLife,theirLife;
  float lastEffectSound;
  AudioClip drawSample,placement,summonSample,impactSample,lifeSample;
  // Side indices mirror CardLayers. White and yellow also identify
  // defensive frost and Soul Core radiance on the four starter decks.
  // Capture speed at launch, just like the matching attack cut-in.
  // Gallery previews and menu interaction keep their authored tempo.
  float EffectScale=>page=="Battle"&&(!modal||ReadingCard)?AIScale:1f;
  void StampAt(DuelEffectLayer.Stamp kind,Vector2 at,int suit,float size,bool gold=false){
   if(!effects||skipScene)return;
   suit=Mathf.Clamp(suit,0,suits.Length-1);
   effects.Mark(kind,at,suit,suits[suit],size*(effects.light?.76f:1),EffectScale,gold);
  }
  int previewSuit;
  void SetupEffects(){
   effects=EnsureUI<DuelEffectLayer>(Node(fx,"Duel effects",U("SetupEffects/Node_Duel_effects")));
   effects.Configure(Resources.Load<DuelEffectLibrary>("BSC/DuelEffects"));
   effects.light=Get("liteFx")==1;
   AudioClip Clip(string file)=>Resources.Load<AudioClip>("BSC/Sfx/"+file);
   drawSample=Clip("cardSlide1");placement=Clip("cardPlace1");summonSample=Clip("cardFan1");
   impactSample=Clip("chipsCollide1");lifeSample=Clip("chipsHandle2");
   LoadBank();LoadSignatures();InitCinema();
  }
  // Cancel only the presentation. Keep field history and life counters intact.
  void SkipCinematics(){
   coreSequence++;SettleCards();ResetCoreMotion();ClearCombatOverlays();ResetImpulse();strikeUnit=strikeGuard=null;ClearArrivalLights();
   StopCinema();
   effects.ClearAll();
   signatures.ResetLayer();
  }
  void ClearEffects(){
   ResetPerformance();SkipCinematics();marks.Clear();departed.Clear();
   lastEffectSound=soundAfter=0;aimed=guarding=highlight=null;myLife=theirLife=5;
  }
  void Emit(DuelCue cue,Vector2 at,Color team,Vector2? target=null){
   if(cue==DuelCue.Guard&&page=="Battle"&&(!modal||ReadingCard)&&duel!=null&&duel.pending!=null&&duel.blocker!=null&&
      duel.window==4&&locations.TryGetValue(duel.pending,out var attacker)&&locations.TryGetValue(duel.blocker,out var blocker)){
    float margin=Mathf.Clamp01(Mathf.Abs(duel.Power-duel.Defense)/10000f);
    StampAt(DuelEffectLayer.Stamp.Clash,(attacker+blocker)*.5f,duel.pending.card.side,89+margin*49);
   }
   var style=effects.Profile(cue);
   if(!style)return;
   if(!skipScene||modal){

    if(cue==DuelCue.Life&&page=="Battle"&&at.x<150)
     target=new Vector2(41,at.y<450?157:728);
    effects.Play(cue,at,target??at,team,cue==DuelCue.Tap?1f:EffectScale);
   }
   if(style.volume<=0)return;
   float level=Mathf.Clamp01(style.volume);
   switch(cue){
    case DuelCue.Tap:return; // Bind already played the UI click.
    case DuelCue.Flash:PlayCue(ClubCue.Flash,level);return;
    case DuelCue.Break:PlayCue(ClubCue.SpiritBreak,level,screenX:at.x);return;
    case DuelCue.Life:PlayCue(ClubCue.LifeBreak,level,screenX:at.x);return;
    case DuelCue.Hit:PlayCue(ClubCue.Clash,level,screenX:at.x);return;
    case DuelCue.Guard:PlayCue(ClubCue.Clash,level,.87f,screenX:at.x);return;
    case DuelCue.Summon:if(summonSample){audioOut.PlayOneShot(summonSample,level);return;}break;
   }
   if(Time.unscaledTime<lastEffectSound)return;
   if(!effectSounds.TryGetValue(cue,out var clip)){
    clip=Sound(Mathf.Clamp(style.pitch,80,1400),Mathf.Clamp(style.duration*.6f,.08f,.42f));
    effectSounds[cue]=clip;
   }
   lastEffectSound=Time.unscaledTime+.07f;
   audioOut.PlayOneShot(clip,Mathf.Clamp01(style.volume));
  }
  int coreSequence;
  void LifeDrop(bool mine,int before,int after){
   if(after>=before)return;
   // BreakLife handles the lowest lost socket, SFX and portrait reaction.
   // Only the visible five sockets can shatter, even after excess healing.
   if(after>=5){
    Emit(DuelCue.Life,Crystal(!mine,4),Red);
    return;
   }
   BreakLife(mine);
   for(int j=Mathf.Max(0,after)+1;j<Mathf.Min(5,before);j++)
    StampAt(DuelEffectLayer.Stamp.Crystal,Crystal(!mine,j),mine?3:0,95);
  }
  void ObserveBoard(){
   // Capture values, not the mutable pieces' old stats. UI-only rebuilds must not replay summons.
   departed.Clear();
   foreach(var pair in marks){
    if(locations.ContainsKey(pair.Key))continue;
    var old=pair.Value;
    if(!CombatLoss(pair.Key)&&(old.mine?duel.me:duel.bot).trash.Contains(pair.Key))
     StampAt(DuelEffectLayer.Stamp.Shatter,old.at,pair.Key.card.side,72);
    departed.Add(pair.Key);
   }
   foreach(var u in departed){marks.Remove(u);arrivals.Remove(u);}
   foreach(var pair in locations){
    var u=pair.Key;var at=pair.Value;
    bool mine=duel.me.field.Contains(u);
    if(!marks.TryGetValue(u,out var old)){
     bool special=u.id==(mine?Key():keys[Rival])||Rare(u.card);
     if(quiz==null&&(special||duel.flash))expressionUntil[mine?0:1]=Time.unscaledTime+1.1f;
     if(quiz==null&&special)SpeakPack(mine?avatar:enemy,"summon",mine);
     MatchFanfare(u.id,at.x,special,false);
     Emit(DuelCue.Summon,at,Hue(u.id));
     // Signature owns the attribute stamp and spark pattern. Never stamp twice.
     Signature(u.id,at,!mine);
     PulseArrival(u);
    }
    else if(old.boost!=u.boost)
     Emit(DuelCue.Buff,at,u.boost<old.boost?Red:Teal);
    bool lunging=u==duel.pending&&u!=aimed;
    bool bracing=u==duel.blocker&&u!=guarding;
    if(lunging||bracing||u.exhaustion*90>old.rotation)
     ExhaustPrint(u,old.rotation,at,mine,lunging,bracing);
    marks[u]=new FieldMark{
     at=at,mine=mine,cores=u.cores,boost=u.boost,rotation=u.exhaustion*90,
     bp=u==duel.pending?duel.Power:u==duel.blocker?duel.Defense:(mine?duel.me:duel.bot).BP(u)
    };
   }
   LifeDrop(true,myLife,duel.me.life);
   LifeDrop(false,theirLife,duel.bot.life);
   myLife=duel.me.life;theirLife=duel.bot.life;
   if(highlight!=focus&&focus!=null&&locations.TryGetValue(focus,out var selected))
    Emit(DuelCue.Highlight,selected,Gold);
   aimed=duel.pending;guarding=duel.blocker;highlight=focus;
  }
  void PreviewEffects(){
   Close();
   var p=Panel();
   if(page=="Battle")returnToPause=p;
   UtilityFrame(p,"Txt_EFFECT_GALLERY");
   Txt(p,"EFFECT GALLERY",U("EffectGallery/Txt_EFFECT_GALLERY"),Gold);
   Txt(p,"Select an effect to preview it. The match stays paused.",U("EffectGallery/Txt_Select_an_effect_to_previe"));
   for(int i=0;i<12;i++){
    var cue=(DuelCue)i;
    Btn(cue.ToString().ToUpperInvariant(),U("EffectGallery/Btn",x:i<6?95:1156,y:(i%6)*91),()=>{
     StopCinema();
     var a=new Vector2(800,444);
     int id=db.cards[galleryIndex].model?galleryIndex:System.Array.FindIndex(db.cards,c=>c.model);
     if(cue==DuelCue.Summon){
      StampAt(DuelEffectLayer.Stamp.Arrival,a,previewSuit,145);
      previewSuit=(previewSuit+1)%6;
     }
     if(cue==DuelCue.Attack){
      var src=new Vector2(710,654);var dst=new Vector2(913,213);
      StartCoroutine(Charge(id,src,dst,.72f,false));
      Emit(cue,src,Teal,dst);
      return;
     }
     if(cue==DuelCue.Guard)StartCoroutine(Deflect(id,a,1.05f));
     if(cue==DuelCue.Break)StartCoroutine(Fracture(id,a,0));
     if(cue==DuelCue.Trail||cue==DuelCue.Grave)Emit(cue,new Vector2(565,559),Teal,new Vector2(1035,320));
     else Emit(cue,a,Teal,new Vector2(800,150));
    },false,p);
   }
   Btn("CARD EFFECTS",U("EffectGallery/Btn_CARD_EFFECTS"),()=>GalleryCard(galleryIndex),true,p);
   Btn(effects.light?"VFX   /   LIGHT":"VFX   /   FULL",U("EffectGallery/Btn_VFX_LIGHT"),()=>{
    effects.light=!effects.light;Set("liteFx",effects.light?1:0);PreviewEffects();
   },true,p);
  }
 }
}
