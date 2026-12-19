// Software depth buffer for the miniature generator. Inputs in screen pixels.
#include <algorithm>
#include <cmath>
using namespace std;
extern "C" void render(unsigned char* dst,int w,float t,float *hue,float *items,int count){
 static thread_local float depth[1024*1024];
 auto put=[&](int k,float r,float g,float b){
  dst[k*3]=min(255.f,max(0.f,r));dst[k*3+1]=min(255.f,max(0.f,g));dst[k*3+2]=min(255.f,max(0.f,b));};
 for(int y=0;y<w;y++)for(int x=0;x<w;x++){
  int k=y*w+x;depth[k]=1e6;
  float u=(x-w*.5f)/w,v=(y-w*.5f)/w,r=sqrtf(u*u+v*v),a=atan2f(v,u);
  float beam=max(0.f,cosf(a*12+4*t+2*r));
  float l=.065f+.3f*max(0.f,1-r*1.9f)+.085f*beam*beam+
    .6f*max(0.f,1-fabsf(r-.434f)*400)+.35f*max(0.f,1-fabsf(r-.45f)*300)*(cosf(a*60-12*t)>0)+
    .65f*max(0.f,1-fabsf(r-t*.85f)*46);
  put(k,5+l*hue[0],9+l*hue[1],23+l*hue[2]);
 }
 for(int j=0;j<count;j++){
  float* p=items+16*j;float *m=p+3,*c=p+12;
  int x0=max(0,int(p[0]-p[15]-1)),x1=min(w,int(p[0]+p[15]+2)),y0=max(0,int(p[1]-p[15]-1)),y1=min(w,int(p[1]+p[15]+2));
  for(int y=y0;y<y1;y++)for(int x=x0;x<x1;x++){
   int k=y*w+x;float u=x-p[0],v=y-p[1];
   float b=m[6]*u+m[7]*v,d=b*b-m[8]*(m[0]*u*u+2*m[1]*u*v+m[4]*v*v-1);
   if(d<=0)continue;
   float z=(-b-sqrtf(d))/m[8];
   if(p[2]+z>=depth[k])continue;
   depth[k]=p[2]+z;
   float nx=m[0]*u+m[1]*v+m[2]*z,ny=m[3]*u+m[4]*v+m[5]*z,nz=b+m[8]*z;
   float len=1/sqrtf(nx*nx+ny*ny+nz*nz);nx*=len;ny*=len;nz*=len;
   float light=.44f+.66f*max(0.f,-.5f*nx-.62f*ny-.59f*nz);
   float edge=powf(max(0.f,1+nz),2),spec=175*powf(max(0.f,-.275f*nx-.35f*ny-.895f*nz),38);
   spec+=120*max(0.f,1-24*fabsf(float(y+x*.32f)/w-2*t+.36f));
   put(k,c[0]*light+spec+edge*80,c[1]*light+spec+edge*190,c[2]*light+spec+edge*246);
  }
 }
}
