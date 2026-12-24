Shader "BSC/Enamel" {
 Properties {
  _MainTex ("Spirit illustration", 2D) = "white" {}
  _Illustrated ("Use artwork", Float) = 0
 }
 SubShader {
  Tags { "RenderType"="Opaque" }
  Pass {
   Cull Back ZWrite On
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   sampler2D _MainTex;
   float _Illustrated;
   struct Input { float4 vertex:POSITION; float3 normal:NORMAL; float4 color:COLOR; float2 uv:TEXCOORD0; };
   struct Vary { float4 pos:SV_POSITION; float3 n:TEXCOORD0; float3 dye:COLOR; float3 paint:TEXCOORD1; };
   Vary vert(Input v){
    Vary o;
    o.pos=UnityObjectToClipPos(v.vertex);
    o.n=UnityObjectToWorldNormal(v.normal);
    o.dye=v.color.rgb;
    o.paint=float3(v.uv,v.color.a);
    #ifndef UNITY_COLORSPACE_GAMMA
    o.dye=GammaToLinearSpace(o.dye);
    #endif
    return o;
   }
   half4 frag(Vary i):SV_Target {
    float3 n=normalize(i.n);
    float3 l=normalize(float3(-.56,.85,-.64));
    float d=dot(n,l);
    float3 key=.38+.39*smoothstep(-.18,-.10,d)+.35*saturate(d);
    float rim=pow(saturate(1+n.z),3);
    float spec=pow(saturate(dot(n,normalize(l+float3(0,0,-1)))),38);
    if(_Illustrated>.5){
     half4 ink=tex2D(_MainTex,i.paint.xy);
     float mask=smoothstep(.06,.91,i.paint.z)*smoothstep(.04,.55,ink.a);
     float3 back=i.dye*(.54+.42*saturate(d))+.035;
     float3 front=ink.rgb*(.89+.17*saturate(d));
     float edge=pow(1-saturate(abs(n.z)),3);
     return half4(lerp(back,front,mask)+edge*float3(.055,.105,.145)+spec*.055,1);
    }
    float3 c=i.dye*key+spec*.54+float3(.22,.65,1)*rim*.76;
    c+=float3(.33,.12,.05)*pow(saturate(dot(n,normalize(float3(1,.6,.2)))),5);
    return half4(c,1);
   }
   ENDCG
  }
 }
}
