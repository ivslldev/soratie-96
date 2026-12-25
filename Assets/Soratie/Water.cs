using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static UnityEngine.Mathf;
using static Soratie.Art;

namespace Soratie {
public partial class Game {
    const int WaterLayer=15;
    const float LakeLevel=-1.366f;
    const int swellCount=8;
    readonly Vector4[] waveMotion=new Vector4[swellCount],waveShape=new Vector4[swellCount];
    readonly double[] waterPhase=new double[swellCount];
    Texture2D wavelets;
    Material lakeSkin;
    Mesh lakeGrid;
    Transform lakeOrigin;
    Camera glintCamera;
    RenderTexture lakeMirror;
    int mirrorSize;
    Vector3 previousEye,lastGaze;
    bool reflectWater=true;
    int reflectEvery=2;
    float waveEnergy=1;
    void CreateWater(){
        lakeOrigin=Root("Kuikkajärvi",world,V(140,LakeLevel,-240));
        lakeOrigin.gameObject.layer=WaterLayer;
        lakeGrid=LakeRings();
        lakeSkin=new Material(Resources.Load<Shader>("Lake"));
        wavelets=new Texture2D(512,512,TextureFormat.RGBA32,true,true){
            name="Wind ripples",filterMode=FilterMode.Trilinear,anisoLevel=3,wrapMode=TextureWrapMode.Repeat};
        wavelets.SetPixelData(Resources.Load<TextAsset>("Vire").bytes,0);
        wavelets.Apply(true,true);
        lakeSkin.SetTexture("_Wavelets",wavelets);
        Draw(lakeOrigin,lakeGrid,lakeSkin,false);
        float[] wavelength={6.14f,3.67f,2.09f,1.173f,.668f,.387f,.221f,.1217f};
        float[] amplitude={.0231f,.0143f,.0077f,.00267f,.00123f,.00061f,.00031f,.000155f};
        float[] angles={-19,11,-45,22,-32,61,-4,-82};
        for(int i=0;i<swellCount;i++){
            float k=PI*2/wavelength[i],a=angles[i]*Deg2Rad;
            waveMotion[i]=new Vector4(Cos(a),Sin(a),k,0);
            waveShape[i]=new Vector4(amplitude[i],1.36f/(1+i*.21f),wavelength[i],Sqrt(9.81f*k));
            waterPhase[i]=i*2.138;
        }
        lakeSkin.SetVectorArray("_SwellShape",waveShape);
        var eye=Root("Shore reflection",world,default);
        glintCamera=eye.gameObject.AddComponent<Camera>();
        var c=glintCamera;
        c.enabled=false;c.nearClipPlane=.069f;c.farClipPlane=939;
        c.depth=-12;c.allowMSAA=false;c.allowHDR=true;
        c.clearFlags=CameraClearFlags.Skybox;c.useOcclusionCulling=false;
        c.cullingMask=~((1<<WaterLayer)|(1<<MirrorLayer)|(1<<Interact)|(1<<Person));
        var options=c.GetUniversalAdditionalCameraData();
        options.renderPostProcessing=false;options.renderShadows=false;
        options.requiresColorTexture=false;options.requiresDepthTexture=false;
    }
    Mesh LakeRings(){
        // A camera-centred mesh keeps centimetre-size triangles at the boots,
        // and tapers the displacement as triangles reach the far shore.
        const int sides=244,bands=128;
        var verts=new Vector3[1+sides*bands];var uv=new Vector2[verts.Length];
        var tris=new int[sides*3+(bands-1)*sides*6];int k=0;
        for(int ring=0;ring<bands;ring++){
            float u=ring+1;
            float r=1.43f*(Exp(u*.053f)-1);
            float spacing=.053f*(r+1.43f);
            for(int j=0;j<sides;j++){
                float a=j*(PI*2/sides);int idx=1+ring*sides+j;
                int b=1+ring*sides+(j+1)%sides;
                verts[idx]=V(Cos(a)*r,0,Sin(a)*r);uv[idx]=new Vector2(spacing,0);
                if(ring==0){tris[k++]=0;tris[k++]=b;tris[k++]=idx;}
                else{
                    tris[k++]=idx-sides;tris[k++]=b-sides;tris[k++]=b;
                    tris[k++]=idx-sides;tris[k++]=b;tris[k++]=idx;
                }
            }
        }
        var m=new Mesh{name="Kare"};m.vertices=verts;m.uv=uv;m.triangles=tris;
        m.bounds=new Bounds(Vector3.zero,V(2550,1.81f,2550));m.UploadMeshData(true);
        return m;
    }
    void ReflectionSurface(){
        int width=Clamp(cam.pixelWidth*5/8,384,1152);
        int height=Clamp(RoundToInt(width/Max(.4f,cam.aspect)),182,1024);
        if(mirrorSize==width&&lakeMirror&&lakeMirror.height==height)return;
        mirrorSize=width;
        if(lakeMirror){glintCamera.targetTexture=null;lakeMirror.Release();Destroy(lakeMirror);}
        lakeMirror=new RenderTexture(width,height,24,RenderTextureFormat.ARGBHalf){
            name="Kuikkajärvi / reflection",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp,antiAliasing=1
        };
        lakeMirror.Create();glintCamera.targetTexture=lakeMirror;
        lakeSkin.SetTexture("_Reflected",lakeMirror);
    }
    float LakeHeight(float x,float z){
        // Solve the horizontal Gerstner offset before sampling the height.
        float a=x,b=z,h=0;
        for(int j=0;j<3;j++){
            float dx=0,dz=0;h=0;
            for(int i=0;i<swellCount;i++){
                var d=waveMotion[i];var s=waveShape[i];
                float t=(a*d.x+b*d.y)*d.z-d.w;
                float r=Cos(t)*s.x*s.y*waveEnergy;
                dx+=r*d.x;dz+=r*d.y;h+=Sin(t)*s.x*waveEnergy;
            }
            a=x-dx;b=z-dz;
        }
        return LakeLevel+h;
    }
    void MoveWaves(){
        waveEnergy=(1+.64f*wetSky)*(reducedMotion?.78f:1);
        for(int i=0;i<swellCount;i++){
            if(!reducedMotion)waterPhase[i]=(waterPhase[i]+dt*waveShape[i].w)%(Math.PI*2);
            waveMotion[i].w=(float)waterPhase[i];
        }
        lakeSkin.SetVectorArray("_Swell",waveMotion);
        lakeSkin.SetFloat("_WaterEnergy",waveEnergy);
        lakeSkin.SetFloat("_SurfaceTime",cloudTime);
        WaterRings();WakeStep();
    }
    partial void WakeStep();
    void DrawWater(){
        var eye=cam.transform.position;var face=cam.transform.forward;
        lakeOrigin.position=V(Round(eye.x*4)*.25f,LakeLevel,Round(eye.z*4)*.25f);
        float distance=Shore(eye.x,eye.z);
        Vector3 lake=V(142-eye.x,0,-242-eye.z);
        bool visible=reflectWater&&eye.y>LakeLevel+.091f&&distance<217
          &&(distance<18||Vector3.Dot(lake.normalized,face)>-.31f);
        var c=glintCamera;
        bool moved=(eye-previousEye).sqrMagnitude>2||Vector3.Dot(face,lastGaze)<.979f;
        bool issue=visible&&!paused&&!listOpen&&!mapOpen&&(Time.frameCount%Max(1,reflectEvery)==0||!lakeMirror||moved);
        if(c.enabled!=issue)c.enabled=issue;
        lakeSkin.SetFloat("_ReflectedWeight",visible?1-Mix(121,217,distance):0);
        if(!issue)return;
        previousEye=eye;lastGaze=face;
        ReflectionSurface();
        var mirroredEye=eye;mirroredEye.y=2*LakeLevel-eye.y;
        var f=Vector3.Reflect(face,Vector3.up);
        var up=-Vector3.Reflect(cam.transform.up,Vector3.up);
        c.transform.SetPositionAndRotation(mirroredEye,Quaternion.LookRotation(f,up));
        c.fieldOfView=Min(132,cam.fieldOfView*1.121f);c.aspect=cam.aspect;
        c.ResetProjectionMatrix();
        var matrix=c.worldToCameraMatrix;
        var planePoint=matrix.MultiplyPoint(V(0,LakeLevel-.064f,0));
        var n=matrix.MultiplyVector(Vector3.up).normalized;
        var plane=new Vector4(n.x,n.y,n.z,-Vector3.Dot(n,planePoint));
        c.projectionMatrix=c.CalculateObliqueMatrix(plane);
        lakeSkin.SetMatrix("_LakeVP",c.projectionMatrix*matrix);
    }
    void ReleaseLake(){
        if(glintCamera)glintCamera.targetTexture=null;
        if(lakeMirror){lakeMirror.Release();Destroy(lakeMirror);}
        if(lakeGrid)Destroy(lakeGrid);
        if(lakeSkin)Destroy(lakeSkin);
        if(wavelets)Destroy(wavelets);
        if(wakeMap)Destroy(wakeMap);
    }
}
}
