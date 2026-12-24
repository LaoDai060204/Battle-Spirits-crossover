using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace BattleSpiritsCrossover {
 // Radial facets use geometry in Canvas space. The shared badge supplies only
 // its opaque centre texel, so neither the atlas nor a glyph limits edge detail.
 internal sealed class KeyStarMesh:BaseMeshEffect {
  public override void ModifyMesh(VertexHelper mesh){
   if(!IsActive())return;
   mesh.Clear();
   Rect rect=graphic.rectTransform.rect;
   float pixel=1f/Mathf.Max(.01f,graphic.rectTransform.lossyScale.x);
   float radius=Mathf.Min(rect.width,rect.height)*.49f;
   if(radius<=0)return;
   Vector2 uv=new Vector2(.5f,.5f);
   mesh.AddVert(rect.center,new Color32(255,251,194,255),uv);
   for(int i=0;i<10;i++){
    float a=i*Mathf.PI*.2f;
    bool tip=(i&1)==0;
    var ray=new Vector2(Mathf.Sin(a),Mathf.Cos(a))*radius*(tip?1f:.47f);
    // Homothetic rings preserve the concave corners. The outer ring fades
    // across approximately one framebuffer pixel normal to each edge.
    float fringe=Mathf.Min(.26f,2.35f*pixel/radius);
    mesh.AddVert(rect.center+ray*(1-fringe-.13f),tip?new Color32(255,221,56,255):new Color32(210,116,12,255),uv);
    mesh.AddVert(rect.center+ray*(1-fringe),new Color32(255,244,164,255),uv);
    mesh.AddVert(rect.center+ray,new Color32(255,217,77,0),uv);
   }
   for(int i=0;i<10;i++){
    int a=i*3+1,b=(i+1)%10*3+1;
    mesh.AddTriangle(0,a,b);
    mesh.AddTriangle(a,a+1,b);
    mesh.AddTriangle(a+1,b+1,b);
    mesh.AddTriangle(a+1,a+2,b+1);
    mesh.AddTriangle(a+2,b+2,b+1);
   }
  }
 }
 public sealed partial class Arena {
  [Serializable] sealed class PrintStyle {
   public string code="",rarity="",family="";
  }
  [Serializable] sealed class PrintStyles {public PrintStyle[] cards=Array.Empty<PrintStyle>();}
  readonly Dictionary<string,PrintStyle> styles=new Dictionary<string,PrintStyle>();
  RectTransform inspectorTemplate;
  Texture2D tileHighlight,countShade,foilBevel;
  TMP_FontAsset cardFont;
  Material numerals;
  static readonly Color Paper=new Color(10/255f,15/255f,31/255f);
  static readonly Color[] suits={new Color(.98f,.2f,.16f),new Color(.68f,.32f,1),new Color(.12f,.91f,.49f),
   new Color(.13f,.61f,1),new Color(.91f,.95f,1),new Color(1,.81f,.12f)};
  static readonly Regex Keywords=new Regex(@"\b(Soul\s?Magic|Flash|Lv\s?[123]|EX|BP|Cost)\b",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
  static string Emphasize(string s)=>Keywords.Replace((s??"").Replace("<","‹").Replace(">","›"),m=>{
   string k=m.Value.ToUpperInvariant();
   string color=k=="FLASH"?"FFC94A":k.StartsWith("SOUL")?"FF9E86":k.StartsWith("LV")?"75E7FF":k=="EX"?"A6FF7A":"FFFFFF";
   return "<color=#"+color+"><b>"+m.Value+"</b></color>";
  });
  void InitCardLayers(){
   var clarity=Resources.Load<Shader>("BSC/PrintClarity");
   if(clarity&&clarity.isSupported)printClarity=new Material(clarity);
   var cardTemplatePrefab=Resources.Load<GameObject>("BSC/DeckCardTile");
   if(!cardTemplatePrefab||!cardTemplatePrefab.TryGetComponent(out cardTemplate))throw new InvalidOperationException("Missing DeckCardTile RectTransform");
   var inspectorTemplatePrefab=Resources.Load<GameObject>("BSC/InspectorCardView");
   if(!inspectorTemplatePrefab||!inspectorTemplatePrefab.TryGetComponent(out inspectorTemplate))throw new InvalidOperationException("Missing InspectorCardView RectTransform");
   var data=Resources.Load<TextAsset>("BSC/CardPresentation");
   try{
    if(data)foreach(var row in JsonUtility.FromJson<PrintStyles>(data.text)?.cards??Array.Empty<PrintStyle>()){
     if(row!=null&&!string.IsNullOrEmpty(row.code))
      styles[row.code]=row;
    }
   }catch(ArgumentException ex){Debug.LogWarning("Card presentation overrides skipped. "+ex.Message);}
   // Share the masks across both bands, including recycled tiles. The corner
   // shadow stays under the numbers without forming a bar over the print.
   countShade=Paint(96,56,(u,v)=>{
    float x=2*u-1,y=2*v-1;
    float opacity=1-Mathf.SmoothStep(0,1,(x*x*x*x+y*y*y*y-.65f)/.32f);
    return new Color(0,0,0,opacity);
   });
   decodedPrints.Add(countShade);
   float Border(float u,float v)=>Mathf.Min(Mathf.Min(u,1-u)*128,Mathf.Min(v,1-v)*188);
   tileHighlight=Paint(256,376,(x,y)=>{
    float d=Border(x+.5f/256,y+.5f/376);
    return new Color(1,1,1,Mathf.Max(Mathf.Clamp01(3.3f-d),.48f*Mathf.Clamp01((6-d)/3)));
   });
   foilBevel=Paint(256,376,(x,y)=>{
    float d=Border(x+.5f/256,y+.5f/376);
    if(d>2.5f)return Color.clear;
    float shine=.5f+.5f*Mathf.Cos((x+.64f*y)*18);
    var tone=Color.Lerp(new Color(.50f,.73f,.96f),new Color(1,.93f,.71f),shine);
    tone=Color.Lerp(tone,White,Mathf.Clamp01((y-x)*.53f+.18f));
    if(d>1.65f)tone*=.56f;
    tone.a=Mathf.Clamp01(2.5f-d)*(.52f+.44f*shine);
    return tone;
   });
   decodedPrints.Add(foilBevel);
   // LegacyRuntime supports uGUI Text but has no readable face for TextCore.
   string reason="Could not create the card atlas. Check Include Font Data on CardFace.ttf.";
   try{
   var source=Resources.Load<Font>("BSC/CardFace");
   if(!source)reason="Missing Resources/BSC/CardFace.ttf.";
   else if(!Resources.Load("TMP Settings")||!Shader.Find("TextMeshPro/Mobile/Distance Field"))
    reason="Missing TMP settings or shader. Import TMP Essential Resources.";
   else{
    cardFont=TMP_FontAsset.CreateFontAsset(source,90,6,GlyphRenderMode.SDFAA,2048,2048,AtlasPopulationMode.Dynamic,true);
    if(cardFont){
     var mat=cardFont.material;
     // A short shadow keeps the counters open in small rules text. Leave
     // the heavy outline to the display lettering and numeric badges.
     mat.EnableKeyword("UNDERLAY_ON");mat.SetColor("_UnderlayColor",new Color(.006f,.01f,.024f,.96f));
     mat.SetFloat("_UnderlayOffsetY",-.42f);mat.SetFloat("_UnderlayDilate",.15f);
     mat.SetFloat("_FaceDilate",.055f);
     numerals=new Material(mat);numerals.SetFloat("_FaceDilate",0);numerals.EnableKeyword("OUTLINE_ON");numerals.SetFloat("_OutlineWidth",.175f);numerals.SetColor("_OutlineColor",Color.black);
    }
   }
   }catch(Exception ex){
    // TMP_FontAsset.OnDestroy owns its dynamic atlases and base material.
    if(numerals)Destroy(numerals);
    if(cardFont)Destroy(cardFont);
    numerals=null;cardFont=null;reason=ex.Message;
   }
   if(!cardFont)Debug.LogWarning("Card SDF unavailable. Using live UI text. "+reason);
  }
  PrintStyle StyleFor(Card c)=>styles.TryGetValue(c.code,out var v)?v:new PrintStyle{rarity=Rare(c)?"X":"?",family=c.code};
  static RawImage Layer(Transform parent,string path)=>EnsureUI<RawImage>(parent.Find(path));
  static Color Suit(Card c)=>suits[Mathf.Clamp(c.side,0,suits.Length-1)];
  float Letter(Transform rootView,string path,string label,float size,Color tint,bool bold=false,bool body=false,bool number=false){
   // The shipped CardFace cmap covers the printed punctuation and math signs.
   // The KEY star is a procedural badge in DressTile. Never send it to TMP or legacy text.
   if(label!=null&&label.IndexOf('★')>=0)label=label.Replace("★",string.Empty);
   var slot=(RectTransform)rootView.Find(path);
   bool title=path=="Name"||path=="PrintTitle"||path=="Title"||path=="Lineage";
   bool fit=title||path=="SuitName"||path=="Serial"||path=="Power"||path=="CostValue"||path=="TypeFlag"||path=="Cores"||path=="Level"||path=="Count";
   int minimum=path=="Lineage"?10:title?15:Mathf.RoundToInt(size*.72f);
   if(cardFont){
    var t=EnsureUI<TextMeshProUGUI>(slot);
    t.font=cardFont;t.fontSharedMaterial=number?numerals:cardFont.material;t.raycastTarget=false;
    t.fontSize=size;t.fontStyle=bold?FontStyles.Bold:FontStyles.Normal;t.color=tint;t.richText=true;
    t.alignment=body?TextAlignmentOptions.TopLeft:TextAlignmentOptions.Center;
    t.enableAutoSizing=fit;
    if(fit){t.fontSizeMin=minimum;t.fontSizeMax=size;}
    t.text=label;
    return body?t.GetPreferredValues(label,slot.rect.width,Mathf.Infinity).y:0;
   }
   var backup=EnsureUI<Text>(slot);
   backup.font=reading;backup.fontSize=Mathf.RoundToInt(size);backup.color=tint;backup.raycastTarget=false;
   backup.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;backup.supportRichText=true;
   backup.alignment=body?TextAnchor.UpperLeft:TextAnchor.MiddleCenter;backup.resizeTextForBestFit=fit;
   backup.resizeTextMinSize=minimum;backup.resizeTextMaxSize=Mathf.RoundToInt(size);backup.lineSpacing=body?1.28f:1;
   // Legacy text has no SDF underlay. Use a single shadow pass on the
   // printed copy over artwork, leaving the scrolling summaries untouched.
   if((path=="Body"&&rootView.parent.localScale.x>=.25f)||path=="Title"||path=="Power"||path=="CostValue"){
    var shadow=EnsureUI<Shadow>(slot);
    shadow.effectColor=new Color(0,0,0,.88f);
    shadow.effectDistance=path=="Body"?new Vector2(1.5f,-2):new Vector2(2,-3);
   }
   backup.text=label.IndexOf("<line-height",StringComparison.Ordinal)<0?label:Regex.Replace(label,@"</?line-height[^>]*>","");
   return body?backup.preferredHeight:0;
  }
  bool ShowSheen(int id){
   // A foil finish can add a static rim. Only X-Rare and the active KEY move.
   return Rare(db.cards[id])||id==(page=="Edit"?draftKey:Key());
  }
  void FaceSheen(RectTransform view,int id,bool key=false){
   bool holo=key||ShowSheen(id);
   bool metal=StyleFor(db.cards[id]).rarity=="M";
   var slot=view.Find("Prism") as RectTransform;
   if(!slot){
    slot=(RectTransform)new GameObject("Prism",typeof(RectTransform),typeof(CanvasRenderer),typeof(Prism)).transform;
    slot.SetParent(view,false);
   }
   slot.anchorMin=Vector2.zero;slot.anchorMax=Vector2.one;
   slot.sizeDelta=slot.anchoredPosition=Vector2.zero;
   // A recycled foil slot must have its renderer before RectMask2D registers it.
   EnsureUI<CanvasRenderer>(slot);
   var shine=EnsureUI<Prism>(slot);
   slot.gameObject.SetActive(true);
   int quality=Get("backgroundQuality",1);
   int hz=quality<=0?0:quality==1?30:60;
   shine.Configure(holo,metal,holo?.46f:metal?.39f:.11f,hz,effects);
  }
  void FinishArt(RectTransform r,int id,bool foil,bool key=false){
   var c=db.cards[id];
   var edge=Layer(r,"FrameBorder");
   edge.color=Color.Lerp(Suit(c),White,.085f);
   if(page=="Battle"&&r.rect.width>=55&&r.rect.width<160){
    var cast=EnsureUI<Shadow>(edge);
    cast.effectDistance=new Vector2(1.5f,-3f);
    cast.effectColor=new Color(.008f,.016f,.038f,.61f);
   }
   var art=Layer(r,"ArtMask");
   if(foil||Rare(c)){
    var inset=art.transform.Find("FoilRim");
    if(!inset){
     var rim=new GameObject("FoilRim",typeof(RectTransform),typeof(CanvasRenderer),typeof(RawImage));
     inset=rim.transform;inset.SetParent(art.transform,false);
     var box=(RectTransform)inset;box.anchorMin=Vector2.zero;box.anchorMax=Vector2.one;
     box.sizeDelta=box.anchoredPosition=Vector2.zero;
     var graphic=EnsureUI<RawImage>(inset);graphic.raycastTarget=false;
     BindImage(graphic,foilBevel,White);
    }
    inset.gameObject.SetActive(true);
   }else if(art.transform.Find("FoilRim") is Transform oldRim)oldRim.gameObject.SetActive(false);

   FaceSheen(r,id,key);
  }
  static readonly string[] legacyTileParts={"CostBadge","Cost","RarityTag","Rarity","KeyStar"};
  void DressTile(RectTransform r,int id,int count=-1,bool key=false,bool dim=false,bool? finish=null){
   FinishArt(r,id,finish??Get("foil"+id)>0,key);
   var ring=Layer(r,"HoverHighlight");BindImage(ring,tileHighlight,new Color32(255,212,59,255));ring.enabled=false;
   // The layered face owns the cost, rarity and rules.
   foreach(var part in legacyTileParts)
    r.Find(part).gameObject.SetActive(false);
   float w=r.rect.width,h=r.rect.height;
   LayoutFace(Layer(r,"ArtMask"),id,w,h,Mathf.Clamp(w*.014f,1,2),false);
   r.Find("CountBadge").gameObject.SetActive(false);
   var number=(RectTransform)r.Find("Count");number.gameObject.SetActive(count>=0);
   if(count<0&&r.Find("KeyBase") is Transform prior)prior.gameObject.SetActive(false);
   if(count>=0){
    float size=Mathf.Clamp(w*.21f,14,29);
    float inset=Mathf.Max(3,w*.03f);
    number.anchorMin=number.anchorMax=number.pivot=new Vector2(1,0);
    number.sizeDelta=new Vector2(size*2.25f,size*1.35f);
    number.anchoredPosition=new Vector2(-inset,inset);
    var badge=Layer(r,"CountBadge");
    badge.gameObject.SetActive(true);
    BindImage(badge,countShade,new Color(1,1,1,count==0?1f:.98f));
    badge.raycastTarget=false;
    var backing=badge.rectTransform;
    backing.anchorMin=backing.anchorMax=backing.pivot=new Vector2(1,0);
    backing.sizeDelta=number.sizeDelta+new Vector2(4,2);
    backing.anchoredPosition=number.anchoredPosition-new Vector2(1,.5f);
    backing.SetAsLastSibling();
    Letter(r,"Count","×"+count.ToString("00"),size,count==0?new Color(1,.36f,.32f):White,true,false,true);
    // TMP uses the shared outlined material. Only the uGUI fallback needs a mesh outline.
    if(number.TryGetComponent<Text>(out var legacy)&&legacy){
     var outline=EnsureUI<Outline>(legacy);
     outline.effectColor=Color.black;outline.effectDistance=new Vector2(1.5f,-1.5f);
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
     var keyEdge=EnsureUI<Outline>(mark);
     keyEdge.effectColor=Color.black;keyEdge.effectDistance=new Vector2(.85f,-.85f);
     mark.transform.SetAsLastSibling();
     BindImage(star,starBadge,Gold);
     star.raycastTarget=false;
     EnsureUI<KeyStarMesh>(star);
     PlaceUI(star.rectTransform,cx,cy,diameter-3,diameter-3);star.transform.SetAsLastSibling();
    }
    ring.transform.SetAsLastSibling();
   }
   Layer(r,"DimOverlay").color=new Color(0,0,0,dim?.45f:0);
  }
  void TileHover(RectTransform r,Pulse pulse){
   if(page=="Battle"&&viewing==null)TrackPreviewHover(pulse);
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
