using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
namespace BattleSpiritsCrossover {
 public sealed partial class Arena {
  RawImage Tile(Transform p,int x,int y,int w,int h,Color c,Texture image=null){
   var t=Img(p,image?image:Texture2D.whiteTexture,U("Modal/Box"),c);
   PlaceUI(t.rectTransform,x,y,w,h);t.raycastTarget=false;return t;
  }
  RectTransform Mini(Transform p,int id,int x,int y,int w,Action click=null){
   var r=Face(p,id,U("SignatureGallery/Face"),false,click,tileWidth:w);
   return PlaceUI(r,x,y,w,Mathf.RoundToInt(w*1.46f));
  }
  static bool Rare(Card c)=>PackRules.Rare(c);
  int Owned(int id){
   return Mathf.Clamp(acquired[id],0,3);
  }
  string Grant(int id,string origin){
   int copies=Owned(id);
   if(copies>=3){Set("gold",gold+30);return "+30 G";}
   acquired[id]=copies+1;Set("owned."+db.cards[id].code,copies+1);Set("source."+id,origin=="Story"?2:origin=="Set"?1:3);
   return copies==0?"NEW":"x"+(copies+1);
  }
  int shopTab;
  void Market(){
   Tile(root,800,453,1600,794,new Color32(92,97,106,242));
   for(int i=-4;i<=4;i++)
    Tile(root,800+i*205,448,2,836,new Color(1,1,1,.1f)).rectTransform.localRotation=Quaternion.Euler(0,0,-31);
   if(shopTab==0){
    Tile(root,825,350,337,478,new Color32(101,213,195,255)).rectTransform.localRotation=Quaternion.Euler(0,0,-15);
    Tile(root,771,350,211,478,new Color32(233,236,238,255)).rectTransform.localRotation=Quaternion.Euler(0,0,-15);
   }
   Tile(root,800,104,1600,94,Footer);
   for(int i=0;i<3;i++){
    int k=i;ActionKey(root,new[]{"BOOSTER PACKS","FIXED SETS","COSMETICS"}[i],370+430*i,103,406,()=>{shopTab=k;Refresh();},i==shopTab);
   }
   if(shopTab==0){
    int[] positions={800,1128,1378,464};
    for(int i=3;i>=0;i--){
     int k=(pack+i)%4,x=positions[i],width=i==0?202:i==2?126:164;
     int y=i==2?308:335,half=Mathf.RoundToInt(width*.73f);
     var ids=Pool(k);
     Tile(root,x,y,width+16,half*2+28,i==0?Gold:Ink);
     Mini(root,keys[k],x,y,width,()=>{pack=k;Refresh();});
     Tile(root,x,y-half+12,width+31,39,new Color(1,1,1,.91f));
     Label(root,Title(k),x,y-half+12,width+24,36,Ink,17,true);
     Tile(root,x,y+half-8,width,28,Footer);
     Label(root,ids.Count(id=>Owned(id)>0)+" / "+ids.Length,x,y+half-8,width,26,White,17,true);
    }
    ActionKey(root,"<",121,331,77,()=>{pack=(pack+3)%4;Refresh();});
    ActionKey(root,">",1523,331,77,()=>{pack=(pack+1)%4;Refresh();});
    Tile(root,800,689,1194,309,White);
    Tile(root,800,689,1186,301,new Color32(29,32,35,255));
    Tile(root,800,567,1166,45,Teal,plate);
    Txt(root,Title(pack),U("Shop/Txt_BOOSTER_PACK"),Ink).fontStyle=FontStyle.Bold;
    MediaLabel(root,"5 CARDS   /   5% X-RARE PER DRAW   /   GUARANTEED BY PACK 10   /   "+Get("pity")+" OF 10",800,630,1130,42,White);
    Tile(root,800,672,800,6,Ink);int widthBar=Get("pity")*80;if(widthBar>0)Tile(root,400+widthBar/2,672,widthBar,6,Teal);
    ActionKey(root,"x1   /   300 G",595,741,365,()=>BuyPacks(1),true);
    ActionKey(root,"x5   /   1,500 G",1005,741,365,()=>BuyPacks(5));
    if(Get("bonusPacks")>0)ActionKey(root,"FREE PACK  x"+Get("bonusPacks"),288,741,217,()=>BuyPacks(1,true));
    ActionKey(root,"COLLECTION",1322,741,226,()=>GalleryCard(keys[pack]));
    Label(root,"EXTRA COPIES AFTER x3    +30 G EACH",800,800,768,45,White,17,true);
   }else if(shopTab==1){
    for(int i=0;i<4;i++){
     int k=i,y=299+i*141;
     Glass(root,800,y,1360,128);Mini(root,keys[i],208,y,79);
     int missing=Pool(i).Sum(id=>3-Owned(id));
     Label(root,Title(i)+"    /    "+Pool(i).Length+" TYPES",537,y-20,520,44,White,19,true);
     Label(root,missing>0?"TOP UP TO x3    /    "+missing+" COPIES MISSING":"COMPLETE",537,y+22,520,38,Teal,16);
     void Bundle(bool coins){
      if(Pool(k).All(id=>Owned(id)>=3)){Notice("Set complete");return;}
      if(coins?gold<6000:bc<600){Notice("Insufficient funds");return;}
      if(coins)Set("gold",gold-6000);else Set("bc",bc-600);
      foreach(int id in Pool(k))for(int left=3-Owned(id);left>0;left--)Grant(id,"Set");
      Refresh();Notice(Title(k)+"   /   COMPLETE");
     }
     ActionKey(root,"6,000 G",999,y,284,()=>Bundle(true));ActionKey(root,"600 BC",1303,y,270,()=>Bundle(false),true);
    }
   }else{
    string[] labels={"PLAYMAT","SLEEVE","AVATAR","VOICE"};
    for(int i=0;i<4;i++){
     int k=i,y=292+i*139;
     Tile(root,800,y,1320,120,Ink);
     if(i==0)Tile(root,228,y,145,82,backgroundFrame?White:Mat(Look("mat")),backgroundFrame);
     else if(i==1)SleeveIcon(root,228,y,71,Look("skin"));
     else Tile(root,228,y,96,110,White,actors[i==2?avatar:Get("voicePack")%6]).uvRect=new Rect(.2f,.51f,.6f,.49f);
     Label(root,labels[i]+"   /   PRISM EDITION",468,y,325,46,Teal,20,true);
     if(i==3&&Get("prism3")==1)
      ActionKey(root,names[Get("voicePack")%6]+"  >",758,y,195,()=>{Set("voicePack",(Get("voicePack")+1)%6);Refresh();Speak(Get("voicePack"),"start");});

     bool paid=Get("prism"+i)>0;
     ActionKey(root,paid?(Get("style"+i)>0?"EQUIPPED":"EQUIP"):"UNLOCK   /   150 BC",1110,y,454,()=>{
      if(!paid){if(bc<150){Notice("Insufficient BC");return;}Set("bc",bc-150);Set("prism"+k,1);}
      Set("style"+k,1-Get("style"+k));Refresh();if(k==3)Speak(avatar,"start");
     },paid);
    }
   }
  }
  void Notice(string message){MediaLabel(Panel(),message,800,421,1200,130,Gold);}
  // Credit the whole pack before animating so early dismissal cannot lose a refund.
  string GrantPackCard(int id){
   string badge=Grant(id,"Pack");
   int past=Get("foil"+id);
   Set("foil"+id,past+1);
   if(badge=="+30 G")return past==0?"NEW FOIL   /   +30 G":"EXTRA   +30 G";
   return past>0?badge:badge=="NEW"?"NEW FOIL":"NEW FOIL   /   "+badge;
  }
  void BuyPacks(int count,bool reward=false){
   if(!reward&&gold<PackRules.Price*count){Notice("Insufficient gold");return;}
   int pity=Get("pity");
   var cards=PackRules.Draw(db.cards,pack,count,ref pity,n=>UnityEngine.Random.Range(0,n));
   if(cards.Length==0){Notice("Check pack data");return;}
   if(reward)Set("bonusPacks",Get("bonusPacks")-1);else Set("gold",gold-PackRules.Price*count);
   var draws=new List<(int id,string badge)>();
   foreach(int id in cards)draws.Add((id,GrantPackCard(id)));
   Set("pity",pity);Refresh();
   void Show(int index,bool opened){
    Close();var p=Panel();
    Tile(p,800,417,1600,774,new Color(0,.55f,.62f,.64f),glow);
    Tile(p,800,104,1052,60,Footer,plate);
    Txt(p,Title(pack)+"    /    PACK "+(index+1)+" OF "+count,U("PackOpening/Txt_FOIL"),White);
    Tile(p,800,806,1600,3,White);
    if(!opened){
     bool rarePack=draws.Skip(index*PackRules.Size).Take(PackRules.Size).Any(row=>Rare(db.cards[row.id]));
     Color hint=rarePack?Gold:Teal;
     var halo=Tile(p,800,431,610,656,hint,glow);
     StartCoroutine(PackHint(p,halo));
     Tile(p,800,431,284,410,hint);
     bool tearing=false;
     void Tear(){
      if(tearing)return;
      tearing=true;
      PlayCue(ClubCue.Draw,.65f,.82f);
      StartCoroutine(TearSeal(p,()=>Show(index,true)));
     }
     Mini(p,keys[pack],800,431,266,Tear);
     Tile(p,800,244,294,13,Ink);
     ActionKey(p,"TEAR OPEN",800,728,390,Tear,true);return;
    }
    RectTransform center=null;bool chimed=false;var flips=new List<Action>();
    for(int i=0;i<5;i++){
     var row=draws[index*5+i];
     int delta=i-2,x=800+delta*286,y=425+delta*delta*11;
     var anchor=Tile(p,x,y,300,434,Teal).rectTransform;
     anchor.localRotation=Quaternion.Euler(0,0,-delta*5);
     StartCoroutine(Fly(anchor,x,y,i*.045f));
     bool rareCard=Rare(db.cards[row.id]);
     var back=Img(anchor,skins,U("Reveal/Sleeve"));
     back.rectTransform.anchorMin=back.rectTransform.anchorMax=new Vector2(.5f,.5f);
     back.rectTransform.anchoredPosition=Vector2.zero;
     if(rareCard){
      var edge=back.gameObject.AddComponent<Outline>();
      edge.effectDistance=new Vector2(2,2);
      StartCoroutine(RareEdge(p,back,edge,i));
     }back.uvRect=UV(skins,423,286,326,469);
     void Flip(){
      if(!back||!back.enabled)return;
      back.enabled=false;
      PlayCue(ClubCue.Place,.36f,1.12f);
      if(rareCard){
       anchor.GetComponent<RawImage>().color=Gold;
       if(!chimed)audioOut.PlayOneShot(chime?chime:tick,.65f);
       chimed=true;
      }
      var front=Mini(anchor,row.id,150,217,292);
      StartCoroutine(FlipIn(front));
      if(rareCard)StartCoroutine(RareBurst(p,x));
      Glass(p,x,754,248,68);
      Label(p,rareCard?"X-RARE":db.cards[row.id].kind.ToUpperInvariant(),x,739,238,27,rareCard?Gold:Sky,14,true);
      bool refund=row.badge.Contains("+30 G");
      string caption=refund&&row.badge.StartsWith("NEW")?"NEW FOIL":"";
      Tile(p,x,768,227,26,Footer);
      if(caption!=""){
       Label(p,caption,x-49,768,119,25,Teal,15,true);
       Tile(p,x+13,768,1,17,Border);
       Label(p,"+30 G",x+62,768,96,25,White,16,true);
      }else Label(p,row.badge,x,768,224,26,row.badge.StartsWith("NEW")?Teal:White,16,true);
     }
     flips.Add(Flip);
     back.raycastTarget=true;
     back.gameObject.AddComponent<Button>().onClick.AddListener(Flip);
     if(i==2)center=anchor;
    }
    center.SetAsLastSibling();
    ActionKey(p,"REVEAL ALL",698,852,343,()=>flips.ForEach(f=>f()),true);
    ActionKey(p,index+1<count?"NEXT PACK":"DONE",1085,852,343,()=>{if(index+1<count)Show(index+1,false);else Close();});
   }
   Show(0,false);
  }
  IEnumerator RareEdge(RectTransform panel,RawImage back,Outline edge,int slot){
   while(panel&&panel==modal&&back&&back.enabled){
    Color hue=Gold;
    hue.a=.52f+.21f*Mathf.Sin(Time.unscaledTime*3+slot);
    edge.effectColor=hue;
    yield return null;
   }
  }
  IEnumerator RareBurst(RectTransform panel,int x){
   var pulse=Tile(panel,x,427,261,374,Color.clear,glow);
   for(float t=0;t<1&&pulse&&panel==modal;t+=Time.unscaledDeltaTime/.36f){
    float intensity=t<.32f?t/.32f:1-(t-.32f)/.68f;
    Color hue=Gold;hue.a=.78f*intensity*intensity;
    pulse.color=hue;
    pulse.rectTransform.localScale=Vector3.one*(1+t*.34f);
    yield return null;
   }
   if(pulse)Destroy(pulse.gameObject);
  }
  IEnumerator PackHint(RectTransform panel,RawImage halo){
   var hue=halo.color;
   while(panel&&panel==modal&&halo){
    hue.a=.59f+.16f*Mathf.Sin(Time.unscaledTime*4);
    halo.color=hue;yield return null;
   }
  }
  IEnumerator TearSeal(RectTransform panel,Action complete){
   var strip=Tile(panel,800,244,294,23,Gold).rectTransform;
   var flash=Tile(panel,650,244,69,69,White,glow).rectTransform;
   for(float t=0;t<1;t+=Time.unscaledDeltaTime*3.6f){
    if(!panel||panel!=modal)yield break;
    float lift=Mathf.Max(0,t*2-1);
    flash.anchoredPosition=new Vector2(650+300*Mathf.Min(1,t*2),-244);
    strip.anchoredPosition=new Vector2(800+220*lift,-244+145*lift);
    strip.localRotation=Quaternion.Euler(0,0,34*lift);
    yield return null;
   }
   if(panel&&panel==modal)complete();
  }
  IEnumerator Fly(RectTransform r,float x,float y,float delay){
   for(float t=-delay;r&&t<1;t+=Time.unscaledDeltaTime*3){
    r.anchoredPosition=Vector2.Lerp(new Vector2(800,-450),new Vector2(x,-y),Mathf.SmoothStep(0,1,t));yield return null;
   }
   if(r)r.anchoredPosition=new Vector2(x,-y);
  }
  IEnumerator FlipIn(RectTransform r){
   for(float t=0;r&&t<1;t+=Time.unscaledDeltaTime*5){r.localScale=new Vector3(Mathf.Sin(t*1.57f),1,1);yield return null;}
   if(r)r.localScale=Vector3.one;
  }
 }
}
