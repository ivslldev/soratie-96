Shader "Soratie/Pelto" {
 Properties {
  _Bends("Foot and wheel pressure",2D)="black"{}
  _Plot("Resolution",Vector)=(1,1,1,0)
  _Location("Local coordinates",Vector)=(0,0,1,0)
  _Hue("Foliage",Color)=(1,1,1,1)
 }
 SubShader {
  Tags{"RenderType"="TransparentCutout" "Queue"="AlphaTest" "RenderPipeline"="UniversalPipeline"}
  Cull Off
  HLSLINCLUDE
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   CBUFFER_START(UnityPerMaterial)
    float4 _Location,_Plot;
    half4 _Hue;
   CBUFFER_END
   TEXTURE2D(_Ruis);SAMPLER(sampler_Ruis);
   TEXTURE2D(_NoiseTex);SAMPLER(sampler_NoiseTex);
   TEXTURE2D(_Bends);SAMPLER(sampler_Bends);
   float4 _SummerSky,_SummerEarth,_DistantHaze,_SummerSun,_Precip;
   float _HazeDensity;
   struct A{float4 p:POSITION;float2 uv:TEXCOORD0;float2 mode:TEXCOORD1;UNITY_VERTEX_INPUT_INSTANCE_ID};
   struct V{float4 pos:SV_POSITION;float3 w:TEXCOORD0;float2 uv:TEXCOORD1;float4 color:TEXCOORD2;float2 local:TEXCOORD3;};
   float2 Place(float2 x){
    float2 from=x-_Location.xy;
    return float2(dot(from,_Location.zw*float2(1,-1)),dot(from.yx,_Location.zw));
   }
   float Treads(float2 p){return SAMPLE_TEXTURE2D_LOD(_Bends,sampler_Bends,p*_Plot.xy+.5,0).r;}
   float Tramlines(float2 local){
    float x=local.x+sin(local.y*.053)*.081;
    float edge=abs(abs(frac((x+4.44)/13.7)-.5)*13.7-.84);
    return 1-smoothstep(.152,.331,edge);
   }
   V VS(A i){
    UNITY_SETUP_INSTANCE_ID(i);
    V o;
    bool ear=i.mode.y>1.0;
    float3 w=TransformObjectToWorld(i.p.xyz);
    float3 org=TransformObjectToWorld(0.0.xxx);
    float2 local=Place(w.xz);
    float2 root=ear?Place(org.xz):local;
    float dd=distance((ear?org.xz:w.xz),_WorldSpaceCameraPos.xz);
    float press=saturate(Treads(root)+.47*Tramlines(root));
    float wave=sin(w.x*1.36+w.z*.637+_Time.y*4.56)*.26
            +sin(w.x*.349-w.z*.083+_Time.y*2.876)*.61
            +sin(w.z*1.563-_Time.y*1.566)*.14;
    if(ear){
     float dx=w.y-org.y;
     float distFade=1-smoothstep(41,54,dd);
     w.y=org.y+dx*lerp(1,.155,press)*distFade-.172*(1-distFade);
     float motion=(.046+.114*wave+.082*_Precip.w)*(1+_Precip.x*.69);
     w.xz+=i.uv.y*dx*float2(motion+.361*press,motion*.516);
    }else{
     float high=lerp(.217,.842,smoothstep(1.635,23.3,dd));
     w.y+=i.mode.x*lerp(high,1,_Plot.w)*(1-.88*press)*(.986+.021*wave);
    }
    o.w=w;o.uv=i.uv;o.local=local;
    o.color=float4(wave*.5+.5,press,ear?1:0,dd);
    o.pos=TransformWorldToHClip(w);return o;
   }
   half4 Portrait(V i){
    half4 tex=half4(1,1,1,1);
    if(i.color.z>.5){
        tex=SAMPLE_TEXTURE2D(_Ruis,sampler_Ruis,i.uv);
        clip(tex.a-.336);
    }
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
   half4 PS(V i):SV_TARGET{
    half4 tex=Portrait(i);
    Light sun=GetMainLight(TransformWorldToShadowCoord(i.w));
    half3 c=_Hue.rgb;
    float3 v=normalize(_WorldSpaceCameraPos-i.w);
    half grain=i.color.x;
    float stripe=sin(i.local.x*2.519+.173*sin(i.local.y*.312));
    half press=i.color.y;
    if(i.color.z>.5){
        c*=tex.rgb*half3(1.139,1.231,3.39);
        c*=lerp(.366,1.129,i.uv.y*i.uv.y);
        c*=.86+grain*.176+stripe*.061;
    }else{
        press=saturate(Treads(i.local)+.57*Tramlines(i.local));
        float4 n=SAMPLE_TEXTURE2D(_NoiseTex,sampler_NoiseTex,i.local*float2(.314,.038));
        float4 m=SAMPLE_TEXTURE2D(_NoiseTex,sampler_NoiseTex,i.local*.074);
        c*=lerp(.373,1.02,smoothstep(2,19,i.color.w)+_Plot.w*(1-smoothstep(2,19,i.color.w)));
        c*=.335 + grain*.115 + n.x*.22+n.w*.373+m.b*.279+stripe*(.036+.055*_Plot.w);
        c*=1-.067*step(.37,cos(i.local.x*.9234));
    }
    float4 dull=SAMPLE_TEXTURE2D(_NoiseTex,sampler_NoiseTex,i.local*float2(.022,.013));
    c*=lerp(half3(.699,.781,.831),half3(1.135,1.061,.98),dull.y);
    c=lerp(c,c*half3(.579,.471,.311),press);
    half3 ambient=lerp(_SummerEarth.rgb,_SummerSky.rgb,.848);
    half3 direct=sun.color*sun.shadowAttenuation;
    half3 lit=c*(ambient+direct*(.209+.521*saturate(sun.direction.y)));
    float rim=pow(saturate(dot(-v,sun.direction)),4.6);
    lit+=c*direct*rim*(.16+.391*grain)*lerp(1,i.uv.y,i.color.z);
    lit*=1-.134*_Precip.y;
    float veil=1-exp(-max(0,distance(_WorldSpaceCameraPos,i.w)-14)*_HazeDensity);
    half3 haze=_DistantHaze.rgb+_SummerSun.rgb*rim*rim*.23;
    return half4(lerp(lit,haze,veil),saturate(tex.a*1.57));
   }
   ENDHLSL
  }
  Pass{
   Name "DepthOnly" Tags{"LightMode"="DepthOnly"} ColorMask R ZWrite On
   HLSLPROGRAM
   #pragma target 3.5
   #pragma vertex VS
   #pragma fragment PS
   #pragma multi_compile_instancing
   half PS(V i):SV_TARGET{Portrait(i);return 0;}
   ENDHLSL
  }
  Pass{
   Name "DepthNormals" Tags{"LightMode"="DepthNormalsOnly"} ZWrite On
   HLSLPROGRAM
   #pragma target 3.5
   #pragma vertex VS
   #pragma fragment PS
   #pragma multi_compile_instancing
   half4 PS(V i):SV_TARGET{Portrait(i);return half4(0,1,0,0);}
   ENDHLSL
  }
 }
}
