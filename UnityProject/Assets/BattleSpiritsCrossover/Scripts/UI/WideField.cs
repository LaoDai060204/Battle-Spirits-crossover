using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace BattleSpiritsCrossover {
 public sealed partial class Arena {
  readonly Dictionary<Piece,Vector2> locations=new Dictionary<Piece,Vector2>();
  bool flipped,showTerms,symbols,hideTray;
  int candidate;
  static readonly Color Slate=new Color(.068f,.072f,.085f),Silver=new Color(.8f,.86f,.9f,.32f);
  void Board(){
   var d=duel;
   bool mine=d.active==d.me,control=d.Actor==d.me,blocking=control&&d.window==2;
   string step=d.flash?"FLASH "+(d.window==1?"I":"II"):d.window==2?"BLOCK":d.attack?"ATTACK":"MAIN";
   Box(root,0,0,1600,900,Slate);
   SetMotion(Get("mat"),.38f);
   Box(root,0,0,1600,900,new Color(.105f,.105f,.112f,.72f));
   Img(root,glow,-350,-270,2300,1390,new Color(.62f,.61f,.58f,.32f));
   var seal=Node(root,"Playmat",0,129,1600,570).gameObject.AddComponent<FieldSigil>();
   seal.raycastTarget=false;seal.style=Get("mat");seal.tint=Silver;
   seal.danger=d.me.life<=2?1:d.bot.life<=2?0:-1;
   for(int k=0;k<3;k++){
    int y=129+285*k;
    Box(root,162,y,1250,1,Silver);
    foreach(int x in new[]{170,800,1400})Box(root,x-4,y-4,8,8,Silver).rectTransform.localRotation=Quaternion.Euler(0,0,45);
   }
   for(int i=0;i<d.bot.hand.Count;i++)Sleeve(root,0,264+i*Mathf.Min(70,280f/d.bot.hand.Count),-24,90,132);
   Txt(root,"× "+d.bot.hand.Count,189,82,70,38,23);
   Img(root,plate,-38,-4,601,46,mine?Teal:Red);
   Img(root,plate,-35,-4,589,41,Ink);
   Txt(root,(mine?"PLAYER":"ENEMY")+" TURN   "+d.turn+"     /     "+step+" STEP",2,1,502,35,25,White,FontStyle.BoldAndItalic);
   Txt(root,d.log,932,18,453,79,18,White);
   locations.Clear();
   for(int i=0;i<2;i++){
    var p=i==0?d.bot:d.me;
    SideHud(p,i==0);
    for(int lane=0;lane<2;lane++){
     bool rear=lane==1;
     var row=p.field.Where(v=>(v.card.bp==0)==rear).ToArray();
     float gap=Mathf.Min(208,1210f/Mathf.Max(1,row.Length));
     for(int j=0;j<row.Length;j++){
      Piece u=row[j];
      float x=800+(j-(row.Length-1)*.5f)*gap;
      float y=i==0?(rear?197:337):(rear?628:491);
      locations[u]=new Vector2(x,y);
      int bp=u==d.pending?d.Power:u==d.blocker?d.Defense:p.BP(u);
      bool marked=u==focus||u==d.pending||u==d.blocker||blocking&&p==d.me&&d.Ready(u);
      float w=Mathf.Min(rear?83:92,(gap-9)/1.46f);
      FieldUnit(u,x,y,w,Mathf.Min(188,gap-4),bp,marked);
     }
    }
   }
   if(d.pending!=null&&locations.TryGetValue(d.pending,out var from)){
    var target=TargetPoint(d.blocker,mine);
    var ray=Node(root,"Attack path",0,0,1600,900).gameObject.AddComponent<AttackPath>();
    ray.raycastTarget=false;ray.source=from;ray.destination=target;ray.hue=mine?Teal:Red;ray.guarded=d.blocker!=null;
   }
   ObserveBoard();
   bool prompt=control&&(blocking||d.flash);
   if(!prompt)hideTray=false;
   if(prompt&&!hideTray)Reactions(blocking);
   else HandFan();
   if(focus!=null)InPlayPrint(focus);
   else if(d.pending!=null)EffectPanel();
   Commands(control,blocking,prompt);
  }
  Vector2 TargetPoint(Piece block,bool mine){
   if(block!=null&&locations.TryGetValue(block,out var pt))return pt;
   return new Vector2(800,mine?74:779);
  }
  void SideHud(Player p,bool top){
   Color ink=top?Red:Teal;
   int ay=top?22:722;
   Img(root,plate,691,ay,218,105,ink);
   Img(root,plate,699,ay+4,202,97,Ink);
   Portrait(root,top?enemy:avatar,735,ay+5,130,95);
   int y=top?158:733;
   Img(root,glow,-52,y-103,204,204,ink);
   for(int i=0;i<2;i++){
    int size=72-i*7;
    Box(root,48-size*.5f,y-size*.5f,size,size,i==0?ink:Ink).rectTransform.localRotation=Quaternion.Euler(0,0,45);
   }
   Txt(root,p.life.ToString(),0,y-27,96,54,38);
   int dir=top?1:-1;
   Img(root,plate,-15,y+dir*45-11,127,23,ink);
   Txt(root,"LIFE",0,y+dir*45-12,91,24,18,Ink);
   int ry=top?54:792;
   Img(root,plate,-21,ry,195,36,ink);
   Img(root,plate,-18,ry+3,181,30,Ink);
   Txt(root,"RESERVE   "+p.reserve,0,ry,144,36,20,White);
   for(int j=0;j<p.life;j++){
    float bx=64+j%3*24,by=top?98+j/3*21:765-j/3*21;
    Box(root,bx,by,13,13,new Color(.17f,.61f,1)).rectTransform.localRotation=Quaternion.Euler(0,0,45);
    Img(root,glow,bx-1,by-4,13,13,White);
   }
   Txt(root,p.soul?"SOUL READY":p.soulHost!=null?"SOUL ON FIELD":"SOUL SPENT",0,top?220:649,170,34,16,ink);
   int deckY=top?222:425;
   Img(root,Gate(),1417,deckY-31,239,224,Silver);
   var pile=Node(root,"Deck",1490,deckY,104,152);
   pile.localRotation=Quaternion.Euler(0,0,top?-38:38);
   Sleeve(pile,top?0:Get("skin"),0,0,104,152);
   Txt(root,p.deck.Count.ToString(),1418,deckY+29,75,44,28);
   int ty=top?53:600;
   Box(root,1410,ty,190,152,new Color(0,0,0,.38f));
   if(p.trash.Count>0){
    int id=p.trash[p.trash.Count-1].id;
    Face(root,id,1440,ty+24,73,false,()=>Choose(p.trash.Last())).localRotation=Quaternion.Euler(0,0,-18);
   }
   Txt(root,"TRASH   "+p.trash.Count,1410,ty,190,25,18,ink);
   Txt(root,"SPENT   "+p.Spent,1410,ty+126,190,25,17,ink);
  }
  void HandFan(){
   var d=duel;int n=d.me.hand.Count,limit=Mathf.Min(n,8);
   offset=n>8?CardRail.Index(offset,n):0;
   if(n>8){
    Btn("<",486,758,78,52,()=>{offset--;Refresh();});
    Btn(">",570,758,78,52,()=>{offset++;Refresh();});
   }
   Txt(root,"HAND   "+n,915,777,117,43,18);
   float inc=Mathf.Min(110,446f/Mathf.Max(1,limit-1));
   RectTransform picked=null;
   for(int i=0;i<limit;i++){
    var u=d.me.hand[(offset+i)%n];float x=1450-(limit-1-i)*inc;
    float a=i-(limit-1)*.5f;
    float y=(u==focus?637:714)+a*a*2;
    if(d.Actor==d.me&&(d.CanFlash(u)||d.CanPlay(u)))Img(root,glow,x-54,y-60,236,221,Teal);
    var card=Face(root,u.id,x,y,120,false,()=>Choose(u));
    if(focus==u)picked=card;
    card.localRotation=Quaternion.Euler(0,0,-a*4);
    var drag=card.gameObject.AddComponent<HandDrag>();
    drag.zone=root;drag.allowed=()=>!busy&&modal==null&&d.Actor==d.me;
    drag.drop=direction=>{
     if(direction!=0){if(n>8){offset+=direction;Refresh();}return;}
     if(d.flash?d.Flash(u):d.Play(u))CastFX(u);else Choose(u);
    };
   }
   if(picked!=null)picked.SetAsLastSibling();
  }
 }
}
