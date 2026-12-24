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
   if(surface==Surface.Field&&!attacking)return;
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
   Band(0,0,1600,900,0,new Color32(0,43,55,255),new Color32(0,22,29,255));
   Band(-152,0,742,900,541,Fade(light,.11f),Fade(light,.05f));
   Band(279,0,607,900,-552,Fade(steel,.08f),Fade(light,.05f));
   for(int i=0;i<2;i++)for(int j=0;j<62;j++){
    float y=112+j*5.5f+i*355;
    float start=i==0?0:1100;
    Line(start,y,start+500,y,1,Fade(light,.065f));
   }
   for(int i=0;i<11;i++){
    float x=i<6?34+82*i:764+36*(i-6);
    float y=i<6?412+(i%3)*119:118+(i-6)*143;
    float r=i%3==0?112:56;
    V(x-r,y,Fade(steel,.1f));V(x,y-r*1.55f,Fade(light,.24f));V(x+r,y,Fade(steel,.09f));V(x,y+r*1.55f,Fade(light,.015f));End();
    Line(x-r,y,x+r,y,1,Fade(steel,.15f));
   }
   Line(994,144,1600,144,1,light);
   Line(1544,173,1544,735,1,light);
   Line(1544,735,1507,772,1,light);
   for(int i=0;i<10;i++)Band(1553,156+i*12,12,4,0,light,Fade(light,.3f));
   for(int i=0;i<38;i++){
    float y=146+Mathf.Repeat(i*181-(frozen?0:t*21),655);
    Gem(439+(i%2==0?-1:1)*(190+92*Mathf.Sin(i*24.5f)),y,2+i%4,light);
   }
  }
  void Builder(bool edit){
   Band(0,115,1600,784,0,new Color(.06f,.1f,.17f),dusk);
   for(int i=-10;i<19;i++){
    float x=i*106;
    Line(x,115,x+785,900,1,Fade(steel,.105f));Line(x,115,x-785,900,1,Fade(steel,.105f));
   }
   if(edit){
    Band(0,96,1600,292,0,dusk,coal);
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
   // Board owns the thin horizontal rules. Taper their ends like cut metal.
   void Flourish(float x,float y,float w,float h,Color c){
    for(int k=-1;k<=1;k+=2){
     V(x,y-h,c);V(x+k*w*.26f,y-h*.24f,c);V(x+k*w,y,Fade(c,0));V(x,y,c);End();
     V(x,y+h,c);V(x+k*w*.26f,y+h*.24f,c);V(x+k*w,y,Fade(c,0));V(x,y,c);End();
    }
   }
   Color etch=Fade(steel,.24f);
   for(int i=-1;i<=1;i+=2){
    float a=800+i*610,b=800+i*645;
    // Keep the hard edge at canvas resolution even on a reduced background.
    Line(a+i*2,130,b+i*2,699,2,Fade(dusk,.53f));
    Line(a,130,b,699,1.25f,etch);
    for(int j=0;j<3;j++){
     float y=129+j*285;
     float x=800+i*(610+17.5f*j);
     Line(x,y+2,x-i*88,y+2,1,Fade(dusk,.48f));
     Line(x,y,x-i*88,y,1,Fade(steel,.18f));
     Flourish(x-i*88,y,19,3,etch);
    }
    Flourish(a,130,32,5,etch);Flourish(b,699,32,5,etch);
    Flourish(800+i*676,415,121,16,etch);
   }
   Color turn=enemyTurn?rival:light;
   float pulse=frozen?0:.5f+.5f*Mathf.Sin(t*3);
   Flourish(800,415,65,9,attacking?Fade(turn,.36f+.32f*pulse):etch);
  }
  void Account(){
   void Diamond(float x,float y,float r,Color c){
    V(x,y-r,c);V(x+r,y,c);V(x,y+r,c);V(x-r,y,c);End();
   }
   Band(0,0,1600,3,0,light,light);
   Band(-94,26,724,94,80,light,light);
   Band(-94,31,706,84,73,coal,dusk);
   Band(-94,34,650,37,30,Fade(steel,.14f),Fade(steel,.02f));
   Band(1213,24,323,96,24,steel,Color.white);
   Band(1219,29,311,86,24,light,light);
   Band(1222,31,305,82,24,new Color(.02f,.28f,.34f),coal);
   Band(1225,67,296,43,16,dusk,coal);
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
