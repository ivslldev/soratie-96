Shader "Soratie/Firewood" {
 Properties{ _Plume("Noise",2D)="white"{} }
 SubShader{
 Tags{"Queue"="Transparent-12" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "DisableBatching"="True"}
 Cull Off ZWrite Off Blend One One
 Pass{
 HLSLPROGRAM
 #pragma vertex VS
 #pragma fragment PS
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 TEXTURE2D(_Plume);SAMPLER(sampler_Plume);
 float4 _Hearth;
 float _Cinders;
 struct V{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float3 flow:TEXCOORD1;};
 V VS(float3 p:POSITION,float2 uv:TEXCOORD0,float4 st:TEXCOORD1){
    V o; o.uv=uv;
    float t=_Hearth.x, lift=_Hearth.w;
    float3 eye=GetCameraPositionWS()-TransformObjectToWorld(p);
    float3 side=normalize(cross(float3(0,1,0),eye)+float3(.00001,0,0));
    float3 up=normalize(cross(eye,side));
    float alive=1;
    if(st.w<.5){
        if(_Cinders>.5){o.pos=float4(0,0,0,1);o.flow=0;return o;}
        float height=st.y*(.94+.072*sin(t*13+st.z*30)+.093*cos(t*7+st.z*41))*lift;
        float h=uv.y;
        p+=side*st.x*uv.x;
        p.y+=h*height;
        p.xz+=(_Hearth.yz*.16+.041*sin(t*6-h*4+st.z*8))*h*h;
        p+=up*.026;
    }else{
        float f=frac(st.z+t*st.w);
        p.xz+=float2(sin(t*7+st.z*98),cos(t*4+3*st.z))*.043*f+_Hearth.yz*.53*f*f;
        p.y+=f*(.8+.45*st.y)*lift;
        p+=(side*uv.x+up*(uv.y-.5)*4)*st.x;
        alive=smoothstep(0,.27,f)*(1-smoothstep(.36,1,f))*lift;
    }
    o.pos=TransformObjectToHClip(p);o.flow=float3(st.z,st.w,alive);
    return o;
 }
 half4 PS(V q):SV_TARGET{
    float t=_Hearth.x;
    if(q.flow.y>.5){
        float2 r=q.uv*float2(1,2)-float2(0,1);
        return half4(lerp(half3(2.79,.23,.024),half3(5,1.2,.16),q.flow.z)*q.flow.z*saturate(1-dot(r,r)),0);
    }
    float seed=q.flow.x;
    float2 uv=q.uv;
    float2 coord=uv*float2(.142,.281)+float2(seed,-t*.49);
    float low=SAMPLE_TEXTURE2D(_Plume,sampler_Plume,coord).r-.5;
    float high=SAMPLE_TEXTURE2D(_Plume,sampler_Plume,coord*2.16+float2(-t*.13,-seed)).r-.5;
    float h=uv.y;
    float x=uv.x+(.59*low+.37*high+.158*cos(t*10+seed*23-h*7))*h;
    float center=saturate(1.12-abs(x)*1.33-h+low*.93+high*.72);
    float edge=smoothstep(.0,.139,h)*smoothstep(0,.263,1-h)*saturate(5-abs(uv.x)*5);
    float strength=pow(center,1.41)*_Hearth.w;
    return half4(edge*strength*half3(2.48,.371+strength*.63,.018+.14*strength*strength),0);
 }
 ENDHLSL
 }
 }
}
