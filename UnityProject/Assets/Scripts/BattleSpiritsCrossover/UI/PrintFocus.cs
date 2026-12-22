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
   var img=r.GetComponent<RawImage>()??r.gameObject.AddComponent<RawImage>();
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
    return new Color(value,value,value,1);
   });
   return rankEnamel;
  }
  // Reuse one optical profile per ink. Keep white reflections independent of the suit.
  readonly System.Collections.Generic.Dictionary<Color32,Texture2D> costOrbs=new System.Collections.Generic.Dictionary<Color32,Texture2D>();
  Texture2D CostOrb(Color ink){
   if(costOrbs.TryGetValue(ink,out var cached))return cached;
   var orb=Paint(192,192,(u,v)=>{
    float x=2*u-1,y=2*v-1,r=Mathf.Sqrt(x*x+y*y);
    if(r>1)return Color.clear;
    float light=Mathf.Clamp01(.5f+.5f*y-.28f*x);
    Color tone;
    if(r>.88f){
     float bevel=Mathf.Clamp01(1-18*Mathf.Abs(r-.94f));
     tone=Color.Lerp(new Color(.33f,.17f,.05f),new Color(1,.95f,.75f),.52f*bevel+.48f*light);
    }else{
     tone=Color.Lerp(new Color(.032f,.016f,.055f),ink,.12f+.71f*r*r*(1-light));
     float glint=Mathf.Clamp01(1-3*(x+.35f)*(x+.35f)-9*(y-.52f)*(y-.52f));
     tone=Color.Lerp(tone,Color.white,.61f*glint*glint);
    }
    tone.a=Mathf.Clamp01((1-r)*64);
    return tone;
   });
   decodedPrints.Add(orb);
   return costOrbs[ink]=orb;
  }
  Texture2D ruleShade;
  Texture2D RuleShade(){
   if(ruleShade)return ruleShade;
   ruleShade=Paint(32,128,(u,v)=>{
    float edge=Mathf.Abs(u-.5f)*2;
    return new Color(.02f,.025f,.065f,Mathf.SmoothStep(.19f,.72f,v*2.5f)+.12f*edge*edge);
   });
   decodedPrints.Add(ruleShade);
   return ruleShade;
  }
  static string PrintedRules(string text){
   // New paragraphs for independent triggers, preserving the actual catalog wording.
   text=Regex.Replace(text,@"(?<=\.) +(?=Lv[123]\b|Flash:|Main:|Attack:|Block:)","\n");
   string rich=Emphasize(text);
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
   Fill("Veil",White,40,853,958,594,RuleShade());
   Fill("Inlay",ink,0,0,1038,1516,PrintPart("Inlay"));
   Fill("Filigree",White,0,0,1038,1516,PrintPart("Filigree"));
   Fill("CostStone",White,33,34,129,129,CostOrb(ink));
   TypeLine("CostValue",c.cost.ToString(),30,34,134,123,c.cost>9?70:99,White);
   for(int j=0;j<4;j++){
    int y=100+(2*j-c.reduce+1)*22;
    int x=183-Mathf.RoundToInt((y-100)*(y-100)*.004f);
    var bezel=PrintImage(plate,"Socket"+j,CostOrb(ink),White,x-23,y-23,46,46);
    bezel.gameObject.SetActive(j<c.reduce);
    var pip=PrintImage(plate,"Reduction"+j,gem,Suit(c),x-18,y-18,36,36);
    pip.gameObject.SetActive(j<c.reduce);
   }
   TypeLine("TypeFlag",c.kind.ToUpperInvariant(),-26,284,170,60,34,White);
   plate.Find("TypeFlag").localRotation=Quaternion.Euler(0,0,-90);
   TypeLine("Lineage",info.family,348,734,342,46,Mathf.Clamp(550/Mathf.Max(1,info.family.Length),16,27),White);
   TypeLine("Title",c.title,65,781,908,82,56,White);
   for(int i=0;i<3;i++){
    var row=PrintSlot(plate,"Level"+i,70,887+i*151,146,142);
    bool show=c.kind!="Magic"&&(i<2||c.HasLv3);
    row.gameObject.SetActive(show);if(!show)continue;
    int core=i==0?c.Minimum:i==1?c.level:c.lv3Cores;
    int bp=i==0?c.bp:i==1?c.high:c.lv3BP;
    var enamel=RankEnamel();
    var bpShadow=PrintImage(row,"PowerShadow",null,new Color(.01f,.012f,.024f,.79f),-2,52,145,65);
    bpShadow.enabled=bp>0;
    bpShadow.transform.SetAsFirstSibling();
    PrintImage(row,"Trim",enamel,metal,-3,-3,147,61);
    PrintImage(row,"Chip",enamel,i==0?new Color(.01f,.42f,.79f):i==1?new Color(.94f,.32f,.02f):suits[1],1,1,139,53);
    PrintSlot(row,"Cores",7,0,46,55);
    Letter(row,"Cores",core.ToString(),core>=10?28:39,White,true,false,true);
    PrintSlot(row,"Level",57,0,82,55);
    Letter(row,"Level","Lv"+(i+1),34,White,true,false,true);
    PrintSlot(row,"Power",-8,51,157,69);
    Letter(row,"Power",bp>0?bp.ToString():"",bp>=10000?46:56,White,true,false,true);
   }
   Fill("Symbol",Suit(c),858,1310,100,100,gem);
   TypeLine("SymbolText",c.exSymbol?"EX":"",859,1310,98,100,33,White);
   var grade=info.rarity=="X"?Gold:info.rarity=="M"?new Color(.87f,.72f,1):
    info.rarity=="R"?Sky:White;
   Fill("GradePlate",grade,702,1445,48,33);
   PrintSlot(plate,"Grade",700,1441,52,40);
   Letter(plate,"Grade",info.rarity,29,Paper,true);
   TypeLine("Serial",c.code,755,1437,229,47,30,White);
   TypeLine("Finish",Get("foil"+id)>0?"FOIL":"",90,1380,140,50,30,Gold);
   int left=c.kind=="Magic"?83:232;
   var window=PrintImage(plate,"Effects",null,Color.clear,left,885,963-left,420);
   var box=window.rectTransform;
   window.raycastTarget=false;
   var body=PrintSlot(box,"Body",0,0,963-left,420);
   body.pivot=new Vector2(0,1);body.anchoredPosition=Vector2.zero;
   var rules=PrintedRules(EffectCopy(c));
   float used=0;
   // The static DeckPrint cannot scroll, so fit its body just like the rail cards.
   bool reader=large&&art.transform.parent.name!="DeckPrint";
   int minFont=reader?34:16;
   for(int font=large?40:34;font>=minFont;font-=2){
    used=Letter(box,"Body",rules,font,White,true,true,true);
    if(used<=412)break;
   }
   if(large){
    window.raycastTarget=used>412;
    if(!box.GetComponent<RectMask2D>())box.gameObject.AddComponent<RectMask2D>();
    var scroll=box.GetComponent<ScrollRect>()??box.gameObject.AddComponent<ScrollRect>();
    scroll.viewport=box;scroll.horizontal=false;scroll.movementType=ScrollRect.MovementType.Clamped;
    scroll.scrollSensitivity=85;body.sizeDelta=new Vector2(963-left,Mathf.Max(420,Mathf.Ceil(used)+8));
    scroll.content=body;
    Fill("More",used>412?Gold:Color.clear,left,1307,963-left,4);
   }
  }
 }
}
