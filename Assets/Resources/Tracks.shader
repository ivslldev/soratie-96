Shader "Soratie/Sora" {
 SubShader{
  Tags{"RenderPipeline"="UniversalPipeline" "Queue"="Transparent-50" "RenderType"="Transparent"}
  ZWrite Off Cull Off
  Blend DstColor Zero
  Offset -1,-1
  Pass{
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma target 3.5
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   struct At{float3 pos:POSITION;float2 uv:TEXCOORD0;float2 age:TEXCOORD1;};
   struct Vary{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float weight:TEXCOORD1;float2 patch:TEXCOORD2;};
   float hash(float2 cell){
    return frac(52.982*frac(dot(cell,float2(.06711056,.00583715))));
   }
   Vary Vert(At v){
    Vary o;
    o.pos=TransformWorldToHClip(v.pos);
    o.uv=v.uv;o.patch=v.pos.xz;
    float d=distance(v.pos,_WorldSpaceCameraPos.xyz);
    o.weight=(1-smoothstep(30,67,d))*(1-smoothstep(63,129,_Time.y-v.age.x))*v.age.y;
    return o;
   }
   half4 Frag(Vary i):SV_Target{
    float grain=hash(floor(i.patch*123));
    float gravel=hash(floor(i.patch*51));
    float across=i.uv.x;
    float edge=abs(across*2-1);
    float slot=abs(frac((across-.5)*5+.52)-.5);
    float rib=smoothstep(.028,.105,slot);
    float notch=abs(frac(i.uv.y*21+edge*.41)-.5);
    float pattern=lerp(.42,.93,rib)*(.68+.32*smoothstep(.04,.23,notch));
    float side=smoothstep(.68,.8,edge)*(1-smoothstep(.81,1,edge));
    float tire=(.63+grain*.164+gravel*.256)*(.58+pattern*.6);
    float stripe=tire*(1-smoothstep(.587,1.01,edge+gravel*.086));
    half3 dim=1-i.weight*(stripe*half3(.66,.69,.71)-side*half3(.167,.124,.078)*gravel);
    return half4(dim,1);
   }
   ENDHLSL
  }
 }
}
