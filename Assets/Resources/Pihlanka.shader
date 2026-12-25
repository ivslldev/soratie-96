Shader "Soratie/Pihlanka" {
 SubShader{
 Tags {"Queue"="Transparent+2" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "DisableBatching"="True"}
 ZWrite Off Cull Off Blend One One ColorMask RGB
 Pass{
 HLSLPROGRAM
 #pragma target 4.5
 #pragma vertex VS
 #pragma fragment PS
 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 float4 _PollenClock,_PollenEye,_SummerSun,_SunAxis;
 float _MoteScale;
 struct V{
    float4 pos:SV_POSITION;
    float2 uv:TEXCOORD0;
    float3 w:TEXCOORD1;
    half3 color:COLOR;
 };
 V VS(float3 p:POSITION,float2 uv:TEXCOORD0,float4 seed:TEXCOORD1){
    V o;o.uv=uv;o.pos=float4(0,0,-2,1);o.w=0;o.color=0;
    bool open=seed.w>.5;
    float t=_PollenClock.z, phase=seed.x*6.283;
    float3 c=_PollenEye.xyz;
    float a=(open?_PollenEye.w:_MoteScale)*_PollenClock.w;
    if(a<.001||distance(GetCameraPositionWS(),c)>.1)return o;
    float3 q;
    if(open){
       float3 span=float3(29,11.41,29);
       q=p*span;
       q.xz+=_PollenClock.xy*(.73+seed.z*.56);
       q.y-=t*(.115+.228*seed.y);
       q+=float3(.387*sin(phase+t*.74),.414*sin(phase+t*(.682+seed.z*.521)),.375*cos(t*.872+phase));
       q=c+(frac((q-c)/span+.5)-.5)*span;
       a*=smoothstep(-1.3,-.84,q.y)*(1-smoothstep(3.87,5.82,abs(q.y-c.y)));
    }else{
       float s=t*(.134+.126*seed.y);
       q=(p-.5)*float3(8.04,3.01,8.09)+float3(0,1.627,0);
       q+=float3(.298*sin(s+phase),.217*sin(s*1.26+phase*2)+.09*cos(s*.77),.31*cos(s*1.12+phase));
       a*=smoothstep(.02,.3,q.y);
    }
    float3 d=q-c;
    float r=max(.01,length(d));
    float3 axis=d/r;
    float k=saturate(dot(axis,_SunAxis.xyz));
    float nearFade=smoothstep(open?.84:.33,open?2.28:1.52,r);
    a*=nearFade*(1-smoothstep(open?7.9:5.43,open?14.:8.83,r));
    a*=.423+.212*sin(t*(1.19+seed.x*1.31)+phase*5.3)+seed.z*.57;
    if(a<.003)return o;
    float grain=lerp(.0029,.0068,seed.y*seed.y)*(open?2.81:1);
    float glint=.043+.954*pow(seed.z,2.5);
    // A pin-prick highlight should stay continuous when it becomes subpixel.
    float minSize=3.1*r/(_ScreenParams.y*max(1.,UNITY_MATRIX_P[1][1]));
    float s=max(grain,minSize);
    a*=grain/s;
    float3 ray=float3(1.,.812,.551)*(.149+.231*glint)*_SummerSun.rgb;
    ray+=(open?float3(.093,.103,.115):float3(.034,.023,.013));
    ray*=a*(.44+.764*glint)*(.59+1.82*k*k*k);
    float3 pointWS=q+mul((float3x3)UNITY_MATRIX_I_V,float3(uv.x,uv.y,0))*s;
    o.pos=TransformWorldToHClip(pointWS);
    o.w=q;o.color=ray;
    return o;
 }
 half4 PS(V i):SV_Target{
    half d=dot(i.uv,i.uv);
    half f=saturate(1-d);
    half lit=MainLightRealtimeShadow(TransformWorldToShadowCoord(i.w));
    half shape=f*f*(.37+.63*f*f*f);
    return half4(i.color*shape*(.028+.972*lit*lit),0);
 }
 ENDHLSL
 }
 }
}
