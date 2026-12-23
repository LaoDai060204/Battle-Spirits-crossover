using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BattleSpiritsCrossover {
 public sealed partial class Arena {
  // Full illustrations and full card prints have distinct caches. The original
  // reader and the card backs never consume this layer.
  readonly Dictionary<string,Texture2D> illustrations=new Dictionary<string,Texture2D>();
  Texture2D artSky;
  Texture2D CleanPicture(int id,bool small,out bool restored){
   restored=false;
   const string folder="Picture/Artwork";
   if(small){
    var preview=ReadArt(id,folder+"/Preview");
    if(preview)return preview;
   }
   var full=ReadArt(id,folder);
   if(full)return full;
   var card=db.cards[id];
   string previewKey="BSC/Restored/"+card.code;
   if(!illustrations.TryGetValue(previewKey,out var standard))
    illustrations[previewKey]=standard=Resources.Load<Texture2D>(previewKey);
   if(standard){restored=true;return standard;}
   if(card.model)return Model(id);
   string key="BSC/Artwork/"+card.code;
   if(!illustrations.TryGetValue(key,out var bundled))
    illustrations[key]=bundled=Resources.Load<Texture2D>(key);
   return bundled;
  }
  Texture2D ReadArt(int id,string folder){
   var code=db.cards[id].code;
   var key=folder+"/"+code;
   if(illustrations.TryGetValue(key,out var hit))return hit;
   var alias=files.Alternate(code);
   var tex=alias!=null?Picture(alias,folder):null;
   if(!tex)tex=Picture(code,folder);
   illustrations[key]=tex;
   return tex;
  }
  Texture2D ArtSky(){
   if(artSky)return artSky;
   // A single shared, tinted backdrop behind transparent character cutouts.
   artSky=Paint(512,512,(u,v)=>{
    float x=u-.5f,y=v-.52f,r=Mathf.Sqrt(x*x+y*y);
    float ray=Mathf.Cos(28*Mathf.Atan2(y,x)+6*r);
    float light=Mathf.Clamp01(1.06f-1.8f*r);
    float rim=Mathf.Clamp01(1-Mathf.Abs(r-.38f)*260);
    float k=.09f+light*light*.84f+rim*.28f+ray*light*.055f;
    return new Color(k,k+.024f,k+.091f,1);
   });
   return artSky;
  }
  void PresentArt(RawImage view,int id,bool zoom=false,bool highResolution=false){
   var rect=view.rectTransform;
   var size=rect.rect.size;
   float ratio=size.x/Mathf.Max(1,size.y);
   bool tile=!zoom&&ratio<1;
   var image=CleanPicture(id,tile,out bool restored);
   var overlay=rect.Find("Illustration") as RectTransform;
   BindImage(view,ArtSky(),Color.Lerp(Suit(db.cards[id]),Color.white,.23f));
   if(!image){
    if(overlay)overlay.gameObject.SetActive(false);
    return;
   }
   if(!overlay){
    overlay=(RectTransform)new GameObject("Illustration",typeof(RectTransform),typeof(CanvasRenderer),typeof(RawImage)).transform;
    overlay.SetParent(rect,false);
    overlay.SetAsFirstSibling(); // keep the foil rim above it on recycled rail slots
    overlay.anchorMin=overlay.anchorMax=overlay.pivot=new Vector2(.5f,.5f);
   }
   overlay.gameObject.SetActive(true);
   var face=EnsureUI<RawImage>(overlay);
   if(face.TryGetComponent<RestoredZoom>(out var loader)&&loader)loader.CancelLoad();
   face.raycastTarget=false;
   BindImage(face,image);
   if(printClarity)face.material=printClarity;
   if(highResolution&&restored)
    EnsureUI<RestoredZoom>(face).Open(db.cards[id].code);
   float scale=Mathf.Min(size.x/image.width,size.y/image.height);
   // Avoid hiding heads under the two upper badges on deck tiles.
   if(tile)scale=Mathf.Min(scale,size.y*.81f/image.height);
   overlay.sizeDelta=new Vector2(image.width*scale,image.height*scale);
   overlay.anchoredPosition=tile?Vector2.down*(size.y*.035f):Vector2.zero;
   if(highResolution){
    FaceSheen(overlay,id);
    view.raycastTarget=true;
    PrintReader.Attach(rect,overlay);
   }
  }
  static bool LiveArtReady(Transform pane){
   if(!pane)return false;
   var target=Layer(pane,"ArtMask");
   var child=target.transform.Find("PrintedFace/Illustration");
   if(child&&child.gameObject.activeSelf){
    if(!child.TryGetComponent<RawImage>(out var face)||!face)return false;
    return face.texture&&face.texture!=Texture2D.whiteTexture&&face.uvRect==new Rect(0,0,1,1)
     &&face.rectTransform.rect.width>0&&face.rectTransform.rect.height>0;
   }
   return false;
  }
 }
}
