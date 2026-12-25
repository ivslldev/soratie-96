Shader "Soratie/Lake"{
 Properties{_Reflected("Kuikka",2D)="black"{}}
 SubShader{
  Tags{"RenderPipeline"="UniversalPipeline" "Queue"="Geometry+35" "RenderType"="Opaque"}
  Cull Off
  HLSLINCLUDE
  #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
  #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
  TEXTURE2D(_NoiseTex);SAMPLER(sampler_NoiseTex);
  float4 _WakeRegion;
  TEXTURE2D(_WakeMap);SAMPLER(sampler_WakeMap);
  TEXTURE2D(_Wavelets);SAMPLER(sampler_Wavelets);
  TEXTURE2D(_Reflected);SAMPLER(sampler_Reflected);
  float4 _Zenith,_DistantHaze,_SunAxis,_SummerSun,_SummerSky,_SolarCycle;
  float _HazeDensity,_Clouds,_WaterEnergy,_SurfaceTime,_ReflectedWeight;
  float4 _Swell[8],_SwellShape[8];
  float4x4 _LakeVP,_Launch;
  float _Propeller;
  float3 BoatSpace(float3 w){
    float3 p=mul(_Launch,float4(w,1)).xyz;
    float width=.565-.165*pow(saturate(-p.z/1.85),3)-.559*pow(saturate(p.z/1.84),2.56);
    clip(max(abs(p.x)-width,abs(p.z)-1.787));
    return p;
  }
  float4 _Rings[9];float _ActiveRings;
  struct V{float4 pos:SV_POSITION;float3 w:TEXCOORD0;float3 original:TEXCOORD1;float4 mirror:TEXCOORD2;};
  float attenuate(float spacing,float wavelength){
    return 1-smoothstep(.177,.511,spacing/wavelength);
  }
  V VS(float4 p:POSITION,float2 uv:TEXCOORD0){
    V o;
    o.original=TransformObjectToWorld(p.xyz);
    float3 disp=0;
    [unroll]for(int j=0;j<8;j++){
       float4 d=_Swell[j],s=_SwellShape[j];
       float a=s.x*attenuate(uv.x,s.z);
       float angle=dot(o.original.xz,d.xy)*d.z-d.w;
       float u,v;sincos(angle,u,v);
       disp+=float3(d.x*s.y*v,u,d.y*s.y*v)*a;
    }
    o.w=o.original+disp*_WaterEnergy;
    o.pos=TransformWorldToHClip(o.w);
    o.mirror=mul(_LakeVP,float4(o.original,1));
    return o;
  }
  float depthBank(float2 p){
    float b=length((p-float2(142,-242))*float2(.703,1))-221;
    b+=sin(p.x*.036+p.y*.017)*4.6+sin(p.x*.079-p.y*.071)*1.75;
    float2 inner=(p-float2(19,-206))*float2(.86,1.115);
    b=max(b,31-length(inner)+(1.63*sin(.379*p.x+.264*p.y)+.716*sin(.427*p.y))*smoothstep(5,17,abs(inner.x)));
    float s=1-smoothstep(-18,14,b);
    return max(0,3.84*s-1.347);
  }
  void lakeNormal(float2 p,float spacing,out float3 n,out float crest,out float jaco){
    float3 dx=float3(1,0,0),dz=float3(0,0,1);
    crest=0;
    [unroll]for(int j=0;j<8;j++){
       float4 d=_Swell[j],s=_SwellShape[j];
       float a=s.x*attenuate(spacing,s.z)*_WaterEnergy;
       float angle=dot(p,d.xy)*d.z-d.w;
       float q,t;sincos(angle,q,t);
       float3 delta=float3(-d.x*s.y*q,t,-d.y*s.y*q)*d.z*a;
       dx+=delta*d.x;dz+=delta*d.y;
       crest+=a*q;
    }
    n=normalize(cross(dz,dx));
    jaco=dx.x*dz.z-dx.z*dz.x;
  }
  ENDHLSL
  Pass{
  Name "Wind and reflected sky"
  Tags{"LightMode"="UniversalForwardOnly"}
  HLSLPROGRAM
  #pragma target 4.0
  #pragma vertex VS
  #pragma fragment PS
  #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
  #pragma multi_compile_fragment _ _SHADOWS_SOFT
  half4 PS(V i):SV_Target {
    float3 hull=BoatSpace(i.w);
    float3 eye=GetCameraPositionWS()-i.w;
    float d=length(eye);
    float3 v=normalize(eye);
    float2 p=i.original.xz;
    float footprint=1.41*length(fwidth(p));
    float crest,jaco;
    float3 n;
    lakeNormal(p,footprint,n,crest,jaco);
    float2 drift=_SurfaceTime*float2(-.037,.022);
    float4 a=SAMPLE_TEXTURE2D(_NoiseTex,sampler_NoiseTex,p*float2(.113,.067)+drift);
    float4 b=SAMPLE_TEXTURE2D(_NoiseTex,sampler_NoiseTex,p.yx*float2(.174,.271)-drift*.87);
    float longFade=1-smoothstep(.127,.7,footprint);
    float fineFade=1-smoothstep(.052,.264,footprint);
    float2 warp=(a.yz-.5)*.044;
    float2 waves=SAMPLE_TEXTURE2D(_Wavelets,sampler_Wavelets,p/13.15+drift*2.1+warp).rg-.5;
    float2 small=SAMPLE_TEXTURE2D(_Wavelets,sampler_Wavelets,p/6.77+drift*float2(3,-1.22)-warp*.45).ba-.5;
    float2 grain=SAMPLE_TEXTURE2D(_Wavelets,sampler_Wavelets,p.yx/2.33+drift.yx*3.57).gr-.5;
    float2 breeze=(waves*.171*longFade+(small*.139+grain*.065)*fineFade)*_WaterEnergy;
    breeze*=.73+.62*a.g;
    if(_ActiveRings>.1&&d<41){
       [loop]for(int j=0;j<9;j++){
          float4 pulse=_Rings[j];float2 delta=p-pulse.xy;
          float distanceRing=length(delta);
          float x=distanceRing-(.028+pulse.z*1.37);
          if(abs(x)<.62&&pulse.w>.001){
              float ring=sin(39*x)*exp(-9*abs(x))*pulse.w*(1-smoothstep(.06,2.51,pulse.z));
              breeze+=delta/max(.001,distanceRing)*ring*.223;
          }
       }
    }
    float2 track=(p-_WakeRegion.xy)*_WakeRegion.z;
    float edge=smoothstep(.003,.082,min(min(track.x,track.y),min(1-track.x,1-track.y)));
    float2 stream=SAMPLE_TEXTURE2D_LOD(_WakeMap,sampler_WakeMap,track+(.005*small+.0034*waves),0).rg*edge*_WakeRegion.w;
    float shape=stream.x, froth=stream.y;
    float churn=saturate(shape+.96*froth);
    float2 ripple=(small*.45+waves*.34+grain*.23)*churn;
    breeze+=ripple;
    n=normalize(n+float3(breeze.x,0,breeze.y));
    float3 r=reflect(-v,n);r.y=abs(r.y)+.002;r=normalize(r);
    float glint=saturate(dot(_SunAxis.xyz,r));
    half shade=GetMainLight(TransformWorldToShadowCoord(i.w)).shadowAttenuation;
    float face=saturate(dot(n,v));
    float grazing=.021+.944*pow(1-face,4.75);
    float3 sky=lerp(_DistantHaze.rgb,_Zenith.rgb,1-exp(-r.y*3.82));
    sky+=_SummerSun.rgb*(.15*pow(glint,4)+.29*pow(glint,39));
    // Project onto the planar capture before adding the fine ripples. A
    // taper at the border reveals the matching atmosphere when looking back.
    float2 uv=i.mirror.xy/max(.0001,i.mirror.w)*.5+.5;
    float3 right=float3(UNITY_MATRIX_V[0].x,0,UNITY_MATRIX_V[0].z);
    float2 slant=float2(dot(right,n),dot(float3(v.x,0,v.z),n));
    uv+=slant*float2(.196,.331)*clamp(15/(d+3),.18,1);
    float2 margin=min(uv,1-uv);
    float weight=smoothstep(.009,.058,min(margin.x,margin.y))*step(.001,i.mirror.w)*_ReflectedWeight;
    float3 reflected=SAMPLE_TEXTURE2D(_Reflected,sampler_Reflected,saturate(uv)).rgb;
    reflected=min(reflected,2.63);
    float3 env=lerp(sky,reflected,weight);
    float depth=depthBank(p);
    float shoal=exp(-depth*2.37);
    float sunFacing=saturate(-dot(v,_SunAxis.xyz));
    float3 water=float3(.012,.066,.068)*(.08+_SolarCycle.x*.92);
    float3 clay=float3(.185,.159,.091)*(.48+a.b*.76)*(_SummerSky.rgb+_SummerSun.rgb*.54*shade);
    water=lerp(water,clay,shoal*.851);
    water+=float3(.013,.122,.091)*shade*_SummerSun.rgb*(.25+sunFacing*sunFacing)*saturate(.44+crest*10);
    float3 col=lerp(water,env,grazing);
    // Finite solar lobe remains wide enough to survive the filtered normal
    // in the distance. Sparse foam is restricted to the bank and rough caps.
    float farLobe=smoothstep(.035,.51,footprint);
    float glitter=pow(glint,lerp(2810,742,farLobe))*lerp(15.2,2.3,farLobe);
    glitter+=pow(glint,77)*.45+pow(glint,18)*.104;
    col+=_SummerSun.rgb*shade*glitter*lerp(.52,1,grazing);
    float edgeBank=saturate(1-depth*14+abs(crest)*4.1);
    float bubbles=saturate((.782-jaco)*3)*_SolarCycle.w+edgeBank*.66;
    float breaks=saturate(.54+a.r*.38+.45*waves.x+.58*small.y-.41*b.b);
    bubbles+=saturate(shape*.74+froth*.94)*breaks;
    float lace=smoothstep(.72,1.04,b.z*.55+a.r*.45+bubbles*.68)*bubbles;
    lace+=churn*(.069+.36*smoothstep(.14,.79,abs(grain.x)*2.7))*(.48+breaks);
    col=lerp(col,.58*(_SummerSky.rgb+.38*_SummerSun.rgb),lace);
    float3 fog=_DistantHaze.rgb+_SummerSun.rgb*pow(sunFacing,8)*.23;
    col=lerp(col,fog,1-exp(-d*_HazeDensity*lerp(.91,.31,grazing*weight)));
    return half4(col,1);
  }
  ENDHLSL
  }
  Pass{
    Name "DepthOnly" Tags{"LightMode"="DepthOnly"} ColorMask R
    HLSLPROGRAM
    #pragma target 4.0
    #pragma vertex VS
    #pragma fragment PS
    half PS(V i):SV_Target{BoatSpace(i.w);return i.pos.z;}
    ENDHLSL
  }
  Pass{
    Name "DepthNormals" Tags{"LightMode"="DepthNormalsOnly"}
    HLSLPROGRAM
    #pragma target 4.0
    #pragma vertex VS
    #pragma fragment PS
    half4 PS(V i):SV_Target{BoatSpace(i.w);return half4(0,1,0,0);}
    ENDHLSL
  }
 }
}
