Shader "Soratie/Bonfire"{
 Properties{ _Billow("Eddy field",3D)="white"{} }
 SubShader{
 Tags{"Queue"="Transparent-9" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "DisableBatching"="True"}
 Cull Back ZWrite Off ZTest LEqual Blend One OneMinusSrcAlpha
 Pass{
 HLSLPROGRAM
 #pragma target 4.5
 #pragma vertex VS
 #pragma fragment PS
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
 TEXTURE3D(_Billow); SAMPLER(sampler_Billow);
 float4 _Kindle, _Wood, _PrimaryEye;
 struct V{float4 pos:SV_POSITION;float3 p:TEXCOORD0;};
 V VS(float3 p:POSITION){
    V o;o.p=TransformObjectToWorld(p);o.pos=TransformWorldToHClip(o.p);return o;
 }
 float4 eddy(float3 p,float lod){
    return SAMPLE_TEXTURE3D_LOD(_Billow,sampler_Billow,p,lod)-.5;
 }
 half3 blackBody(float t){
    half3 coal=half3(1.16,.044,.004);
    half3 orange=half3(3.32,.44,.016);
    half3 hot=half3(5.13,2.41,.363);
    half3 white=half3(6.78,5.01,1.98);
    return lerp(lerp(coal,orange,smoothstep(.06,.41,t)),lerp(hot,white,smoothstep(.75,.995,t)),smoothstep(.39,.79,t));
 }
 half4 PS(V q):SV_TARGET{
    float3 eye=GetCameraPositionWS();
    float3 ray=normalize(q.p-eye);
    float3 p0=q.p-_Wood.xyz;
    const float3 ext=float3(3.15,5.036,3.15);
    float3 diff=sign(ray)*ext-(p0-float3(0,ext.y,0));
    float3 face=diff/(ray+1e-7);
    float end=min(min(face.x,face.z),face.y);
    float distance=length(eye-q.p);
    // The lake camera has its own oblique projection and no copied depth.
    // It still tests depth at the front surface of the volume.
    if(length(eye-_PrimaryEye.xyz)<.017){
        float2 uv=GetNormalizedScreenSpaceUV(q.pos);
        float raw=SampleSceneDepth(uv);
        #if !UNITY_REVERSED_Z
        raw=lerp(UNITY_NEAR_CLIP_VALUE,1,raw);
        #endif
        float3 contact=ComputeWorldSpacePosition(uv,raw,UNITY_MATRIX_I_VP);
        end=min(end,length(contact-eye)-distance);
    }
    if(end<=.014)discard;
    float height=lerp(1.3,9.68,_Kindle.w);
    float warpTime=_Kindle.x;
    float farFade=1-smoothstep(173,267,distance);
    float ds=clamp(end/47,.097,.251);
    float lod=clamp(log2(max(.6,distance)*.012),0,2.63);
    half4 sum=0;
    [loop]
    for(int i=0;i<51;i++){
        float t=(i+.36)*ds;
        if(t>=end||sum.a>.987)break;
        float3 p=p0+t*ray;
        float h=p.y/height;
        if(h<=0||h>1)continue;
        float2 radial=p.xz-_Kindle.yz*h*h*.71;
        float radius=length(radial);
        float bound=(1-smoothstep(2.61,3.12,length(p.xz)))*(1-smoothstep(.805,.999,h));
        if(bound<.015||radius>3.32-h*.76)continue;
        // Invert the travel time of hot air accelerating with height.
        float rising=3.21*log(1+.361*p.y)-warpTime*1.97;
        float3 uvw=float3(radial.x,rising,radial.y)*float3(.164,.122,.164);
        float4 large=eddy(uvw+float3(.048*warpTime,0,.077),lod);
        float3 deflect=large.xzy*.116;
        float4 small=eddy(uvw*1.791+deflect+float3(.81,-.03*warpTime,.41),lod+.19);
        float4 fine=eddy(uvw*3.873+deflect*2.69+small.yxz*.077,lod+.418);
        float tongue=large.r*.618+large.g*.52+small.g*.279+small.b*.242+fine.r*.261+fine.a*.074;
        float r=length(radial+large.xz*.689+small.xy*.373);
        float width=1.943+.146*sin(19*h+warpTime*3.611)-2.51*h;
        float field=(width-r)*.569+tongue*.921;
        float feet=smoothstep(.021,.63,p.y+.57*large.g);
        float density=smoothstep(-.148,.18,field)*bound*feet*_Kindle.w;
        float heat=saturate(.307+field*.941+.291*small.x-.402*h+.114*fine.z)*feet;
        half3 light=blackBody(heat);
        float absorb=1-exp(-density*ds*3.418);
        // Wisps of soot are lit from below, then cool as they leave the flame.
        float veil=max(0.,.67+large.a*1.334+small.x*.66-.44*r);
        float soot=veil*bound*(1-density)*smoothstep(.19,.561,h)*ds*.51*_Kindle.w;
        float haze=exp(-max(.0,r-width)*1.771)*.047*ds*feet*bound*_Kindle.w;
        half3 smoke=lerp(half3(.68,.148,.041),half3(.077,.067,.062),smoothstep(.23,.68,h));
        sum.rgb+=(1-sum.a)*(light*absorb+smoke*soot+haze*half3(2,.462,.017));
        sum.a+=(1-sum.a)*saturate(absorb*.94+soot);
    }
    return sum*farFade;
 }
 ENDHLSL
 }
 }
}
