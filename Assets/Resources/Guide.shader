Shader "Soratie/Fitting guide"{
 Properties{_GuideTone("Colour",Color)=(.9,.64,.22,1)}
 SubShader{
 Tags{"RenderPipeline"="UniversalPipeline" "Queue"="Transparent-28" "RenderType"="Transparent"}
 Blend SrcAlpha OneMinusSrcAlpha
 ZWrite On
 Cull Back
 Pass{
 Tags{"LightMode"="UniversalForwardOnly"}
 HLSLPROGRAM
 #pragma target 3.5
 #pragma vertex VS
 #pragma fragment PS
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 CBUFFER_START(UnityPerMaterial)
 half4 _GuideTone;
 CBUFFER_END
 struct V{float4 pos:SV_POSITION;float3 w:TEXCOORD0;float3 n:TEXCOORD1;};
 V VS(float3 p:POSITION,float3 n:NORMAL){
    V o;o.w=TransformObjectToWorld(p);o.pos=TransformWorldToHClip(o.w);
    o.n=TransformObjectToWorldNormal(n);return o;
 }
 half4 PS(V i):SV_Target{
    float3 n=normalize(i.n);
    float3 v=normalize(_WorldSpaceCameraPos-i.w);
    float rim=pow(1-abs(dot(n,v)),2.11);
    float stripe=smoothstep(.56,.79,sin((i.pos.x+i.pos.y)*.71));
    float light=.91+.29*n.y+.12*n.x;
    float alpha=_GuideTone.a*(.125+rim*.64+.162*stripe);
    return half4(_GuideTone.rgb*(light+rim*.58),alpha);
 }
 ENDHLSL
 }
 }
}
