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
   public float left=.115f,right=.937f,portraitTop=.12f,top=.17f,bottom=.475f,focus=.525f;
  }
  [Serializable] sealed class PrintStyles {public PrintStyle[] cards=Array.Empty<PrintStyle>();}
  readonly Dictionary<string,PrintStyle> styles=new Dictionary<string,PrintStyle>();
  RectTransform inspectorTemplate;
  Texture2D disc,star,shadeStrip,tileHighlight;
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
   cardTemplate=Resources.Load<GameObject>("BSC/DeckCardTile").GetComponent<RectTransform>();
   inspectorTemplate=Resources.Load<GameObject>("BSC/InspectorCardView").GetComponent<RectTransform>();
   var data=Resources.Load<TextAsset>("BSC/CardPresentation");
   try{
    if(data)foreach(var row in JsonUtility.FromJson<PrintStyles>(data.text)?.cards??Array.Empty<PrintStyle>()){
     if(row!=null&&!string.IsNullOrEmpty(row.code)&&row.left>=0&&row.right<=1&&row.left<row.right&&
        row.top>=0&&row.portraitTop>=0&&row.bottom>Mathf.Max(row.top,row.portraitTop)&&row.bottom<=1)
      styles[row.code]=row;
    }
   }catch(ArgumentException ex){Debug.LogWarning("Card crop overrides skipped. "+ex.Message);}
   disc=Paint(128,128,(x,y)=>{
    float d=Vector2.Distance(new Vector2(x,y),new Vector2(.5f,.5f));
    return d>.49f?Color.clear:d>.43f?White:Paper;
   });
   shadeStrip=Paint(256,2,(x,y)=>Color.Lerp(new Color(.65f,.65f,.65f),new Color(.14f,.16f,.23f),x));
   tileHighlight=Paint(128,188,(x,y)=>x<.025f||x>.975f||y<.018f||y>.982f?White:Color.clear);
   star=Paint(128,128,(x,y)=>{
    x-=.5f;y-=.5f;
    float a=Mathf.Repeat(Mathf.Atan2(x,y)+Mathf.PI/5,2*Mathf.PI/5)-Mathf.PI/5;
    return Mathf.Sqrt(x*x+y*y)*Mathf.Cos(1.05f-Mathf.Abs(a))<.232f?White:Color.clear;
   });
   try{
   if(Resources.Load("TMP Settings")&&Shader.Find("TextMeshPro/Mobile/Distance Field")){
    var source=Resources.Load<Font>("BSC/InterfaceFont")??Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
    cardFont=TMP_FontAsset.CreateFontAsset(source,90,6,GlyphRenderMode.SDFAA,2048,2048,AtlasPopulationMode.Dynamic,true);
    if(cardFont){
     var mat=cardFont.material;
     mat.EnableKeyword("UNDERLAY_ON");mat.SetColor("_UnderlayColor",new Color(0,0,0,.6f));mat.SetFloat("_UnderlayOffsetY",-1);
     numerals=new Material(mat);numerals.SetFloat("_OutlineWidth",.15f);numerals.SetColor("_OutlineColor",Color.black);
    }
   }
   }catch(Exception ex){cardFont=null;Debug.LogWarning(ex.Message);}
   if(!cardFont)Debug.LogWarning("Card SDF unavailable. Using live UI text. Import TMP Essential Resources.");
  }
  PrintStyle StyleFor(Card c)=>styles.TryGetValue(c.code,out var v)?v:new PrintStyle{rarity=Rare(c)?"X":"?",family=c.code};
  static RawImage Layer(Transform parent,string path)=>parent.Find(path).GetComponent<RawImage>();
  static Color Suit(Card c)=>suits[Mathf.Clamp(c.side,0,suits.Length-1)];
  static Color Grade(string grade)=>grade=="X"?new Color(1,.74f,.13f):grade=="M"?suits[1]:grade=="R"?suits[3]:new Color(.64f,.71f,.8f);
  static Rect Crop(Texture image,PrintStyle s,float aspect){
   float top=aspect<1?s.portraitTop:s.top;
   float ratio=aspect*image.height/image.width;
   float w=Mathf.Min(s.right-s.left,(s.bottom-top)*ratio),h=w/ratio;
   return new Rect(Mathf.Clamp(s.focus-w/2,s.left,s.right-w),1-(top+s.bottom+h)/2,w,h);
  }
  void Artwork(RectTransform r,int id){
   var target=Layer(r,"ArtMask");var tex=CardImage(id);var size=target.rectTransform.rect.size;
   BindImage(target,tex);target.uvRect=Crop(tex,StyleFor(db.cards[id]),size.x/Mathf.Max(1,size.y));
   // The UV rectangle clips the picture itself. No duplicate texture or stencil pass.
  }
  float Letter(Transform rootView,string path,string label,float size,Color tint,bool bold=false,bool body=false,bool number=false){
   var slot=(RectTransform)rootView.Find(path);
   bool title=path=="Name";
   if(cardFont){
    var t=slot.GetComponent<TextMeshProUGUI>()??slot.gameObject.AddComponent<TextMeshProUGUI>();
    t.font=cardFont;t.fontSharedMaterial=number?numerals:cardFont.material;t.raycastTarget=false;
    t.fontSize=size;t.fontStyle=bold?FontStyles.Bold:FontStyles.Normal;t.color=tint;t.richText=true;
    t.alignment=body?TextAlignmentOptions.TopLeft:TextAlignmentOptions.Center;
    t.enableAutoSizing=title;
    if(title){t.fontSizeMin=16;t.fontSizeMax=20;}
    t.text=label;
    return body?t.GetPreferredValues(label,slot.rect.width,Mathf.Infinity).y:0;
   }
   var backup=slot.GetComponent<Text>()??slot.gameObject.AddComponent<Text>();
   backup.font=reading;backup.fontSize=Mathf.RoundToInt(size);backup.color=tint;backup.raycastTarget=false;
   backup.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;backup.supportRichText=true;
   backup.alignment=body?TextAnchor.UpperLeft:TextAnchor.MiddleCenter;backup.resizeTextForBestFit=title;
   backup.resizeTextMinSize=16;backup.resizeTextMaxSize=20;backup.lineSpacing=body?1.28f:1;
   backup.text=Regex.Replace(label,@"</?line-height[^>]*>","");
   return body?backup.preferredHeight:0;
  }
  void FinishArt(RectTransform r,int id,bool foil){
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
     BindImage(graphic,tileHighlight,new Color(1,.79f,.22f,.76f));
    }
    inset.gameObject.SetActive(true);
   }else if(art.transform.Find("FoilRim") is Transform oldRim)oldRim.gameObject.SetActive(false);
   Artwork(r,id);
   var shine=r.Find("Prism").GetComponent<Prism>();
   shine.gameObject.SetActive(foil||Rare(c));shine.raycastTarget=false;shine.strength=foil?.44f:.24f;
  }
  void DressTile(RectTransform r,int id,int count=-1,bool key=false,bool dim=false,bool? finish=null){
   var c=db.cards[id];var grade=StyleFor(c).rarity;
   FinishArt(r,id,finish??Get("foil"+id)>0);
   float unit=r.rect.width/100;
   var ring=Layer(r,"HoverHighlight");BindImage(ring,tileHighlight,Gold);ring.enabled=false;
   var cost=Layer(r,"CostBadge");BindImage(cost,disc,Rare(c)?Gold:Color.Lerp(Suit(c),White,.35f));
   Letter(r,"Cost",c.cost.ToString(),18*unit,White,true,false,true);
   Layer(r,"RarityTag").color=Grade(grade);
   Letter(r,"Rarity",grade,13*unit,Paper,true);
   Layer(r,"CountBadge").color=new Color(.02f,.04f,.1f,.86f);
   r.Find("CountBadge").gameObject.SetActive(count>=0);r.Find("Count").gameObject.SetActive(count>=0);
   if(count>=0)Letter(r,"Count","x"+count,15*unit,White,true);
   BindImage(Layer(r,"KeyStar"),star,Gold);r.Find("KeyStar").gameObject.SetActive(key);
   Layer(r,"DimOverlay").color=new Color(0,0,0,dim?.45f:0);
  }
  void TileHover(RectTransform r,Pulse pulse){
   var rim=Layer(r,"HoverHighlight");
   pulse.onHover+=()=>rim.enabled=true;pulse.leave+=()=>rim.enabled=false;
  }
  RectTransform Inspector(Transform parent,int id,int x,int y,int width,int height){
   var r=PlaceUI(Instantiate(inspectorTemplate,parent,false),x,y,width,height);
   r.name="InspectorCardView";
   var c=db.cards[id];var style=StyleFor(c);
   FinishArt(r,id,Get("foil"+id)>0);
   Layer(r,"Surface").color=Paper;BindImage(Layer(r,"Header"),shadeStrip,Suit(c));
   Layer(r,"Stats").color=new Color(.08f,.14f,.23f);Layer(r,"Divider").color=Suit(c);
   Letter(r,"Name",c.title,20,White,true);
   Letter(r,"Type",c.kind.ToUpperInvariant()+"   /   "+c.code+(c.exSymbol?"   /   EX":""),14,White,true);
   Letter(r,"Cost","COST  "+c.cost,17,White,true,false,true);
   Letter(r,"Reduce","REDUCE  "+(c.reduce==0?"0":new string('●',c.reduce)),15,Color.Lerp(Suit(c),White,.45f),true);
   Letter(r,"Rarity",style.rarity+(Get("foil"+id)>0?"  FOIL":""),15,Grade(style.rarity),true);
   Letter(r,"Family",style.family,15,White);
   string Level(int level,int cores,int bp)=>"<color=#3DE0FF>Lv"+level+"</color>    "+cores+" Core"+(cores==1?"":"s")+(bp>0?"     <b>"+bp+" BP</b>":"");
   string levels=c.kind=="Magic"?(c.SoulMagic?"Soul Magic":"Magic"):Level(1,c.Minimum,c.bp)+"\n"+Level(2,c.level,c.high)+(c.HasLv3?"\n"+Level(3,c.lv3Cores,c.lv3BP):"");
   Letter(r,"Levels",levels,17,White);
   var window=Layer(r,"Effects");window.color=Paper;window.raycastTarget=true;
   window.gameObject.AddComponent<RectMask2D>();
   var scroll=window.gameObject.AddComponent<ScrollRect>();scroll.viewport=window.rectTransform;
   scroll.horizontal=false;scroll.movementType=ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=32;
   var content=(RectTransform)new GameObject("Body",typeof(RectTransform),typeof(CanvasRenderer)).transform;
   content.SetParent(window.transform,false);content.anchorMin=new Vector2(0,1);content.anchorMax=Vector2.one;
   content.pivot=new Vector2(.5f,1);content.sizeDelta=Vector2.zero;content.anchoredPosition=Vector2.zero;
   string effects=(c.SoulMagic?"Soul Magic   ":"")+(c.inherit?"EX Succession   ":"")+(c.releaseLv2?"True Release   ":"");
   if(effects!="")effects+="\n";
   effects+=c.effect;
   if(!string.IsNullOrEmpty(c.clubText)&&(duel==null||duel.clubPlus))effects+="\n\nCLUB+   "+c.clubText;
   float h=Letter(window.transform,"Body","<line-height=128%>"+Emphasize(effects)+"</line-height>",17,White,false,true);
   content.sizeDelta=new Vector2(0,Mathf.Ceil(h)+8);scroll.content=content;
   return r;
  }
 }
}
