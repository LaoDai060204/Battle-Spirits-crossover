using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BattleSpiritsCrossover {
 // Cache asset templates only, never objects from the previous page.
 internal sealed class PrefabViews {
  readonly Dictionary<string,RectTransform> layouts=new Dictionary<string,RectTransform>();
  readonly Dictionary<string,RectTransform> parts=new Dictionary<string,RectTransform>();
  RectTransform Layout(string name){
   if(layouts.TryGetValue(name,out var cached))return cached;
   var asset=Resources.Load<GameObject>((name=="MainMenu"?"BSC/":"BSC/UI/")+name);
   if(!asset)throw new InvalidOperationException("Missing layout "+name);
   return layouts[name]=(RectTransform)asset.transform;
  }
  public RectTransform Spawn(string name,Transform parent){
   var instance=UnityEngine.Object.Instantiate(Layout(name),parent,false);
   instance.name=name;
   return instance;
  }
  public RectTransform Mount(string name,Transform parent){
   var screen=Spawn(name,parent);
   // Conditional alternatives share a page. Show them only when bound.
   foreach(Transform child in screen)child.gameObject.SetActive(false);
   return screen;
  }
  public RectTransform Template(string key){
   if(parts.TryGetValue(key,out var part))return part;
   int slash=key.IndexOf('/');
   var root=Layout(key.Substring(0,slash));
   part=root.Find(key.Substring(slash+1)) as RectTransform;
   if(!part)throw new InvalidOperationException("Missing UI part "+key);
   return parts[key]=part;
  }
 }

 internal readonly struct UiPart {
  readonly RectTransform source;
  readonly Vector2 offset,size;
  public float Width=>size.x;
  public float Height=>size.y;
  public UiPart(RectTransform template,float x,float y,float w,float h){
   source=template;
   offset=new Vector2(x,-y);
   size=source.sizeDelta+new Vector2(w,h);
  }
  public void Place(RectTransform t,float height){
   t.anchorMin=source.anchorMin;t.anchorMax=source.anchorMax;
   t.pivot=source.pivot;
   t.sizeDelta=new Vector2(size.x,height);
   Vector2 delta=t.sizeDelta-source.sizeDelta;
   t.anchoredPosition=source.anchoredPosition+offset+
    new Vector2(t.pivot.x*delta.x,(t.pivot.y-1)*delta.y);
  }
  public RectTransform Take(Transform parent){
   // Consume the page's first copy, clone the asset for repeats and nested groups.
   RectTransform t=null;
   if(parent.name==source.parent.name){
    var existing=parent.Find(source.name);
    if(existing&&!existing.gameObject.activeSelf)t=(RectTransform)existing;
   }
   if(t==null)t=UnityEngine.Object.Instantiate(source,parent,false);
   Place(t,size.y);t.SetAsLastSibling();t.gameObject.SetActive(true);
   return t;
  }
 }

 public sealed partial class Arena {
  readonly PrefabViews views=new PrefabViews();
  UiPart U(string key,float x=0,float y=0,float w=0,float h=0)=>
   new UiPart(views.Template(key),x,y,w,h);
  RectTransform Node(Transform p,string label,UiPart slot){
   var t=slot.Take(p);t.name=label;return t;
  }
  // Start with the full texture on every view, including Inspection, the
  // zoom reader and the Spirit render target. Atlas callers crop afterwards.
  static void BindImage(RawImage target,Texture texture,Color? tint=null){
   target.material=null;
   target.color=tint??White;
   target.canvasRenderer.SetColor(Color.white);
   target.uvRect=new Rect(0,0,1,1);
   target.texture=texture;
   target.enabled=true;
  }
  RawImage Img(Transform p,Texture texture,UiPart slot,Color? tint=null){
   var g=slot.Take(p).GetComponent<RawImage>();
   BindImage(g,texture,tint);return g;
  }
  RawImage Box(Transform p,UiPart slot,Color color)=>Img(p,Texture2D.whiteTexture,slot,color);
  Text Txt(Transform p,string s,UiPart slot,Color? c=null){
   var t=slot.Take(p).GetComponent<Text>();
   if(!t.font)t.font=s!=null&&s.Length>45?reading:font;t.text=s;t.color=c??t.color;
   return t;
  }
  MetalButton highlighted;
  RectTransform Btn(string label,UiPart slot,Action act,bool accent=false,Transform parent=null){
   var t=slot.Take(parent??root);t.name=label;
   var rim=t.GetComponent<RawImage>();rim.texture=plate;rim.color=accent?Gold:Teal;
   var metal=t.GetComponent<MetalButton>();
   metal.accent=accent;
   rim.SetVerticesDirty();
   var title=t.Find("Caption").GetComponent<Text>();
   if(t.sizeDelta.x>=160){
    title.rectTransform.offsetMin=new Vector2(16,title.rectTransform.offsetMin.y);
    title.rectTransform.offsetMax=new Vector2(-16,title.rectTransform.offsetMax.y);
    title.resizeTextForBestFit=true;title.resizeTextMinSize=11;title.resizeTextMaxSize=Mathf.Max(16,title.fontSize);
   }
   if(!title.font)title.font=font;title.text=label;if(accent)title.color=Gold;
   var pulse=Bind(t,rim,act);
   if(metal.major){
    title.color=White;
    if(accent)highlighted=metal;
    pulse.onHover+=()=>{
     if(highlighted&&highlighted!=metal)highlighted.Mark(false);
     highlighted=metal;metal.Mark(true);
    };
   }
   return t;
  }
  void Portrait(Transform p,int i,UiPart slot){
   Img(p,actors[i],slot,Get("style2")==1?new Color(.86f,1,.98f):White).uvRect=new Rect(.285f,.67f,.43f,.29f);
  }
  void Sleeve(Transform p,int i,UiPart slot){
   Img(p,skins,slot,Get("style1")==1?Gold:White).uvRect=i==0?UV(skins,423,286,326,469):UV(skins,873+189*(i%4),266+187*(i/4),147,162);
  }
  void Art(Transform parent,int id,UiPart slot){
   var image=Raised(id)?Model(id):null;
   if(!image)image=CardImage(id);
   var t=Img(parent,image,slot).rectTransform;
   float scale=Mathf.Min(t.sizeDelta.x/image.width,t.sizeDelta.y/image.height);
   t.sizeDelta=new Vector2(image.width*scale,image.height*scale);
  }
 }
}
