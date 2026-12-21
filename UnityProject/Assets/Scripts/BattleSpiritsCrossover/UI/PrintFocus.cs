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
   Fill("Veil",new Color(.015f,.015f,.05f,.58f),40,853,958,594);
   Fill("Inlay",ink,0,0,1038,1516,PrintPart("Inlay"));
   Fill("Filigree",White,0,0,1038,1516,PrintPart("Filigree"));
   Fill("CostStone",ink,42,43,111,111,gem);
   TypeLine("CostValue",c.cost.ToString(),30,34,134,123,c.cost>9?70:92,White);
   for(int j=0;j<4;j++){
    int y=100+(2*j-c.reduce+1)*22;
    int x=183-Mathf.RoundToInt((y-100)*(y-100)*.004f);
    var pip=PrintImage(plate,"Reduction"+j,gem,Suit(c),x-20,y-20,40,40);
    pip.gameObject.SetActive(j<c.reduce);
   }
   TypeLine("TypeFlag",c.kind.ToUpperInvariant(),-26,284,170,60,34,White);
   plate.Find("TypeFlag").localRotation=Quaternion.Euler(0,0,-90);
   TypeLine("Lineage",info.family,348,734,342,46,Mathf.Clamp(550/Mathf.Max(1,info.family.Length),16,27),White);
   TypeLine("Title",c.title,65,783,908,78,54,White);
   for(int i=0;i<3;i++){
    var row=PrintSlot(plate,"Level"+i,70,887+i*151,146,142);
    bool show=c.kind!="Magic"&&(i<2||c.HasLv3);
    row.gameObject.SetActive(show);if(!show)continue;
    int core=i==0?c.Minimum:i==1?c.level:c.lv3Cores;
    int bp=i==0?c.bp:i==1?c.high:c.lv3BP;
    PrintImage(row,"Trim",null,metal,0,0,141,55);
    PrintImage(row,"Chip",null,i==0?new Color(.01f,.42f,.79f):i==1?new Color(.94f,.32f,.02f):suits[1],4,4,133,47);
    PrintSlot(row,"Level",0,0,141,55);
    Letter(row,"Level",core+"  Lv"+(i+1),33,White,true,false,true);
    PrintSlot(row,"Power",-8,51,157,69);
    Letter(row,"Power",bp>0?bp.ToString():"",bp>=10000?45:53,White,true,false,true);
   }
   Fill("Symbol",Suit(c),858,1310,100,100,gem);
   TypeLine("SymbolText",c.exSymbol?"EX":"",859,1310,98,100,33,White);
   TypeLine("Serial",info.rarity+"    "+c.code,546,1436,442,47,31,White);
   TypeLine("Finish",Get("foil"+id)>0?"FOIL":"",90,1380,140,50,30,Gold);
   int left=c.kind=="Magic"?83:232;
   var window=PrintImage(plate,"Effects",null,Color.clear,left,885,963-left,420);
   var box=window.rectTransform;
   window.raycastTarget=false;
   var body=PrintSlot(box,"Body",0,0,963-left,420);
   body.pivot=new Vector2(0,1);body.anchoredPosition=Vector2.zero;
   var rules=Regex.Replace(Emphasize(EffectCopy(c)),@"(?i)\b(Summon|Attack|Block|Main|When Summoned|When Attacking):","<color=#83DEFF><b>$1:</b></color>");
   float used=0;
   for(int font=large?40:34;font>=16;font-=2){
    used=Letter(box,"Body",rules,font,White,true,true,true);
    if(used<=412||large)break;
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
