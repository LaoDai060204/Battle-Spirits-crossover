using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace BattleSpiritsCrossover {
 public sealed partial class Arena {
  Dictionary<string,byte[]> reliefs;
  RectTransform movieLayer,landingRig;
  int fragmentCount;
  System.IDisposable activeFilm;
  void InitCinema(){
   var file=Resources.Load<TextAsset>("BSC/Reliefs");
   reliefs=new Dictionary<string,byte[]>();
   try{if(file)reliefs=JsonUtility.FromJson<ReliefBook>(file.text).Decode()??reliefs;}
   catch(System.Exception e){Debug.LogWarning("Optional relief data ignored: "+e.Message);}
  }
  void StopFilm(){
   var film=activeFilm;
   activeFilm=null;
   film?.Dispose();
  }
  void StopCinema(){
   // Release the decoder and its target even when the owning coroutine never resumes.
   StopFilm();
   if(movieLayer){movieLayer.gameObject.SetActive(false);Destroy(movieLayer.gameObject);}
   movieLayer=null;RevealStand();fragmentCount=0;
  }
  RectTransform Cinema(){
   if(!movieLayer)movieLayer=Node(fx,"Spirit projections",U("SetupEffects/Projection"));
   movieLayer.SetAsLastSibling();
   return movieLayer;
  }
  ClashLayer Lines(Transform parent)=>Node(parent,"Combat light",U("SetupEffects/Clash")).GetComponent<ClashLayer>();
  Color Hue(int id)=>motifs.TryGetValue(db.cards[id].code,out var spec)?spec.hue:tones[db.cards[id].side];
  SpiritRelief Surface(RawImage art,int id,bool full,bool shatter=false,bool field=false){
   var mesh=art.GetComponent<SpiritRelief>();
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
  SpiritRelief Project(Transform parent,int id,Texture2D art,float width,float height,bool shatter=false,bool cardOnly=false){
   float s=Mathf.Min(width/art.width,height/art.height);
   var pic=Img(parent,art,U("FieldSpirit/Img_art__3",w:s*art.width,h:s*art.height));
   pic.raycastTarget=false;
   if(!shatter&&(cardOnly||!Raised(id))){
    var flat=pic.GetComponent<SpiritRelief>();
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
  // Ignore the old card-only default. Explicit choices in this version persist.
  const string PresentationKey="fieldPresentationV2";
  int Presentation=>Get(PresentationKey,1);
  string PresentationLabel=>Presentation==0?"CARD ONLY":Presentation==1?"SPIRIT 3D":"SUMMON VIDEO";
  void CyclePresentation()=>Set(PresentationKey,(Presentation+1)%3);
  bool Raised(int id)=>Presentation!=0&&db.cards[id].model&&SpiritFigure.Ready(db.cards[id].code);
  void RevealStand(){
   if(landingRig)landingRig.gameObject.SetActive(true);
   landingRig=null;
  }
  Texture2D ProjectionArt(int id){
   var model=Raised(id)?Model(id):null;
   return model?model:CardImage(id);
  }
  IEnumerator SummonScene(int id,Vector2 at,bool preview=false,bool secondary=false){
   if(skipScene)yield break;
   if(!db.cards[id].model)yield break;
   bool cardOnly=!Raised(id);
   var layer=Cinema();
   if(!secondary&&!preview&&!smoke&&!effects.light&&Get("pace",1)!=2&&Presentation==2){
    var state=new FilmState();
    // Advance only while this projection owns the screen. Disposing Film also
    // disposes PlayFilm, which stops the decoder and releases its render target.
    StopFilm();
    var playback=Film(layer,id,new Vector2(800,417),state);
    activeFilm=(System.IDisposable)playback;
    try{
     while(layer&&layer==movieLayer&&!skipScene&&ReferenceEquals(activeFilm,playback)&&playback.MoveNext())
      yield return playback.Current;
     if(!ReferenceEquals(activeFilm,playback))yield break;
    }finally{if(ReferenceEquals(activeFilm,playback))StopFilm();}
    if(!layer||layer!=movieLayer)yield break;
    if(skipScene){RevealStand();yield break;}
    if(state.complete){
     Emit(DuelCue.Summon,at,Hue(id));
     RevealStand();
     yield break;
    }
    cardOnly=true;
   }
   // Load the projection only when needed. A failed clip uses the layered
   // illustration immediately, without decoding an additional model texture.
   var art=cardOnly?CleanPicture(id,false,out _):ProjectionArt(id);
   if(!art)art=CardImage(id);
   if(cardOnly)StampAt(DuelEffectLayer.Stamp.Arrival,at,db.cards[id].side,97);
   if(cardOnly||!art)Emit(DuelCue.Buff,at,Hue(id));
   if(!art){if(!secondary&&!preview)RevealStand();yield break;}
   var gate=Lines(layer);
   Accent(ClashLayer.Mode.Gate,.26f);
   bool compact=secondary||effects.light||cardOnly;
   var mesh=Project(layer,id,art,compact?234:preview?430:558,compact?222:preview?368:465,cardOnly:cardOnly);
   if(mesh.figure)mesh.move=FigureMove.Summon;
   var light=Hue(id);
   Orbit orbit=null;
   if(!secondary&&!effects.light){
    if(chime)audioOut.PlayOneShot(chime,.32f);
    if(!mesh.figure)orbit=AttachOrbit((RectTransform)mesh.transform,light);
   }
   float tall=((RectTransform)mesh.transform).sizeDelta.y;
   float duration=(compact?.58f:mesh.figure?1.46f:1.07f)*(Get("pace",1)==2?.54f:1);
   var hero=preview?at:secondary?at+Vector2.up*66:Vector2.Lerp(at,new Vector2(800,393),.79f);
   for(float t=0;t<1&&!skipScene&&layer&&layer==movieLayer&&mesh&&gate;t+=Time.unscaledDeltaTime/duration){
    float rise=1-Mathf.Pow(1-Mathf.Clamp01(t/.44f),3);
    float land=Mathf.SmoothStep(0,1,(t-.62f)/.38f);
    float size=Mathf.Lerp(.055f,1,rise)*(1+.065f*Mathf.Sin(t*Mathf.PI*3));
    size=Mathf.Lerp(size,preview?.86f:Mathf.Min(.84f,113f/tall),land);
    Vector2 pos=Vector2.Lerp(at,hero,rise*(1-land));
    pos.y-=Mathf.Sin(Mathf.PI*t)*24;
    Put(mesh,pos,size);
    orbit?.Draw(t);
    mesh.Pose(-45*(1-rise)+13*Mathf.Sin(5*t)*(1-land),65*(1-rise)-7*Mathf.Sin(Mathf.PI*t),1,t);
    gate.Frame(ClashLayer.Mode.Gate,at,pos+Vector2.up*(tall*size*.46f),t,light,compact);
    yield return null;
   }
   if(!secondary&&!preview&&layer&&layer==movieLayer)RevealStand();
   if(gate)Destroy(gate.gameObject);
   if(mesh)Destroy(mesh.gameObject);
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
   for(float t=0;t<1&&!skipScene&&layer&&layer==movieLayer&&slash;t+=Time.unscaledDeltaTime/duration){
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
    for(float t=0;t<1&&!skipScene&&layer&&layer==movieLayer&&mesh;t+=Time.unscaledDeltaTime/recovery){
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
   for(float t=0;t<1&&!skipScene&&layer&&layer==movieLayer&&shield;t+=Time.unscaledDeltaTime/duration){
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
   float duration=Get("pace",1)==2?.38f:.76f;
   Put(mesh,at,1,rotation);
   for(float t=0;t<1&&!skipScene&&layer&&layer==movieLayer&&mesh&&sparks;t+=Time.unscaledDeltaTime/duration){
    mesh.Pose(0,0,0,t);
    sparks.Frame(ClashLayer.Mode.Crack,at,at,t,Hue(id),effects.light);
    yield return null;
   }
   if(layer&&layer==movieLayer)fragmentCount--;
   if(mesh)Destroy(mesh.gameObject);
   if(sparks)Destroy(sparks.gameObject);
  }
 }
}
