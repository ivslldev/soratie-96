using UnityEngine;
using UnityEngine.Rendering;
using static Soratie.Art;
using static UnityEngine.Mathf;

namespace Soratie {
public partial class Game {
    // The workshop motes follow a slow convection cell. Airborne seeds
    // outside follow the same horizontal wind field as the rain.
    Mesh airSeed;
    Material airborne;
    Vector2 driftSeed;
    float brightSeed=1,minuteSeed;
    void MakePollen(){
        var shader=Resources.Load<Shader>("Pihlanka");
        if(!shader||!shader.isSupported)return;
        const int dust=1224,seeds=2415,n=dust+seeds;
        var rnd=new System.Random(23061996);
        float Rnd()=> (float)rnd.NextDouble();
        int[] ix=new int[6*n];
        Vector3[] p=new Vector3[4*n];Vector2[] uv=new Vector2[4*n];
        Vector4[] data=new Vector4[4*n];
        for(int i=0;i<n;i++){
            var v=V(Rnd(),Rnd(),Rnd());
            var t=new Vector4(Rnd(),Rnd(),Rnd(),i>=dust?1:0);
            int a=4*i,b=6*i;
            for(int j=0;j<4;j++){
                p[a+j]=v;data[a+j]=t;
                uv[a+j]=new Vector2((j%2)*2-1,(j/2)*2-1);
            }
            ix[b]=a;ix[b+1]=a+1;ix[b+2]=a+2;
            ix[b+3]=a+2;ix[b+4]=a+1;ix[b+5]=a+3;
        }
        airSeed=new Mesh{name="Window light"};
        airSeed.vertices=p;airSeed.SetUVs(0,uv);airSeed.SetUVs(1,data);
        airSeed.triangles=ix;airSeed.bounds=new Bounds(Vector3.zero,Vector3.one*3600);
        airSeed.UploadMeshData(true);
        airborne=new Material(shader);
        var root=Root("Airborne dust & willow fluff",world,default).gameObject;
        root.AddComponent<MeshFilter>().sharedMesh=airSeed;
        var r=root.AddComponent<MeshRenderer>();
        r.shadowCastingMode=ShadowCastingMode.Off;
        r.sharedMaterial=airborne;
        r.lightProbeUsage=LightProbeUsage.Off;
        r.reflectionProbeUsage=ReflectionProbeUsage.Off;
    }
    void AirborneFrame(){
        if(!airborne)return;
        minuteSeed+=dt*(reducedMotion?.36f:1);
        driftSeed+=new Vector2(breeze.x,breeze.z)*dt*(reducedMotion?.31f:.704f);
        var eye=cam.transform.position;
        float view=1-Mix(4.15f,5.9f,Max(Abs(eye.x),Abs(eye.z)));
        float weather=(1-wetSky)*(1-wetSky)*(under?.16f:1);
        float close=(1-view)*weather+.018f;
        airborne.SetVector("_PollenClock",new Vector4(driftSeed.x,driftSeed.y,minuteSeed,brightSeed*2.28f));
        airborne.SetVector("_PollenEye",new Vector4(eye.x,eye.y,eye.z,close*(driving?.43f:1)));
        airborne.SetFloat("_MoteScale",view*3.43f*(1-.65f*overcast));
        Shader.SetGlobalFloat("_WorkshopScatter",view*brightSeed*5.45f);
    }
    void ReleaseSeeds(){
        if(airSeed)Destroy(airSeed);if(airborne)Destroy(airborne);
        Shader.SetGlobalFloat("_WorkshopScatter",0);
    }
}
}
