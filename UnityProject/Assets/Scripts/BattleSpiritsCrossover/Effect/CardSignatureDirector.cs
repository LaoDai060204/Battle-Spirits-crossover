using System.Collections.Generic;
using UnityEngine;
namespace BattleSpiritsCrossover {
 public sealed partial class Arena {
  CardSignatureLayer signatures;
  readonly Dictionary<string,SignatureSpec> motifs=new Dictionary<string,SignatureSpec>();
  int galleryIndex;
  readonly Dictionary<int,AudioClip> stingers=new Dictionary<int,AudioClip>();
  float soundAfter;
  AudioClip Stinger(int id,SignatureSpec spec){
   if(stingers.TryGetValue(id,out var cached))return cached;
   const int rate=24000;
   int key=(int)spec.shape;
   float root=174.61f*Mathf.Pow(2,(key%12+db.cards[id].side*2)/12f);
   int third=db.cards[id].side==1?3:4;
   float[] samples=new float[rate/2];
   for(int n=0;n<samples.Length;n++){
    float time=n/(float)rate;
    float amp=0;
    for(int note=0;note<3;note++){
     float t=time-note*(.038f+spec.count*.003f);
     if(t<0)continue;
     float ratio=note==0?1:note==1?Mathf.Pow(2,third/12f):1.5f+spec.count*.05f;
     float phase=6.283185f*root*ratio*t;
     amp+=(Mathf.Sin(phase)+.23f*Mathf.Sin(phase*2.005f))*Mathf.Exp(-t*(9+key%6))*Mathf.Min(1,t*165);
    }
    samples[n]=amp*.23f*Mathf.Min(1,(samples.Length-n)/300f);
   }
   var clip=AudioClip.Create(spec.name,samples.Length,1,rate,false);
   clip.SetData(samples,0);stingers[id]=clip;return clip;
  }
  void LoadSignatures(){
   signatures=EnsureUI<CardSignatureLayer>(Node(fx,"Card signatures",U("LoadSignatures/Node_Card_signatures")));
   signatures.raycastTarget=false;
   var file=Resources.Load<TextAsset>("BSC/CardSignatures");
   if(!file)return;
   try{
    var book=JsonUtility.FromJson<SignatureBook>(file.text);
    if(book?.entries==null)return;
    foreach(var item in book.entries){
     if(item!=null&&item.Parse()&&!motifs.ContainsKey(item.code))motifs.Add(item.code,item);
     else Debug.LogWarning("Invalid card signature: "+item?.code);
    }
    OverrideMotifs();
   }catch(System.Exception e){Debug.LogWarning(e.Message);}
  }
  void Signature(int id,Vector2 at,bool top,float scale=1){
   if(skipScene&&page=="Battle"&&!modal)return;
   bool live=page=="Battle"&&(!modal||ReadingCard);
   if(scale>=1){
    var card=db.cards[id];
    bool premium=Rare(card)||page=="Battle"&&duel!=null&&id==(top?keys[Rival]:Key());
    bool feature=premium||card.SoulMagic;
    StampAt(DuelEffectLayer.Stamp.Arrival,at,card.side,feature?91:63,premium);
    if(feature)PushField();
   }
   if(!motifs.TryGetValue(db.cards[id].code,out var spec))return;
   if(!live&&scale>=.8f&&Time.unscaledTime>=soundAfter){
    soundAfter=Time.unscaledTime+.13f;
    audioOut.PlayOneShot(Stinger(id,spec),.42f);
   }
   signatures.lite=effects.light||live&&ReducedMotion;
   if(live)scale*=ReducedMotion?.46f:.73f;
   signatures.Play(spec,at,top,EffectScale,scale);
  }
  int galleryMode;
  bool foilGallery;
  bool InCollection(int id)=>foilGallery?Get("foil"+id)>0:Owned(id)>0;
  void GalleryCard(int id){
   Close();signatures.ResetLayer();
   int direction=id<galleryIndex?-1:1;
   galleryIndex=CardRail.Index(id,db.cards.Length);
   int collected=0;
   for(int i=0;i<db.cards.Length;i++)if(InCollection(i))collected++;
   bool empty=galleryMode==1&&collected==0||galleryMode==2&&collected==db.cards.Length;
   for(int i=0;!empty&&i<db.cards.Length&&galleryMode!=0&&InCollection(galleryIndex)!=(galleryMode==1);i++)
    galleryIndex=CardRail.Index(galleryIndex+direction,db.cards.Length);
   var card=db.cards[galleryIndex];
   var p=Panel();
   if(page=="Battle")returnToEffects=p;
   ActionKey(p,new[]{"ALL","OWNED","MISSING"}[galleryMode]+"   "+collected+" / "+db.cards.Length,271,61,355,()=>{galleryMode=(galleryMode+1)%3;GalleryCard(galleryIndex);});
   ActionKey(p,foilGallery?"FOIL":"NORMAL",269,742,268,()=>{foilGallery=!foilGallery;galleryMode=0;GalleryCard(galleryIndex);});
   if(empty){
    MediaLabel(p,galleryMode==1?"NO CARDS OWNED IN THIS FINISH":"COLLECTION COMPLETE",800,410,1170,80,Gold);
    ActionKey(p,"SHOW ALL",800,535,320,()=>{galleryMode=0;GalleryCard(galleryIndex);},true);
    return;
   }
   UtilityFrame(p,"Txt_CARD_EFFECTS");
   Txt(p,"CARD EFFECTS     /     "+(galleryIndex+1)+" OF "+db.cards.Length,U("SignatureGallery/Txt_CARD_EFFECTS"),Teal);
   var print=Face(p,galleryIndex,U("SignatureGallery/Face"),false,()=>GalleryCard(galleryIndex),foilGallery&&InCollection(galleryIndex));
   if(!InCollection(galleryIndex))print.gameObject.AddComponent<CanvasGroup>().alpha=.42f;
   int copies=foilGallery?Get("foil"+galleryIndex):Owned(galleryIndex);
   string origin=foilGallery?"PACK":new[]{"STARTER","FIXED SET","STORY","PACK"}[Mathf.Clamp(Get("source."+galleryIndex),0,3)];
   MediaLabel(p,copies==0?"NOT OWNED":"x"+copies+"   /   "+origin,1311,63,434,45,Gold);
   Txt(p,card.title,U("SignatureGallery/Txt_cardtitle"),Gold);
   Txt(p,card.code+"   /   "+card.kind,U("SignatureGallery/Txt"));
   var center=new Vector2(1030,453);
   Img(p,glow,U("SignatureGallery/Img_glow"),tones[card.side]*.45f);
   SpiritFigure display=null;
   if(Raised(galleryIndex)&&Model(galleryIndex)){
    var portrait=Img(p,Model(galleryIndex),U("FieldSpirit/Img_art__3",x:830,y:253,w:400,h:400));
    var sculpture=Surface(portrait,galleryIndex,!effects.light);
    display=sculpture.figure;
    if(!display)portrait.enabled=false;
   }
   if(!display)Art(p,galleryIndex,U("SignatureGallery/Art"));
   string title=motifs.TryGetValue(card.code,out var data)?data.name:"Standard effect";
   Txt(p,title,U("SignatureGallery/Txt_title"),Teal);
   void Replay(){StopCinema();if(display)display.Turntable(1.5f);signatures.ResetLayer();Signature(galleryIndex,center,false,1.5f);}
   Btn("PREVIOUS",U("SignatureGallery/Btn_PREVIOUS"),()=>GalleryCard(galleryIndex-1),false,p);
   Btn("NEXT",U("SignatureGallery/Btn_NEXT"),()=>GalleryCard(galleryIndex+1),false,p);
   Btn("REPLAY",U("SignatureGallery/Btn_REPLAY"),Replay,true,p);
   Btn("GENERAL FX",U("SignatureGallery/Btn_GENERAL_FX"),()=>{signatures.ResetLayer();PreviewEffects();},false,p);
   Replay();
  }
 }
}
