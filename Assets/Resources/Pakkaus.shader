Shader "Soratie/Pakkaus"{
 Properties{_MainTex("Paper",2D)="white"{}}
 SubShader{
 Tags{"RenderPipeline"="UniversalPipeline" "Queue"="Geometry+7"}
 Cull Off Offset -1,-1
 Pass{
 Tags{"LightMode"="UniversalForwardOnly"}
 HLSLPROGRAM
 #pragma target 3.5
 #pragma vertex VS
 #pragma fragment PS
 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
 #pragma multi_compile _ _ADDITIONAL_LIGHTS
 #pragma multi_compile_fragment _ _SHADOWS_SOFT
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 #include "LocalSky.hlsl"
 TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
 float4 _SummerSky,_SummerEarth,_DistantHaze;
 float _HazeDensity;
 struct V{
    float4 pos:SV_POSITION;
    float3 n:TEXCOORD0;
    float2 uv:TEXCOORD1;
    float3 w:TEXCOORD2;
 };
 V VS(float3 pos:POSITION,float3 n:NORMAL,float2 uv:TEXCOORD0){
    V o;o.w=TransformObjectToWorld(pos);o.pos=TransformWorldToHClip(o.w);
    o.uv=uv;o.n=TransformObjectToWorldNormal(n);return o;
 }
 half4 PS(V i):SV_Target{
    float3 n=normalize(i.n);
    float3 tint=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv).rgb;
    Light solar=GetMainLight(TransformWorldToShadowCoord(i.w));
    float3 c=lerp(_SummerEarth.rgb,_SummerSky.rgb,saturate(n.y*.47+.52))*.67+.046;
    c+=solar.color*(.5*solar.shadowAttenuation*saturate(dot(solar.direction,n)));
    #if defined(_ADDITIONAL_LIGHTS)
       uint num=GetAdditionalLightsCount();
       for(uint a=0u;a<num;a++){
          Light light=GetAdditionalLight(a,i.w);
          c+=light.color*light.distanceAttenuation*(.067+.325*saturate(dot(light.direction,n)));
       }
    #endif
    c=tint*c;
    return half4(lerp(c,_DistantHaze.rgb,1-exp(-max(0,distance(i.w,_WorldSpaceCameraPos)-14)*_HazeDensity)),1);
 }
 ENDHLSL
 }
 }
}
