Shader "Soratie/Foliage" {
 SubShader {
  Tags{"RenderType"="TransparentCutout" "Queue"="AlphaTest" "RenderPipeline"="UniversalPipeline"}
  Cull Off
  HLSLINCLUDE
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   TEXTURE2D(_Tuohi);SAMPLER(sampler_Tuohi);
   TEXTURE2D(_Leaves);SAMPLER(sampler_Leaves);
   TEXTURE2D(_NoiseTex);SAMPLER(sampler_NoiseTex);
   float4 _SummerSky,_SummerEarth,_DistantHaze,_SummerSun;
   float _HazeDensity;
   struct A{float4 p:POSITION;float3 n:NORMAL;float4 c:COLOR;float2 uv:TEXCOORD0;float2 pattern:TEXCOORD2;UNITY_VERTEX_INPUT_INSTANCE_ID};
   struct V{float4 pos:SV_POSITION;float3 w:TEXCOORD0;float3 n:TEXCOORD1;half4 c:COLOR;float2 uv:TEXCOORD2;float3 leaf:TEXCOORD3;float4 local:TEXCOORD4;};
   V VS(A i){
    UNITY_SETUP_INSTANCE_ID(i);
    V o;
    o.w=TransformObjectToWorld(i.p.xyz);
    o.n=TransformObjectToWorldNormal(i.n);
    float card=step(8.8,i.pattern.x);
    float2 org=TransformObjectToWorld(float3(0,0,0)).xz;
    float rand=frac(sin(dot(org,float2(.775,1.93)))*4437.34);
    float amp=saturate(i.p.y*.96)*.041+saturate(i.p.y*.07)*.18;
    float bend=sin(dot(o.w.xz,float2(.47,.53))+_Time.y*2.68)*.65+sin(_Time.y*4.7+o.w.z*.96)*.35;
    o.w.x+=bend*amp*card;
    o.w.z+=amp*.27*bend*card;
    o.c=i.c;o.uv=i.uv;o.local=float4(i.p.xyz,i.pattern.x);
    o.leaf=float3(card,rand,saturate(i.p.y*1.45));
    o.pos=TransformWorldToHClip(o.w);
    return o;
   }
   half4 Crown(V i){
    half4 tex=SAMPLE_TEXTURE2D(_Leaves,sampler_Leaves,i.uv);
    clip(lerp(1,tex.a,i.leaf.x)-.39);
    float nearFade=smoothstep(.32,1.05,distance(i.w,_WorldSpaceCameraPos));
    float pixel=frac(52.982f*frac(dot(floor(i.pos.xy),float2(.06711056,.00583715))));
    clip(lerp(1,nearFade,i.leaf.x)-max(.00001,pixel));
    return tex;
   }
  ENDHLSL
  Pass{
   Tags{"LightMode"="UniversalForwardOnly"}
   AlphaToMask On
   HLSLPROGRAM
   #pragma target 3.5
   #pragma vertex VS
   #pragma fragment PS
   #pragma multi_compile_instancing
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
   #pragma multi_compile_fragment _ _SHADOWS_SOFT
   half4 PS(V i, FRONT_FACE_TYPE front:FRONT_FACE_SEMANTIC):SV_TARGET{
    half4 mask=Crown(i);
    float3 n=normalize(i.n)*IS_FRONT_VFACE(front,1,-1);
    float3 v=normalize(_WorldSpaceCameraPos-i.w);
    float dist=distance(_WorldSpaceCameraPos,i.w);
    float card=i.leaf.x;
    Light sun=GetMainLight(TransformWorldToShadowCoord(i.w));
    half3 base=SRGBToLinear(i.c.rgb);
    if(card>.5){
      base*=mask.rgb*lerp(half3(.74,.94,.84),half3(1.34,1.04,.73),i.leaf.y);
      base*=.51+.68*i.leaf.z;
    }else if(i.local.w>7.5){
      float y=i.local.y;
      float2 r=i.local.xz-float2(.13*sin(y*.41)+y*.019,.06*sin(y*.72));
      float2 uv=float2(atan2(r.x,r.y+.00001)*.15915494,y*.312);
      uv+=float2(i.leaf.y*.97,i.leaf.y*6.83);
      // Derive the angular footprint analytically across the wrap seam.
      float2 along=float2(r.y,-r.x)*(.15915494/max(.0001,dot(r,r)));
      float2 gx=float2(dot(along,ddx(r)),ddx(uv.y));
      float2 gy=float2(dot(along,ddy(r)),ddy(uv.y));
      float4 b=SAMPLE_TEXTURE2D_GRAD(_Tuohi,sampler_Tuohi,uv,gx,gy);
      float silver=step(.72,i.c.r);
      float moss=saturate(.82-y*1.66+(b.b-.5)*.76);
      float damaged=saturate((.56-y*.6)-b.b*.49);
      float wood=lerp(.28+1.38*b.b,.064+1.48*b.r*b.r+max(0,b.r-.346)*.41,silver);
      base=lerp(base*wood,float3(.074,.057,.035)*(.45+b.b),damaged);
      base=lerp(base,half3(.076,.086,.026)*(.65+b.g),moss*.83);
      base*=lerp(.56,1.0,smoothstep(-.13,.49,y));
      if(dist<21){
        float4 bu=SAMPLE_TEXTURE2D_GRAD(_Tuohi,sampler_Tuohi,uv+float2(.002604,0),gx,gy);
        float4 bv=SAMPLE_TEXTURE2D_GRAD(_Tuohi,sampler_Tuohi,uv+float2(0,.0009765),gx,gy);
        float2 dh=lerp(float2(bu.a,bv.a)-b.a,float2(bu.g,bv.g)-b.g,silver);
        float3 t=normalize(cross(float3(0,1,0),n)+float3(.00001,0,0));
        n=normalize(n-(t*dh.x+cross(n,t)*dh.y)*lerp(1.26,1.78,silver)*(1-smoothstep(9,21,dist)));
      }
    }else{
      float4 field=SAMPLE_TEXTURE2D(_NoiseTex,sampler_NoiseTex,i.uv*float2(1.3,.43));
      float split=smoothstep(.66,.8,field.x*.59+field.w*.41);
      base*=.76+field.y*.45+field.w*.14-split*.67;
    }
    float direct=lerp(saturate(dot(n,sun.direction)),.38+.42*abs(dot(n,sun.direction)),card);
    half3 ambient=lerp(_SummerEarth.rgb,_SummerSky.rgb,card>.5?.67:n.y*.5+.5);
    half3 lit=base*(ambient+sun.color*sun.shadowAttenuation*direct*.79);
    lit+=base*sun.color*sun.shadowAttenuation*pow(saturate(dot(-v,sun.direction)),5)*card*.95;
    float veil=1-exp(-max(0,dist-14)*_HazeDensity);
    half3 haze=_DistantHaze.rgb+_SummerSun.rgb*pow(saturate(dot(-v,sun.direction)),8)*.23;
    return half4(lerp(lit,haze,veil),lerp(1,saturate(mask.a*1.36),card));
   }
   ENDHLSL
  }
  Pass{
   Name "ShadowCaster" Tags{"LightMode"="ShadowCaster"} ColorMask 0 ZWrite On
   HLSLPROGRAM
   #pragma vertex VS
   #pragma fragment PS
   #pragma multi_compile_instancing
   half4 PS(V i):SV_TARGET{Crown(i);return 0;}
   ENDHLSL
  }
  Pass{
   Name "DepthOnly" Tags{"LightMode"="DepthOnly"} ColorMask R ZWrite On
   HLSLPROGRAM
   #pragma vertex VS
   #pragma fragment PS
   #pragma multi_compile_instancing
   half PS(V i):SV_TARGET{Crown(i);return i.pos.z;}
   ENDHLSL
  }
  Pass{
   Name "DepthNormals" Tags{"LightMode"="DepthNormalsOnly"} ZWrite On
   HLSLPROGRAM
   #pragma vertex VS
   #pragma fragment PS
   #pragma multi_compile_instancing
   half4 PS(V i):SV_TARGET{Crown(i);return half4(normalize(i.n),0);}
   ENDHLSL
  }
 }
}
