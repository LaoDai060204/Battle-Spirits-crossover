using System;
using System.Threading.Tasks;
using static System.Math;
using static BattleSpiritsCrossover.MotionAtlas;

namespace BattleSpiritsCrossover {
 // Procedural backplates. All motion uses integer harmonics over a nine-second loop.
 public sealed class ArenaRenderer {
  const double Tau=PI*2;
  readonly int id,mode;
  static readonly int[,] ColorKeys={
   {0x070619,0x721528,0xff6523,0xffeb9f},{0x010c24,0x073b84,0x07bddd,0xb7fffa},
   {0x10051c,0x5d1783,0xc056ff,0xffd6fc},{0x011527,0x006068,0x45d694,0xffeb95},
   {0x160715,0x81102c,0xff3441,0xffd073},{0x050f2b,0x17539b,0x50e6ff,0xf5ffff},
   {0x06071c,0x392182,0xe44eaa,0xffd498},{0x011b24,0x115342,0xa2d046,0xffefac},
   {0x170c19,0x973733,0xffa026,0xfff9cd},{0x040b30,0x192585,0x4e93ff,0x98fff7},
   {0x120b2c,0x60247d,0xec55eb,0xffebf1},{0x051429,0x085474,0x17ffb8,0xf7fff1}};
  struct Field { public float baseLight,amp;public int phase,phase2; }
  readonly Field[] field=new Field[W*H];
  readonly byte[] lut=new byte[4096*3];
  readonly float[] sine=new float[4096];
  readonly int[] stars=new int[3*620];
  byte[] pixels;
  static double Smooth(double v)=>v*v*(3-2*v);
  static double Frac(double x)=>x-Floor(x);
  static double Line(double x,double width)=>width/(width+x*x);
  double Hash(int x,int y){
   unchecked{uint h=(uint)(x*374761393+y*668265263+id*144269);h=(h^(h>>13))*1274126177;return (h^(h>>16))/4294967296.0;}
  }
  double Noise(double x,double y){
   int a=(int)Floor(x),b=(int)Floor(y);
   double u=Smooth(x-a),v=Smooth(y-b);
   return (Hash(a,b)*(1-u)+Hash(a+1,b)*u)*(1-v)+(Hash(a,b+1)*(1-u)+Hash(a+1,b+1)*u)*v;
  }
  double Fog(double x,double y){
   double v=0,weight=.53;
   for(int n=0;n<7;n++){
    v+=Noise(x,y)*weight;double t=x*1.63-y*1.23+11;
    y=x*1.23+y*1.63+2;x=t;weight*=.5;
   }
   return v;
  }
  public ArenaRenderer(int index){
   id=index;mode=index/4;
   for(int i=0;i<4096;i++){
    sine[i]=(float)Sin(i*Tau/4096);
    double t=i/4095.0*3;int j=Min(2,(int)t);
    for(int c=0;c<3;c++){
     int shift=16-8*c;
     double a=(ColorKeys[id,j]>>shift)&255,b=(ColorKeys[id,j+1]>>shift)&255;
     lut[i*3+c]=(byte)(a+(b-a)*(t-j));
    }
   }
   var random=new Random(9128+id*179);
   for(int i=0;i<stars.Length;i++)stars[i]=random.Next(8192);
   Parallel.For(0,H,y=>{
    for(int x=0;x<W;x++){
     double u=(x-W*.5)/H,v=(y-H*.5)/H;
     double r=Sqrt(u*u+v*v),a=Atan2(v,u);
     double n=Fog(u*3.3,v*3.3),m=Fog(u*4+2*n,v*4+n);
     double filaments=Abs(m-.52),band,phase;
     if(mode==0){
      double spiral=Sin(a*(id+2)+r*14+n*6);
      band=Line(r-.37-.065*spiral,.002)*.5+.33*Line(r-.35,.000006);
      phase=a*(2+id)+r*11+m*6;
     }else if(mode==1){
      double g=.04+Abs(v),depth=.17/g;
      double gx=Abs(Frac(u/g*1.8+.5)-.5),gy=Abs(Frac(depth*4+.5)-.5);
      double grid=(Line(gx,.00028)+Line(gy,.00054))*Min(1,Abs(v)*4);
      band=.43*grid+.38*Line(Abs(v)-.043,.004)+.18*Line(Abs(u)-.72,.00012);
      phase=depth*7+u*5;
     }else{
      double wave=v-.21*Sin(4*u+id)-.17*(n-.5);
      double curtain=Pow(Noise(u*87+wave*3,1.6),2);
      band=Line(wave,.016)*(.43+.42*curtain)+.25*Line(wave+.095,.00035);
      phase=5*u+wave*8+9*m;
     }
     double edge=Min(1,.33+1.25*r),cloud=Line(filaments,.0034);
     field[y*W+x]=new Field{baseLight=(float)(edge*(.018+.23*m*m+.085*n+.07*cloud+.62*band)*4095),
      amp=(float)(edge*(.02+.11*cloud+.24*band)*4095),phase=(int)(phase*4096/Tau),phase2=(int)((n*11+a*(id%3+1)+r*9)*4096/Tau)};
    }
   });
  }
  public void Render(int frame,byte[] output){
   pixels=output;
   int k=frame*4096/Frames;
   Parallel.For(0,H,y=>{
    int end=(y+1)*W;
    for(int i=y*W;i<end;i++){
     ref Field p=ref field[i];
     int val=(int)(p.baseLight+p.amp*(.61f*sine[(p.phase+k)&4095]+.39f*sine[(p.phase2-2*k)&4095]));
     int j=3*Min(4095,Max(0,val)),d=3*i;
     output[d]=lut[j];output[d+1]=lut[j+1];output[d+2]=lut[j+2];
    }
   });
   double t=frame*Tau/Frames;
   for(int i=0;i<stars.Length;i+=3){
    double z=stars[i+2]/8192.0;
    double x=Frac(stars[i]/8192.0+t/Tau*(id%2==0?1:-1)+.04*z*Sin(t*2+i))*W;
    double y=Frac(stars[i+1]/8192.0+.055*Cos(t+i)+(mode==2?t/Tau:0))*H;
    Spot(x,y,1.3+z*z*3,(.55+.45*Sin(i+3*t))*z*.75);
   }
   int arms=6+id%4*2;
   for(int i=0;i<arms;i++){
    double a=t+Tau*i/arms;
    if(mode==0){
     double radius=404+27*Cos(t*2+i);
     double x=960+radius*Cos(a)*1.36,y=540+radius*Sin(a);
     Crystal(x,y,20+12*Sin(a*3),a+2*t);
     for(int d=0;d<72;d++){
      double b=a-.0019*d;
      Spot(960+radius*Cos(b)*1.36,540+radius*Sin(b),3,(72-d)/210.0);
     }
    }else if(mode==1){
     double depth=Frac(a/Tau),z=1-depth;
     for(int s=-1;s<=1;s+=2){
      double x=960+s*(163+830*depth),y=540+(i%2==0?1:-1)*(24+depth*463);
      Crystal(x,y,4+depth*51,s*t*2+a);
      Spot(x,y,12+depth*64,z*.35);
     }
    }else{
     double x=960+1110*Sin(a),y=540+406*Cos(2*a+t)*Sin(a+1);
     Crystal(x,y,10+22*(.5+.5*Cos(a*3)),t*3+i);
    }
   }
   for(int layer=0;layer<3;layer++){
    for(int i=0;i<2500;i++){
     double a=i*Tau/2500;
     double x,y,l=.1+.9*Pow(.5+.5*Sin(3*a+t*2+layer),4);
     if(mode==0){
      double r=370+layer*43+4*Cos(arms*a+t*(layer+1));
      x=960+1.36*r*Cos(a);y=540+r*Sin(a);
      if(layer==1&&Frac((a+t)*48/Tau)>.62)continue;
     }else{
      x=i*W/2500.0;
      double amp=mode==1?42:174;
      y=540+amp*Sin(a*(id%3+1)+t+layer*.16)+amp*.48*Cos(3*a-t*2)+26*Sin(5*a+2*t+layer*.32);
     }
     Spot(x,y,2.2,.52*l);
     if(i%5==0)Spot(x,y,16,.09*l);
    }
   }
  }
  void Crystal(double x,double y,double radius,double angle){
   Spot(x,y,2.6*radius,.27);
   for(int j=0;j<4;j++){
    double a=angle+j*PI/2,b=a+PI/2;
    for(int i=0;i<80;i++){
     double f=i/80.0,s=1-f;
     double u=x+radius*Cos(a)*.6,v=y+radius*.24*Sin(a);
     Spot(x*s+u*f,y+radius*s+(v-y)*f,1.6,.26);
     Spot(x*s+u*f,y-radius*s+(v-y)*f,1.6,.26);
     Spot(u*s+(x+radius*Cos(b)*.6)*f,v*s+(y+radius*.24*Sin(b))*f,1.5,.09);
    }
   }
  }
  void Spot(double x,double y,double radius,double power){
   if(power<.001||radius<.1)return;
   int xa=Max(0,(int)(x-radius)),xb=Min(W-1,(int)(x+radius));
   int ya=Max(0,(int)(y-radius)),yb=Min(H-1,(int)(y+radius));
   double inv=1/(radius*radius);
   for(int v=ya;v<=yb;v++)for(int u=xa;u<=xb;u++){
    double f=1-((u-x)*(u-x)+(v-y)*(v-y))*inv;
    if(f<=0)continue;
    int offset=3*(v*W+u);
    for(int c=0;c<3;c++)pixels[offset+c]=(byte)Min(255,pixels[offset+c]+(int)(power*f*f*lut[10950+c]));
   }
  }
 }
}
