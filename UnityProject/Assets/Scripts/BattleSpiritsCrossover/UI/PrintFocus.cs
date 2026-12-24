using UnityEngine;
using UnityEngine.UI;
using System.Text.RegularExpressions;

namespace BattleSpiritsCrossover {
 public sealed partial class Arena {
  // Coordinates in the 1038 x 1516 reference print. Reuse parts on carousel rebind.
  readonly System.Collections.Generic.Dictionary<string,Texture2D> printParts=new System.Collections.Generic.Dictionary<string,Texture2D>();
  Texture2D PrintPart(string key){
   if(!printParts.TryGetValue(key,out var t))
    printParts[key]=t=Resources.Load<Texture2D>("BSC/PrintFace/"+key);
   return t;
  }
  static RectTransform PrintSlot(Transform parent,string name,float x,float y,float w,float h){
   var r=parent.Find(name) as RectTransform;
   if(!r){
    r=(RectTransform)new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer)).transform;
    r.SetParent(parent,false);
   }
   r.anchorMin=r.anchorMax=new Vector2(0,1);
   r.pivot=new Vector2(.5f,.5f);
   r.sizeDelta=new Vector2(w,h);
   r.anchoredPosition=new Vector2(x+w*.5f,-y-h*.5f);
   return r;
  }
  static RawImage PrintImage(Transform parent,string name,Texture tex,Color color,float x,float y,float w,float h){
   var r=PrintSlot(parent,name,x,y,w,h);
   var img=EnsureUI<RawImage>(r);
   img.raycastTarget=false;
   BindImage(img,tex?tex:Texture2D.whiteTexture,color);
   return img;
  }
  // One shared bevel for all ranks. The core number stays inside the hexagonal socket.
  Texture2D rankEnamel;
  Texture2D RankEnamel(){
   if(rankEnamel)return rankEnamel;
   rankEnamel=Paint(282,110,(u,v)=>{
    float x=u*141,y=Mathf.Abs(v-.5f)*55;
    float edge=Mathf.Min(Mathf.Min(x-.56f*y,141-x),27.5f-y);
    if(edge<0)return Color.clear;
    float socket=Mathf.Abs(x-30)+.56f*y;
    float shine=Mathf.Clamp01(1-Mathf.Abs(v-.82f)*7);
    float value=socket<29?.36f+.25f*v:.68f+.25f*v;
    value+=shine*.23f;
    if(edge<1.5f)value*=v>.5f?1.18f:.54f;
    if(Mathf.Abs(socket-29)<1.3f)value=.96f;
    return new Color(value,value,value,1);
   });
   return rankEnamel;
  }
  // Reuse one optical profile per ink. Keep white reflections independent of the suit.
  readonly System.Collections.Generic.Dictionary<Color32,Texture2D> costOrbs=new System.Collections.Generic.Dictionary<Color32,Texture2D>();
  Texture2D CostOrb(Color ink){
   if(costOrbs.TryGetValue(ink,out var cached)&&cached)return cached;
   var orb=Paint(192,192,(u,v)=>{
    float x=2*u-1,y=2*v-1,r=Mathf.Sqrt(x*x+y*y);
    if(r>1)return Color.clear;
    float light=Mathf.Clamp01(.5f+.5f*y-.28f*x);
    Color tone;
    if(r>.88f){
     float bevel=Mathf.Clamp01(1-18*Mathf.Abs(r-.94f));
     float facet=Mathf.Cos(Mathf.Floor(Mathf.Atan2(y,x)*8/Mathf.PI)*Mathf.PI*.25f);
     light=Mathf.Clamp01(light+.23f*facet);
     tone=Color.Lerp(new Color(.33f,.17f,.05f),new Color(1,.95f,.75f),.52f*bevel+.48f*light);
    }else{
     tone=Color.Lerp(new Color(.032f,.016f,.055f),ink,.12f+.71f*r*r*(1-light));
     float glint=Mathf.Clamp01(1-3*(x+.35f)*(x+.35f)-9*(y-.52f)*(y-.52f));
     float caustic=Mathf.Clamp01(1-21*Mathf.Abs(r-.78f))*Mathf.Clamp01(-y+.3f*x);
     tone=Color.Lerp(tone,ink,caustic*.84f);
     tone=Color.Lerp(tone,Color.white,.72f*glint*glint);
    }
    tone.a=Mathf.Clamp01((1-r)*64);
    return tone;
   });
   decodedPrints.Add(orb);
   return costOrbs[ink]=orb;
  }
  static readonly string[] printSuitNames={"RED","PURPLE","GREEN","BLUE","WHITE","YELLOW"};
  // Keep the card's bottom edge legible over bright illustrations without a solid black band.
  Texture2D ruleShade;
  Texture2D RuleShade(){
   if(ruleShade)return ruleShade;
   ruleShade=Paint(32,128,(u,v)=>{
    float edge=Mathf.Abs(u-.5f)*2;
    float shade=Mathf.SmoothStep(.53f,.91f,v*4.4f)+.08f*edge*edge;
    return new Color(.02f,.025f,.065f,shade);
   });
   decodedPrints.Add(ruleShade);
   return ruleShade;
  }
  // One shared stock for standard miniature cards. Keep the darker
  // translucent treatment on the full reader and borderless X prints.
  Texture2D ivoryStock;
  Texture2D IvoryStock(){
   if(ivoryStock)return ivoryStock;
   ivoryStock=Paint(128,96,(u,v)=>{
    float edge=Mathf.Abs(u-.5f)*2;
    float light=.99f-.09f*edge*edge-.045f*(1-v);
    float alpha=Mathf.SmoothStep(.72f,.97f,v*4.5f);
    return new Color(light,light*.992f,light*.955f,alpha);
   });
   decodedPrints.Add(ivoryStock);
   return ivoryStock;
  }
  // The same print can appear repeatedly in a deck, carousel and hand.
  // Cache by language-independent catalog index, rules mode and layout.
  sealed class PrintCopy {
   public string text;
   public int size;
  }
  readonly System.Collections.Generic.Dictionary<int,PrintCopy> printCopies=new System.Collections.Generic.Dictionary<int,PrintCopy>();
  PrintCopy RulesForPrint(int id,bool compact,bool ivory,bool large,bool reader){
   int key=id*32+(compact?16:0)+((duel==null||duel.clubPlus)?1:0)+(ivory?2:0)+(large?4:0)+(reader?8:0);
   if(printCopies.TryGetValue(key,out var copy))return copy;
   string raw=EffectCopy(db.cards[id]);
   string text=ivory?raw.Replace("<","‹").Replace(">","›").Replace("\n\n","\n"):PrintedRules(raw);
   return printCopies[key]=new PrintCopy{text=text};
  }
  static string PrintedRules(string text){
   // New paragraphs for independent triggers, preserving the actual catalog wording.
   text=Regex.Replace(text,@"(?i)(?<=\.) +(?=Lv[123]\b|Flash:|Main:|Attack:|Block:|Summon:|Destruction:|Deploy:)","\n");
   string rich=Emphasize(text);
   rich=Regex.Replace(rich,@"\b(True Release|Succession|F-Change|CLUB\+)","<color=#FFD78C><b>$1</b></color>");
   return Regex.Replace(rich,@"(?i)\b(Summon|Attack|Block|Destruction|Deploy|Main|When Summoned|When Attacking)(?=:|, once per turn)",
    "<color=#83DEFF><b>$1</b></color>");
  }
  // Rebind this subtree in place, including when a carousel slot changes card.
  void PrintLayout(RawImage art,int id,bool large){
   var c=db.cards[id];var info=StyleFor(c);
   BindImage(art,ArtSky(),Color.Lerp(Suit(c),Paper,.74f));
   var plate=PrintSlot(art.transform,"PrintedFace",0,0,1038,1516);
   plate.pivot=new Vector2(.5f,.5f);
   plate.anchorMin=plate.anchorMax=new Vector2(.5f,.5f);
   plate.anchoredPosition=Vector2.zero;
   float k=Mathf.Min(art.rectTransform.rect.width/1038f,art.rectTransform.rect.height/1516f);
   plate.localScale=new Vector3(k,k,1);
   plate.SetAsFirstSibling();
   // Other card prefabs already own a Prism above the art.
   if(large&&art.transform.parent.name=="DeckPrint")FaceSheen(art.rectTransform,id);
   var picture=CleanPicture(id,!large,out _);
   if(!picture)picture=CardImage(id);
   float w=1038,h=picture?w*picture.height/picture.width:738;
   if(h>1516){w*=1516/h;h=1516;}
   // Fill the opening between the curved gold cap and the nameplate.
   float artTop=h<764?764-h:0;
   var face=PrintImage(plate,"Illustration",picture,White,(1038-w)/2,artTop,w,h);
   face.enabled=picture;
   if(printClarity)face.material=printClarity;
   var metal=new Color(1,.83f,.49f);
   var ink=Color.Lerp(Suit(c),Color.black,.16f);
   var gem=PrintPart("Jewel");
   void Fill(string name,Color tint,int x,int y,int width,int height,Texture tex=null){
    PrintImage(plate,name,tex,tint,x,y,width,height);
   }
   void TypeLine(string name,string s,int x,int y,int width,int height,int size,Color color){
    PrintSlot(plate,name,x,y,width,height);
    Letter(plate,name,s,size,color,true,false,true);
   }
   bool compact=k<.20f;
   bool ivory=compact&&info.rarity!="X";
   Fill("Veil",White,40,853,958,594,ivory?IvoryStock():RuleShade());
   Fill("Inlay",ink,0,0,1038,1516,PrintPart("Inlay"));
   Fill("Filigree",White,0,0,1038,1516,PrintPart("Filigree"));
   // Scale the single printed cost and its sockets together on narrow
   // cards. The left shoulder remains visible in a fanned hand.
   int centre=compact?143:98;
   int radius=compact?124:66;
   int spacing=compact?34:22;
   int socketRadius=compact?34:22;
   int jewelRadius=compact?29:18;
   Fill("CostStone",White,centre-radius,centre-radius,2*radius,2*radius,CostOrb(ink));
   int digits=c.cost>9?(compact?138:76):(compact?192:106);
   TypeLine("CostValue",c.cost.ToString(),centre-radius,centre-radius-2,2*radius,2*radius,digits,White);
   for(int j=0;j<4;j++){
    int offset=(2*j-c.reduce+1)*spacing;
    int y=centre+offset;
    int x=centre+radius+socketRadius-Mathf.RoundToInt(offset*offset/(2f*(radius+socketRadius)));
    var bezel=PrintImage(plate,"Socket"+j,CostOrb(ink),White,x-socketRadius,y-socketRadius,2*socketRadius,2*socketRadius);
    bezel.gameObject.SetActive(j<c.reduce);
    var pip=PrintImage(plate,"Reduction"+j,gem,Color.Lerp(Suit(c),White,.20f),x-jewelRadius,y-jewelRadius,2*jewelRadius,2*jewelRadius);
    pip.gameObject.SetActive(j<c.reduce);
   }
   TypeLine("TypeFlag",c.kind.ToUpperInvariant(),-10,312,138,60,36,White);
   plate.Find("TypeFlag").localRotation=Quaternion.Euler(0,0,-90);
   TypeLine("Lineage",info.family,348,734,342,46,30,new Color(1,.91f,.71f));
   // The Ex-Aid titles on the pack screen use two balanced lines in one cartouche.
   string title=c.title;
   if(title.Length>30){
    int split=-1;
    for(int i=1;i<title.Length-1;i++){
     if(title[i]==' '&&(split<0||Mathf.Abs(2*i-title.Length)<Mathf.Abs(2*split-title.Length)))split=i;
    }
    if(split>0)title=title.Substring(0,split)+"\n"+title.Substring(split+1);
   }
   TypeLine("Title",title,65,786,908,77,compact?65:59,White);
   float rankScale=compact?1.21f:1f;
   for(int i=0;i<3;i++){
    var row=PrintSlot(plate,"Level"+i,70,887+i*151,146,142);
    row.localScale=new Vector3(rankScale,rankScale,1);
    row.anchoredPosition+=new Vector2(73,-71)*(rankScale-1);
    bool show=c.kind!="Magic"&&(i<2||c.HasLv3);
    row.gameObject.SetActive(show);if(!show)continue;
    int core=i==0?c.Minimum:i==1?c.level:c.lv3Cores;
    int bp=i==0?c.bp:i==1?c.high:c.lv3BP;
    var enamel=RankEnamel();
    var bpShadow=PrintImage(row,"PowerShadow",null,new Color(.01f,.012f,.024f,.91f),-2,52,145,65);
    bpShadow.enabled=bp>0;
    bpShadow.transform.SetAsFirstSibling();
    PrintImage(row,"Trim",enamel,metal,-3,-3,147,61);
    PrintImage(row,"Chip",enamel,i==0?new Color(.01f,.42f,.79f):i==1?new Color(.94f,.32f,.02f):suits[1],1,1,139,53);
    PrintImage(row,"LevelDivider",null,new Color(.96f,.83f,.53f,.83f),56,10,3,35);
    PrintSlot(row,"Cores",7,0,46,55);
    Letter(row,"Cores",core.ToString(),core>=10?28:39,White,true,false,true);
    PrintSlot(row,"Level",57,0,82,55);
    Letter(row,"Level","Lv"+(i+1),34,White,true,false,true);
    PrintSlot(row,"Power",-8,51,157,69);
    Letter(row,"Power",bp>0?bp.ToString():"",bp>=10000?46:56,White,true,false,true);
   }
   Fill("SymbolBezel",metal,845,1305,126,126,CostOrb(ink));
   Fill("Symbol",Color.Lerp(Suit(c),White,.09f),856,1316,104,104,gem);
   TypeLine("SymbolText",c.exSymbol?"EX":"",859,1318,98,100,40,White);
   var grade=info.rarity=="X"?Gold:info.rarity=="M"?new Color(.73f,.94f,1):
    info.rarity=="R"?Sky:White;
   // Printed colour key sits beside the rarity stamp, independent of the foil finish.
   Fill("SuitTrim",metal,546,1445,144,33);
   Fill("SuitSeal",Color.Lerp(ink,Color.black,.62f),548,1447,140,29);
   TypeLine("SuitName",printSuitNames[Mathf.Clamp(c.side,0,printSuitNames.Length-1)],552,1447,132,29,23,White);
   Fill("GradePlate",grade,702,1445,48,33);
   PrintSlot(plate,"Grade",700,1441,52,40);
   Letter(plate,"Grade",info.rarity,29,Paper,true);
   TypeLine("Serial",c.code,755,1437,229,47,30,White);
   TypeLine("Finish",Get("foil"+id)>0?"FOIL":"",90,1380,140,50,30,ivory?Paper:Gold);
   int left=c.kind=="Magic"?83:compact?262:232;
   var window=PrintImage(plate,"Effects",null,Color.clear,left,885,963-left,420);
   var box=window.rectTransform;
   window.raycastTarget=false;
   var body=PrintSlot(box,"Body",0,0,963-left,420);
   body.pivot=new Vector2(0,1);body.anchoredPosition=Vector2.zero;

   float used=0;
   // The static DeckPrint cannot scroll, so fit its body just like the rail cards.
   bool reader=large&&art.transform.parent.name!="DeckPrint"&&
    (!art.transform.parent.parent||art.transform.parent.parent.name!="Enemy card preview");
   var copy=RulesForPrint(id,compact,ivory,large,reader);
   int minFont=reader?40:16;
   // Keep the battle reader above 13 canvas pixels, even on long effects.
   int start=copy.size>0?copy.size:reader?46:large?42:48;
   for(int font=start;font>=minFont;font-=2){
    // Rich text carries the trigger emphasis. A full numeral outline on
    // every glyph obscures punctuation at deck-preview scale.
    used=Letter(box,"Body",copy.text,font,ivory?Paper:White,!cardFont,true,false);
    if(used<=412||font==minFont){copy.size=font;break;}
   }
   if(large){
    window.raycastTarget=used>412;
    EnsureUI<RectMask2D>(box);
    var scroll=EnsureUI<ScrollRect>(box);
    scroll.viewport=box;scroll.horizontal=false;scroll.movementType=ScrollRect.MovementType.Clamped;
    scroll.scrollSensitivity=85;body.sizeDelta=new Vector2(963-left,Mathf.Max(420,Mathf.Ceil(used)+8));
    scroll.StopMovement();scroll.content=body;scroll.enabled=used>412;
    Fill("More",used>412?Gold:Color.clear,left,1307,963-left,4);
   }
  }
 }
}
