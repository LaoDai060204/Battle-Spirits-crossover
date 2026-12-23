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
