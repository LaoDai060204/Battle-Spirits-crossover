Shader "Hidden/Crossover/LivePlaymat"
{
 Properties {
  _MainTex ("Source", 2D) = "white" {}
  _Tone ("Primary", Color) = (0,0.8,1,1)
  _Rim ("Accent", Color) = (1,0.7,0.3,1)
  _Theme ("Theme", Float) = 0
  _Clock ("Local time", Float) = 0
  _Field ("Battle", Float) = 0
 }
 SubShader {
  Cull Off ZWrite Off ZTest Always
  Pass {
   CGPROGRAM
   #pragma target 3.0
   #pragma vertex vert_img
   #pragma fragment frag
   #include "UnityCG.cginc"
   float4 _Tone, _Rim;
   float _Clock, _Theme, _Field;
   float band(float d,float width){ float x=d/width; return 1.0/(1.0+x*x); }
   float gridLine(float v,float w){return band(frac(v+.5)-.5,w);}
   float2 spin(float2 p,float a){
    float c=cos(a),s=sin(a);return float2(c*p.x-s*p.y,s*p.x+c*p.y);
   }
   float hashCell(float2 p){
    float3 q=frac(p.xyx*float3(.1031,.1030,.0973));
    q+=dot(q,q.yzx+33.33);return frac((q.x+q.y)*q.z);
   }
   float4 frag(v2f_img input):SV_Target {
    float2 uv=input.uv;
    float2 p=(uv-.5)*float2(1.777778,1);
    float v=fmod(_Theme,4.0);
    float t=_Clock*(.55+.065*v)+_Theme*1.71;
    float2 o=p+float2(.355*(1-_Field),-.04);
    float r=length(o);
    float2 tile=float2(p.x*7+p.y*4,p.x*7-p.y*4);
    float facet=hashCell(floor(tile));
    float3 primary=_Tone.rgb, accent=_Rim.rgb;
    float3 col=float3(.009,.017,.037)+primary*(.035+.051*facet+.09*band(r,.46));
    float fog=sin(6*p.x+sin(5*p.y+t)+t*.36)*cos(p.y*8-p.x*2+t*.42);
    col+=primary*(.035+.032*fog);
    if(_Theme<4){
     // Armillary arcs and a revolving band of faceted stones.
     float2 q=spin(o,t*.21);
     float a=atan2(q.y,q.x+.00001);
     float radius=.327+.012*sin(t*1.5);
     float d=r-radius;
     float arc=smoothstep(-.35,.35,sin(a*(3+v)+t*.47));
     float teeth=gridLine(a*11.45916,.085);
     col+=primary*(.42*band(d,.034)+.44*band(d,.0025)+teeth*.37*band(d-.032,.012));
     col+=accent*arc*(.65*band(d+.019,.0019)+.35*band(d-.052,.0015));
     float gem=abs(frac(a*1.90986+.5)-.5)*.17+abs(d)*.76;
     col+=accent*(1-smoothstep(.009,.012,gem))+.32*primary*band(gem,.022);
     float2 tilted=spin(o,-.4+.19*sin(t*.44));
     col+=primary*band(length(tilted*float2(.87,2.4))-.39,.0018)*.52;
    }else if(_Theme<8){
     // Perspective lattice and three overlapping filaments.
     float depth=1.0/(abs(p.y)+.18);
     float floorMask=smoothstep(.025,.34,abs(p.y));
     float grid=gridLine(p.x*depth*2,.018)+gridLine(depth*1.7-t*.34,.027);
     col+=primary*grid*floorMask*.26;
     [unroll] for(int i=0;i<3;i++){
      float f=i*1.0;
      float y=.09*sin(p.x*(6+v)+t+f*.43)+.04*sin(14*p.x-t*1.43+f*.73);
      float deltaY=p.y-y;
      col+=lerp(primary,accent,.38*f)*(.13*band(deltaY,.04)+.55*band(deltaY,.0024));
     }
     col+=accent*band(length(float2(p.x-.65*sin(t*.6),p.y)),.026);
    }else{
     // Vertical light curtains above a reflected horizon.
     float x=p.x+.085*sin(p.y*5+t*.7);
     float y=abs(p.y+.16);
     float horizon=.23+.095*sin(x*(4+v)+t)+.027*sin(x*13-t*1.3);
     float ridge=y-horizon;
     float ray=.5+.5*sin(x*103+4*sin(x*23+t)+t);
     float silk=.62+.24*sin(x*39-t*.5)+.14*ray;
     float mirror=lerp(.32,1.0,smoothstep(-.18,-.12,p.y));
     col+=mirror*(primary*silk*band(ridge,.128)*.69+accent*band(ridge,.006)*.58);
     col+=primary*band(y,.005)*.32;
     col+=accent*band(ridge-.13,.12)*ray*ray*.18;
    }
    float vignette=1-.6*saturate(dot(p,p));
    return float4(saturate(col*vignette*lerp(1,.52,_Field)),1);
   }
   ENDCG
  }
 }
 Fallback Off
}
