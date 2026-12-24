using System;
namespace BattleSpiritsCrossover {
 // Six original eight-bar cues. Time and echoes wrap at the bar boundary.
 public static class ClubScore {
  public const int Rate=32000;
  static readonly int[][] roots={
   new[]{50,46,53,48,50,46,45,48},new[]{43,46,48,41,43,46,51,41},
   new[]{45,41,43,40,45,41,38,40},new[]{48,52,53,55,57,55,53,55},
   new[]{53,48,50,46,53,45,46,48},new[]{38,41,43,45,38,46,43,45}
  };
  static readonly int[][] motifs={
   new[]{12,19,26,27,26,19,15,19},new[]{12,24,19,15,22,19,24,19},
   new[]{12,19,12,24,15,19,22,26},new[]{12,16,19,24,28,26,24,19},
   new[]{19,16,12,19,24,19,16,19},new[]{12,19,22,24,19,26,24,19}
  };
  static double Hz(int n)=>440*Math.Pow(2,(n-69)/12.0);
  public static float[] Render(int scene){
   int beat=new[]{20000,16000,14400,18000,21600,16640}[scene];
   int frames=beat*32;
   float[] pcm=new float[frames*2];
   var rng=new Random(800+scene);
   const double tau=2*Math.PI;
   double prev=0;
   for(int bar=0;bar<8;bar++){
    int root=roots[scene][bar];
    bool minor=scene==0?bar==0||bar==4||bar==6:scene==3?bar==1||bar==4:scene==4?bar==2||bar==5:bar%4==0||bar%4==2;
    double f=Hz(root),third=Hz(root+(minor?3:4)),fifth=Hz(root+7);
    for(int step=0;step<8;step++){
     int n=motifs[scene][(step+(bar==7?2:0))%8];
     if(n%12==3&&!minor)n++;else if(n%12==4&&minor)n--;
     double lead=Hz(root+n);
     double pan=.35*Math.Sin(bar+step*2.2);
     for(int j=0;j<beat/2;j++){
      int sample=step*(beat/2)+j;
      int i=2*(bar*4*beat+sample);
      double sec=(double)sample/Rate,t=(double)j/Rate;
      double envelope=Math.Min(1,Math.Min(sample,4*beat-sample)/2400.0);
      double pad=.058*envelope*(Math.Sin(tau*f*sec)+Math.Sin(tau*third*sec)+Math.Sin(tau*fifth*sec)+.6*Math.Sin(tau*f*1.004*sec));
      double bell=.122*Math.Min(1,t*150)*Math.Exp(-13*t)*(Math.Sin(tau*lead*t)+.32*Math.Sin(tau*lead*2.003*t)+.09*Math.Sin(tau*lead*4.02*t));
      double bass=.157*Math.Sin(tau*f*.5*t)*Math.Min(1,t*100)*Math.Exp(-9*t);
      double noise=rng.NextDouble()*2-1;
      double drums=(noise-prev)*.039*Math.Exp(-67*t);
      prev=noise;
      if(step%2==0||scene==2&&step==5)drums+=.235*Math.Sin(tau*(49*t+2.1*(1-Math.Exp(-44*t))))*Math.Exp(-19*t);
      if(step%4==2)drums+=.11*noise*Math.Exp(-24*t);
      double baseMix=pad+bass+(scene==0?.23:scene==4?.12:1)*drums;
      double gate=Math.Min(1,(beat/2-j)/180.0);
      pcm[i]=(float)(gate*(baseMix+bell*(1-pan)));
      pcm[i+1]=(float)(gate*(baseMix+bell*(1+pan)));
     }
    }
   }
   var dry=(float[])pcm.Clone();
   for(int i=0;i<pcm.Length;i++){
    int echo=(i+pcm.Length-3*beat)^1;
    pcm[i]=(float)Math.Tanh(pcm[i]+.34*dry[echo%pcm.Length]+.16*dry[(i+pcm.Length-6*beat)%pcm.Length]);
   }
   return pcm;
  }
 }
}
