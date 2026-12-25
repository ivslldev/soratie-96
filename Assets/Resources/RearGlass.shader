Shader "Soratie/Rear glass" {
 Properties { _Picture("View",2D)="black"{} _Aspect("Aspect",Float)=3.3 }
 SubShader {
   Tags{"RenderPipeline"="UniversalPipeline" "Queue"="Geometry+7"}
   Cull Back
   Pass {
    Tags{"LightMode"="UniversalForwardOnly"}
    HLSLPROGRAM
    #pragma vertex VS
    #pragma fragment PS
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
    TEXTURE2D(_Picture);SAMPLER(sampler_Picture);
    TEXTURE2D(_NoiseTex);SAMPLER(sampler_NoiseTex);
    float4 _SummerSky;
    CBUFFER_START(UnityPerMaterial)
    float _Aspect;
    CBUFFER_END
    struct V{float4 clip:SV_POSITION;float2 uv:TEXCOORD0;};
    V VS(float4 p:POSITION,float2 uv:TEXCOORD0){
      V o;o.clip=TransformObjectToHClip(p.xyz);o.uv=uv;return o;
    }
    half4 PS(V i):SV_Target{
      float2 mid=i.uv*2-1;
      float2 corner=abs(mid)*float2(_Aspect,1)-float2(_Aspect-.154,.846);
      float d=length(max(corner,0.0));
      clip(.156-d);
      float2 uv=mid*(.478+.009*dot(mid,mid))+.5;
      float speck=SAMPLE_TEXTURE2D(_NoiseTex,sampler_NoiseTex,uv*float2(_Aspect,1)*.64).w;
      half3 reflection=SAMPLE_TEXTURE2D(_Picture,sampler_Picture,float2(1-uv.x,uv.y)).rgb;
      reflection*=half3(.786,.871,.89)*(.965+speck*.07);
      reflection+=(.012+speck*speck*.042)*_SummerSky.rgb;
      return half4(reflection*(1-.55*smoothstep(.071,.157,d)),1);
    }
    ENDHLSL
   }
 }
}
