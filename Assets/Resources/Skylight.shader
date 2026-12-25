Shader "Soratie/Skylight" {
 SubShader{
 Tags{"Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline"}
 Cull Off ZWrite Off
 Pass{
 HLSLPROGRAM
 #pragma target 4.0
 #pragma vertex VS
 #pragma fragment PS
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 TEXTURE2D(_NoiseTex); SAMPLER(sampler_NoiseTex);
 TEXTURE3D(_Cumulus); SAMPLER(sampler_Cumulus);
 float4 _DistantHaze,_SummerSun,_SunAxis,_Zenith,_SolarCycle;
 float4 _SkyCrack;
 float _Clouds,_Night,_VolumeClouds,_CloudClock;
 struct V{float4 pos:SV_POSITION;float3 ray:TEXCOORD0;};
 V VS(float4 pos:POSITION){V o;o.pos=TransformObjectToHClip(pos.xyz);o.ray=pos.xyz;return o;}
 float n2(float2 uv){return SAMPLE_TEXTURE2D(_NoiseTex,sampler_NoiseTex,uv).y;}
 float stars(float3 v){
    float3 p=v*183;
    float3 b=floor(p);
    float3 q=frac(b*float3(.2371,.1538,.3719));
    q+=dot(q,q.yzx+19.19);
    float f=frac((q.x+q.z)*q.y);
    float3 d=frac(p)-.5;
    return pow(saturate(1-dot(d,d)*8.91),3)*smoothstep(.996,1,f);
 }
 float4 field(float3 p,float mip){
    return SAMPLE_TEXTURE3D_LOD(_Cumulus,sampler_Cumulus,p,mip);
 }
 float heightMask(float r){return smoothstep(-.04,.19,r)*(1-smoothstep(.52,.99,r));}
 float body(float4 f){return f.r+(f.g-.48)*.26+(f.a-.493)*.197+(f.b-.5)*.072+_Clouds*.354-.587;}
 half4 PS(V i):SV_TARGET{
   float3 v=normalize(i.ray);
   float h=saturate(v.y);
   float3 S=_SunAxis.xyz;
   float mu=saturate(dot(v,S));
   float3 sun=_SummerSun.rgb;
   float day=_SolarCycle.x, gold=_SolarCycle.y, dusk=_SolarCycle.z, rain=_SolarCycle.w;
   float3 horizon=_DistantHaze.rgb;
   float facing=saturate(dot(normalize(float3(v.x,.001,v.z)),normalize(float3(S.x,.001,S.z))));
   horizon+=float3(.57,.204,.054)*pow(facing,5)*dusk*(1-_Clouds);
   float3 rgb=lerp(horizon,_Zenith.rgb,1-exp(-h*3.82));
   rgb+=sun*(.146*pow(mu,4)+.41*pow(mu,36)+1.34*pow(mu,373)+5.73*pow(mu,3300));
   rgb+=float3(.316,.129,.109)*dusk*pow(facing,3.6)*exp(-h*6.2);
   float disk=smoothstep(.999945,.999974,mu);
   rgb+=sun*disk*29;
   if(_Night>0){
      float3 lunar=normalize(float3(-.54,.39,.78));
      float a=dot(v,lunar);
      float moon=smoothstep(.999906,.999948,a);
      moon*=.24+.76*smoothstep(-.006,.003,v.x-lunar.x+v.y-lunar.y);
      rgb+=_Night*(float3(.63,.76,1)*(.17*pow(saturate(a),440)+moon*1.75)+stars(v)*smoothstep(.15,.55,h)*.584);
   }
   // Wind shears the fine cirrus layer above the separately lit cumulus.
   float2 uv=mul(float2x2(.117,.067,-.042,.051),v.xz)/(h+.055)+_CloudClock*float2(.00051,.00021);
   float thin=.48*n2(uv)+.31*n2(uv*1.99)+.21*n2(uv*4.13);
   float thinCover=smoothstep(.536,.675,thin)*smoothstep(.023,.23,h);
   rgb=lerp(rgb,horizon*.86+sun*(.13+.51*pow(mu,7)),thinCover*.28*(1-.96*disk));
   if(h<.008||_VolumeClouds<.5)return half4(rgb,1);
   // Traverse a thin atmospheric shell in adaptive horizontal strata. The height
   // term closes the tops and breaks the regularity of the cloud base.
   float cosH=sqrt(h*h+.0098);
   float jitter=frac(52.982f*frac(dot(i.pos.xy,float2(.06711056,.00583715))));
   int count=h<.21?24:17;
   float stepSize=.54/(count*cosH);
   float3 shift=float3(.347,.059,.292)+_CloudClock*float3(.000634,0,-.000196)*(1+rain*1.5);
   float3 vStep=float3(v.x*.171,cosH*.271,v.z*.171);
   float3 offset=shift+vStep*(.82/cosH);
   float3 shadeDir=float3(S.x*.171,S.y*.271,S.z*.171);
   float3 accum=0;
   float visibility=1;
   float mie=pow(mu,11);
   float mip=saturate(.299-h)*5.82;
   float stratus=SAMPLE_TEXTURE2D(_NoiseTex,sampler_NoiseTex,uv*.87+_CloudClock*.00004).g;
   float variation=(thin-.49)*.257+(stratus-.47)*.084;
   float3 underside=lerp(float3(.03,.044,.077),float3(.239,.299,.431),day);
   underside=lerp(underside,horizon*.52,.46*dusk);
   underside*=1-.56*rain;
   float3 ambient=lerp(horizon*.55,_Zenith.rgb*.54+horizon*.39,day);
   float3 warm=lerp(float3(.0,.0,.0),float3(1.08,.388,.169),dusk)*(1-_Clouds);
   [loop]for(int j=0;j<count;j++){
      float t=j+lerp(.5,jitter,.76);
      float s=t/count;
      float3 sampleAt=offset+vStep*(stepSize*t);
      float4 f=field(sampleAt,mip);
      float vertical=heightMask(s+.099*(f.b-.5));
      float4 fine=field(sampleAt*3.76+float3(.12,-.21,.78),mip+.23);
      float shape=body(f)+variation+(fine.r-.48)*.205+(fine.g-.49)*.238+(fine.a-.5)*.093;
      float density=saturate((shape-(1-vertical)*.324-.018)*5.9)*vertical;
      if(density>.001){
         float4 f1=field(sampleAt+shadeDir*.149,mip+.33);
         float dFar=body(field(sampleAt+shadeDir*.367,mip+1.28));
         float up=heightMask(s+.272*S.y);
         float cover=max(0,body(f1))*up*5.7+max(0,dFar)*2.28*heightMask(s+.69*S.y);
         float direct=exp(-cover*(1.56+gold))*(.74+.48*fine.g+.36*variation);
         float alpha=1-exp(-density*stepSize*13.6);
         float edge=.48*pow(mu,63)*pow(1-density,2);
         float3 light=lerp(underside,ambient,.21+.71*s)+sun*(.055+direct*(.54+.68*mie+edge*4.3));
         light+=warm*(.083+.46*direct);
         accum+=light*alpha*visibility;
         visibility*=1-alpha;
         if(visibility<.005)break;
      }
   }
   float fade=smoothstep(.017,.146,h)*lerp(.64,1,smoothstep(.072,.318,h));
   float3 clouds=rgb*visibility+accum+horizon*.11*(1-visibility)*(1-rain);
   rgb=lerp(rgb,clouds,fade);
   rgb+=sun*disk*.67;
   if(_SkyCrack.w>.001){
      float peak=pow(saturate(dot(v,_SkyCrack.xyz)),7);
      rgb+=_SkyCrack.w*float3(.62,.748,1.154)*(.42+peak*3.21)*(1-visibility*.718);
   }
   return half4(rgb,1);
 }
 ENDHLSL
 }
 }
}
