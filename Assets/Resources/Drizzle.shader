Shader "Soratie/Drizzle" {
 SubShader {
 Tags{"RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-18" "DisableBatching"="True"}
 Blend SrcAlpha OneMinusSrcAlpha
 ZWrite Off Cull Off
 Pass{
 HLSLPROGRAM
 #pragma vertex VS
 #pragma fragment PS
 #pragma target 3.5
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 struct V{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;half4 tint:COLOR;};
 float4 _RainAnchor,_Precip,_Prevailing,_RelativeAir,_SummerSky,_DistantHaze,_SummerSun,_SunAxis;
 float4x4 _CarInverse,_CoachInverse;
 float4 _Canopy[24],_Awning[24];
 int _Canopies;
 bool sheltered(float3 p){
    float3 bpos=mul(_CoachInverse,float4(p,1)).xyz;
    if(bpos.y<2.44&&abs(bpos.x)<1.16&&abs(bpos.z)<3.54)return true;
    float3 a=mul(_CarInverse,float4(p,1)).xyz;
    if(a.y<1.386&&abs(a.x)<.763&&abs(a.z+.113)<1.08)return true;
    [loop] for(int i=0;i<_Canopies;i++){
        float4 e=_Awning[i];
        float4 cell=_Canopy[i];
        float2 q=p.xz-cell.xy;
        float2 b=abs(float2(dot(q,e.xy),dot(q,e.yx*float2(-1,1))));
        if(p.y<cell.z && all(b<e.zw))return true;
    }
    return false;
 }
 V VS(float3 rnd:POSITION,float2 uv:TEXCOORD0,float4 extra:TEXCOORD1){
    V o;o.uv=uv;
    float s=extra.x,fall=extra.y;
    float span=extra.z;
    float3 box=float3(span,14,span);
    float3 a=rnd*box;
    float speed=7.4+fall*4.82;
    a.xz+=_Prevailing.xy*(.727+fall*.38);
    a.y-=_Precip.z*speed;
    float3 c=_RainAnchor.xyz;
    a=c+(frac((a-c)/box+.5)-.5)*box;
    float dist=distance(a,c);
    float density=_Precip.x*1.139-extra.w;
    float visible=(1-smoothstep(span*.322,span*.49,dist))*smoothstep(.33,1.15,dist)*saturate(density*9.31);
    if(visible<.001||sheltered(a)){
        o.pos=float4(0,0,-2,1);o.tint=0;return o;
    }
    float3 motion=(float3(_Prevailing.z,-speed,_Prevailing.w)-_RelativeAir.xyz);
    float3 ray=normalize(GetCameraPositionWS()-a);
    float3 side=normalize(cross(ray,motion)+float3(.00007,0,0));
    float meters=(.00084+.00076*s)*dist+.00083;
    a+=side*(meters*uv.x)+motion*(.0055+.00721*s)*uv.y;
    o.pos=TransformWorldToHClip(a);
    float opacity=(.121+.12*s)*visible*(1-smoothstep(4,21,dist)*.65);
    float bright=pow(saturate(dot(_SunAxis.xyz,-ray)),4);
    half3 color=.046+_DistantHaze.rgb*1.07+_SummerSky.rgb*.9+_SummerSun.rgb*bright*.78;
    o.tint=half4(color,opacity);
    return o;
 }
 half4 PS(V i):SV_Target{
    float r=1-abs(i.uv.x);
    float f=r*r*(1-pow(abs(i.uv.y),3));
    return half4(i.tint.rgb,i.tint.a*f);
 }
 ENDHLSL
 }
 }
}
