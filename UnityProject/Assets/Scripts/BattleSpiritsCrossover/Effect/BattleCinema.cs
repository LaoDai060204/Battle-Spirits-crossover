using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace BattleSpiritsCrossover {
 public sealed partial class Arena {
  Dictionary<string,byte[]> reliefs;
  RectTransform projectionLayer;
  int fragmentCount;
  void InitCinema(){
   var file=Resources.Load<TextAsset>("BSC/Reliefs");
   reliefs=new Dictionary<string,byte[]>();
   try{if(file)reliefs=JsonUtility.FromJson<ReliefBook>(file.text).Decode()??reliefs;}
   catch(System.Exception e){Debug.LogWarning("Optional relief data ignored: "+e.Message);}
  }
  void StopCinema(){
   if(projectionLayer){projectionLayer.gameObject.SetActive(false);Destroy(projectionLayer.gameObject);}
   projectionLayer=null;fragmentCount=0;
  }
  RectTransform Cinema(){
   if(!projectionLayer)projectionLayer=Node(fx,"Spirit projections",U("SetupEffects/Projection"));
   projectionLayer.SetAsLastSibling();
   return projectionLayer;
  }
  ClashLayer Lines(Transform parent)=>EnsureUI<ClashLayer>(Node(parent,"Combat light",U("SetupEffects/Clash")));
  Color Hue(int id)=>motifs.TryGetValue(db.cards[id].code,out var spec)?spec.hue:tones[db.cards[id].side];
  SpiritRelief Surface(RawImage art,int id,bool full,bool shatter=false,bool field=false){
   var mesh=EnsureUI<SpiritRelief>(art);
   reliefs.TryGetValue(db.cards[id].code,out var map);
   mesh.Configure(map,Hue(id),full,shatter);
   if(!shatter){
    mesh.figure=SpiritFigure.Attach(art,db.cards[id].code,field,effects.light);
    if(!mesh.figure){
     mesh.enabled=false;
     var face=CardImage(id);art.texture=face;
     var rect=art.rectTransform;
     rect.sizeDelta=new Vector2(rect.sizeDelta.y*face.width/face.height,rect.sizeDelta.y);
    }else{
     if(!field)mesh.figure.LightStage(Hue(id),false);
     var size=art.rectTransform.sizeDelta;
     float side=Mathf.Max(size.x,size.y);
     if(field)side=Mathf.Min(158,side);
     art.rectTransform.sizeDelta=Vector2.one*side;
    }
   }
   return mesh;
  }
  SpiritRelief Project(Transform parent,int id,Texture2D art,float width,float height,bool shatter=false){
   float s=Mathf.Min(width/art.width,height/art.height);
   var pic=Img(parent,art,U("FieldSpirit/Img_art__3",w:s*art.width,h:s*art.height));
   pic.raycastTarget=false;
   if(!shatter&&!Raised(id)){
    var flat=EnsureUI<SpiritRelief>(pic);
    flat.enabled=false;
    return flat;
   }
   return Surface(pic,id,!effects.light,shatter);
  }
  static void Put(SpiritRelief mesh,Vector2 at,float scale,float angle=0){
   var rect=(RectTransform)mesh.transform;
   rect.anchoredPosition=new Vector2(at.x,-at.y);
   rect.localScale=Vector3.one*scale;
   rect.localRotation=Quaternion.Euler(0,0,angle);
  }
  // Ignore V2 movie/stand preferences. A fresh profile always shows the layered print.
  const string PresentationKey="fieldFiguresV3";
  bool FieldFigures=>Get(PresentationKey,0)==1;
  string PresentationLabel=>FieldFigures?"FIELD   /   SPIRIT 3D":"FIELD   /   CARD 2D";
  void CyclePresentation()=>Set(PresentationKey,FieldFigures?0:1);
  bool Raised(int id)=>FieldFigures&&db.cards[id].model&&SpiritFigure.Ready(db.cards[id].code);
  Texture2D ProjectionArt(int id){
   var model=Raised(id)?Model(id):null;
   return model?model:CardImage(id);
  }
  // A pulse is a child of the already-rendered illustration, underneath its printed
  // frame, cost and BP. It follows REST rotation and dies with its field slot.
  const string IllustrationPath="ArtMask/PrintedFace/Illustration";
  readonly Dictionary<Piece,Transform> fieldArt=new Dictionary<Piece,Transform>();
  readonly List<RawImage> arrivalLights=new List<RawImage>(12);
  void ClearArrivalLights(){
   foreach(var item in arrivalLights)if(item){item.enabled=false;Destroy(item.gameObject);}
   arrivalLights.Clear();
  }
  // Rotate the print only. BP, level and hit areas on the HUD stay upright.
  void ExhaustPrint(Piece unit,int previous,Vector2 at,bool mine,bool attack,bool block){
   if(skipScene)return;
   var card=FieldPrint(unit);
   if(!card)return;
   if(card.parent&&card.parent.name=="Orientation")card=(RectTransform)card.parent;
   var aim=block?duel.pending:attack?duel.blocker:null;
   Vector2 toward=attack?TargetPoint(aim,mine)-at:
    aim!=null&&locations.TryGetValue(aim,out var other)?other-at:new Vector2(0,mine?-1:1);
   toward.y=-toward.y;
   TableCue(ClubCue.Place,at.x);
   StartCoroutine(SettlePrint(card,at,previous,unit.exhaustion*90,toward.normalized*(block?27:attack?30:0),attack,block));
  }
  IEnumerator SettlePrint(RectTransform card,Vector2 at,int start,int end,Vector2 move,bool attack,bool block){
   int version=coreSequence;
   var home=card.anchoredPosition;
   var board=root;
   bool reduced=ReducedMotion,released=false,contact=false;
   float span=(reduced?.09f:.36f)*AIScale;
   for(float t=0;t<1&&card&&board==root&&version==coreSequence&&!skipScene;t+=Time.unscaledDeltaTime/span){
    float push=Mathf.SmoothStep(0,1,t/.54f)-Mathf.SmoothStep(0,1,(t-.54f)/.46f);
    // Meet the redirected rail at .21 seconds, then recoil on its axis.
    if(block||attack){
     float brace=Mathf.SmoothStep(0,1,(t-.11f)/.41f);
     float kick=Mathf.SmoothStep(0,1,(t-.58f)/.19f);
     float settle=Mathf.SmoothStep(0,1,(t-.77f)/.23f);
     float recoil=block?.44f:.18f;
     push=brace-(1+recoil)*kick+recoil*settle;
     if(attack)push-=.2f*Mathf.Sin(Mathf.PI*Mathf.Clamp01(t/.24f));
    }
    float roll=Mathf.SmoothStep(0,1,t/.65f);
    card.anchoredPosition=home+move*(reduced?0:push);
    card.localRotation=Quaternion.Euler(0,0,reduced?end:Mathf.Lerp(start,end,roll)+(block?-10:4)*push);
    if(attack&&!released&&t>=.15f){released=true;TableCue(ClubCue.Flash,at.x);}
    if(block&&!contact&&t>=.58f){
     contact=true;
     var facing=new Vector2(move.x,-move.y).normalized;
     effects.Play(DuelCue.Guard,at,at+facing*62,Sky,span/.55f,!reduced);
     TableCue(ClubCue.Clash,at.x);
    }
    yield return null;
   }
   if(card){card.anchoredPosition=home;card.localRotation=Quaternion.Euler(0,0,end);}
  }

  // Capture BP before Resolve mutates the pieces. Launch after the command
  // commits so a nested choice cannot consume the comparison or its recoil.
  Piece strikeUnit,strikeGuard;
  Vector2 strikeFrom,strikeTo;
  int strikePower,strikeDefense,strikeLife;
  bool playerStrike;
  float CombatHold {get;set;}
  bool CombatLoss(Piece u)=>strikeGuard!=null&&
   (u==strikeUnit&&strikePower<=strikeDefense||u==strikeGuard&&strikeDefense<=strikePower);
  void CombatStrike(Piece attacker,Piece guard){
   skipScene=false;strikeUnit=attacker;strikeGuard=guard;
   strikePower=duel.Power;strikeDefense=guard!=null?duel.Defense:0;
   playerStrike=duel.active==duel.me;strikeLife=duel.other.life;
   CombatHold=(ReducedMotion?.16f:.50f)*AIScale;
   if(!locations.TryGetValue(attacker,out strikeFrom))strikeFrom=new Vector2(800,playerStrike?540:310);
   strikeTo=TargetPoint(guard,playerStrike);
  }
  void CombatMotion(){
   if(strikeUnit==null||duel.pending!=null||duel.PendingChoice)return;
   if(!skipScene&&viewing==null){
    if(strikeGuard!=null){
     var fallenA=CombatLoss(strikeUnit)&&(playerStrike?duel.me:duel.bot).trash.Contains(strikeUnit);
     var fallenB=CombatLoss(strikeGuard)&&(playerStrike?duel.bot:duel.me).trash.Contains(strikeGuard);
     StartCoroutine(ComparePower(strikeFrom,strikeTo,fallenA?strikeUnit.card.side:-1,fallenB?strikeGuard.card.side:-1));
    }else if(!ReducedMotion)StartCoroutine(ReleaseBeam());
   }
   strikeUnit=strikeGuard=null;
  }
  IEnumerator ReleaseBeam(){
   var path=Node(fx,"Life strike",U("Battle/Node_Attack_path"));
   combatOverlays.Add(path);
   var ray=path.GetComponent<AttackPath>();
   ray.raycastTarget=false;ray.source=strikeFrom;ray.destination=strikeTo;
   ray.hue=AttackPath.BeamColor(playerStrike);
   var fade=EnsureUI<CanvasGroup>(path);
   fade.blocksRaycasts=fade.interactable=false;
   if((playerStrike?duel.bot:duel.me).life<strikeLife)
    effects.Play(DuelCue.Hit,strikeTo,strikeFrom,ray.hue,AIScale,true);
   float span=.14f*AIScale;
   var from=strikeFrom;
   for(float t=0;t<1&&path&&path.gameObject.activeSelf&&!skipScene;t+=Time.unscaledDeltaTime/span){
    ray.source=Vector2.Lerp(from,ray.destination,t*t);
    fade.alpha=(1-t)*.82f;
    ray.SetVerticesDirty();
    yield return null;
   }
   combatOverlays.Remove(path);
   if(path){path.gameObject.SetActive(false);Destroy(path.gameObject);}
  }
  IEnumerator ComparePower(Vector2 from,Vector2 to,int lossA,int lossB){
   float hold=CombatHold;
   if(!ReducedMotion){
    // Paired cuts above the BP strips, under the comparison panel.
    for(int i=0;i<2;i++)
     effects.Mark(DuelEffectLayer.Stamp.Clash,(i==0?from:to)-Vector2.up*20,0,Sky,effects.light?44:60,AIScale,false);
   }
   int version=coreSequence;
   var panel=Tile(fx,800,414,530,54,new Color(.018f,.04f,.075f,.97f),plate).rectTransform;
   combatOverlays.Add(panel);
   var fade=EnsureUI<CanvasGroup>(panel);
   fade.blocksRaycasts=fade.interactable=false;
   bool tie=strikePower==strikeDefense;
   for(int i=0;i<2;i++){
    int x=i==0?143:387;
    bool winner=i==0?strikePower>strikeDefense:strikeDefense>strikePower;
    var tint=winner?new Color(.04f,.81f,.56f):new Color(.98f,.13f,.22f);
    Tile(panel,x,27,224,45,Color.Lerp(Ink,tint,.35f),plate);
    Tile(panel,x,27,210,46,new Color(tint.r,tint.g,tint.b,.36f),glow);
    Tile(panel,x,4,204,2,winner?Gold:tint);
    Tile(panel,x,50,204,2,tint);
    Label(panel,i==0?"ATK":"DEF",x-68,27,54,32,White,16,true);
    Label(panel,(i==0?strikePower:strikeDefense)+" BP",x+26,27,151,38,winner?Gold:White,25,true);
   }
   Label(panel,tie?"=":"VS",265,27,42,34,White,19,true);
   TableCue(ClubCue.Clash,800);
   for(float t=0;t<1&&panel&&panel.gameObject.activeSelf&&!skipScene;t+=Time.unscaledDeltaTime/hold){
    fade.alpha=1-Mathf.SmoothStep(0,1,(t-.87f)/.13f);
    yield return null;
   }
   combatOverlays.Remove(panel);
   if(panel){panel.gameObject.SetActive(false);Destroy(panel.gameObject);}
   if(version!=coreSequence||skipScene||page!="Battle"||viewing!=null)yield break;
   if(lossA>=0)StampAt(DuelEffectLayer.Stamp.Shatter,from,lossA,78);
   if(lossB>=0)StampAt(DuelEffectLayer.Stamp.Shatter,to,lossB,78);
   if(lossA>=0||lossB>=0)TableCue(ClubCue.SpiritBreak,lossA>=0?from.x:to.x);
  }
  void PulseArrival(Piece unit){
   if(skipScene||!fieldArt.TryGetValue(unit,out var art)||!art||!glow)return;
   // Peak when the reader finishes sliding in, then let the original
   // short illustration fade finish beneath the longer outer aura.
   float fade=effects.light?.35f:.41f;
   StartCoroutine(PulseIllustration(art,Hue(unit.id),(.18f+fade)*EffectScale,.18f/(.18f+fade)));
  }
  IEnumerator PulseIllustration(Transform art,Color hue,float duration,float peak=.32f){
   int generation=coreSequence;
   var shine=Tile(art,0,0,1,1,Color.clear,glow);
   shine.name="Arrival light";shine.raycastTarget=false;arrivalLights.Add(shine);
   var rect=shine.rectTransform;
   rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;
   rect.sizeDelta=rect.anchoredPosition=Vector2.zero;
   var tint=Color.Lerp(hue,White,.67f);
   float strength=effects&&effects.light?.13f:.24f;
   try{
    for(float t=0;t<1&&generation==coreSequence&&shine&&shine.isActiveAndEnabled&&!skipScene;t+=Time.unscaledDeltaTime/duration){
     float decay=1-Mathf.Clamp01((t-peak)/(1-peak));
     tint.a=strength*Mathf.SmoothStep(0,1,t/peak)*decay*decay;
     shine.color=tint;
     yield return null;
    }
   }finally{
    if(arrivalLights.Remove(shine)&&shine){shine.enabled=false;Destroy(shine.gameObject);}
   }
  }
  IEnumerator Charge(int id,Vector2 src,Vector2 dst,float duration,bool guarded){
   if(skipScene)yield break;
   var layer=Cinema();
   var slash=Lines(layer);
   Accent(ClashLayer.Mode.Rush,.4f);
   var art=ProjectionArt(id);
   var mesh=art?Project(layer,id,art,290,254):null;
   if(mesh)mesh.move=FigureMove.Attack;
   var figure=mesh?mesh.figure:null;
   float arc=figure?figure.Arc:56f;
   float contact=figure?figure.Contact:1f;
   var dir=(dst-src).normalized;var side=new Vector2(-dir.y,dir.x);
   Color tint=Hue(id);
   for(float t=0;t<1&&!skipScene&&layer&&layer==projectionLayer&&slash;t+=Time.unscaledDeltaTime/duration){
    float k=Mathf.Clamp01((t-.2f)/.8f);
    float lunge=k*k;
    var spot=Vector2.Lerp(src,dst-dir*(guarded?55:0),lunge)
     +side*(Mathf.Sin(k*Mathf.PI)*arc)-dir*(Mathf.Sin(Mathf.Min(1,t*5)*Mathf.PI)*28);
    if(mesh){
     Put(mesh,spot,.54f+.65f*Mathf.Sin(t*Mathf.PI),-dir.y*15*Mathf.Sin(t*Mathf.PI));
     mesh.Pose(28-54*t,14*Mathf.Sin(t*Mathf.PI),1,t*contact);
    }
    slash.Frame(ClashLayer.Mode.Rush,src,spot,t,tint,effects.light);
    yield return null;
   }
   if(slash)Destroy(slash.gameObject);
   // Hit exactly at the end of travel. Finish the recovery over the impact flash.
   if(figure&&mesh&&contact<1){
    float recovery=duration*(1-contact);
    for(float t=0;t<1&&!skipScene&&layer&&layer==projectionLayer&&mesh;t+=Time.unscaledDeltaTime/recovery){
     Put(mesh,dst-dir*(guarded?55:0),.54f*(1-t*t));
     mesh.Pose(0,0,0,Mathf.Lerp(contact,1,t));
     yield return null;
    }
   }
   if(mesh)Destroy(mesh.gameObject);
  }
  IEnumerator Deflect(int id,Vector2 at,float duration){
   if(skipScene)yield break;
   var layer=Cinema();var art=ProjectionArt(id);
   var mesh=art?Project(layer,id,art,195,172):null;
   if(mesh)mesh.move=FigureMove.Guard;
   var shield=Lines(layer);
   Accent(ClashLayer.Mode.Barrier,.32f);
   for(float t=0;t<1&&!skipScene&&layer&&layer==projectionLayer&&shield;t+=Time.unscaledDeltaTime/duration){
    float push=Mathf.Sin(Mathf.Clamp01((t-.38f)*3)*Mathf.PI);
    var pos=at+Vector2.up*(at.y<414?-1:1)*(push*13);
    if(mesh){
     Put(mesh,pos,.87f-.14f*push);
     mesh.Pose(12-24*t,13*push,.82f,t);
    }
    shield.Frame(ClashLayer.Mode.Barrier,at,pos,t,Teal,effects.light);
    yield return null;
   }
   if(shield)Destroy(shield.gameObject);
   if(mesh)Destroy(mesh.gameObject);
  }
  IEnumerator Fracture(int id,Vector2 at,float rotation){
   if(skipScene)yield break;
   if(fragmentCount>=(effects.light?2:6))yield break;
   var layer=Cinema();fragmentCount++;
   Accent(ClashLayer.Mode.Crack,.4f);
   var mesh=Project(layer,id,CardImage(id),110,160,true);
   var sparks=Lines(layer);
   float duration=.76f*EffectScale;
   Put(mesh,at,1,rotation);
   for(float t=0;t<1&&!skipScene&&layer&&layer==projectionLayer&&mesh&&sparks;t+=Time.unscaledDeltaTime/duration){
    mesh.Pose(0,0,0,t);
    sparks.Frame(ClashLayer.Mode.Crack,at,at,t,Hue(id),effects.light);
    yield return null;
   }
   if(layer&&layer==projectionLayer)fragmentCount--;
   if(mesh)Destroy(mesh.gameObject);
   if(sparks)Destroy(sparks.gameObject);
  }
 }
}
