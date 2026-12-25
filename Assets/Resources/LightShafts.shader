Shader "Soratie/LightShafts"{
 SubShader{
 Tags{"RenderPipeline"="UniversalPipeline"}
 Cull Off ZWrite Off ZTest Always
 HLSLINCLUDE
 #pragma target 4.5
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 float4 _SunAxis,_SummerSun,_ScatterPixel;
 float _ShaftAmount,_WorkshopScatter;
 float depthAt(float2 uv){
    float d=SampleSceneDepth(uv);
    #if !UNITY_REVERSED_Z
       d=lerp(UNITY_NEAR_CLIP_VALUE,1,d);
    #endif
    return d;
 }
 // Rays are integrated in world space along each view direction. Samples
 // stop at the nearest opaque surface. Occlusion uses the same cascades as
 // the sun and retains holes between the alpha-clipped leaf clusters.
 half4 Integrate(Varyings i):SV_Target{
    float2 uv=i.texcoord;
    float3 eye=GetCameraPositionWS();
    float raw=depthAt(uv);
    float3 contact=ComputeWorldSpacePosition(uv,raw,UNITY_MATRIX_I_VP);
    float3 offset=contact-eye;
    float3 ray=normalize(offset);
    float stop=min(63.,length(offset));
    float a=saturate(dot(ray,_SunAxis.xyz));
    float phase=.159+a*a*(.43+a*a*(.97+2.74*pow(a,13)));
    float seed=frac(52.982f*frac(dot(i.positionCS.xy,float2(.06711056,.00583715))));
    float found=0;
    if(stop>.152){
       [loop]for(int k=0;k<26;k++){
          float u=(k+seed)*(1./26.);
          float dist=stop*(u*.46+u*u*.54);
          float3 w=eye+ray*dist;
          float4 sh=TransformWorldToShadowCoord(w);
          half lit=MainLightRealtimeShadow(sh);
          float air=rcp(1+.034*dist)*rcp(1+.037*max(0,w.y));
          // Sawdust is suspended between rafters and over the bay, with
          // the densest band at the open doors. All light is shadow tested.
          float bay=saturate((4.24-max(abs(w.x),abs(w.z)))*2.46)*saturate((3.5-w.y)*2);
          float workshop=bay*_WorkshopScatter*(2.46+1.39*saturate(w.z*.32));
          found+=lit*(air+workshop)*(.46+1.08*u);
       }
    }
    return half4(found*(stop/26.)*phase,stop,0,1);
 }
 half4 Combine(Varyings i):SV_Target{
    float2 uv=i.texcoord;
    float raw=depthAt(uv);
    float3 w=ComputeWorldSpacePosition(uv,raw,UNITY_MATRIX_I_VP);
    float z=min(63.,distance(w,GetCameraPositionWS()));
    float2 q=_ScatterPixel.xy;
    float total=0,weight=.0001;
    [unroll]for(int u=-1;u<=1;u++){
      [unroll]for(int v=-1;v<=1;v++){
         float2 p=uv+float2(u,v)*q*.79;
         float2 haze=SAMPLE_TEXTURE2D_X_LOD(_BlitTexture,sampler_PointClamp,p,0).rg;
         float d=abs(haze.g-z)/max(.24,z*.106);
         float amount=rcp(1+d*d*3)*rcp(1+(u*u+v*v)*.69);
         total+=haze.r*amount;
         weight+=amount;
      }
    }
    float directional=total/weight;
    float3 beam=directional*_SummerSun.rgb*_ShaftAmount*.00161;
    beam*=smoothstep(.17,2.,z);
    return half4(min(.41,beam),0);
 }
 ENDHLSL
 Pass{
  Name "Sample shadow volume"
  HLSLPROGRAM
  #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
  #pragma vertex Vert
  #pragma fragment Integrate
  ENDHLSL
 }
 Pass{
  Name "Add scattered radiance"
  Blend One One
  ColorMask RGB
  HLSLPROGRAM
  #pragma vertex Vert
  #pragma fragment Combine
  ENDHLSL
 }
 }
}
