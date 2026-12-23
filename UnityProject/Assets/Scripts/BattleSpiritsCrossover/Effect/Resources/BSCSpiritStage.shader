Shader "BSC/SpiritStage" {
 Properties {
  _MainTex ("Illustration", 2D) = "white" {}
  _Illustrated ("Paint", Float) = 1
  _EdgeColor ("Attribute", Color) = (0.3,0.84,1,1)
  _Rest ("Exhausted", Float) = 0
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
   half4 _EdgeColor;
   half _Rest, _Illustrated;
   struct App { float4 vertex:POSITION; float3 normal:NORMAL; float4 color:COLOR; float2 uv:TEXCOORD0; };
   struct Vary { float4 pos:SV_POSITION; float3 n:TEXCOORD0; half4 dye:COLOR; float2 uv:TEXCOORD1; };
   Vary vert(App v){
    Vary o;
    o.pos=UnityObjectToClipPos(v.vertex);
    o.n=UnityObjectToWorldNormal(v.normal);
    o.dye=v.color;
    o.uv=v.uv;
    #ifndef UNITY_COLORSPACE_GAMMA
    o.dye.rgb=GammaToLinearSpace(o.dye.rgb);
    #endif
    return o;
   }
   half4 frag(Vary i):SV_Target {
    float3 n=normalize(i.n);
    float3 key=normalize(float3(-.56,.85,-.64));
    float d=saturate(dot(n,key));
    half4 ink=tex2D(_MainTex,i.uv);
    float mask=smoothstep(.06,.91,i.dye.a)*smoothstep(.04,.55,ink.a)*_Illustrated;
    half3 col=lerp(i.dye.rgb*(.53+.46*d)+.025,ink.rgb*(.89+.19*d),mask);
    float rim=1-smoothstep(.06,.68,abs(n.z));
    float glint=pow(saturate(dot(n,normalize(key+float3(0,0,-1)))),44);
    col+=rim*(_EdgeColor.rgb*.53+.07)*(.69+.31*d)+glint*.09;
    half luma=dot(col,half3(.2126,.7152,.0722));
    return half4(lerp(col,luma*half3(.81,.87,1),_Rest*.72),1);
   }
   ENDCG
  }
 }
}
