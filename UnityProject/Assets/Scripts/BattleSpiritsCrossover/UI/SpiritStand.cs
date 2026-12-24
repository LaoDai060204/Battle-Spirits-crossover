using UnityEngine;
using UnityEngine.UI;

namespace BattleSpiritsCrossover {
 // The relief and its shadows leave input to the card pedestal.
 public sealed class SpiritStand:MonoBehaviour {
  public RectTransform figure,shadow;
  public Pulse button;
  public bool selected,spent;
  public float phase;
  public float rise;
  public int affinity;
  public SpiritRelief relief;
  int lastLight=-1;
  Vector2 home;
  Graphic contactShadow;
  Color shadowTint;
  float emphasis;
  void Start(){
   if(!figure||!shadow)return;
   home=figure.anchoredPosition;
   shadow.TryGetComponent(out contactShadow);
   if(contactShadow)shadowTint=contactShadow.color;
  }
  void LateUpdate(){
   if(!figure||!shadow||!figure.gameObject.activeInHierarchy)return;
   float time=Time.unscaledTime;
   float t=Mathf.Clamp01((time-rise)*2.6f);
   float lift=1-Mathf.Pow(1-t,3);
   emphasis=Mathf.MoveTowards(emphasis,(button&&button.hover)||selected?1:0,Time.unscaledDeltaTime*6);
   bool flying=relief&&relief.figure&&relief.figure.Airborne;
   float breath=Mathf.Sin((flying?2.38f:1.66f)*time+phase);
   float bob=spent?.35f*breath:flying?4.3f*breath+4.5f:.65f*breath;
   // Weight only the landing, then resume the normal hover unchanged.
   float settle=Mathf.Sin(t*Mathf.PI)*(1-t);
   float sway=affinity==1?-8:affinity==2?13:affinity==3?6:0;
   float arc=affinity==0?23:affinity==3?15:9;
   figure.anchoredPosition=home+new Vector2(sway*settle,arc*settle)+new Vector2(Mathf.Sin(time+phase)*(flying?1.9f:.62f),bob+emphasis*6-32*(1-lift));
   figure.localScale=Vector3.one*(.65f+.35f*lift+.06f*emphasis);
   figure.localRotation=Quaternion.Euler(0,0,spent?-11f+.45f*breath:flying?1.85f*breath:.42f*breath);
   // Offset the expensive miniature camera ticks across the field.
   int frame=(int)(time*20+Mathf.Repeat(phase,1));
   bool sampleLight=lastLight!=frame;
   if(sampleLight)lastLight=frame;
   if(relief&&sampleLight){
    float wave=Mathf.Sin(time*.88f+phase);
    relief.Pose(wave*(6+emphasis*5),3*Mathf.Cos(time*.79f+phase),.35f,Mathf.Repeat(time*.34f+phase,1));
   }
   // The base stays fixed on the card. Its contact shadow contracts as
   // the Spirit floats upward and broadens when it settles into REST.
   float air=Mathf.Clamp01((bob+3+emphasis*6)/12);
   float spread=(spent?1.09f:1f)-.19f*air;
   if(relief&&relief.figure)spread*=Mathf.Min(1.05f,figure.rect.width*relief.figure.Footprint/Mathf.Max(1,shadow.rect.width));
   shadow.localScale=new Vector3(spread,(.69f+.24f*spread+.21f*air),1);
   if(contactShadow&&sampleLight){
    var tint=shadowTint;
    tint.a*=lift*(1-.44f*air);
    contactShadow.color=tint;
   }
  }
 }
 public sealed partial class Arena {
  readonly System.Collections.Generic.Dictionary<int,Texture2D> models=new System.Collections.Generic.Dictionary<int,Texture2D>();
  readonly System.Collections.Generic.Dictionary<Piece,float> arrivals=new System.Collections.Generic.Dictionary<Piece,float>();
  Texture2D Model(int id){
   var c=db.cards[id];
   if(!c.model)return null;
   if(!models.TryGetValue(id,out var value)){
    value=Picture(c.code,"Platforms/StandaloneWindows64/MonsterCutin","Picture/Closeup");
    models[id]=value=value?value:Resources.Load<Texture2D>("BSC/Models/"+c.code);
   }
   return value;
  }
  Texture2D gate;
  Texture2D Gate(){
   if(gate)return gate;
   gate=Paint(768,768,(u,v)=>{
    float x=u*2-1,y=v*2-1,r=Mathf.Sqrt(x*x+y*y);
    float angle=Mathf.Atan2(y,x);
    float arc=Mathf.SmoothStep(0,1,.45f+1.5f*Mathf.Cos(6*angle));
    float ticks=Mathf.Abs(Mathf.Sin(angle*32))<.16f&&r>.79f&&r<.86f ? .8f : 0;
    float a=Mathf.Clamp01(1-Mathf.Abs(r-.89f)*85)+arc*Mathf.Clamp01(1-Mathf.Abs(r-.945f)*62)
     +Mathf.Clamp01(1-Mathf.Abs(r-.73f)*70)+ticks+.34f*Mathf.Max(0,1-r);
    return new Color(1,1,1,Mathf.Clamp01(a));
   });
   return gate;
  }
  void FieldUnit(Piece u,float x,float y,float w,float span,int bp,bool eligible,bool guardPick){
   float width=Mathf.Min(194,span-4);
   float h=u.tired&&u.exhaustion==1?w:1.46f*w;
   float breadth=u.tired&&u.exhaustion==1?w*1.46f:w;
   bool active=guardPick||u==focus||u==duel.pending||u==duel.blocker;
   bool selected=active||eligible;
   var side=u==duel.blocker?new Color(.44f,.78f,1):active?Gold:Teal;
   if(selected){
    Img(root,glow,U("FieldSpirit/Img_glow",x:x-breadth*1.25f,y:y-h,w:2.5f*breadth,h:2*h),side);
   }
   // Keep the rig standing while the print below it rotates to indicate REST.
   var art=Raised(u.id)?ProjectionArt(u.id):null;

   Color tint=selected?side:tones[u.card.side];
   RectTransform target;
   bool shield=duel.bot.field.Contains(u)&&duel.flash&&duel.Protected(duel.bot,u);
   if(art==null){
    // Trace the actual print footprint, even after a quarter turn.
    int cx=Mathf.RoundToInt(x),cy=Mathf.RoundToInt(y);
    int fw=Mathf.RoundToInt(breadth),fh=Mathf.RoundToInt(h);
    Tile(root,cx,cy+2,fw+6,fh+6,new Color(0,0,0,.63f));
    if(selected)Tile(root,cx,cy,fw+5,fh+5,side);
    var flat=Face(root,u.id,U("FieldSpirit/Face",x:x-w/2,y:y-w*.73f,w:w),false,()=>Choose(u));
    fieldArt[u]=flat.Find(IllustrationPath);
    target=flat;flat.localRotation=Quaternion.Euler(0,0,90*u.exhaustion);
   }else{
    var pad=Node(root,"Spirit "+u.card.code,U("FieldSpirit/Node_Spirit",x:x-width/2,y:y-100,w:width));
    target=pad;pad.localScale=new Vector3(1,.68f,1);
    var hit=Box(pad,U("FieldSpirit/Box__3",w:width),Color.clear);
    float center=width*.5f;
    float deckWidth=w;
    float floorHeight=deckWidth*1.46f;
    var plinth=Node(pad,"Tilted print",U("FieldSpirit/Node_Tilted_print",x:center-deckWidth/2,y:-floorHeight/2,w:deckWidth,h:floorHeight));
    // Unflatten the print independently from the halo. At 68 degrees the
    // print was only 25% of its height and disappeared beneath the BP strip.
    plinth.anchoredPosition=new Vector2(center,-pad.rect.height*.5f);
    plinth.localScale=new Vector3(1,1/pad.localScale.y,1);
    var print=Node(plinth,"Orientation",U("FieldSpirit/Node_Orientation",w:deckWidth,h:floorHeight));
    print.localRotation=Quaternion.Euler(0,0,90*u.exhaustion);
    Box(print,U("FieldSpirit/Box__4",w:deckWidth+4,h:floorHeight+5),Ink);
    Box(print,U("FieldSpirit/Box__5",w:deckWidth+4,h:floorHeight+4),selected?side:u.tired?Border:tint);
    var baseTile=PlaceUI(Instantiate(cardTemplate,print,false),(int)(deckWidth/2),(int)(floorHeight/2),(int)deckWidth,(int)floorHeight);
    DressTile(baseTile,u.id);
    fieldArt[u]=baseTile.Find(IllustrationPath);
    Img(pad,glow,U("FieldSpirit/Img_glow__2",w:width),new Color(tint.r,tint.g,tint.b,selected?.30f:.12f));
    var circle=Img(pad,Gate(),U("FieldSpirit/Img_Gate",w:width),new Color(tint.r,tint.g,tint.b,selected?.94f:.56f));
    var shadow=Img(pad,glow,U("FieldSpirit/Img_glow__3",x:center-width*.43f,w:width*.86f),new Color(.01f,.018f,.04f,.83f));
    float scale=Mathf.Min((width-6)/art.width,152f/art.height);
    float aw=art.width*scale,ah=art.height*scale;
    var rig=Node(pad,"Stand",U("FieldSpirit/Node_Stand",x:center-aw/2,y:-ah,w:aw,h:ah));
    var outline=Img(rig,art,U("FieldSpirit/Img_art",w:aw+4,h:ah),new Color(0,.015f,.04f,.7f));
    var aura=Img(rig,art,U("FieldSpirit/Img_art__2",w:aw+2,h:ah+2),new Color(tint.r,tint.g,tint.b,.68f));
    var sculpture=Img(rig,art,U("FieldSpirit/Img_art__3",w:aw,h:ah),u.tired?new Color(.66f,.72f,.86f):White);
    // Pulse resets card scales to one on hover exit. The rig already supplies
    // hover motion and the pedestal must retain its 0.68 Y projection.
    var button=Bind(pad,circle,()=>Choose(u));
    hit.raycastTarget=true;
    if(!arrivals.TryGetValue(u,out var bornAt))arrivals[u]=bornAt=Time.unscaledTime;
    var stand=EnsureUI<SpiritStand>(pad);
    stand.relief=Surface(sculpture,u.id,false,false,true);
    outline.raycastTarget=aura.raycastTarget=sculpture.raycastTarget=false;
    if(stand.relief&&stand.relief.figure){
     stand.relief.figure.LightStage(tint,u.tired);
     outline.enabled=aura.enabled=false;
     // The pedestal is foreshortened. Compensate so the camera image stays square.
     float height=Mathf.Min(width/pad.localScale.y,174f);
     float size=height*pad.localScale.y;
     rig.sizeDelta=new Vector2(size,height);
     rig.anchoredPosition+=new Vector2(0,(height-ah)*.5f);
     sculpture.rectTransform.sizeDelta=rig.sizeDelta;
     sculpture.rectTransform.anchoredPosition=new Vector2(size*.5f,-height*.5f);
    }
    // Copy the pedestal coordinate space so all figures render above all prints.
    var host=new GameObject("Figure "+u.id,typeof(RectTransform),typeof(CanvasGroup));
    var anchor=(RectTransform)host.transform;
    anchor.SetParent(root,false);
    anchor.anchorMin=pad.anchorMin;anchor.anchorMax=pad.anchorMax;anchor.pivot=pad.pivot;
    anchor.sizeDelta=pad.sizeDelta;anchor.anchoredPosition=pad.anchoredPosition;
    anchor.localScale=pad.localScale;anchor.localRotation=pad.localRotation;
    var pass=EnsureUI<CanvasGroup>(anchor);
    pass.blocksRaycasts=false;pass.interactable=false;pass.alpha=shield?.46f:1;
    rig.SetParent(anchor,false);raisedLayer.Add(anchor);
    stand.affinity=u.card.side;
    stand.figure=rig;stand.shadow=shadow.rectTransform;stand.rise=bornAt;
    stand.button=button;stand.phase=x*.013f;stand.selected=selected;stand.spent=u.tired;
   }
   var pointer=EnsureUI<Pulse>(target);
   if(!shield&&viewing==null)pointer.right=()=>{
    if(!busy&&!modal&&!transitioning)Inspect(u.id);
   };
   BindFieldHint(pointer,u,x,y);
   if(shield){
    var group=EnsureUI<CanvasGroup>(target);group.alpha=.46f;group.blocksRaycasts=false;
   }
   hudPass.Add(()=>{
   // Keep focus corners above the raised figure, clear of the adjacent lane.
   if(selected){
    int rx=Mathf.RoundToInt(Mathf.Min(span*.5f,breadth*.5f+4));
    int ry=Mathf.RoundToInt(Mathf.Min(71,h*.5f+4));
    // Keep the selected print continuous above the standee. Other legal
    // guards retain the open teal brackets so they read as alternatives.
    if(active){
     int cx=Mathf.RoundToInt(x),cy=Mathf.RoundToInt(y);
     for(int sign=-1;sign<=1;sign+=2){
      Tile(root,cx+sign*rx,cy,3,ry*2,side);
      Tile(root,cx,cy+sign*ry,rx*2,3,side);
     }
    }
    Color edge=Color.Lerp(side,White,active?.56f:.18f);
    Color halo=new Color(side.r,side.g,side.b,.32f);
    for(int dx=-1;dx<=1;dx+=2)for(int dy=-1;dy<=1;dy+=2){
     int px=Mathf.RoundToInt(x)+dx*rx,py=Mathf.RoundToInt(y)+dy*ry;
     Tile(root,px-dx*7,py,21,7,halo);
     Tile(root,px,py-dy*7,7,21,halo);
     // UiPart adds to the 14 x 3 and 3 x 14 prefab strokes.
     Box(root,U("FieldSpirit/Box",x:px-(dx>0?16:0),y:py-2,w:2,h:1),edge);
     Box(root,U("FieldSpirit/Box__2",x:px-2,y:py-(dy>0?16:0),w:1,h:2),edge);
    }
   }
   // Two short rows hug the lower edge, even when the print is exhausted.
   float wide=Mathf.Min(148,span-3);
   // Keep labels upright. Let the strip extend below small prints
   // so the top status and the BP never cover one another.
   int bottom=Mathf.RoundToInt(y+Mathf.Max(h*.5f,u.card.bp>0?50:46));
   bool sideways=u.exhaustion==1;
   int left=Mathf.RoundToInt(x-breadth*.5f);
   int top=Mathf.RoundToInt(y-h*.5f);
   int widthPx=Mathf.Clamp(Mathf.RoundToInt(wide),28,98);
   bool soul=u==duel.me.soulHost||u==duel.bot.soulHost;
   Color level=u.Level>=3?new Color32(255,151,104,255):u.Level==2?new Color32(255,211,107,255):new Color32(105,220,255,255);
   Color power=bp>u.BaseBP?(Color)new Color32(134,239,172,255):bp<u.BaseBP?Red:White;
   int chip=Mathf.Min(widthPx,u.card.bp>0?(bp>=10000?(sideways?90:96):86):70);
   // Exhausted cards turn left. Keep the cost at the rotated corner
   // and move the two upright stat rows right to reveal the illustration.
   int statX=Mathf.RoundToInt(x+(sideways?Mathf.Max(0,(breadth-chip)*.5f-2):0));
   bool status=shield||symbols||u==duel.blocker||u==duel.pending||u.exhaustion==2;
   if(breadth>=62&&(!status||sideways||eligible)&&(!sideways||breadth>=chip+34)){
    int cy=sideways?bottom-12:top+12+(eligible?23:0);
    Tile(root,left+17,cy,32,21,Ink,plate);
    Label(root,u.card.cost.ToString(),left+17,cy,27,21,White,16,true);
   }
   // Keep the core gem and both counters at their original child indices.
   int strip=u.card.bp>0?50:44;
   var pill=Tile(root,statX,bottom-strip/2,chip,strip,new Color(.012f,.02f,.04f,.98f)).rectTransform;
   Tile(pill,chip/2,21,chip-4,1,new Color(level.r,level.g,level.b,.55f));
   int gem=Mathf.Min(chip/2,24);
   Tile(pill,chip*3/4,10,gem,gem,White,soul?soulFacet:coreFacet);
   Label(pill,"Lv"+u.Level,chip/4,10,chip/2,21,level,18,true);
   var count=Label(pill,u.cores.ToString(),chip*3/4,10,gem,22,White,17,true);
   var stroke=EnsureUI<Outline>(count);
   stroke.effectColor=Color.black;stroke.effectDistance=new Vector2(1,-1);
   var number=Label(pill,u.card.bp>0?bp.ToString():"NEXUS",chip/2,(strip+21)/2,chip-2,strip-18,power,u.card.bp>0?29:17,true);
   var rim=EnsureUI<UnityEngine.UI.Outline>(number);
   rim.effectColor=new Color(0,0,0,.95f);rim.effectDistance=new Vector2(1.25f,-1.25f);
   if(selected)Tile(pill,chip/2,strip-1,chip,2,side);
   if(eligible){
    int badge=Mathf.Min(widthPx,94);
    int cy=Mathf.Min(top+12,bottom-strip-13);
    Tile(root,(int)x,cy,badge,24,Ink);
    Tile(root,(int)x,cy,badge-2,22,side);
    Label(root,guardPick?"SELECTED":"CAN BLOCK",(int)x,cy,badge-4,22,Ink,15,true);
   }else if(status){
    string label=shield?"PROTECTED":u==duel.blocker?"BLOCK":u==duel.pending?"ATTACK":u.exhaustion==2?"HEAVY REST":u.tired?"REST":"COST "+u.card.cost;
    wide=Mathf.Min(wide,Mathf.Max(84,breadth));
    float statusTop=Mathf.Min(top,bottom-strip-22);
    Img(root,plate,U("FieldSpirit/Img_plate__2",x:x-wide/2,y:statusTop,w:wide),Ink);
    Txt(root,label,U("FieldSpirit/Txt_label",x:x-wide/2,y:statusTop,w:wide),shield?Teal:u==duel.pending||u==duel.blocker?side:White);
   }
   });
  }
 }
}
