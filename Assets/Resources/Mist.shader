Shader "Soratie/Mist" {
 Properties{ _Vapour("Noise",2D)="white"{} }
 SubShader{
 Tags{"Queue"="Transparent-10" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "DisableBatching"="True"}
 Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
 Pass{
 HLSLPROGRAM
 #pragma vertex VS
 #pragma fragment PS
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 TEXTURE2D(_Vapour);
 SAMPLER(sampler_Vapour);
 float4 _SummerSky,_SummerSun,_SunAxis,_DistantHaze;
 struct V{float4 pos:SV_POSITION; float2 coords:TEXCOORD0;float3 flow:TEXCOORD1;half4 c:COLOR;};
 V VS(float3 centre:POSITION,float2 corner:TEXCOORD0,float4 k:TEXCOORD1,half4 tone:COLOR){
    V o;
    float2 spun=float2(dot(corner,k.zy*float2(-1,1)),dot(corner,k.yz));
    float3 relative=TransformWorldToView(centre);
    relative.xy+=spun*k.x;
    o.pos=mul(UNITY_MATRIX_P,float4(relative,1));
    o.coords=corner;
    o.flow=float3(centre.xz*.34,k.w);
    float3 toEye=normalize(GetCameraPositionWS()-centre);
    float fwd=pow(saturate(dot(-toEye,_SunAxis.xyz)),6);
    o.c=half4(tone.rgb*(.044+_SummerSky.rgb*.81+_SummerSun.rgb*(.38+fwd*.93)),tone.a);
    o.c.a*=smoothstep(.12,.77,-relative.z);
    return o;
 }
 half4 PS(V q):SV_TARGET{
    float2 r=q.coords;
    half n=SAMPLE_TEXTURE2D(_Vapour,sampler_Vapour,q.flow.xy*.16+r*.44+q.flow.z*float2(.06,-.17)).r;
    half d=SAMPLE_TEXTURE2D(_Vapour,sampler_Vapour,q.flow.xy*.19+r*.79-q.flow.z*.08).r;
    half edge=saturate(1-dot(r,r)+(d-.46)*.52);
    half coverage=saturate((n*.91+d*.62-.36)*1.9);
    half alpha=q.c.a*edge*edge*coverage;
    return half4(q.c.rgb*(.89+.25*d),alpha);
 }
 ENDHLSL
 }
 }
}
