Shader "Soratie/Workshop" {
 Properties{
  _Tint("Tint",Color)=(1,1,1,1)
  _Glow("Light",Range(0,8))=1
  _Metal("Metal",Float)=0
  _Smooth("Smooth",Float)=0
  _Surface("Pattern",Float)=0
  _Enamel("Enamel",Vector)=(1,1,1,0)
  _Splash("Bodywork",Vector)=(0,0,0,0)
  _TyreSag("Tyre deformation",Float)=0
  [HideInInspector] _HeldDepth("Near view",Float)=0
  _Size("Scale",Float)=1
  _Cull("Cull",Float)=2
 }
 SubShader{
  Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }
  Cull [_Cull]
  HLSLINCLUDE
  #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
  CBUFFER_START(UnityPerMaterial)
  half4 _Tint,_Enamel,_Splash;
  float _Glow,_Metal,_Smooth,_Surface,_Size,_Cull,_TyreSag,_HeldDepth;
  CBUFFER_END
  // Reserve a shallow range in the main camera depth buffer for items in hand.
  // Keep projection, light transport and shadow coordinates in world space.
  float4 HandsDepth(float4 p){
   #if UNITY_REVERSED_Z
    p.z=lerp(p.z,p.w,_HeldDepth);
   #else
    p.z=lerp(p.z,UNITY_NEAR_CLIP_VALUE*p.w,_HeldDepth);
   #endif
    return p;
  }
  float3 FlexContact(float3 p){
    if(_TyreSag>0){
      float3 axis=TransformWorldToObjectDir(float3(0,1,0));
      float h=dot(p,axis);
      float lift=max(0,-.301+_TyreSag*.068-h);
      float bulge=smoothstep(.18,.244,-h)*(1-smoothstep(.264,.303,-h));
      p.x+=(_TyreSag*.019*bulge+lift*.186)*clamp(p.x*19,-1,1);
      p+=axis*lift;
    }
    return p;
  }
  struct Attr{float4 pos:POSITION;float3 n:NORMAL; float4 c:COLOR; float2 uv:TEXCOORD0; float2 finish:TEXCOORD1; float2 pat:TEXCOORD2; UNITY_VERTEX_INPUT_INSTANCE_ID};
  ENDHLSL
  Pass{
   Name "Workshop"
   Tags{"LightMode"="UniversalForwardOnly"}
   HLSLPROGRAM
   #pragma target 3.5
   #pragma vertex VS
   #pragma fragment PS
   #pragma multi_compile_instancing
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
   #pragma multi_compile _ _ADDITIONAL_LIGHTS
   #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
   #pragma multi_compile_fragment _ _SHADOWS_SOFT
   #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
   #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   #include "LocalSky.hlsl"
   TEXTURE2D(_NoiseTex);SAMPLER(sampler_NoiseTex);
   float4 _SummerSky,_SummerEarth,_DistantHaze,_SummerSun;
   float _HazeDensity;
   float4x4 _CarInverse;
   float4 _ImpactScars;
   float4 _LooseWheel;
   TEXTURE2D(_Gravel);SAMPLER(sampler_Gravel);
   TEXTURE2D(_SoratieEdge);
   float4 _Precip; // rain, wet road, active time, gusts
   float4 _Zenith;
   float3 showerNormal(float2 uv){
    float2 id=floor(uv),cell=frac(uv)-.5;
    float k=frac(52.982*frac(dot(id,float2(.06711056,.00583715))));
    float age=frac(k+_Precip.z*2.77);
    float2 r=cell+.23*(frac(float2(7.13,14.2)*k)-.5);
    float d=length(r);
    return float3(r.x,0,r.y)*(saturate(1-abs(d-age*.384)*21)*sin((d-age*.384)*85)*(1-age));
   }
   float4 _MissingTyres;
   float foot(float2 d,float2 radius) {
    d/=radius;return exp2(-dot(d,d)*1.67);
   }
   // Short-range occlusion from the sill and the contact patch of each tyre.
   float chassisOcclusion(float3 worldPos){
    float3 p=mul(_CarInverse,float4(worldPos,1)).xyz;
    float factor=1;
    if(abs(p.y)<.2 && abs(p.x)<1.95 && abs(p.z)<3.18) {
     float2 b=abs(p.xz)-float2(.49,1.66);
     float body=1.0-smoothstep(-.16,.69,length(max(b,0.0)) + min(0.0,max(b.x,b.y)));
     float2 tyre=abs(p.xz)-float2(.741,1.2);
     float contact=foot(tyre,float2(.179,.272))*.85+foot(tyre,float2(.29,.49))*.15;
     contact*=1-(p.z>0?(p.x<0?_MissingTyres.x:_MissingTyres.y):(p.x<0?_MissingTyres.z:_MissingTyres.w));
     factor=lerp(1.0,(1-.78*body)*(1-.899*contact),1-smoothstep(.035,.196,abs(p.y)));
    }
    float3 loose=worldPos-_LooseWheel.xyz;
    if (_LooseWheel.w>.5 && abs(loose.y)<.43) factor*=1-.73*foot(loose.xz,float2(.216,.247));
    return factor;
   }
   struct Vary{
    float4 pos:SV_POSITION;
    float3 w:TEXCOORD0; half3 n:TEXCOORD1;
    half4 c:COLOR0;float2 uv:TEXCOORD2; half4 p:TEXCOORD3; float2 lane:TEXCOORD4;
   };
   Vary VS(Attr i){
    UNITY_SETUP_INSTANCE_ID(i);
    Vary o;
    o.w=TransformObjectToWorld(FlexContact(i.pos.xyz));
    o.pos=HandsDepth(TransformWorldToHClip(o.w));
    o.n=TransformObjectToWorldNormal(i.n);
    o.c=half4(SRGBToLinear(i.c.rgb)*_Tint.rgb,i.c.a);
    o.uv=i.uv*_Size;
    o.lane=i.finish;
    o.p=_Surface>.01 ? half4(_Metal,_Smooth,_Surface,0) : half4(i.finish+half2(_Metal,_Smooth),i.pat);
    return o;
   }
   float4 field(float2 p){return SAMPLE_TEXTURE2D(_NoiseTex,sampler_NoiseTex,p);}
   half4 PS(Vary i, FRONT_FACE_TYPE front: FRONT_FACE_SEMANTIC):SV_Target{
    float3 n=normalize(i.n)*IS_FRONT_VFACE(front,1,-1);
    float3 eye=_WorldSpaceCameraPos-i.w;
    float dist=length(eye);
    float3 v=eye/max(.001,dist);
    half3 albedo=i.c.rgb;
    float2 uv=i.uv;
    int kind=(int)round(i.p.z);
    float metal=saturate(i.p.x), smoothness=saturate(i.p.y);
    float4 grain=field(uv);
    float4 shade=field(uv*.203+0.387);
    float relief=0;
    float clearLayer=0;
    float amount=1;
    float puddle=0,moist=0;
    float3 grainNormal=0;
    if(kind==1){
     // The local horizontal axis follows the board. A warped radius forms grain contours.
     float2 xy=uv*float2(.23,1);
     float4 fibre=field(xy*float2(.15,1.75));
     float radius=length(float2(xy.x*.36-.18,xy.y*.93+.34))+.014*grain.y+.03*shade.x;
     float year=radius*96+fibre.y*.35;
     float late=(1-smoothstep(.03,.16,abs(frac(year)-.65)))*(1-smoothstep(.13,.64,fwidth(year)));
     float woodValue=fibre.y*.36+fibre.z*.14+grain.z*.14;
     float gap=smoothstep(.69,.84,fibre.x);
     amount=.67+woodValue+(.5-shade.y)*.58-late*.23-gap*.22;
     relief=amount*.0013;
     smoothness*=1.1-late*.32;
    }else if(kind==2||kind==12||kind==13){
     if(kind==12)albedo=lerp(albedo,_Enamel.rgb,_Enamel.a);
     // Old enamel. Dirt settles in fine scratches and oxidised islands.
     float4 scuff=field(uv*float2(.32,3.1));
     float stain=smoothstep(.64,.86,shade.y*.40+grain.x*.29+scuff.z*.31);
     amount=1+(grain.y-.5)*.16+(grain.z-.5)*.09;
     albedo=lerp(albedo,half3(.15,.048,.016),stain*.83);
     smoothness=saturate(smoothness+(grain.y-.5)*.25+(scuff.z-.5)*.105-stain*.6);
     metal*=1-stain;
     relief=(grain.y*.00024+scuff.z*.000035-stain*.0004);
     if(kind>=12){
      float3 car=mul(_CarInverse,float4(i.w,1)).xyz;
      float3 home=TransformWorldToObject(i.w);
      float y=car.y;
      float2 paintUV=float2(home.x*.81+home.z,home.y+home.z*.16+home.x*.27);
      float4 freckles=field(paintUV*float2(1.84,4.6));
      float tire=1-smoothstep(.31,.74,abs(abs(car.z)-1.22));
      float bodySoil=saturate(_Splash.x*1.42);
      float splash=tire*.123+(freckles.g-.5)*.284+(shade.y-.51)*.384;
      float hill=.264+bodySoil*.515+splash;
      float grit=1-smoothstep(hill-.161,hill+.17,y);
      float drops=smoothstep(.699,.83,freckles.r*.58+grain.y*.42);
      float dried=saturate(grit+drops*1.88*(1-smoothstep(.57,1.23,y)));
      float damp=saturate(_Precip.y+_Splash.y);
      float mud=saturate(bodySoil*(.061+dried*1.42))*(.75+.25*grain.g);
      float3 earth=lerp(float3(.231,.147,.082),float3(.087,.046,.016),damp)*(.63+freckles.y*.67+grain.r*.21);
      albedo=lerp(albedo,earth,mud);
      metal*=1-mud;
      smoothness=lerp(smoothness,.28+damp*.278,mud);
      relief+=mud*(freckles.y*.0013+grain.x*.0004);
      // Salt-sized exposed steel near folds in the wings and grille.
      float injury=car.z>=0?(car.x<0?_ImpactScars.x:_ImpactScars.y):(car.x<0?_ImpactScars.z:_ImpactScars.w);
      float abrasion=injury*smoothstep(1.15,1.89,abs(car.z)+abs(car.x)*.37)*smoothstep(.14,.63,abs(car.x));
      float scrape=smoothstep(.61,.716,scuff.z*.41+freckles.r*.33+grain.w*.26+abrasion*.295)*saturate(3*abrasion);
      albedo=lerp(albedo,lerp(half3(.121,.049,.029),half3(.43,.383,.346),grain.x),scrape);
      metal=lerp(metal,.76,scrape);relief-=scrape*.00066;
      clearLayer=(1-.947*mud)*(1-scrape)*lerp(.849,1.123,damp);
      if(damp>.02&&dist<7.1){
       float2 hoodUV=home.xz*112;
       float2 key=floor(hoodUV);
       float2 speck=frac(hoodUV)-.5;
       float seed=frac(52.982*frac(dot(key,float2(.06711056,.00583715))));
       speck+=float2(frac(seed*4.67),frac(seed*8.68))*.455-.226;
       float bead=(1-smoothstep(.007,.041,dot(speck,speck)))*step(.62,seed)*smoothstep(.73,.97,n.y);
       float fading=(1-smoothstep(2.13,6.26,dist))*damp;
       relief+=bead*.00127*fading;
       smoothness=lerp(smoothness,.96,saturate(.267*damp+bead*fading));
      }
     }
    }else if(kind==3){
     // Aggregate, oil and pitted concrete.
     float pebble=grain.w*.58+grain.z*.42;
     float oil=smoothstep(.62,.76,shade.x*.68+grain.y*.32);
     amount=.43+pebble*.87+grain.y*.29-oil*.18;
     relief=pebble*.0025+grain.y*.0025;
     smoothness+=oil*.22;
     if(abs(i.w.y)<.025 && max(abs(i.w.x),abs(i.w.z))<4.25 && n.y>.8){
      float2 floorUV=i.w.xz;
      float4 porous=field(floorUV*.82);
      float2 warp=.36*(porous.xy-.5)+.116*(grain.yz-.5);
      float2 p=floorUV+warp;
      float stain=foot(p-float2(-.11,1.35),float2(.53,.43))+
                  foot(p-float2(.18,.825),float2(.28,.86))+
                  .82*foot(p-float2(-1.09,-.91),float2(.281,.42))+
                  foot(p-float2(-2.73,.48),float2(.37,.27))+
                  .67*foot(p-float2(.63,-1.74),float2(.45,.19));
      float dark=smoothstep(.24,.44,stain+porous.z*.113)*.54+smoothstep(.53,.88,stain)*.25;
      float grime=saturate(.89*smoothstep(2.84,4.05,abs(p.x))+.94*smoothstep(3.01,4.12,-p.y));
      float trace=1-smoothstep(.039,.18,abs(abs(i.w.x+.06*sin(i.w.z*2.7))-.741)+porous.g*.077);
      amount*=(1-grime*.62)*(1-trace*(.054+porous.r*.168));
      albedo=lerp(albedo,albedo*half3(.22,.174,.132),dark);
      smoothness=lerp(smoothness,.72,dark*dark);
     }
    }else if(kind==4){
     // Rounded glacial fragments and dust. Tyre tracks follow the centre line
     // through the bends. Stone coordinates remain in metres at junctions.
     float2 pos=i.w.xz;
     float spaced=(i.lane.y>.01?1:0)*(1-smoothstep(1.876,2.91,abs(i.lane.x)));
     float4 g=SAMPLE_TEXTURE2D(_Gravel,sampler_Gravel,pos/2.64);
     float4 striation=field(i.lane*float2(.52,.053));
     float wobble=.088*(striation.y-.5)+.291*(shade.y-.5);
     float width=abs(i.lane.x+wobble);
     float rut=spaced*(1-smoothstep(.138,.485,abs(width-.88+striation.z*.035)));
     float furrow=spaced*(1-smoothstep(.016,.087,abs(width-.818+.05*shade.x)));
     float mid=spaced*(1-smoothstep(.086,.59,width));
     float dirt=field(pos*.0421).y;
     float4 strata=field(i.lane*float2(1.854,.0176)+float2(.74,.11));
     float band=(strata.y-.5)*spaced;
     float chunk=lerp(.96,.5,rut*.71+furrow*.28);
     amount=.936+(g.b-.5)*1.49*chunk+(grain.y-.5)*.413+(shade.y-.5)*.57;
     amount+=(dirt-.5)*.61+band*.196+rut*.055+furrow*.027-mid*.074;
     albedo=lerp(albedo,albedo*half3(.58,.623,.72),g.a*chunk*.79);
     albedo*=lerp(1,half3(.83,.784,.64),saturate((shade.x-.51)*2.3));
     relief=grain.w*.003+grain.y*.011+shade.y*.024;
     grainNormal=float3(g.r-.5,0,g.g-.5)*1.64*chunk;
     moist=_Precip.y;
     float pool=(shade.y*.76+grain.y*.13+dirt*.54+rut*.25+band*.12);
     puddle=smoothstep(.77,.94,pool-.65*(1-moist))*smoothstep(.37,.89,moist);
     puddle*=smoothstep(.915,.987,n.y);
     amount*=1-moist*(.401+.237*shade.x+.077*furrow);
     smoothness=lerp(smoothness,lerp(.415,.718,rut*.74+grain.x*.26),moist);
     smoothness=lerp(smoothness,.956,puddle);
     grainNormal*=1-puddle*.961;
     relief*=1-puddle*.98;
     if(_Precip.x>.03&&dist<26)
        grainNormal+=showerNormal(pos*2.953)*puddle*_Precip.x*(1-smoothstep(7,26,dist));
    }else if(kind==5){
     // Forest floor.
     float patch=field(uv*.081).y;
     amount=.4+grain.z*.31+grain.w*.35+grain.x*.49+(.5-shade.y)*.68;
     albedo=lerp(albedo,albedo*half3(1.7,1.13,.74),smoothstep(.42,.69,patch));
     relief=grain.y*.019+grain.w*.009;
     amount*=1-.351*_Precip.y;
     smoothness+=_Precip.y*.113;
    }else if(kind==6){
     // Brushed iron and chrome.
     float4 streak=field(uv*float2(.12,4));
     smoothness=saturate(smoothness+(shade.y-.5)*.14+(streak.z-.5)*.25);
     amount=.92+grain.z*.16;
     relief=streak.y*.00012;
    }else if(kind==7){
     amount=.62+grain.z*.49+grain.y*.29;
     relief=grain.z*.00065;
    }else if(kind==8){
     // Ageing bark.
     float4 bark=field(uv*float2(.5,2.2));
     amount=.4+grain.y*.85+bark.z*.4-bark.x*.22;
     relief=bark.y*.014;
    }
    if(kind==14){
     float3 a=TransformWorldToObject(i.w);
     float2 coat=a.zy*.334+float2(a.x*.112,.219*a.x)+.157;
     float w=field(coat).y*.68+.19*field(coat*2.43).x+.13*field(coat*.442).z;
     w+=.096*cos(a.z*7.3-a.y*4.2)+.064*sin(4.4*a.y+1.2*a.z);
     w+=.201*(1-smoothstep(.58,.818,a.y));
     albedo=lerp(albedo,half3(.866,.787,.64),smoothstep(.566,.588,w));
     float4 fibre=field(coat*float2(1.3,12.3));
     amount=.68+grain.y*.214+.34*fibre.g+.104*grain.w;
     relief=fibre.z*.00067;
    }
    if(kind==10){
     // Knuckle wear and etched grain on the work gloves.
     float crease=1-smoothstep(.016,.11,abs(grain.y-.45)+.13*shade.w);
     float worn=smoothstep(.53,.76,shade.x+grain.z*.154);
     albedo=lerp(albedo,albedo*half3(.49,.455,.421),worn*.71);
     amount=.745+.29*grain.y+.119*grain.w+.114*grain.z-crease*.109;
     relief=.000169*grain.y+.000131*grain.w-.000095*crease;
     smoothness+=worn*.058;
    }else if(kind==11){
     float2 thread=uv*137;
     float weave=sin((thread.x+thread.y)*6.283)*.087*(1-saturate(fwidth(thread.x)));
     amount=.48+grain.y*.54+grain.z*.27+grain.w*.22+weave;
     relief=weave*.00045+grain.w*.00021;
    }
    albedo*=max(.12,amount);
    // The carrier meshes cross under the terrain at different angles. Give
    // both sides the same band of fines, exposed humus and creeping turf.
    if(kind==4||kind==5){
     float2 earth=i.w.xz;
     float edgeField=SAMPLE_TEXTURE2D(_SoratieEdge,sampler_Gravel,.5+earth/1536.0).r;
     float onRoad=kind==4;
     float edge=(.5-edgeField)*3.22;
     if(edgeField>.001 && (edgeField<.999 || kind==5)){
      float4 g0=field(earth*.2381+.419);
      float4 g1=field(earth*.9536+.112);
      float4 g2=SAMPLE_TEXTURE2D(_Gravel,sampler_Gravel,earth/2.64);
      float h=edge+(g0.r-.5)*.77+(g0.g-.5)*.419+(g1.w-.5)*.26+(g1.z-.5)*.38;
      float jagged=h*1.138+(g1.g-.5)*.68-(g2.b-.5)*.23;
      float grass=smoothstep(.03,.47,jagged);
      float scrub=smoothstep(-.376,.194,jagged+.786*(g1.r-.49));
      float fines=lerp(1,.34,grass)*g2.a;
      float4 loam=field(earth*.039);
      float dried=smoothstep(.367,.653,loam.r*.584+g0.g*.416);
      half3 dryClay=lerp(half3(.328,.227,.134),half3(.241,.198,.128),dried);
      half3 peat=lerp(half3(.125,.087,.041),half3(.254,.184,.069),g0.g);
      half3 turf=lerp(half3(.052,.087,.019),half3(.199,.196,.044),dried);
      half3 baseEarth=lerp(dryClay,peat,scrub);
      baseEarth=lerp(baseEarth,turf,grass);
      float mixWeight=lerp(1-smoothstep(.438,1.467,edge),smoothstep(-.963,-.21,edge),onRoad);
      float speckle=.933+(g2.b-.5)*1.19+(g1.g-.5)*.58+(g0.g-.5)*.526+(g1.z-.5)*.31;
      baseEarth*=lerp(1,half3(.558,.578,.716),fines*.815);
      baseEarth*=max(.214,speckle)*(1-.486*_Precip.y);
      albedo=lerp(albedo,baseEarth,mixWeight);
      float soilHeight=g0.r*.024+g1.g*.009+g1.b*.006+g2.b*.009;
      relief=lerp(relief,soilHeight,mixWeight);
      grainNormal=lerp(grainNormal,float3(g2.r-.5,0,g2.g-.5)*(1.42-.686*grass),mixWeight);
      smoothness=lerp(smoothness,.186+.174*_Precip.y,mixWeight);
      puddle*=1-mixWeight;
      moist*=1-mixWeight;
     }
    }
    float3 dx=ddx(i.w),dy=ddy(i.w);
    float3 r1=cross(dy,n),r2=cross(n,dx);
    float determinant=dot(dx,r1);
    float3 grad=(r1*ddx(relief)+r2*ddy(relief))*sign(determinant);
    n=normalize(n-grad/max(max(abs(determinant),.000000001),length(grad)*2.7));
    n=normalize(n+grainNormal);
    InputData d=(InputData)0;
    d.positionWS=i.w;
    d.normalWS=n;
    d.viewDirectionWS=v;
    d.shadowCoord=TransformWorldToShadowCoord(i.w);
    d.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.pos);
    d.bakedGI=lerp(_SummerEarth.xyz,_SummerSky.xyz,n.y*.5+.5)*i.c.a;
    d.shadowMask=half4(1,1,1,1);
    SurfaceData sd=(SurfaceData)0;
    sd.albedo=albedo;
    sd.alpha=1;
    sd.occlusion=1;
    sd.emission=albedo*i.p.w*_Glow;
    sd.metallic=metal;
    sd.smoothness=smoothness;
    sd.normalTS=half3(0,0,1);
    half3 rgb=UniversalFragmentPBR(d,sd).rgb;
    if(_MirrorPos.w>.0&&dist<32&&(clearLayer>.016||(kind==6&&smoothness>.52))){
     float3 surfacePos=mul(_CarInverse,float4(i.w,1)).xyz;
     float atCar=1-smoothstep(2.36,2.8,length(surfacePos));
     if(atCar>0){
      float trim=kind==6;
      float fresnel=pow(1-saturate(dot(n,v)),4);
      float mip=trim?lerp(3.4,.283,saturate((smoothness-.52)*2.35)):lerp(1.91,.381,smoothstep(.38,.92,smoothness));
      half3 sky=EnamelSky(i.w,reflect(-v,n),mip);
      float pin=trim?(.119+.358*smoothness):clearLayer*(.087+.449*fresnel);
      pin*=atCar*_MirrorPos.w*(1-smoothstep(14,32,dist));
      rgb=rgb*(1-pin*.669)+sky*lerp(1,albedo,.44*trim)*pin;
     }
    }
    if(kind==4 && moist>.015){
     float3 skyRay=reflect(-v,n);
     half3 wetSky=lerp(_DistantHaze.rgb,_Zenith.rgb,smoothstep(.04,.56,skyRay.y));
     float sheen=.047+.688*pow(1-saturate(dot(n,v)),4);
     rgb=lerp(rgb,wetSky,sheen*(.09*moist+.847*puddle)*smoothstep(-.032,.078,skyRay.y));
    }
    if(kind>=3 && kind<=5 && n.y>.35)rgb*=chassisOcclusion(i.w);
    float veil=1-exp(-max(0,dist-14)*_HazeDensity);
    half3 haze=_DistantHaze.rgb+_SummerSun.rgb*pow(saturate(dot(-v,_MainLightPosition.xyz)),8)*.23;
    return half4(lerp(rgb,haze,veil),1);
   }
   ENDHLSL
  }
  Pass{
   Name "ShadowCaster" Tags{"LightMode"="ShadowCaster"}
   ZWrite On ZTest LEqual ColorMask 0
   HLSLPROGRAM
   #pragma vertex VS
   #pragma fragment PS
   #pragma multi_compile_instancing
   #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
   float3 _LightDirection,_LightPosition;
   float4 VS(Attr i):SV_POSITION{
    UNITY_SETUP_INSTANCE_ID(i);
    float3 pos=TransformObjectToWorld(FlexContact(i.pos.xyz));
    float3 dir=_LightDirection;
    #if _CASTING_PUNCTUAL_LIGHT_SHADOW
    dir=normalize(_LightPosition-pos);
    #endif
    float4 clipPos=TransformWorldToHClip(ApplyShadowBias(pos,TransformObjectToWorldNormal(i.n),dir));
    return ApplyShadowClamping(clipPos);
   }
   half4 PS():SV_Target{return 0;}
   ENDHLSL
  }
  Pass{
   Name "DepthOnly" Tags{"LightMode"="DepthOnly"} ColorMask R ZWrite On
   HLSLPROGRAM
   #pragma vertex VS
   #pragma fragment PS
   #pragma multi_compile_instancing
   float4 VS(Attr i):SV_POSITION{UNITY_SETUP_INSTANCE_ID(i);return HandsDepth(TransformObjectToHClip(FlexContact(i.pos.xyz)));}
   half PS(float4 pos:SV_POSITION):SV_Target{return pos.z;}
   ENDHLSL
  }
  Pass{
   Name "DepthNormals" Tags{"LightMode"="DepthNormalsOnly"} ZWrite On
   HLSLPROGRAM
   #pragma vertex VS
   #pragma fragment PS
   #pragma multi_compile_instancing
   struct V{float4 p:SV_POSITION;half3 n:TEXCOORD0;};
   V VS(Attr i){UNITY_SETUP_INSTANCE_ID(i); V o; o.p=HandsDepth(TransformObjectToHClip(FlexContact(i.pos.xyz)));o.n=TransformObjectToWorldNormal(i.n);return o;}
   half4 PS(V i):SV_Target{return half4(normalize(i.n),0);}
   ENDHLSL
  }
 }
}
