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
   signatures=Node(fx,"Card signatures",0,0,1600,900).gameObject.AddComponent<CardSignatureLayer>();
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
   }catch(System.ArgumentException e){Debug.LogWarning(e.Message);}
  }
  void Signature(int id,Vector2 at,bool top,float scale=1){
   if(!motifs.TryGetValue(db.cards[id].code,out var spec))return;
   if(scale>=.8f&&Time.unscaledTime>=soundAfter){
    soundAfter=Time.unscaledTime+.13f;
    audioOut.PlayOneShot(Stinger(id,spec),.42f);
   }
   signatures.lite=effects.light;
   signatures.Play(spec,at,top,Get("fast")==1,scale);
  }
  void GalleryCard(int id){
   Close();signatures.ResetLayer();
   galleryIndex=CardRail.Index(id,db.cards.Length);
   var card=db.cards[galleryIndex];
   var p=Panel();
   Txt(p,"CARD EFFECTS     /     "+(galleryIndex+1)+" OF "+db.cards.Length,92,38,1416,57,34,Teal);
   Face(p,galleryIndex,138,128,389);
   Txt(p,card.title,552,117,975,66,36,Gold);
   Txt(p,card.code+"   /   "+card.kind,554,190,975,42,22);
   var center=new Vector2(1030,453);
   Img(p,glow,686,210,688,486,tones[card.side]*.45f);
   Art(p,galleryIndex,796,275,468,350);
   string title=motifs.TryGetValue(card.code,out var data)?data.name:"Standard effect";
   Txt(p,title,573,665,919,64,33,Teal,FontStyle.BoldAndItalic);
   void Replay(){signatures.ResetLayer();Signature(galleryIndex,center,false,1.5f);}
   Btn("PREVIOUS",84,787,270,64,()=>GalleryCard(galleryIndex-1),false,p);
   Btn("NEXT",361,787,237,64,()=>GalleryCard(galleryIndex+1),false,p);
   Btn("REPLAY",608,787,288,64,Replay,true,p);
   Btn("GENERAL FX",906,787,306,64,()=>{signatures.ResetLayer();PreviewEffects();},false,p);
   Replay();
  }
 }
}
