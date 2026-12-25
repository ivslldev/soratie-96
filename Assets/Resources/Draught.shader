Shader "Soratie/Draught"{
 Properties{_Selected("Select",Float)=0}
 SubShader{
 Tags{"RenderType"="Opaque" "RenderPipeline"="UniversalPipeline"}
 Cull Back ZWrite On
 Pass{
 HLSLPROGRAM
 #pragma vertex VS
 #pragma fragment PS
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
 CBUFFER_START(UnityPerMaterial)
 float _Selected;
 CBUFFER_END
 struct A{float3 p:POSITION;float3 normal:NORMAL;half4 c:COLOR;float2 finish:TEXCOORD1;};
 struct V{float4 p:SV_POSITION;float3 n:TEXCOORD0;half3 c:COLOR;float2 metal:TEXCOORD1;};
 V VS(A v){
    V o;o.p=TransformObjectToHClip(v.p);
    o.n=TransformWorldToViewDir(TransformObjectToWorldNormal(v.normal));o.c=v.c.rgb;
    o.metal=v.finish;return o;
 }
 half4 PS(V i):SV_Target{
    float3 n=normalize(i.n);
    float key=saturate(dot(n,normalize(float3(-.6,.941,.428))));
    float rim=pow(1-saturate(n.z),3);
    float lower=saturate(dot(n,normalize(float3(.8,-.2,-.13))));
    float spec=pow(saturate(dot(n,normalize(float3(-.48,.36,.843)))),17);
    float stroke=abs(ddx(n.z))+abs(ddy(n.z));
    float halftone=sin(i.p.x*.823+i.p.y*1.396)*.5+.5;
    half3 ink=half3(.021,.049,.086),al=SRGBToLinear(i.c);
    float bright=dot(al,half3(.241,.654,.105));
    half3 base=lerp(half3(.071,.146,.195),half3(.661,.571,.36),saturate(.16+bright));
    float paint=saturate(abs(al.r-al.g)+abs(al.g-al.b));
    base=lerp(base,al,.41+paint*.29);
    base=lerp(base,half3(.93,.219,.047),saturate(_Selected));
    half3 c=base*(.49+key*.79+lower*.23);
    c+=spec*(.17+i.metal.x*.25)+rim*.213;
    c*=1-(1-key)*halftone*.157;
    c=lerp(c,ink,saturate(.53*stroke+.72*smoothstep(.46,.96,rim)));
    c=lerp(c,ink,saturate(-_Selected)*.418);
    return half4(c,1);
 }
 ENDHLSL
 }
 }
}
