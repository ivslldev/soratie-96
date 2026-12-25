Shader "Soratie/Print"{
 Properties{_Paper("Printed sheet",Float)=0 _Lamp("Light",Float)=0 [HideInInspector] _HeldDepth("Near view",Float)=0}
 SubShader{
  Tags{"RenderPipeline"="UniversalPipeline" "Queue"="Geometry+6"}
  Cull Off Offset -1,-1
  Pass{
   Tags{"LightMode"="UniversalForwardOnly"}
   HLSLPROGRAM
   #pragma vertex VS
   #pragma fragment PS
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
   #pragma multi_compile_fragment _ _SHADOWS_SOFT
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   TEXTURE2D(_Ink); SAMPLER(sampler_Ink);
   TEXTURE2D(_Press); SAMPLER(sampler_Press);
   TEXTURE2D(_Kilpi); SAMPLER(sampler_Kilpi);
   TEXTURE2D(_Posters); SAMPLER(sampler_Posters);
   float4 _DistantHaze,_SummerSky;
   float _HazeDensity;
   CBUFFER_START(UnityPerMaterial)
   float _Lamp,_Paper,_HeldDepth;
   CBUFFER_END
   struct V{float4 pos:SV_POSITION;float3 n:TEXCOORD0;float2 uv:TEXCOORD1;float3 w:TEXCOORD2;};
   V VS(float4 p:POSITION,float2 uv:TEXCOORD0){
    V o;o.w=TransformObjectToWorld(p.xyz);o.n=TransformObjectToWorldNormal(float3(0,0,-1));
    o.pos=TransformWorldToHClip(o.w);
    #if UNITY_REVERSED_Z
     o.pos.z=lerp(o.pos.z,o.pos.w,_HeldDepth);
    #else
     o.pos.z=lerp(o.pos.z,UNITY_NEAR_CLIP_VALUE*o.pos.w,_HeldDepth);
    #endif
    o.uv=uv;return o;
   }
   half4 PS(V i):SV_Target{
     half4 tone=_Paper>2.5?SAMPLE_TEXTURE2D(_Kilpi,sampler_Kilpi,(i.uv*float2(4,8)-float2(.5,7.5))/float2(.987,.989)+.5):_Paper>1.5?SAMPLE_TEXTURE2D(_Posters,sampler_Posters,i.uv):_Paper>.5?SAMPLE_TEXTURE2D(_Press,sampler_Press,i.uv):SAMPLE_TEXTURE2D(_Ink,sampler_Ink,i.uv);
     Light sun=GetMainLight(TransformWorldToShadowCoord(i.w));
     float3 c=tone.rgb*(_SummerSky.rgb*.90+sun.color*.41*sun.shadowAttenuation*saturate(dot(sun.direction,i.n))+.054+_Lamp);
     return half4(lerp(c,_DistantHaze.rgb,1-exp(-max(0,distance(i.w,_WorldSpaceCameraPos)-14)*_HazeDensity)),1);
   }
   ENDHLSL
  }
 }
}
