Shader "Soratie/Lahi TV"{
 Properties{ _MainTex("Film",2D)="white"{} _Signal("Frame",Vector)=(0,0,1,0) }
 SubShader{
 Tags{"RenderPipeline"="UniversalPipeline" "Queue"="Geometry+9"}
 Cull Off Offset -1,-1
 Pass{
 Tags{"LightMode"="UniversalForwardOnly"}
 HLSLPROGRAM
 #pragma target 3.5
 #pragma vertex VS
 #pragma fragment PS
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 CBUFFER_START(UnityPerMaterial)
 float4 _Signal;
 CBUFFER_END
 TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
 struct V{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
 V VS(float3 p:POSITION,float2 uv:TEXCOORD0){
    V o;o.pos=TransformObjectToHClip(p);o.uv=uv;return o;
 }
 float snow(float2 p){
    float3 p3=frac(p.xyx*float3(.163755,.12113,.178721));
    p3+=dot(p3,p3.zyx+24.26);
    return frac((p3.x+p3.z)*p3.y);
 }
 float2 localFilm(float2 p){
    float rows=_Signal.y;
    float2 cell=float2(fmod(_Signal.x,8),rows-1-floor(_Signal.x*.125));
    return (clamp(p,.004,.996)+cell)/float2(8,rows);
 }
 half4 PS(V i):SV_Target{
    float2 uv=i.uv;
    float2 f=uv*2-1;
    float t=_Signal.w;
    float radius=dot(f,f);
    float2 p=f*(1+.027*radius);
    float2 q=abs(p)-float2(.922,.884);
    float clipTube=length(max(q,0.0))+min(max(q.x,q.y),0.0);
    clip(.116-clipTube);
    float2 at=p*.5+.5;
    float start=saturate(_Signal.z);
    float scanY=floor(192*at.y);
    float scint=snow(float2(scanY,floor(t*25.)));
    at.x+=(scint-.5)*(.00182+.067*start);
    at.y-=start*.092;
    float2 edge=float2(.0024,0);
    float3 rgb=SAMPLE_TEXTURE2D_LOD(_MainTex,sampler_MainTex,localFilm(at),0).rgb;
    rgb.r=lerp(rgb.r,SAMPLE_TEXTURE2D_LOD(_MainTex,sampler_MainTex,localFilm(at+edge),0).r,.72);
    rgb.b=lerp(rgb.b,SAMPLE_TEXTURE2D_LOD(_MainTex,sampler_MainTex,localFilm(at-edge),0).b,.68);
    float noise=snow(floor(at*float2(387,241))+frac(t*23.3)*113);
    rgb=lerp(rgb,float3(.69,.82,.86)*noise*noise,start);
    float scroll=frac(at.y+t*.517);
    float l=cos(6.28318*at.y*191.);
    float shown=1-smoothstep(.0027,.009,fwidth(at.y));
    float beam=(.955+.119*l*shown+.077*scint)*(1+.115*exp(-abs(scroll-.56)*12));
    float3 coat=.029*float3(.73,.89,1.17)+.062*saturate(at.y*1.59-.826);
    float3 outTV=coat+(rgb*float3(1.02,1.08,1.16)*beam+noise*.013)*saturate(1.39-radius*.36);
    outTV*=1-.41*smoothstep(.031,.132,clipTube);
    return half4(outTV,1);
 }
 ENDHLSL
 }
 }
}
