using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using static Soratie.Art;

namespace Soratie {
public partial class Game {
    // Batches for the mechanical effects and wood smoke. All centres stay in
    // world space. The vertex shader orients them for each rear mirror as well.
    struct Puff {
        public Vector3 centre,direction;
        public float radius,growth,age,duration,roll,spin,lift;
        public Color colour;
    }
    const int airCapacity=272;
    readonly Puff[] air=new Puff[airCapacity];
    readonly Vector3[] puffPoints=new Vector3[airCapacity*4];
    readonly Vector4[] puffData=new Vector4[airCapacity*4];
    readonly Color[] puffTints=new Color[airCapacity*4];
    readonly int[] mistIndices=new int[airCapacity*6];
    Mesh vapourMesh;
    Material vapourMaterial;
    Texture2D vapourMap;
    MeshRenderer vapourRender;
    int nextPuff;
    float nextGas,nextBoil,nextSand,nextSteam,nextSmoke,richMixture;
    bool wasIgnited;
    bool reducedMotion;
    Vector3 breeze=V(.65f,0,-.21f);
    uint puffSeed=73695;
    float RangeFx(float lo,float hi){
        puffSeed=puffSeed*1664525u+1013904223u;
        return Lerp(lo,hi,(puffSeed>>8)/16777215f);
    }
    void PrepareCloudlets(){
        const int n=128;
        vapourMap=new Texture2D(n,n,TextureFormat.RGBA32,true,true){
            wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Trilinear,name="Turbulence"};
        var pixels=new Color32[n*n];
        for(int k=0;k<pixels.Length;k++){
            float x=(k%n)/(float)n,y=(k/n)/(float)n;
            float v=0;
            for(int i=0;i<5;i++){
                float period=6*(1<<i),u=32+x*period,w=48+y*period;
                var a=Lerp(PerlinNoise(u,w),PerlinNoise(u-period,w),SmoothStep(0,1,x));
                var b=Lerp(PerlinNoise(u,w-period),PerlinNoise(u-period,w-period),SmoothStep(0,1,x));
                v+=Lerp(a,b,SmoothStep(0,1,y))*(.52f/(1<<i));
            }
            byte lum=(byte)RoundToInt(Clamp01(.5f+(v-.5f)*1.48f)*255);
            pixels[k]=new Color32(lum,lum,lum,255);
        }
        vapourMap.SetPixels32(pixels);vapourMap.Apply(true,true);
        vapourMaterial=new Material(Resources.Load<Shader>("Mist"));
        vapourMaterial.SetTexture("_Vapour",vapourMap);
        vapourMesh=new Mesh{name="Dust, steam, exhaust"};
        vapourMesh.MarkDynamic();
        var uv=new Vector2[airCapacity*4];
        for(int i=0;i<airCapacity;i++){
            int j=i*4,t=i*6;
            uv[j]=new Vector2(-1,-1);uv[j+1]=new Vector2(1,-1);
            uv[j+2]=new Vector2(1,1);uv[j+3]=new Vector2(-1,1);
            mistIndices[t]=j;mistIndices[t+1]=j+1;mistIndices[t+2]=j+2;
            mistIndices[t+3]=j;mistIndices[t+4]=j+2;mistIndices[t+5]=j+3;
        }
        vapourMesh.vertices=puffPoints;vapourMesh.uv=uv;vapourMesh.colors=puffTints;
        vapourMesh.SetUVs(1,puffData);vapourMesh.triangles=mistIndices;
        var node=Root("Airborne",world,default).gameObject;
        node.AddComponent<MeshFilter>().sharedMesh=vapourMesh;
        vapourRender=node.AddComponent<MeshRenderer>();vapourRender.sharedMaterial=vapourMaterial;
        vapourRender.shadowCastingMode=ShadowCastingMode.Off;vapourRender.receiveShadows=false;
    }
    void Emit(Vector3 centre,Vector3 direction,float radius,float grow,float seconds,Color tone,float lift=.13f){
        if((centre-cam.transform.position).sqrMagnitude>185*185)return;
        air[nextPuff]=new Puff{centre=centre,direction=direction,radius=radius,growth=grow,
            duration=seconds,colour=tone,lift=lift,roll=RangeFx(-PI,PI),spin=RangeFx(-1.1f,1.1f)};
        nextPuff=(nextPuff+1)%airCapacity;
    }
    partial void EngineEffects(){
        if(!vapourMesh)return;
        if(running&&!wasIgnited)richMixture=1;
        richMixture=Max(0,richMixture-dt*1.14f);wasIgnited=running;
        if((car.position-cam.transform.position).sqrMagnitude>60*60)return;
        float v=Abs(speed);
        Vector3 fwd=car.forward;
        if(running&&!reducedMotion&&(nextGas-=dt)<=0){
            nextGas=RangeFx(.042f,.103f);
            var c=Color.Lerp(new Color(.52f,.564f,.63f,.091f+.16f*richMixture+.11f*InverseLerp(81,27,heat)),new Color(.088f,.072f,.064f,.376f),Surplus);
            for(int s=-1;s<=1;s+=2){
                var at=car.TransformPoint(V(.49f*s,.187f,-2.061f));
                Emit(at,breeze*.35f-fwd*RangeFx(.81f,1.33f)+Vector3.up*.18f,.061f,.28f,RangeFx(.65f,1.63f),c,.31f);
            }
        }
        if(heat>103&&(nextBoil-=dt)<0){
            nextBoil=reducedMotion?.34f:RangeFx(.024f,.068f);
            float intensity=InverseLerp(103,121,heat);
            Vector3 at=car.TransformPoint(V(RangeFx(-.38f,.46f),.873f,RangeFx(1.49f,1.86f)));
            Vector3 rise=V(RangeFx(-.18f,.17f),RangeFx(.72f,1.28f),0)+breeze*.51f+fwd*speed*.61f;
            Emit(at,rise,.122f,.411f,RangeFx(1,2.6f),new Color(.91f,.97f,.984f,.094f+intensity*.27f),.29f);
        }
        if(!reducedMotion&&v>3.9f&&(nextSand-=dt)<=0){
            nextSand=Max(.021f,.99f/v);
            float amount=Sqrt(InverseLerp(3.9f,16,v))*RoadDust;
            var c=new Color(.617f,.452f,.283f,amount*(distanceFromRoad>4?.26f:.401f));
            for(int i=2;i<4;i++){
                var local=hubs[i];local.y=.146f;
                Vector3 at=car.TransformPoint(local+V(0,0,-.105f));
                var drift=breeze*.65f+car.right*(i==2?-1:1)*RangeFx(.23f,.87f)+V(0,RangeFx(.66f,1.45f),0)-fwd*RangeFx(.4f,1.45f);
                Emit(at,drift,.176f,RangeFx(.54f,.86f),RangeFx(1.61f,3.4f),c,.13f);
            }
        }
    }
    float RoadDust=>1f-wetRoad*.964f;
    void AirStep(){
        if(!vapourMesh)return;
        if(fireSeconds>0&&(nextSmoke-=dt)<0){
            nextSmoke=reducedMotion?.48f:.117f;
            var p=sauna.TransformPoint(V(-.169f,4.224f,-1.872f));
            Emit(p,breeze*1.1f+Vector3.up*.89f,.166f,.34f,RangeFx(3.35f,6),new Color(.55f,.579f,.61f,.196f),.16f);
        }
        if(steamSeconds>0&&(nextSteam-=dt)<0){
            nextSteam=reducedMotion?.45f:.064f;
            var p=sauna.TransformPoint(V(RangeFx(-.39f,.11f),1.163f,RangeFx(-1.93f,-1.43f)));
            Emit(p,V(RangeFx(-.36f,.08f),RangeFx(.38f,.63f),RangeFx(.27f,.6f)),.171f,.346f,RangeFx(1.42f,2.65f),new Color(1,.97f,.926f,.293f),.02f);
        }
        ExtraDust();
        int count=0;
        var bounds=new Bounds(cam.transform.position,Vector3.one*4);
        for(int i=0;i<airCapacity;i++){
            ref Puff p=ref air[i];
            if(p.age>=p.duration)continue;
            p.age+=dt;
            if(p.age>=p.duration)continue;
            float age=p.age/p.duration;
            p.centre+=dt*p.direction;
            p.direction.y+=dt*p.lift;
            p.roll+=dt*p.spin;
            var v=new Vector4(p.radius+p.age*p.growth,Sin(p.roll),Cos(p.roll),age);
            var tone=p.colour;
            tone.a*=Min(1,age*13)*SmoothStep(1,0,age);
            for(int j=0;j<4;j++){
                int k=count*4+j;puffPoints[k]=p.centre;puffData[k]=v;puffTints[k]=tone;
            }
            bounds.Encapsulate(p.centre);count++;
        }
        vapourRender.enabled=count>0;
        if(count==0)return;
        vapourMesh.SetVertices(puffPoints);vapourMesh.SetUVs(1,puffData);vapourMesh.SetColors(puffTints);
        vapourMesh.SetTriangles(mistIndices,0,count*6,0,false);
        bounds.Expand(11);vapourMesh.bounds=bounds;
    }
    partial void ExtraDust();
    void ClearAir(){
        System.Array.Clear(air,0,air.Length);
        if(vapourRender)vapourRender.enabled=false;
        nextPuff=0;wasIgnited=false;
    }
    void ReleaseAir(){
        if(vapourMesh)Destroy(vapourMesh);
        if(vapourMaterial)Destroy(vapourMaterial);
        if(vapourMap)Destroy(vapourMap);
    }
}
}
