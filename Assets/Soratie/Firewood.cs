using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using static Soratie.Art;

namespace Soratie {
public partial class Game {
    Mesh woodFire;
    Material liveFire;
    MeshRenderer fireBody;
    float glowing;
    void LightFire(){
        // A loose ring of split logs, a chimney of hot gas, and sparks. Draw
        // in one call, independent of the number of visible embers.
        const int logs=21,sparks=47,n=logs+sparks;
        woodFire=new Mesh{name="Kipinät"};
        var vertices=new Vector3[4*n];var coords=new Vector2[4*n];
        var streams=new Vector4[4*n];var triangles=new int[n*6];
        for(int i=0;i<n;i++){
            float angle=i*2.39996f;
            float r=i<logs?.322f*Sqrt(i/(float)logs):RangeFx(.013f,.279f);
            var offset=V(r*Cos(angle),RangeFx(.08f,.171f),r*Sin(angle));
            var values=i<logs?
                new Vector4(RangeFx(.078f,.201f),RangeFx(.94f,1.47f)-r,RangeFx(0,1),0):
                new Vector4(RangeFx(.0014f,.0061f),RangeFx(.1f,1.64f),RangeFx(0,1),RangeFx(.56f,1.67f));
            for(int k=0;k<4;k++){
                vertices[4*i+k]=offset;coords[4*i+k]=new Vector2((k&1)==0?-1:1,k/2);
                streams[4*i+k]=values;
            }
            int b=i*6,a=i*4;
            triangles[b]=a;triangles[b+1]=a+1;triangles[b+2]=a+2;
            triangles[b+3]=a+1;triangles[b+4]=a+3;triangles[b+5]=a+2;
        }
        woodFire.vertices=vertices;woodFire.SetUVs(0,coords);woodFire.SetUVs(1,streams);woodFire.triangles=triangles;
        woodFire.bounds=new Bounds(Vector3.up*.9f,V(4,3.5f,4));
        woodFire.UploadMeshData(true);
        liveFire=new Material(Resources.Load<Shader>("Firewood"));liveFire.SetTexture("_Plume",vapourMap);
        var node=Root("Birch fire",camp,V(0,0,3.62f)).gameObject;
        node.AddComponent<MeshFilter>().sharedMesh=woodFire;
        fireBody=node.AddComponent<MeshRenderer>();fireBody.sharedMaterial=liveFire;
        fireBody.shadowCastingMode=ShadowCastingMode.Off;fireBody.receiveShadows=false;
    }
    partial void FlamesFrame(){
        if(campEmbers<=0&&!fireBody)return;
        if(!fireBody)LightFire();
        glowing=MoveTowards(glowing,Min(campEmbers/19,1),dt*1.72f);
        fireBody.enabled=glowing>.01f;
        if(fireBody.enabled){
            hearthLight.intensity*=glowing;
            liveFire.SetVector("_Hearth",new Vector4(Time.time,breeze.x,breeze.z,glowing));
        }
    }
    void ReleaseFlames(){
        if(liveFire)Destroy(liveFire);
        if(woodFire)Destroy(woodFire);
    }
}
}
