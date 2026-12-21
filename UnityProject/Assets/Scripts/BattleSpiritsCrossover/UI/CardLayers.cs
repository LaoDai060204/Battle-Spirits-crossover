using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace BattleSpiritsCrossover {
 public sealed partial class Arena {
  [Serializable] sealed class PrintStyle {
   public string code="",rarity="",family="";
  }
  [Serializable] sealed class PrintStyles {public PrintStyle[] cards=Array.Empty<PrintStyle>();}
  readonly Dictionary<string,PrintStyle> styles=new Dictionary<string,PrintStyle>();
  RectTransform inspectorTemplate;
  Texture2D tileHighlight;
  TMP_FontAsset cardFont;
  Material numerals;
  static readonly Color Paper=new Color(10/255f,15/255f,31/255f);
  static readonly Color[] suits={new Color(.98f,.2f,.16f),new Color(.68f,.32f,1),new Color(.12f,.91f,.49f),
   new Color(.13f,.61f,1),new Color(.91f,.95f,1),new Color(1,.81f,.12f)};
  static readonly Regex Keywords=new Regex(@"\b(Soul\s?Magic|Flash|Lv\s?[123]|EX|BP|Cost)\b",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
  static string Emphasize(string s)=>Keywords.Replace((s??"").Replace("<","‹").Replace(">","›"),m=>{
   string k=m.Value.ToUpperInvariant();
   string color=k=="FLASH"?"FFC94A":k.StartsWith("SOUL")?"FF6B4A":k.StartsWith("LV")?"3DE0FF":k=="EX"?"A6FF7A":"FFFFFF";
   return "<color=#"+color+"><b>"+m.Value+"</b></color>";
  });
  void InitCardLayers(){
   var clarity=Resources.Load<Shader>("BSC/PrintClarity");
   if(clarity&&clarity.isSupported)printClarity=new Material(clarity);
   cardTemplate=Resources.Load<GameObject>("BSC/DeckCardTile").GetComponent<RectTransform>();
   inspectorTemplate=Resources.Load<GameObject>("BSC/InspectorCardView").GetComponent<RectTransform>();
   var data=Resources.Load<TextAsset>("BSC/CardPresentation");
   try{
    if(data)foreach(var row in JsonUtility.FromJson<PrintStyles>(data.text)?.cards??Array.Empty<PrintStyle>()){
     if(row!=null&&!string.IsNullOrEmpty(row.code))
      styles[row.code]=row;
    }
   }catch(ArgumentException ex){Debug.LogWarning("Card presentation overrides skipped. "+ex.Message);}
   tileHighlight=Paint(128,188,(x,y)=>x<.02f||x>.98f||y<.014f||y>.986f?White:Color.clear);
   try{
   if(Resources.Load("TMP Settings")&&Shader.Find("TextMeshPro/Mobile/Distance Field")){
    var source=Resources.Load<Font>("BSC/InterfaceFont")??Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
    cardFont=TMP_FontAsset.CreateFontAsset(source,90,6,GlyphRenderMode.SDFAA,2048,2048,AtlasPopulationMode.Dynamic,true);
    if(cardFont){
     var mat=cardFont.material;
     mat.EnableKeyword("UNDERLAY_ON");mat.SetColor("_UnderlayColor",new Color(0,0,0,.6f));mat.SetFloat("_UnderlayOffsetY",-1);
     numerals=new Material(mat);numerals.EnableKeyword("OUTLINE_ON");numerals.SetFloat("_OutlineWidth",.15f);numerals.SetColor("_OutlineColor",Color.black);
    }
   }
   }catch(Exception ex){cardFont=null;Debug.LogWarning(ex.Message);}
   if(!cardFont)Debug.LogWarning("Card SDF unavailable. Using live UI text. Import TMP Essential Resources.");
  }
  PrintStyle StyleFor(Card c)=>styles.TryGetValue(c.code,out var v)?v:new PrintStyle{rarity=Rare(c)?"X":"?",family=c.code};
  static RawImage Layer(Transform parent,string path)=>parent.Find(path).GetComponent<RawImage>();
  static Color Suit(Card c)=>suits[Mathf.Clamp(c.side,0,suits.Length-1)];
  float Letter(Transform rootView,string path,string label,float size,Color tint,bool bold=false,bool body=false,bool number=false){
   var slot=(RectTransform)rootView.Find(path);
   bool title=path=="Name"||path=="PrintTitle"||path=="Title"||path=="Lineage";
   bool fit=title||path=="Serial"||path=="Power"||path=="CostValue"||path=="TypeFlag"||path=="Cores"||path=="Level";
   int minimum=path=="Lineage"?10:title?15:Mathf.RoundToInt(size*.72f);
   if(cardFont){
    var t=slot.GetComponent<TextMeshProUGUI>()??slot.gameObject.AddComponent<TextMeshProUGUI>();
    t.font=cardFont;t.fontSharedMaterial=number?numerals:cardFont.material;t.raycastTarget=false;
    t.fontSize=size;t.fontStyle=bold?FontStyles.Bold:FontStyles.Normal;t.color=tint;t.richText=true;
    t.alignment=body?TextAlignmentOptions.TopLeft:TextAlignmentOptions.Center;
    t.enableAutoSizing=fit;
    if(fit){t.fontSizeMin=minimum;t.fontSizeMax=size;}
    t.text=label;
    return body?t.GetPreferredValues(label,slot.rect.width,Mathf.Infinity).y:0;
   }
   var backup=slot.GetComponent<Text>()??slot.gameObject.AddComponent<Text>();
   backup.font=reading;backup.fontSize=Mathf.RoundToInt(size);backup.color=tint;backup.raycastTarget=false;
   backup.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;backup.supportRichText=true;
   backup.alignment=body?TextAnchor.UpperLeft:TextAnchor.MiddleCenter;backup.resizeTextForBestFit=fit;
   backup.resizeTextMinSize=minimum;backup.resizeTextMaxSize=Mathf.RoundToInt(size);backup.lineSpacing=body?1.28f:1;
   backup.text=Regex.Replace(label,@"</?line-height[^>]*>","");
   return body?backup.preferredHeight:0;
  }
  bool ShowSheen(int id){
   // A foil finish can add a static rim. Only X-Rare and the active KEY move.
   return Rare(db.cards[id])||id==(page=="Edit"?draftKey:Key());
  }
  void FaceSheen(RectTransform view,int id,bool key=false){
   bool visible=key||ShowSheen(id);
   var slot=view.Find("Prism") as RectTransform;
   if(!slot&&!visible)return;
   if(!slot){
    slot=(RectTransform)new GameObject("Prism",typeof(RectTransform),typeof(CanvasRenderer),typeof(Prism)).transform;
    slot.SetParent(view,false);
    slot.anchorMin=Vector2.zero;slot.anchorMax=Vector2.one;
    slot.sizeDelta=slot.anchoredPosition=Vector2.zero;
   }
   slot.gameObject.SetActive(visible);
   if(!visible)return;
   var shine=slot.GetComponent<Prism>();
   shine.raycastTarget=false;
   shine.strength=Rare(db.cards[id])?.135f:.105f;
  }
  void FinishArt(RectTransform r,int id,bool foil,bool key=false){
   var c=db.cards[id];
   Layer(r,"FrameBorder").color=Suit(c);
   var art=Layer(r,"ArtMask");
   if(foil||Rare(c)){
    var inset=art.transform.Find("FoilRim");
    if(!inset){
     var rim=new GameObject("FoilRim",typeof(RectTransform),typeof(CanvasRenderer),typeof(RawImage));
     inset=rim.transform;inset.SetParent(art.transform,false);
     var box=(RectTransform)inset;box.anchorMin=Vector2.zero;box.anchorMax=Vector2.one;
     box.sizeDelta=box.anchoredPosition=Vector2.zero;
     var graphic=rim.GetComponent<RawImage>();graphic.raycastTarget=false;
     BindImage(graphic,tileHighlight,new Color(.69f,.81f,.94f,.52f));
    }
    inset.gameObject.SetActive(true);
   }else if(art.transform.Find("FoilRim") is Transform oldRim)oldRim.gameObject.SetActive(false);

   FaceSheen(r,id,key);
  }
  void DressTile(RectTransform r,int id,int count=-1,bool key=false,bool dim=false,bool? finish=null){
   FinishArt(r,id,finish??Get("foil"+id)>0,key);
   var ring=Layer(r,"HoverHighlight");BindImage(ring,tileHighlight,Gold);ring.enabled=false;
   // The layered face owns the cost, rarity and rules.
   foreach(var part in new[]{"CostBadge","Cost","RarityTag","Rarity","KeyStar"})
    r.Find(part).gameObject.SetActive(false);
   float w=r.rect.width,h=r.rect.height;
   LayoutFace(Layer(r,"ArtMask"),id,w,h,Mathf.Clamp(w*.014f,1,2),false);
   r.Find("CountBadge").gameObject.SetActive(false);
   var number=(RectTransform)r.Find("Count");number.gameObject.SetActive(count>=0);
   if(count<0&&r.Find("KeyBase") is Transform prior)prior.gameObject.SetActive(false);
   if(count>=0){
    float size=Mathf.Clamp(w*.186f,13,26);
    float inset=Mathf.Max(3,w*.03f);
    number.anchorMin=number.anchorMax=number.pivot=new Vector2(1,0);
    number.sizeDelta=new Vector2(size*2.25f,size*1.35f);
    number.anchoredPosition=new Vector2(-inset,inset);
    var badge=Layer(r,"CountBadge");
    badge.gameObject.SetActive(true);
    BindImage(badge,Texture2D.whiteTexture,count==0?new Color(0,0,0,.94f):new Color(0,0,0,.76f));
    badge.raycastTarget=false;
    var backing=badge.rectTransform;
    backing.anchorMin=backing.anchorMax=backing.pivot=new Vector2(1,0);
    backing.sizeDelta=number.sizeDelta+new Vector2(2,1);
    backing.anchoredPosition=number.anchoredPosition-new Vector2(1,.5f);
    var badgeEdge=badge.GetComponent<Outline>()??badge.gameObject.AddComponent<Outline>();
    badgeEdge.effectColor=Color.black;badgeEdge.effectDistance=new Vector2(.85f,-.85f);
    backing.SetAsLastSibling();
    Letter(r,"Count","×"+count.ToString("00"),size,count==0?Red:White,true,false,true);
    // TMP uses the shared outlined material. Only the uGUI fallback needs a mesh outline.
    var legacy=number.GetComponent<Text>();
    if(legacy){
     var outline=legacy.GetComponent<Outline>()??legacy.gameObject.AddComponent<Outline>();
     outline.effectColor=Color.black;outline.effectDistance=new Vector2(1.25f,-1.25f);
    }
    number.SetAsLastSibling();
    var star=Layer(r,"KeyStar");star.gameObject.SetActive(key);
    var keyBase=r.Find("KeyBase");
    if(keyBase)keyBase.gameObject.SetActive(key);
    if(key){
     EnsureStar();
     // Keep the cost stone at the upper left unobstructed.
     int diameter=Mathf.RoundToInt(size*1.35f),cx=Mathf.RoundToInt(inset+diameter*.5f);
     int cy=Mathf.RoundToInt(h-inset-diameter*.5f);
     var mark=PrintImage(r,"KeyBase",null,Footer,cx-diameter*.5f,cy-diameter*.5f,diameter,diameter);
     var keyEdge=mark.GetComponent<Outline>()??mark.gameObject.AddComponent<Outline>();
     keyEdge.effectColor=Color.black;keyEdge.effectDistance=new Vector2(.85f,-.85f);
     mark.transform.SetAsLastSibling();
     BindImage(star,starBadge,Gold);PlaceUI(star.rectTransform,cx,cy,diameter-3,diameter-3);star.transform.SetAsLastSibling();
    }
    ring.transform.SetAsLastSibling();
   }
   Layer(r,"DimOverlay").color=new Color(0,0,0,dim?.45f:0);
  }
  void TileHover(RectTransform r,Pulse pulse){
   var rim=Layer(r,"HoverHighlight");
   pulse.onHover+=()=>rim.enabled=true;pulse.leave+=()=>rim.enabled=false;
  }
  string EffectCopy(Card c){
   string effects=(c.SoulMagic?"Soul Magic   ":"")+(c.inherit?"EX Succession   ":"")+(c.releaseLv2?"True Release   ":"");
   if(effects!="")effects+="\n";
   effects+=c.effect;
   if(!string.IsNullOrEmpty(c.clubText)&&(duel==null||duel.clubPlus))effects+="\n\nCLUB+   "+c.clubText;
   return effects;
  }
  RectTransform Inspector(Transform parent,int id,int x,int y,int width,int height){
   var r=PlaceUI(Instantiate(inspectorTemplate,parent,false),x,y,width,height);
   r.name="InspectorCardView";
   foreach(string part in new[]{"Header","Surface","Name","Type","Cost","Reduce","Rarity","Family","Stats","Levels","Divider","Effects"})
    r.Find(part).gameObject.SetActive(false);
   FinishArt(r,id,Get("foil"+id)>0);
   var art=Layer(r,"ArtMask");
   LayoutFace(art,id,width,height,1,true);
   // Attach the prefab sheen to the moving sheet so zoom and pan stay registered.
   var sheen=(RectTransform)r.Find("Prism");
   sheen.SetParent(art.transform,false);
   sheen.anchorMin=Vector2.zero;sheen.anchorMax=Vector2.one;
   sheen.sizeDelta=sheen.anchoredPosition=Vector2.zero;
   return r;
  }
 }
}
