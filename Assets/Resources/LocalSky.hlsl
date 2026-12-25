#ifndef SORATIE_LOCAL_SKY
#define SORATIE_LOCAL_SKY
TEXTURECUBE(_MirrorEnv);
SAMPLER(sampler_MirrorEnv);
float4 _MirrorPos,_MirrorChoice;
// The shell of the shed is a box, with a 4.95m opening to the yard.
// The near side of the bonnet samples the same horizontal boards as the far wing.
half3 EnamelSky(float3 p,float3 r,float mip) {
    if(_MirrorChoice.x>.5){
        float3 top=float3(4.057,3.382,4.163),bottom=float3(-4.049,.006,-4.126);
        float3 edge=lerp(bottom,top,step(0,r));
        float3 t=(edge-p)/(sign(r)*max(abs(r),.00011)+.0000002);
        float dist=max(.0,min(min(t.x,t.y),t.z));
        float3 hit=p+r*dist;
        float opening=(1-smoothstep(2.215,2.564,abs(hit.x)))*
                        smoothstep(3.962,4.166,hit.z)*(1-smoothstep(2.507,2.917,hit.y));
        r=lerp(hit-_MirrorPos.xyz,r*6.74,opening*.57);
    }
    half3 c=SAMPLE_TEXTURECUBE_LOD(_MirrorEnv,sampler_MirrorEnv,r,mip).rgb;
    return clamp(c,0,6);
}
#endif
