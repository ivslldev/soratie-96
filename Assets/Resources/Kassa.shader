Shader "Soratie/Kassa"{
 Properties{_Sum("Bill",Float)=0 _Active("Open",Float)=1 _Flash("Fault",Float)=0}
 SubShader{
 Tags{"RenderPipeline"="UniversalPipeline" "Queue"="Geometry+7"}
 Cull Off Offset -1,-1
 Pass{
 Tags{"LightMode"="UniversalForwardOnly"}
 HLSLPROGRAM
 #pragma target 3.5
 #pragma vertex VS
 #pragma fragment PS
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 CBUFFER_START(UnityPerMaterial)
 float _Sum,_Active,_Flash;
 CBUFFER_END
 struct V{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
 V VS(float3 p:POSITION,float2 uv:TEXCOORD0){
    V o;o.pos=TransformObjectToHClip(p);o.uv=uv;return o;
 }
 float section(float2 at,float2 p,float w){
    float2 d=abs(at-p);
    float sdf=max(d.y-.062,d.x+.79*d.y-w);
    return 1-smoothstep(-.024,.026,sdf);
 }
 float digital(float2 p,int value){
    int mask=0;
    if(value==0)mask=63;
    if(value==1)mask=6;
    if(value==2)mask=91;
    if(value==3)mask=79;
    if(value==4)mask=102;
    if(value==5)mask=109;
    if(value==6)mask=125;
    if(value==7)mask=7;
    if(value==8)mask=127;
    if(value==9)mask=111;
    p.x-=.063*p.y;
    float f=0;
    if((mask&1)!=0) f+=section(p,float2(0,.678),.281);
    if((mask&2)!=0) f+=section(p.yx,float2(.339,.312),.325);
    if((mask&4)!=0) f+=section(p.yx,float2(-.339,.312),.325);
    if((mask&8)!=0) f+=section(p,float2(0,-.678),.281);
    if((mask&16)!=0)f+=section(p.yx,float2(-.339,-.312),.325);
    if((mask&32)!=0)f+=section(p.yx,float2(.339,-.312),.325);
    if((mask&64)!=0)f+=section(p,float2(0,0),.282);
    return saturate(f);
 }
 half4 PS(V i):SV_Target{
    float x=i.uv.x*6.9-.81;
    int column=clamp((int)floor(x),0,4);
    int value=(int)round(_Sum);
    int digit=0;
    if(column==0)digit=value>=100?value/100:-1;
    if(column==1)digit=value>=10?(value/10)%10:-1;
    if(column==2)digit=value%10;
    float d=x-column-.5;
    float y=(i.uv.y-.5)*1.88;
    float visible=digital(float2(d,y),digit);
    visible=max(visible,1-smoothstep(.043,.104,length(float2(x-3,y+.645))));
    float3 bg=float3(.003,.012,.008)+.027*pow(saturate(i.uv.y),8);
    float3 led=lerp(float3(.33,1.43,.77),float3(1.784,.268,.111),_Flash);
    return half4(bg+visible*_Active*led,1);
 }
 ENDHLSL
 }
 }
}
