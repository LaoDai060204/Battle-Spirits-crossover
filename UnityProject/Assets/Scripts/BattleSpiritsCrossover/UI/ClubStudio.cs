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
  void ResultScreen(){
   Color mint=new Color32(185,232,218,255);
   Color emerald=new Color32(0,90,74,255);
   Color accent=won?Gold:(Color)new Color32(241,96,121,255);
   Color slate=new Color32(51,68,100,255);
   int mat=Mathf.Clamp(Look("mat"),0,ThemeNames.Length-1);
   SetPlaymat(mat,true);
   Tile(root,800,477,1600,846,new Color(.06f,.38f,.33f,.32f),DeskPattern());
   Tile(root,406,493,758,796,new Color(.33f,1,.86f,.38f),glow);
   Hero(avatar);
   // Keep the right side bright even when the loss portrait uses its slate wash.
   DeskShade(Tile(root,1214,477,1080,846,White,DeskStrip()),mint,new Color32(234,246,242,255));
   Tile(root,1214,477,1040,846,new Color(0,.68f,.53f,.12f),DeskStrip());
   Tile(root,1210,477,830,846,new Color(1,1,1,.21f),DeskPattern());
   Tile(root,1214,111,548,46,Footer,DeskStrip());
   string summary=relayLeg>0&&tagSeries!=null&&tagSeries.Complete?
    "TAG FINAL    /    "+tagSeries.PlayerWins+"  -  "+tagSeries.RivalWins:
    names[avatar]+"    /    "+DeckLabel(side);
   Label(root,summary,1214,111,457,40,White,20,true);
   Tile(root,1214,212,738,112,accent,DeskStrip());
   DeskShade(Tile(root,1214,212,724,104,White,DeskStrip()),Footer,won?emerald:slate);
   var title=Txt(root,won?"VICTORY":"LOSE",U("Result/Txt_VICTORY"),won?Gold:White);
   title.fontStyle=FontStyle.BoldAndItalic;
   var depth=EnsureUI<Shadow>(title);
   depth.effectColor=won?Ink:accent;depth.effectDistance=new Vector2(2,-3);
   int xp=Mathf.Max(0,Get("xp")),division=Mathf.Max(1,5-xp/100);
   Tile(root,1214,376,662,136,Footer);
   int progress=division==1?100:xp%100;
   void Diamond(int size,Color color){
    Tile(root,968,376,size,size,color).rectTransform.localRotation=Quaternion.Euler(0,0,45);
   }
   Diamond(86,accent);Diamond(79,Ink);Diamond(70,won?emerald:slate);
   Label(root,"D"+division,968,376,69,49,White,30,true);
   Txt(root,xp+" XP    /    "+(division==1?"TOP DIVISION":(100-progress)+" XP TO D"+(division-1)),U("Result/Txt_LOCAL_PROGRESS"),White);
   Box(root,U("Result/Box"),Border);
   var fill=Box(root,U("Result/Box__2",w:4.6f*progress),Teal);
   if(progress>0&&!smoke)StartCoroutine(GrowBar(fill.rectTransform,.12f));
   Tile(root,1214,517,662,112,Ink);
   Tile(root,1214,462,662,3,accent);
   Label(root,"MATCH REWARDS",1214,489,500,38,White,21,true);
   string reward=won?(league&&(enemy==5||relayLeg>0)?"CHAMPION   +18 XP   +800 BC   +3000 GOLD":"+18 XP     +200 BC     +3000 GOLD"):"REGROUP    /    +50 GOLD";
   RewardTally(Txt(root,reward,U("Result/Txt_CHAMPION_18_XP_800_BC"),Gold));
   if(story){
    Tile(root,1112,836,930,64,Footer,plate);
    MediaLabel(root,names[chapter]+"    /    "+(won?new[]{"Keep that card. You earned your place at the club.","The final table is yours. Make every core count.","Take the cup. Next time, I want a rematch."}[chapter]:"Play me again. Watch what I keep in reserve."),1112,836,868,52,White);
   }
   Recap();
  }
  static bool Rare(Card c)=>PackRules.Rare(c);
  int Owned(int id){
   return Mathf.Clamp(acquired[id],0,3);
  }
  // Queue all changes for one pack purchase before flushing PlayerPrefs.
  // Smoke sessions still route through Arena.Set's isolated wallet.
  void StoreGrant(string key,int value,bool batch){
   if(batch&&!smoke)PlayerPrefs.SetInt("club1."+key,value);
   else Set(key,value);
  }
  string Grant(int id,string origin,bool batch=false){
   int copies=Owned(id);
   if(copies>=3){StoreGrant("gold",gold+30,batch);return "+30 G";}
   acquired[id]=copies+1;StoreGrant("owned."+db.cards[id].code,copies+1,batch);
   StoreGrant("source."+id,origin=="Story"?2:origin=="Set"?1:3,batch);
   return copies==0?"NEW":"x"+(copies+1);
  }
  // Shared, clamped foil masks. Move only the UV window for the specular reflection.
  Texture2D packCrimp,packGlint,packMetal;
  void PackMaterials(){
   if(packCrimp&&packGlint&&packMetal)return;
   packCrimp=Paint(640,64,(u,v)=>{
    float ridge=.5f+.5f*Mathf.Cos(2*Mathf.PI*36*u);
    float light=.28f+.56f*ridge+.15f*Mathf.Sin(v*23);
    if(v<.05f||v>.95f)light=.98f;
    return new Color(light,light,light,1);
   });
   packMetal=Paint(384,512,(u,v)=>{
    float crease=4*Mathf.Abs(v-.5f)*Mathf.Sin(35*u+6*v);
    float fold=Mathf.Abs(Mathf.Cos(17*u-8*v+crease));
    float light=.2f+.44f*fold*fold+.32f*Mathf.Abs(2*u-1);
    light+=.24f*Mathf.Pow(fold,16);
    return new Color(light,light,light,1);
   });
   packGlint=Paint(512,128,(u,v)=>{
    float d=Mathf.Abs(u+.14f*v-.57f);
    float shine=Mathf.Clamp01(1-d*12);
    float crinkle=Mathf.Abs(Mathf.Sin(117*u-17*v+2*Mathf.Sin(v*14)));
    float fine=Mathf.Clamp01(1-138*Mathf.Abs(d-.036f));
    return new Color(.91f+.09f*crinkle,.98f,1,shine*shine*(.12f+.23f*crinkle)+fine*.20f);
   });
   decodedPrints.Add(packCrimp);decodedPrints.Add(packMetal);decodedPrints.Add(packGlint);
  }
  IEnumerator SweepFoil(RawImage glint,int set,Pulse pulse,RectTransform bag){
   Vector2 resting=bag.anchoredPosition;
   float hover=0;
   while(glint&&pulse&&bag&&glint.gameObject.activeInHierarchy){
    float t=Mathf.Repeat(Time.unscaledTime*.31f+set*.19f,1);
    hover=Mathf.MoveTowards(hover,pulse.hover&&!pulse.down?1:0,Time.unscaledDeltaTime*7);
    bag.anchoredPosition=resting+Vector2.up*(Mathf.SmoothStep(0,1,hover)*(5+1.5f*Mathf.Sin(Time.unscaledTime*3)));
    float pass=Mathf.Clamp01(t*1.65f);
    glint.uvRect=new Rect(.68f*(1-pass),0,.32f,1);
    glint.color=new Color(1,1,1,(.62f+.38f*hover)*Mathf.Clamp01(8*Mathf.Min(pass,1-pass)));
    yield return null;
   }
  }
  RectTransform SealedPack(Transform parent,int set,int x,int y,int w,Color rim,string footer,Action select){
   PackMaterials();
   int h=w*9/5,cx=w/2,cy=h/2,seal=Mathf.RoundToInt(w*.105f);
   Color tint=tones[set];
   Tile(parent,x,y+cy-3,w*2,65,Color.Lerp(tint,White,.4f),glow);
   Tile(parent,x,y+cy-1,w+63,11,White,glow);
   Tile(parent,x+5,y+7,w+5,h+4,new Color(0,0,0,.55f));
   var outline=Tile(parent,x,y,w+6,h+6,rim);
   var bag=outline.rectTransform;
   bag.name="Foil pack "+set;
   var hover=Bind(bag,outline,select,true);
   hover.onHover=()=>PlayCue(ClubCue.Hover,.19f,.98f+.045f*set,screenX:x);
   var wrap=Tile(bag,cx+3,cy+3,w,h,tint,packMetal).rectTransform;
   Tile(wrap,cx,cy,w-14,h-2*seal,Ink);
   int aw=w-20,ah=w*11/10,artY=cy+2;
   var art=CleanPicture(keys[set],true,out _);
   if(!art)art=CardImage(keys[set]);
   Tile(wrap,cx,artY,aw+4,ah+4,Color.Lerp(tint,White,.55f));
   var picture=Tile(wrap,cx,artY,aw,ah,White,art);
   float scale=(float)aw*art.height/(ah*art.width);
   float u=Mathf.Min(1,scale),v=Mathf.Min(1,1/scale);
   picture.uvRect=new Rect((1-u)/2,(1-v)/2,u,v);
   Tile(wrap,cx,seal+w/9,w+6,w/5,White,plate);
   Label(wrap,Title(set),cx,seal+w/9,w-8,w/5,Ink,w/9,true);
   Label(wrap,footer,cx,h-seal-w/9,w-14,w/5,White,w/10,true);
   var silver=Color.Lerp(tint,White,.74f);
   Tile(wrap,cx,h-seal/2,w,seal,silver,packCrimp);
   var cap=Tile(wrap,cx,seal/2,w,seal,silver,packCrimp).rectTransform;
   if(detail>0)StartCoroutine(SweepFoil(Tile(wrap,cx,cy,w,h,White,packGlint),set,hover,bag));
   return cap;
  }
  int shopTab;
  void Market(){
   var screen=root;
   bool Current()=>screen&&root==screen&&!modal;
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
    int[] positions={800,1112,1350,485};
    for(int i=3;i>=0;i--){
     int k=(pack+i)%4,x=positions[i],width=i==0?192:i==2?126:164;
     int y=i==2?308:346;
     var ids=Pool(k);
     SealedPack(root,k,x,y,width,i==0?Gold:Ink,ids.Count(id=>Owned(id)>0)+" / "+ids.Length,()=>{pack=k;Refresh();});
    }
    ActionKey(root,"<",121,331,77,()=>{pack=(pack+3)%4;Refresh();});
    ActionKey(root,">",1523,331,77,()=>{pack=(pack+1)%4;Refresh();});
    Tile(root,800,689,1194,309,White);
    Tile(root,800,689,1186,301,new Color32(29,32,35,255));
    Tile(root,800,567,1166,45,Teal,plate);
    Txt(root,Title(pack),U("Shop/Txt_BOOSTER_PACK"),Ink).fontStyle=FontStyle.Bold;
    MediaLabel(root,"5 CARDS   /   5% X-RARE PER DRAW   /   GUARANTEED BY PACK 10   /   "+Get("pity")+" OF 10",800,630,1130,42,White);
    Tile(root,800,672,800,6,Ink);int widthBar=Get("pity")*80;if(widthBar>0)Tile(root,400+widthBar/2,672,widthBar,6,Teal);
    ActionKey(root,"x1   /   300 G",595,741,365,()=>{if(Current())BuyPacks(1);},true);
    ActionKey(root,"x5   /   1,500 G",1005,741,365,()=>{if(Current())BuyPacks(5);});
    if(Get("bonusPacks")>0)ActionKey(root,"FREE PACK  x"+Get("bonusPacks"),288,741,217,()=>{if(Current())BuyPacks(1,true);});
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
      if(!Current())return;
      if(Pool(k).All(id=>Owned(id)>=3)){Notice("Set complete");return;}
      if(coins?gold<6000:bc<600){Notice("Insufficient funds");return;}
      if(coins)StoreGrant("gold",gold-6000,true);else StoreGrant("bc",bc-600,true);
      foreach(int id in Pool(k))for(int left=3-Owned(id);left>0;left--)Grant(id,"Set",true);
      if(!smoke)PlayerPrefs.Save();
      Refresh();Notice(Title(k)+"   /   COMPLETE");
     }
     ActionKey(root,"6,000 G",999,y,284,()=>Bundle(true));ActionKey(root,"600 BC",1303,y,270,()=>Bundle(false),true);
    }
   }else{
    PrismShelf(screen);
   }
  }
  void PrismShelf(RectTransform screen){
   int mat=Mathf.Clamp(Look("mat"),0,ThemeNames.Length-1);
   int skin=Mathf.Clamp(Look("skin"),0,11);
   int voice=Mathf.Clamp(Get("voicePack"),0,names.Length-1);
   // Sample the equipped playmat, not the grey shop background. SetPlaymat
   // owns the shared surface, including its low-detail and no-shader fallback.
   SetPlaymat(mat,true);
   var shelf=Tile(screen,800,494,1470,642,Footer).rectTransform;
   shelf.name="Prism shelf";
   Tile(shelf,734,320,2,608,Border);
   Tile(shelf,735,445,1426,2,Border);
   string[] labels={"PLAYMAT","SLEEVE","AVATAR","VOICE"};
   for(int i=0;i<4;i++){
    int k=i,x=i==0||i==2?367:1102;
    bool paid=Get("prism"+i)>0,active=paid&&Get("style"+i)>0;
    Color accent=active?Gold:paid?Teal:White;
    if(i<2){
     Tile(shelf,x,37,654,45,Teal,plate);
     Label(shelf,labels[i]+"   /   PRISM EDITION",x,37,606,40,Ink,22,true);
     Tile(shelf,x,205,602,302,i==0?MatColor(mat):Teal,glow);
     if(i==0){
      Tile(shelf,x,202,414,236,accent);
      Tile(shelf,x,202,408,230,Ink);
      Tile(shelf,x,202,400,225,backgroundFrame?White:Mat(mat),backgroundFrame).name="Playmat swatch";
     }else{
      Tile(shelf,x+7,211,181,254,Ink).rectTransform.localRotation=Quaternion.Euler(0,0,-9);
      var border=Tile(shelf,x,202,175,249,accent).rectTransform;
      border.localRotation=Quaternion.Euler(0,0,-9);
      var sleeve=Tile(shelf,x,202,169,243,active?Gold:White,skins);
      sleeve.name="Sleeve preview";
      sleeve.rectTransform.localRotation=border.localRotation;
      sleeve.uvRect=skin==0?UV(skins,423,286,326,469):UV(skins,873+189*(skin%4),266+187*(skin/4),147,162);
     }
     if(detail>0){
      PackMaterials();
      var sheen=Tile(shelf,x,202,i==0?400:169,i==0?225:243,Color.clear,packGlint);
      if(i==1)sheen.rectTransform.localRotation=Quaternion.Euler(0,0,-9);
      StartCoroutine(PrismSheen(screen,sheen,i));
     }
     Label(shelf,i==0?ThemeNames[mat]:"SLEEVE   "+(skin+1).ToString("00"),x,356,575,28,White,17,true);
    }else{
     Tile(shelf,x-244,541,119,147,accent);
     Tile(shelf,x-244,541,113,141,White,actors[i==2?avatar:voice]).uvRect=new Rect(.21f,.41f,.58f,.59f);
     Label(shelf,labels[i]+"   /   PRISM EDITION",x+65,483,444,40,Teal,20,true);
     if(i==3&&paid)
      KeyButton(shelf,names[voice]+"  >",x+65,532,290,38,()=>{Set("voicePack",(voice+1)%names.Length);Refresh();SpeakPack(Get("voicePack"),"start");});
     else Label(shelf,names[i==2?avatar:voice],x+65,532,400,38,White,19,true);
    }
    int y=i<2?402:590,center=i<2?x:x+65;
    Tile(shelf,center-121,y,201,44,accent,plate);
    var status=Label(shelf,active?"EQUIPPED":paid?"OWNED":"150 BC",center-121,y,180,40,Ink,18,true);
    if(i<2)status.name=i==0?"Playmat status":"Sleeve status";
    KeyButton(shelf,active?"UNEQUIP":paid?"EQUIP":"UNLOCK",center+110,y,220,45,()=>{
     if(!screen||screen!=root||modal)return;
     if(!paid){if(bc<150){Notice("Insufficient BC");return;}Set("bc",bc-150);Set("prism"+k,1);}
     Set("style"+k,active?0:1);Refresh();if(k==3)SpeakPack(avatar,"start");
    },paid);
   }
  }
  IEnumerator PrismSheen(RectTransform screen,RawImage sheen,int slot){
   while(screen&&screen==root&&sheen&&sheen.isActiveAndEnabled){
    float t=Mathf.Clamp01(Mathf.Repeat(Time.unscaledTime*.25f+slot*.5f,1)*3);
    sheen.uvRect=new Rect(.68f*(1-t),0,.32f,1);
    sheen.color=new Color(1,1,1,.54f*Mathf.Sin(t*Mathf.PI));
    yield return null;
   }
  }
  void Notice(string message){MediaLabel(Panel(),message,800,421,1200,130,Gold);}
  // Credit the whole pack before animating so early dismissal cannot lose a refund.
  string GrantPackCard(int id,bool batch=false){
   string badge=Grant(id,"Pack",batch);
   int past=Get("foil"+id);
   StoreGrant("foil"+id,past+1,batch);
   if(badge=="+30 G")return past==0?"NEW FOIL   /   +30 G":"EXTRA   +30 G";
   return past>0?badge:badge=="NEW"?"NEW FOIL":"NEW FOIL   /   "+badge;
  }
  void BuyPacks(int count,bool reward=false){
   if(count<1||reward&&(count!=1||Get("bonusPacks")<=0))return;
   if(!reward&&gold<PackRules.Price*count){Notice("Insufficient gold");return;}
   int pity=Get("pity");
   var cards=PackRules.Draw(db.cards,pack,count,ref pity,n=>UnityEngine.Random.Range(0,n));
   if(cards.Length==0){Notice("Check pack data");return;}
   if(reward)StoreGrant("bonusPacks",Get("bonusPacks")-1,true);
   else StoreGrant("gold",gold-PackRules.Price*count,true);
   var draws=new List<(int id,string badge)>(cards.Length);
   foreach(int id in cards)draws.Add((id,GrantPackCard(id,true)));
   StoreGrant("pity",pity,true);
   if(!smoke)PlayerPrefs.Save();
   Refresh();
   void Show(int index,bool opened){
    Close();var p=Panel();
    Tile(p,800,417,1600,774,new Color(0,.55f,.62f,.64f),glow);
    Tile(p,800,104,1052,60,Footer,plate);
    Txt(p,Title(pack)+"    /    PACK "+(index+1)+" OF "+count,U("PackOpening/Txt_FOIL"),White);
    Tile(p,800,806,1600,3,White);
    if(!opened){
     bool rarePack=draws.Skip(index*PackRules.Size).Take(PackRules.Size).Any(row=>Rare(db.cards[row.id]));
     Color hint=rarePack?Gold:Teal;
     var halo=Tile(p,800,431,610,778,hint,glow);
     StartCoroutine(PackHint(p,halo));
     RectTransform cap=null;
     bool tearing=false;
     void Tear(){
      if(!p||modal!=p||tearing||!cap)return;
      tearing=true;
      PlayCue(ClubCue.Draw,.65f,.82f);
      StartCoroutine(TearSeal(p,cap,()=>Show(index,true)));
     }
     cap=SealedPack(p,pack,800,431,266,hint,"5 CARDS",Tear);
     ActionKey(p,"TEAR OPEN",800,728,390,Tear,true);return;
    }
    // Keep all five glows behind the fan, never over adjacent revealed prints.
    var beams=new RawImage[5];
    for(int i=0;i<5;i++){
     int offset=i-2;
     Color aura=Rare(db.cards[draws[index*5+i].id])?Gold:Teal;
     Tile(p,800+offset*286,425+offset*offset*11,438,646,aura,glow);
     if(Rare(db.cards[draws[index*5+i].id])){
      var beam=beams[i]=Tile(p,800+offset*286,425+offset*offset*11,156,752,Gold,glow);
      beam.name="X-Rare flare";beam.enabled=false;
      Tile(beam.transform,78,376,34,752,White,glow);
      beam.gameObject.SetActive(false);
     }
    }
    int shownRefund=0,refundTarget=0;
    var tally=Label(p,"",299,852,340,44,Teal,20,true);
    IEnumerator CountRefund(){
     int start=shownRefund;
     int target=refundTarget+=30;
     for(float t=0;;t=Mathf.Min(1,t+Time.unscaledDeltaTime/.22f)){
      if(!p||modal!=p||!tally||refundTarget!=target)yield break;
      int value=Mathf.RoundToInt(Mathf.Lerp(start,target,t*(2-t)));
      if(shownRefund!=value){shownRefund=value;tally.text="REFUND   +"+value+" G";}
      if(t>=1)break;
      yield return null;
     }
     PlayCue(ClubCue.Core,.32f,1.42f);
    }
    RectTransform center=null;bool chimed=false;var flips=new List<Action>();
    for(int i=0;i<5;i++){
     var row=draws[index*5+i];var beam=beams[i];
     int delta=i-2,x=800+delta*286,y=425+delta*delta*11;
     bool rareCard=Rare(db.cards[row.id]);
     Color aura=rareCard?Gold:Teal;

     var anchor=Tile(p,x,y,300,434,aura).rectTransform;
     anchor.localRotation=Quaternion.Euler(0,0,-delta*5);
     StartCoroutine(Fly(anchor,x,y,i*.045f));
     var back=Img(anchor,skins,U("Reveal/Sleeve"));
     back.rectTransform.anchorMin=back.rectTransform.anchorMax=new Vector2(.5f,.5f);
     back.rectTransform.anchoredPosition=Vector2.zero;
     if(rareCard){
      var edge=EnsureUI<Outline>(back);
      edge.effectDistance=new Vector2(2,2);
      StartCoroutine(RareEdge(p,back,edge,i));
     }back.uvRect=UV(skins,423,286,326,469);
     void Flip(){
      if(!p||modal!=p||!back||!back.enabled)return;
      back.enabled=false;
      PlayCue(ClubCue.Place,.36f,1.05f+delta*.055f,screenX:x);
      if(rareCard){
       if(anchor.TryGetComponent<RawImage>(out var frame))frame.color=Gold;
       if(!chimed){RingSeal(row.id,x,.63f);audioOut.PlayOneShot(chime?chime:tick,.36f);}
       chimed=true;
      }
      var front=Mini(anchor,row.id,150,217,292);
      StartCoroutine(FlipIn(front));
      if(rareCard)StartCoroutine(RareBurst(p,beam));
      Glass(p,x,759,248,68);
      Label(p,rareCard?"X-RARE":db.cards[row.id].kind.ToUpperInvariant(),x,743,238,27,rareCard?Gold:Sky,14,true);
      bool refund=row.badge.Contains("+30 G");
      if(refund)StartCoroutine(CountRefund());
      bool fresh=row.badge.StartsWith("NEW");
      if(fresh||refund){
       // Screen-aligned labels live above the rotated fan. Reserve one
       // 286-unit column per card, even when all five reveal together.
       var tag=Tile(p,x,160+delta*delta*6,166,39,Footer,plate).rectTransform;
       Tile(tag,83,19,161,34,fresh?Gold:Teal,plate);
       if(detail>0)StartCoroutine(BadgeBounce(tag));
       Tile(tag,83,4,132,2,White);
       Tile(tag,83,34,132,2,new Color(0,0,0,.42f));
       Tile(tag,26,6,53,18,White,glow);
       Label(tag,refund?(fresh?"NEW  +30 G":"+30 G"):"NEW!",83,19,145,32,Ink,23,true);
      }
      string caption=refund&&row.badge.StartsWith("NEW")?"NEW FOIL":"";
      Tile(p,x,774,227,26,Footer);
      if(caption!=""){
       Label(p,caption,x-49,774,119,25,Teal,15,true);
       Tile(p,x+13,774,1,17,Border);
       Label(p,"+30 G",x+62,774,96,25,White,16,true);
      }else Label(p,row.badge,x,774,224,26,row.badge.StartsWith("NEW")?Teal:White,16,true);
     }
     flips.Add(Flip);
     back.raycastTarget=true;
     EnsureUI<Button>(back).onClick.AddListener(Flip);
     if(i==2)center=anchor;
    }
    if(center)center.SetAsLastSibling();
    bool revealing=false;
    IEnumerator Cascade(){
     revealing=true;
     foreach(var flip in flips){
      if(!p||p!=modal)yield break;
      flip();
      if(!smoke)yield return new WaitForSecondsRealtime(.102f);
     }
    }
    ActionKey(p,"REVEAL ALL",698,852,343,()=>{if(!revealing)StartCoroutine(Cascade());},true);
    ActionKey(p,index+1<count?"NEXT PACK":"DONE",1085,852,343,()=>{if(!p||modal!=p)return;if(index+1<count)Show(index+1,false);else Close();});
   }
   Show(0,false);
  }
  IEnumerator BadgeBounce(RectTransform tag){
   for(float t=0;tag&&tag.gameObject.activeInHierarchy&&t<1;t+=Time.unscaledDeltaTime/.24f){
    tag.localScale=Vector3.one*(1-.22f*Mathf.Cos(2*Mathf.PI*t)*(1-t)*(1-t));
    yield return null;
   }
   if(tag)tag.localScale=Vector3.one;
  }
  IEnumerator RareEdge(RectTransform panel,RawImage back,Outline edge,int slot){
   while(panel&&panel==modal&&back&&back.enabled){
    Color hue=Gold;
    hue.a=.52f+.21f*Mathf.Sin(Time.unscaledTime*3+slot);
    edge.effectColor=hue;
    yield return null;
   }
  }
  IEnumerator RareBurst(RectTransform panel,RawImage beam){
   if(!beam||panel!=modal)yield break;
   beam.gameObject.SetActive(true);beam.enabled=true;
   var shaft=beam.rectTransform;
   float duration=effects.light?.27f:.54f;
   for(float t=0;t<1&&beam&&panel==modal;t+=Time.unscaledDeltaTime/duration){
    float intensity=(1-t)*(1-t);
    shaft.localScale=new Vector3(.62f+1.35f*intensity,.81f+.53f*intensity,1);
    yield return null;
   }
   if(beam)beam.gameObject.SetActive(false);
  }
  IEnumerator PackHint(RectTransform panel,RawImage halo){
   var hue=halo.color;
   while(panel&&panel==modal&&halo){
    hue.a=.59f+.16f*Mathf.Sin(Time.unscaledTime*4);
    halo.color=hue;yield return null;
   }
  }
  IEnumerator TearSeal(RectTransform panel,RectTransform strip,Action complete){
   if(!strip||!panel||panel!=modal)yield break;
   var wrap=strip.parent;
   var start=strip.anchoredPosition;
   var flash=Tile(wrap,0,27,69,69,White,glow).rectTransform;
   var burst=Tile(wrap,133,27,525,118,Color.clear,glow);
   var seam=Tile(wrap,133,27,386,15,Color.clear,glow);
   for(float t=0;t<1;t+=Time.unscaledDeltaTime*3.6f){
    if(!panel||panel!=modal||!flash||!strip)yield break;
    float lift=Mathf.Max(0,t*2-1);
    float flare=Mathf.Sin(lift*Mathf.PI);
    burst.color=Color.Lerp(Color.clear,Gold,flare);
    seam.color=Color.Lerp(Color.clear,White,flare);
    burst.rectTransform.localScale=new Vector3(.62f+lift,.56f+lift*1.7f,1);
    flash.anchoredPosition=new Vector2(266*Mathf.Min(1,t*2),-27);
    strip.anchoredPosition=start+new Vector2(220,145)*lift;
    strip.localRotation=Quaternion.Euler(0,0,34*lift);
    yield return null;
   }
   if(panel&&panel==modal)complete();
  }
  IEnumerator Fly(RectTransform r,float x,float y,float delay){
   bool sounded=false;
   for(float t=-delay;r&&r.gameObject.activeInHierarchy&&t<1;t+=Time.unscaledDeltaTime*3){
    if(t>=0&&!sounded){sounded=true;PlayCue(ClubCue.Draw,.18f,.9f+.2f*x/1600f,screenX:x);}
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
