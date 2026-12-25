using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Soratie {
public partial class Game {
    // Signed distance in metres from all road surfaces, including crossings
    // and gravel yards. Both ground shaders sample the same physical texel.
    const int vergeSize=3072;
    const float vergeScale=2f;
    const float reach=1.61f;
    readonly List<Vector4> aprons=new();
    Texture2D vergeMap;
    byte[] margin;
    static int Pixel(float x)=>Clamp(FloorToInt(x*vergeScale+vergeSize*.5f),0,vergeSize-1);
    static float CentreOf(int i)=>(i+.5f-vergeSize*.5f)/vergeScale;
    void Register(int x,int z,float relative){
        if(relative>=reach)return;
        int idx=x+z*vergeSize;
        byte strength=(byte)Clamp(RoundToInt((1-relative/reach)*127.5f),0,255);
        if(margin[idx]<strength)margin[idx]=strength;
    }
    void TraceLane(Vector3 a,Vector3 b){
        float dx=b.x-a.x,dz=b.z-a.z;
        float inv=1/Max(.00001f,dx*dx+dz*dz);
        int top=Pixel(Max(a.z,b.z)+4.96f),right=Pixel(Max(a.x,b.x)+4.96f);
        int lo=Pixel(Min(a.x,b.x)-4.96f);
        for(int j=Pixel(Min(a.z,b.z)-4.96f);j<=top;j++){
            float z=CentreOf(j)-a.z;
            for(int i=lo;i<=right;i++){
                float x=CentreOf(i)-a.x;
                float t=Clamp01((x*dx+z*dz)*inv);
                float r=x-t*dx,s=z-t*dz;
                float d=r*r+s*s;
                if(d<24.6f)Register(i,j,Sqrt(d)-3.13f);
            }
        }
    }
    void BuildVerges(){
        margin=new byte[vergeSize*vergeSize];
        foreach(var route in routes)for(int j=1;j<route.Length;j++)TraceLane(route[j-1],route[j]);
        for(int j=Pixel(-10);j<=Pixel(16);j++)for(int i=Pixel(-13);i<=Pixel(13);i++){
            float x=CentreOf(i),z=CentreOf(j);
            float radius=Sqrt(x*x+(z-3)*(z-3))+.63f*Sin(x+z*.73f);
            Register(i,j,radius-10.42f);
        }
        foreach(var pad in aprons){
            float cx=pad.x,cz=pad.y,rx=pad.z,rz=pad.w;
            for(int j=Pixel(cz-rz-2);j<=Pixel(cz+rz+2);j++)
            for(int i=Pixel(cx-rx-2);i<=Pixel(cx+rx+2);i++){
                float px=CentreOf(i),pz=CentreOf(j);
                float x=Abs(px-cx)/rx,z=Abs(pz-cz)/rz;
                float k=Sqrt(Sqrt(x*x*x*x+z*z*z*z))+.029f*Sin(px+pz*.73f);
                float den=Max(.01f,x*x*x+z*z*z);
                Register(i,j,(k-.909f)*Max(2,(rx*x*x*x+rz*z*z*z)/den)-.047f);
            }
        }
        vergeMap=new Texture2D(vergeSize,vergeSize,TextureFormat.R8,true,true){
            name="Soratie / pientareet",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear,anisoLevel=4
        };
        vergeMap.SetPixelData(margin,0);
        vergeMap.Apply(true,true);
        Shader.SetGlobalTexture("_SoratieEdge",vergeMap);
    }
    readonly List<GroveBatch> shoulderGroups=new();
    void DustRoadside(Vector3 observer){
        if(shoulderGroups.Count==0)for(int k=0;k<5;k++)
            shoulderGroups.Add(new GroveBatch(art.library["Karike"+k],art.solid,true));
        foreach(var group in shoulderGroups)group.instances.Clear();
        int cx=FloorToInt(observer.x),cz=FloorToInt(observer.z);
        for(int iz=cz-24;iz<=cz+24;iz++)for(int ix=cx-24;ix<=cx+24;ix++){
            int rr=(ix-cx)*(ix-cx)+(iz-cz)*(iz-cz);
            if(rr>24*24||Abs(Rim(ix+.5f,iz+.5f))>1.589f)continue;
            uint seed=unchecked((uint)(ix*9912191+iz*668268619+5183));
            float R(){
                seed^=seed>>16;seed*=2146121005u;seed^=seed>>15;seed*=2221713035u;seed^=seed>>16;
                return (seed&65535)/65535f;
            }
            float patch=PerlinNoise(ix*.272f+364,iz*.214f+15);
            int n=1+RoundToInt(Mix(.251f,.706f,patch)*3.44f);
            for(int j=0;j<n;j++){
                float x=ix+R(),z=iz+R();
                float edge=Rim(x,z);
                if(edge< -1.207f||edge>.759f)continue;
                float density=Mix(-1.17f,-.298f,edge)*Mix(.76f,.08f,edge);
                if(R()>.096f+.798f*density)continue;
                float gravel=Surface(x,z)+.04f;
                float soil=Surface(x,z);
                float h=Lerp(gravel,soil,Mix(-.138f,.23f,edge));
                float size=Lerp(.39f,1.17f,R())*Lerp(.58f,1,density);
                size*=1-Mix(19*19,24*24,rr);
                float ax=Atan2(Surface(x,z-.142f)-Surface(x,z+.142f),.284f)*Rad2Deg;
                float az=Atan2(Surface(x+.142f,z)-Surface(x-.142f,z),.284f)*Rad2Deg;
                var q=Q(ax,0,az)*Q(0,R()*360);
                int k=Min(edge<0?3:4,(int)(R()*5));
                shoulderGroups[k].instances.Add(Matrix4x4.TRS(V(x,h+.004f,z),q,Vector3.one*size));
            }
        }
    }
    float Rim(float x,float z){
        float fx=Clamp(x*vergeScale+vergeSize*.5f-.5f,0,vergeSize-1.003f);
        float fz=Clamp(z*vergeScale+vergeSize*.5f-.5f,0,vergeSize-1.003f);
        int k=(int)fx+(int)fz*vergeSize;
        fx-=(int)fx;fz-=(int)fz;
        float cover=Lerp(Lerp(margin[k],margin[k+1],fx),Lerp(margin[k+vergeSize],margin[k+vergeSize+1],fx),fz);
        return (1-cover/127.5f)*reach;
    }
}
}
