Shader "Soratie/Glass" {
 Properties{_Color("Glass",Color)=(.16,.31,.34,.13)}
 SubShader{
 Tags{"Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline"}
 Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
 Pass{
 HLSLPROGRAM
 #pragma target 3.5
 #pragma vertex VS
 #pragma fragment PS
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
 #include "LocalSky.hlsl"
 float4 _DistantHaze,_SummerSun,_SunAxis,_Zenith,_GlassLoad,_GlassFlow;
 float4x4 _CarInverse,_CoachInverse;
 float4 _CoachRain;
 half4 _Color;
 struct V{float4 pos:SV_POSITION;float3 n:NORMAL;float3 w:TEXCOORD0;};
 V VS(float4 pos:POSITION,float3 n:NORMAL){
    V o;o.pos=TransformObjectToHClip(pos.xyz);
    o.n=TransformObjectToWorldNormal(n);o.w=TransformObjectToWorld(pos.xyz);return o;
 }
 float3 beadRandom(float2 p){
    float3 p3=frac(float3(p.xyx)*float3(.1031,.1030,.0973));
    p3+=dot(p3,p3.yzx+33.33);
    return frac((p3.xxy+p3.yzz)*p3.zyx);
 }
 // For a point on the plane, solve the instants within a cycle when the
 // offset rubber strip crossed it in either direction. Retain water outside.
 float blade(float2 p){
    float r=max(.0001,length(p));
    float angle=atan2(p.y,-p.x)-asin(saturate(.067/r));
    float inBlade=smoothstep(.107,.119,r)*(1-smoothstep(.516,.527,r))*
        smoothstep(-.013,.009,angle)*(1-smoothstep(1.77,1.79,angle));
    float k=acos(clamp(1-angle/.890118,-1,1))*.15915494;
    float since=min(frac(_GlassLoad.y-k),frac(_GlassLoad.y+k))/.91+_GlassLoad.z;
    float dirt=.035+.026*sin(1031*r)+.018*sin(621*r);
    float wetBack=dirt+saturate(since*(_GlassFlow.z*.477+.025))*saturate(_GlassFlow.z*4.81);
    return lerp(1,saturate(wetBack),inBlade);
 }
 // XY refractive slope, Z meniscus coverage, W highlight.
 float4 beads(float2 uv,float water,float cols,float salt,float anim){
    float2 cell=uv*cols+salt;
    float2 id=floor(cell);
    float3 hash=beadRandom(id);
    float2 p=frac(cell)-.5;
    float life=frac(hash.x+_GlassFlow.x*(.21+hash.z*.22)*anim);
    float size=(.094+.271*hash.z*hash.z)*lerp(.32,1,saturate(life*3.4));
    p-=(hash.xy-.5)*(.88-2*size);
    p.y+=(life-.5)*.16*anim;
    p.x+=p.y*p.y*(hash.x-.5)*1.7;
    p.y*=.907;
    float2 local=p/max(size,.016);
    float d=dot(local,local);
    float visible=saturate(7*(water-hash.y*.936))*smoothstep(0,.087,life)*(1-smoothstep(.91,1,life));
    float cover=(1-smoothstep(.72,1.18,d))*visible;
    float gleam=saturate(1-length(local-float2(-.294,-.46))*2.87)+.31*saturate(1-abs(d-.71)*4.1);
    return float4(local*cover,cover,cover*gleam);
 }
 float4 runnel(float2 p,float water){
    float2 cell=p*float2(31,5.2);
    float band=floor(cell.x);
    float3 h=beadRandom(float2(band,33));
    cell.y+=_GlassFlow.y*(3+2*h.y)+h.x;
    float y=frac(cell.y)-.5;
    float x=frac(cell.x)-.5+(h.z-.5)*.41;
    x+=.06*sin(51*p.y+17*h.x)+.019*sin(163*p.y+41*h.y);
    float2 relative=float2(x*6.26,y*23);
    float core=length(relative);
    float tail=abs(x)*(12+118*y);
    float amount=saturate((water-.368-h.x*.554)*7);
    float tip=(1-smoothstep(.71,1.18,core))*amount;
    float trail=smoothstep(.02,.06,y)*(1-smoothstep(.21,.46,y))*(1-smoothstep(.21,.92,tail))*amount;
    return float4(relative*tip+float2(x*5*trail,0),tip+.62*trail,.56*tip*saturate(-relative.y)+.19*trail);
 }
 half4 PS(V i):SV_TARGET{
   float3 eye=normalize(_WorldSpaceCameraPos-i.w);
   float3 n=normalize(i.n);
   float f=pow(1-saturate(abs(dot(eye,n))),3);
   float3 d=reflect(-eye,n);
   half3 env=lerp(_DistantHaze.rgb*.17,_Zenith.rgb,smoothstep(-.16,.36,d.y));
   env+=_SummerSun.rgb*pow(saturate(dot(d,_SunAxis.xyz)),140)*4;
   half4 pane=half4(lerp(_Color.rgb,env,.3+.66*f), saturate(_Color.a+f*.56));
   float3 bodyPos=mul(_CarInverse,float4(i.w,1)).xyz;
   if(_MirrorPos.w>0&&abs(bodyPos.x)<.936&&abs(bodyPos.z)<2.109&&bodyPos.y<1.71){
     float cabin=1-_MirrorChoice.y;
     float outside=cabin*smoothstep(1.03,1.914,distance(_WorldSpaceCameraPos,_MirrorPos.xyz));
     half3 silver=EnamelSky(i.w,d,.54+.468*_GlassLoad.x);
     float facing=dot(eye,n);
     env=lerp(env,silver,_MirrorPos.w*outside);
     pane.rgb=lerp(pane.rgb,env*half3(.826,.977,1.013)+half3(.009,.026,.026),_MirrorPos.w*outside*.917);
     pane.a=lerp(pane.a,.231+.526*f,_MirrorPos.w*outside);
   }
   if(max(_GlassLoad.x,_CoachRain.x)<.002||dot(eye,n)>.0)return pane;
   float3 c=mul(_CoachInverse,float4(i.w,1)).xyz;
   bool busPane=abs(c.x)<1.187&&abs(c.z)<3.465&&c.y>1.05&&c.y<2.207;
   if(busPane&&distance(_WorldSpaceCameraPos,i.w)>8)return pane;
   float3 p=mul(_CarInverse,float4(i.w,1)).xyz;
   if(!busPane&&(abs(p.x)>.79||p.y<.852||p.y>1.343||p.z< -1.59||p.z>.755))return pane;
   float side=abs(p.x)>.599&&abs(p.z)<.44;
   float frontGlass=abs(p.z-.723+1.04895*(p.y-.889))<.017;
   float2 uv=frontGlass?float2(p.x,(p.y-.902)*1.449):
                 (side?float2(p.z,p.y):float2(p.x,p.y*1.682));
   float wet=_GlassLoad.x;
   if(busPane){
      wet=_CoachRain.x*.784;
      side=abs(c.x)>1.058;
      uv=side?c.zy:c.xy;
      if(c.z>3.11&&!side){
        float2 arm=float2(c.x-(c.x<0?-.891:.133),(c.y-1.182)*1.011);
        float r=length(arm);
        float phi=atan2(arm.y,arm.x)-asin(saturate(.062/max(.001,r)));
        if(r>.079&&r<.841&&phi>0&&phi<1.458){
           float stepAt=acos(clamp(1-phi/.72955,-1,1))*.159155;
           float since=min(frac(_CoachRain.y-stepAt),frac(_CoachRain.y+stepAt))/.744+_CoachRain.z;
           wet*=saturate(.06+.034*sin(714*r)+since*_CoachRain.w*.529);
        }
      }
   }
   else if(frontGlass)wet*=min(blade(uv-float2(-.147,0)),blade(uv-float2(.507,0)));
   else wet*=.764;
   float4 big=beads(uv,wet,side?76:59,11.47,1);
   float4 small=beads(uv,wet,side?151:126,19.75,.41);
   float4 film=runnel(uv,wet);
   float4 water=big+small*float4(.51,.51,.76,.61)+film;
   if(water.z<.004)return pane;
   half daylight=.028+.97*_GlassLoad.w;
   float2 screen=GetNormalizedScreenSpaceUV(i.pos);
   half3 bent=lerp(_DistantHaze.rgb,_Zenith.rgb,water.y*.51+.5);
   if(_GlassFlow.w>.5){
       float2 delta=water.xy*float2(.009,.018);
       bent=SampleSceneColor(clamp(screen+delta,.001,.999));
   }
   half3 wetColor=bent*(.65+.19*water.y)+env*.084+daylight*water.w*.331;
   return lerp(pane,half4(wetColor,.869),saturate(water.z));
 }
 ENDHLSL
 }
 }
}
