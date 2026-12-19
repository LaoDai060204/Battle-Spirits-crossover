using UnityEngine;
using UnityEngine.UI;
namespace BattleSpiritsCrossover {
 [RequireComponent(typeof(CanvasRenderer))]
 public sealed class StageLines:MaskableGraphic {
  public enum Surface { Menu,Deck,Editor,Field,Curtain,Account }
  public Surface surface;
  public Color light=new Color(.03f,.95f,.87f);
  public Color rival=new Color(1,.29f,.24f);
  [Range(0,1)] public float strength=1;
  public bool attacking,enemyTurn;
  public float progress;
  [System.NonSerialized] public bool frozen;
  int frame;
  VertexHelper mesh;
  static readonly Color steel=new Color(.79f,.9f,1),gold=new Color(1,.81f,.18f);
  static readonly Color dusk=new Color(.016f,.041f,.064f),coal=new Color(.043f,.065f,.083f);
  void Update(){
   if(frozen)return;
   if(surface!=Surface.Field&&surface!=Surface.Menu)return;
   int tick=(int)(Time.unscaledTime*24);
   if(frame!=tick){frame=tick;SetVerticesDirty();}
  }
  static Color Fade(Color c,float alpha){c.a=alpha;return c;}
  void V(float x,float y,Color tint){
   tint.a*=strength;
   mesh.AddVert(new Vector2(x-800,450-y),tint,Vector2.zero);
  }
  void End(){
   int i=mesh.currentVertCount-4;
   mesh.AddTriangle(i,i+1,i+2);mesh.AddTriangle(i,i+2,i+3);
  }
  void Band(float x,float y,float w,float h,float lean,Color a,Color b){
   V(x+lean,y,a);V(x+w+lean,y,a);V(x+w,y+h,b);V(x,y+h,b);End();
  }
  void Line(float x,float y,float X,float Y,float width,Color c){
   Vector2 n=new Vector2(y-Y,X-x).normalized*(width*.5f);
   V(x-n.x,y-n.y,c);V(X-n.x,Y-n.y,c);
   V(X+n.x,Y+n.y,c);V(x+n.x,y+n.y,c);End();
  }
  void Ray(float x,float y,float X,float Y,Color c){
   Line(x,y,X,Y,14,Fade(c,.064f));Line(x,y,X,Y,6,Fade(c,.18f));Line(x,y,X,Y,1.65f,c);
  }
  void Gem(float x,float y,float r,Color c){
   V(x,y-r,Color.white);V(x+r,y,c);V(x,y+r,Fade(c,.3f));V(x-r,y,c);End();
  }
  void Brackets(float x,float y,float w,float h,Color c){
   for(int i=0;i<4;i++){
    float dx=(i&1)==0?1:-1,dy=i<2?1:-1;
    float a=dx>0?x:x+w,b=dy>0?y:y+h;
    Ray(a,b+dy*12,a+dx*12,b,c);
    Ray(a+dx*12,b,a+dx*48,b,c);
    Line(a,b+dy*12,a,b+dy*32,3,c);
   }
  }
  void Menu(float t){
   for(int i=0;i<10;i++){
    float x=i*186-180;
    Band(x,0,92,900,480,Fade(light,.055f),Fade(light,.008f));
   }
   for(int i=0;i<8;i++){
    float x=90+(i*283)%700,y=160+(i*157)%585+9*Mathf.Sin(t+i);
    float r=42+13*(i%4);
    V(x-r,y,Fade(steel,.055f));V(x,y-r*1.55f,Fade(light,.21f));V(x+r,y,Fade(steel,.055f));V(x,y+r*1.55f,Fade(light,.03f));End();
    Line(x-r,y,x+r,y,1,Fade(steel,.2f));
   }
   Ray(844,145,878,110,light);Line(878,110,1496,110,1,Fade(light,.62f));
   Line(1518,156,1518,746,1,Fade(light,.6f));Ray(1518,746,1460,804,light);
   Line(678,804,1460,804,1,Fade(light,.54f));
   float sx=742+Mathf.Repeat(t*.22f,1)*655;
   Ray(sx,804,sx+57,804,light);Gem(sx+55,804,5,light);
   for(int i=0;i<14;i++)Band(1533,158+i*10,11,4,0,Fade(light,i%3==0?.9f:.32f),Fade(light,.3f));

  }
  void Builder(bool edit){
   Band(0,115,1600,784,0,new Color(.19f,.37f,.43f),dusk);
   for(int i=-10;i<19;i++){
    float x=i*106;
    Line(x,115,x+785,900,1,Fade(steel,.105f));Line(x,115,x-785,900,1,Fade(steel,.105f));
   }
   if(edit){
    Band(0,96,1600,292,0,new Color(.01f,.26f,.27f),new Color(.02f,.54f,.48f));
    Band(0,389,1600,305,0,coal,dusk);
    Band(0,698,1600,202,0,dusk,coal);
    Band(0,100,465,646,16,dusk,new Color(.026f,.19f,.21f));
    Brackets(36,113,431,617,light);
    for(int i=0;i<2;i++){
     float y=138+i*305;
     Ray(485,y-3,1540,y-3,light);Ray(485,y+249,1540,y+249,light);
     Brackets(931,y+7,162,232,gold);
    }
    Ray(0,782,1600,782,light);
    Band(0,22,512,63,52,Fade(light,.42f),Fade(light,.04f));
   }else{
    Band(34,137,1068,637,0,coal,dusk);
    Band(50,242,646,507,0,new Color(.13f,.19f,.23f),coal);
    Brackets(33,136,1070,639,light);Brackets(738,248,362,520,gold);
    Band(53,241,578,59,47,Fade(light,.33f),Fade(light,.08f));
    Ray(695,234,695,748,light);Ray(88,782,1020,782,light);
    for(int i=0;i<9;i++)Line(72,361+i*48,679,361+i*48,1,Fade(steel,.16f));
   }
  }
  void Field(float t){
   Color active=enemyTurn?rival:light;
   Band(0,0,1600,132,0,Fade(dusk,.86f),Fade(dusk,.18f));
   Band(0,698,1600,140,0,Fade(dusk,.1f),Fade(dusk,.84f));
   for(int side=0;side<2;side++){
    Color c=side==0?rival:light;float y=side==0?129:699;
    float sign=side==0?1:-1;
    Band(0,side*414,147,414,0,Fade(coal,.7f),Fade(dusk,.44f));
    Band(1436,side*414,164,414,0,Fade(dusk,.61f),Fade(coal,.74f));
    Line(165,y,1432,y,1.5f,Fade(c,.48f));
    Ray(147,y+sign*19,165,y,c);Ray(1432,y,1450,y+sign*19,c);
    float py=side==0?74:774;
    for(int j=-1;j<=1;j+=2){
     Ray(800+j*114,py,800+j*83,py-48,c);
     Ray(800+j*114,py,800+j*83,py+48,c);
    }
    float cx=1532,cy=side==0?298:501;
    for(int j=0;j<60;j++){
     float a=j*.105f+t*.15f*sign;
     float dx=Mathf.Cos(a),dy=Mathf.Sin(a);
     Line(cx+dx*91,cy+dy*91,cx+dx*(j%5==0?101:95),cy+dy*(j%5==0?101:95),2,Fade(c,.48f));
    }
   }
   float speed=attacking?.52f:.19f;
   for(int side=-1;side<=1;side+=2){
    float x=800+side*(30+Mathf.Repeat(t*speed,1)*524);
    Ray(x,414,x+side*62,414,active);Gem(x,414,4,active);
   }
   Gem(800,414,12,active);Gem(800,414,7,dusk);
   Ray(0,835,1600,835,active);
  }
  void Account(){
   void Diamond(float x,float y,float r,Color c){
    V(x,y-r,c);V(x+r,y,c);V(x,y+r,c);V(x-r,y,c);End();
   }
   float x=541,y=66;
   Diamond(x,y,61,Fade(light,.18f));Diamond(x,y,56,light);
   Diamond(x,y,53,dusk);Diamond(x,y,48,steel);Diamond(x,y,42,coal);
   for(int i=0;i<48;i++){
    float a=i*Mathf.PI/24,b=(i+1)*Mathf.PI/24;
    Vector2 p=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
    Vector2 q=new Vector2(Mathf.Cos(b),Mathf.Sin(b));
    Line(x+30*p.x,y+30*p.y,x+30*q.x,y+30*q.y,6,Color.Lerp(rival,new Color(.45f,.01f,.065f),.5f+.5f*p.y));
   }
   Gem(1253,46,13,light);Gem(1253,79,12,gold);
   Line(1244,63,1519,63,1,Fade(steel,.52f));
   Ray(167,95,425,95,light);
  }
  protected override void OnPopulateMesh(VertexHelper vh){
   vh.Clear();mesh=vh;
   switch(surface){
    case Surface.Account:Account();break;
    case Surface.Menu:Menu(Time.unscaledTime);break;
    case Surface.Deck:Builder(false);break;
    case Surface.Editor:Builder(true);break;
    case Surface.Field:Field(Time.unscaledTime);break;
    case Surface.Curtain:
     float x=Mathf.Lerp(-530,1740,progress);
     Band(x,-2,2350,906,422,coal,dusk);
     Band(x,-2,86,906,422,light,Fade(light,.21f));
     Ray(x,-2+906,x+422,-2,light);
     Ray(x-32,904,x+390,-2,gold);
     for(int j=0;j<12;j++)Band(x+100+j*131,0,54,900,422,Fade(light,.09f),Fade(light,.008f));
     break;
   }
   mesh=null;
  }
 }
}
