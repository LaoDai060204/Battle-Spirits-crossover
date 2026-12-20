Shader "UI/Crossover/PrintClarity"
{
 Properties {
  [PerRendererData] _MainTex ("Card", 2D) = "white" {}
  _StencilComp ("Comparison", Float) = 8
  _Stencil ("ID", Float) = 0
  _StencilOp ("Operation", Float) = 0
  _StencilWriteMask ("Write mask", Float) = 255
  _StencilReadMask ("Read mask", Float) = 255
  _ColorMask ("Color mask", Float) = 15
  [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Alpha Clip", Float) = 0
 }
 SubShader {
  Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" }
  Stencil {
   Ref [_Stencil]
   Comp [_StencilComp]
   Pass [_StencilOp]
   ReadMask [_StencilReadMask]
   WriteMask [_StencilWriteMask]
  }
  Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode]
  Blend SrcAlpha OneMinusSrcAlpha
  ColorMask [_ColorMask]
  Pass {
   CGPROGRAM
   #pragma target 3.0
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
   #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
   #include "UnityCG.cginc"
   #include "UnityUI.cginc"
   sampler2D _MainTex;
   float4 _MainTex_TexelSize, _ClipRect;
   struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float2 local:TEXCOORD1; half4 tint:COLOR; };
   v2f vert(appdata_full v){
    v2f o;
    o.pos=UnityObjectToClipPos(v.vertex);
    o.local=v.vertex.xy;
    o.uv=v.texcoord.xy;
    o.tint=v.color;
    return o;
   }
   half4 frag(v2f i):SV_Target{
    float2 dx=ddx(i.uv),dy=ddy(i.uv);
    float footprint=max(length(dx*_MainTex_TexelSize.zw),length(dy*_MainTex_TexelSize.zw));
    half4 col=tex2D(_MainTex,i.uv);
    // For reduced prints, sample four quarter-pixel positions from a finer mip.
    // Use the screen-space basis so rotated cards retain the same sampling pattern.
    float2 u=(dx+dy)*.25;
    float2 v=(dx-dy)*.25;
    half3 detail=(tex2Dbias(_MainTex,float4(i.uv+u,0,-.55)).rgb+
                  tex2Dbias(_MainTex,float4(i.uv-u,0,-.55)).rgb+
                  tex2Dbias(_MainTex,float4(i.uv+v,0,-.55)).rgb+
                  tex2Dbias(_MainTex,float4(i.uv-v,0,-.55)).rgb)*.25;
    col.rgb=lerp(col.rgb,detail,saturate((footprint-1)*.75));
    // Mild local contrast after minification, with limited halos on printed type.
    half3 avg=(tex2D(_MainTex,i.uv+dx).rgb+tex2D(_MainTex,i.uv-dx).rgb+
               tex2D(_MainTex,i.uv+dy).rgb+tex2D(_MainTex,i.uv-dy).rgb)*.25;
    col.rgb=saturate(col.rgb+clamp((col.rgb-avg)*.36,-.045,.045)*saturate(footprint-1));
    col*=i.tint;
    #ifdef UNITY_UI_CLIP_RECT
    col.a*=UnityGet2DClipping(i.local,_ClipRect);
    #endif
    #ifdef UNITY_UI_ALPHACLIP
    clip(col.a-.001);
    #endif
    return col;
   }
   ENDCG
  }
 }
 Fallback "UI/Default"
}
