using UnityEngine;
using UnityEngine.UI;
namespace BattleSpiritsCrossover {
 // Shade actual glyph vertices so the emblem stays crisp at the Canvas resolution.
 internal sealed class SilverHeading:BaseMeshEffect {
  public override void ModifyMesh(VertexHelper mesh){
   if(!IsActive())return;
   var vertex=UIVertex.simpleVert;
   for(int i=0;i<mesh.currentVertCount;i++){
    mesh.PopulateUIVertex(ref vertex,i);
    float y=Mathf.InverseLerp(graphic.rectTransform.rect.yMin,graphic.rectTransform.rect.yMax,vertex.position.y);
    var tint=Color.Lerp(new Color32(131,186,216,255),Color.white,Mathf.SmoothStep(0,1,y*1.32f));
    tint.a=vertex.color.a/255f;vertex.color=tint;
    mesh.SetUIVertex(vertex,i);
   }
  }
 }
 public sealed partial class Arena {
  Texture2D glassSky,glassDepth;
  RawImage GlassPane(Transform parent,int x,int y,int width,int height){
   if(!glassDepth){
    glassDepth=Paint(4,128,(u,v)=>{
     var shade=Color.Lerp(new Color32(6,13,24,238),Ink,v);
     return Color.Lerp(shade,new Color32(43,65,84,226),Mathf.Pow(v,6)*.73f);
    });
    decodedPrints.Add(glassDepth);
   }
   return Tile(parent,x,y,width,height,White,glassDepth);
  }
  void MenuEmblem(){
   // Space between the profile and balances, above the first button.
   Tile(root,955,61,484,112,new Color(.14f,.75f,.8f,.34f),glow);
   Tile(root,955,52,314,8,new Color(.98f,.84f,.42f,.70f),glow);
   Tile(root,799,36,90,1,Teal);Tile(root,1111,36,90,1,Teal);
   Label(root,"BATTLE SPIRITS",955,36,207,32,Gold,23,true);
   var title=Label(root,"CrossOver",955,80,404,74,White,64,true);
   title.fontStyle=FontStyle.BoldAndItalic;
   title.gameObject.AddComponent<SilverHeading>();
   var shadow=title.gameObject.AddComponent<Shadow>();
   shadow.effectColor=new Color(.01f,.06f,.11f,.92f);
   shadow.effectDistance=new Vector2(2,-3);
  }
  void Glass(Transform parent,int x,int y,int width,int height){
   GlassPane(parent,x,y,width,height);
   GlassRim(parent,x,y,width,height);
  }
  void GlassRim(Transform parent,int x,int y,int width,int height){
   int l=x-width/2,t=y-height/2;
   Tile(parent,x,t,width,1,Border);Tile(parent,x,t+1,width,1,new Color(.78f,.94f,1,.23f));
   Tile(parent,x,t+height,width,1,Border);
   Tile(parent,l,y,1,height,Border);Tile(parent,l+width,y,1,height,Border);
  }
  const int GlassTabHeight=42;
  void GlassBack(Transform p,System.Action action){
   Btn("BACK",U("Modal/Btn_BACK"),action,false,p);
  }
  void GlassTab(Transform p,int x,int y,int width){
   Glass(p,x,y,width,GlassTabHeight);
   Tile(p,x,y+GlassTabHeight/2,width,2,Teal);
  }
  void PauseGlass(Transform p){
   Glass(p,800,387,1360,732);
   GlassTab(p,800,64,506);
   GlassPane(p,800,830,1600,140);
   Tile(p,800,760,1600,1,Border);
   Tile(p,800,898,1600,2,Teal);
   var back=p.Find("BACK");
   if(back)back.SetAsLastSibling();
  }
  void PauseShortcuts(RectTransform p){
   // Match log ends at 577, Resume starts at 650. Keep the history and modal intact.
   void Toggle(int x,System.Func<string> name,System.Action change){
    RectTransform key=null;
    key=KeyButton(p,name(),x,613,262,42,()=>{
     change();
     if(!key)return;
     key.name=name();
     var caption=key.Find("Caption");
     if(caption&&caption.TryGetComponent<Text>(out var text))text.text=key.name;
    });
   }
   KeyButton(p,"DISPLAY",947,613,262,42,DisplaySettings);
   Toggle(338,()=>Gain(0)>0?"MUTE":"UNMUTE",()=>{
    int level=Get("mix0",100);
    if(level>0){
     Set("beforeMute",level);
     Set("mix0",0);
     foreach(var source in output)if(source)source.volume=0;
    }else Set("mix0",Mathf.Clamp(Get("beforeMute",100),1,100));
   });
   Toggle(642,()=>EffectPaceCaption,NextEffectPace);
   Toggle(1254,()=>AiCaption,NextAiSpeed);
  }
  string EffectPaceCaption=>"EFFECT PACE: "+(Get("pace",1)==2?"FAST":"NORMAL");
  void NextEffectPace()=>Set("pace",Get("pace",1)==2?1:2);
  string AiCaption=>"AI SPEED   /   "+(smoke?AISpeedMode.NORMAL:GetAISpeed());
  void NextAiSpeed(){
   var speed=GetAISpeed();
   SetAISpeed(speed==AISpeedMode.SLOW?AISpeedMode.NORMAL:speed==AISpeedMode.NORMAL?AISpeedMode.FAST:AISpeedMode.SLOW);
  }
  Text Label(Transform parent,string value,int x,int y,int w,int h,Color color,int size=17,bool bold=false){
   var label=MediaLabel(parent,value,x,y,w,h,color);
   label.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;
   label.resizeTextMinSize=10;label.fontSize=label.resizeTextMaxSize=size;
   label.alignment=TextAnchor.MiddleCenter;
   return label;
  }
  void Heading(Transform parent,string value,int x,int y,int width){
   var tab=Tile(parent,x,y,width,42,White).gameObject.AddComponent<MetalButton>();
   tab.major=tab.header=true;
   var title=Label(parent,value,x,y,width,43,White,26,true);
   title.fontStyle=FontStyle.BoldAndItalic;
   var shadow=title.gameObject.AddComponent<Shadow>();shadow.effectDistance=new Vector2(1,-1);
   shadow.effectColor=new Color(0,0,0,.48f);
  }
  RectTransform KeyButton(Transform p,string text,int x,int y,int width,int height,System.Action action,bool active=false){
   var button=PlaceUI(Btn(text,U("MainMenu/Btn_HOW_TO_PLAY"),action,active,p),x,y,width,height);
   var caption=button.Find("Caption");
   if(!caption||!caption.TryGetComponent<Text>(out var label))return button;
   label.rectTransform.offsetMin=new Vector2(width>120?8:2,1);
   label.rectTransform.offsetMax=-label.rectTransform.offsetMin;
   label.resizeTextMaxSize=height>40?19:16;
   return button;
  }
  int previousG=-1,previousBC=-1;
  float balanceDeadline;
  void Balances(Text money,Text credits){
   int fromG=previousG,fromBC=previousBC;
   previousG=gold;previousBC=bc;
   bool plain=page=="Main";
   void Draw(int g,int b){
    string Format(int value)=>value.ToString(plain?"D":"N0",System.Globalization.CultureInfo.InvariantCulture);
    money.text=Format(g)+" G";
    credits.text=Format(b)+" BC";
   }
   Draw(previousG,previousBC);
   if(smoke||fromG<0||fromBC<0||fromG>=previousG&&fromBC>=previousBC)return;
   if(Time.unscaledTime<balanceDeadline)return;
   balanceDeadline=Time.unscaledTime+.35f;
   StartCoroutine(Tick(previousG,previousBC));
   System.Collections.IEnumerator Tick(int toG,int toBC){
    for(float t=0;t<1;t+=Time.unscaledDeltaTime/.35f){
     if(!money||!credits||!money.isActiveAndEnabled||!credits.isActiveAndEnabled)yield break;
     float amount=1-(1-t)*(1-t);
     Draw(fromG+(int)((toG-fromG)*(double)amount),fromBC+(int)((toBC-fromBC)*(double)amount));
     yield return null;
    }
    if(money&&credits)Draw(toG,toBC);
   }
  }
  void Header(){
   if(page=="Main"){
    MenuEmblem();
    Node(root,"Profile insignia",U("Chrome/Insignia"));
    Portrait(root,avatar,U("Chrome/Portrait"));
    Label(root,names[avatar],298,51,208,40,White,30,true);
    Label(root,"D"+System.Math.Max(1,5-Get("xp")/100),541,66,60,42,Gold,25,true);
    Balances(Label(root,"",1406,87,242,36,Gold,28,true),Label(root,"",1406,48,242,38,White,30,true));
    return;
   }
   GlassPane(root,800,27,1600,54);
   Tile(root,800,53,1600,1,Border);
   var banner=ThemeColor(Mathf.Clamp(Look("banner",5),0,11));
   Tile(root,10,27,5,50,banner);
   Tile(root,60,50,70,2,banner);
   Tile(root,60,26,70,46,White,actors[avatar]).uvRect=new Rect(.285f,.67f,.43f,.29f);
   Label(root,names[avatar],165,27,130,40,White,19,true);
   Tile(root,265,27,60,36,Border,plate);
   Tile(root,265,27,58,34,Footer,plate);
   Label(root,"D"+System.Math.Max(1,5-Get("xp")/100),265,27,54,32,Teal,18,true);
   int right=page=="Main"||page=="Result"?1580:1390;
   Emblem(right-345,27,"B","Battle credits",Sky);
   var creditLabel=Label(root,"",right-262,27,130,36,White,17,true);
   Tile(root,right-185,27,1,26,Border);
   Emblem(right-150,27,"G","Gold",White);
   Balances(Label(root,"",right-68,27,136,36,White,17,true),creditLabel);
   if(page!="Main"&&page!="Result"&&page!="Customization")KeyButton(root,"BACK",1500,27,150,36,Back);
  }
 }
}
