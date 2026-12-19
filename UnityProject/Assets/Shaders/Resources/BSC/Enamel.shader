Shader "BSC/Enamel" {
 SubShader {
  Tags { "RenderType"="Opaque" }
  Pass {
   Cull Back ZWrite On
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   struct Input { float4 vertex:POSITION; float3 normal:NORMAL; float4 color:COLOR; };
   struct Vary { float4 pos:SV_POSITION; float3 n:TEXCOORD0; float3 dye:COLOR; };
   Vary vert(Input v){
    Vary o;
    o.pos=UnityObjectToClipPos(v.vertex);
    o.n=UnityObjectToWorldNormal(v.normal);
    o.dye=v.color.rgb;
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
    float3 c=i.dye*key+spec*.54+float3(.22,.65,1)*rim*.76;
    c+=float3(.33,.12,.05)*pow(saturate(dot(n,normalize(float3(1,.6,.2)))),5);
    return half4(c,1);
   }
   ENDCG
  }
 }
}
