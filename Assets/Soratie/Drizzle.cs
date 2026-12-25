using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static UnityEngine.Mathf;
using static Soratie.Art;
namespace Soratie {
public partial class Game {
    Mesh rainDrops;
    Material showerMat;
    MeshRenderer showerBody;
    Vector4[] canopy=new Vector4[24],awning=new Vector4[24];
    Vector2 accumulated;
    int roofs;
    bool under,carUnder;
    Vector3 prevEye,smear;
    void SetShelter(int i,Vector3 p,float yaw,float w,float d){
        canopy[i]=new Vector4(p.x,p.z,p.y,0);
        awning[i]=new Vector4(Cos(yaw*Deg2Rad),-Sin(yaw*Deg2Rad),w*.5f,d*.5f);
    }
    void Roof(Transform tr,float h,float w,float d){
        SetShelter(roofs++,tr.position+Vector3.up*h,tr.eulerAngles.y,w,d);
    }
    bool UnderRoof(Vector3 p){
        for(int i=0;i<roofs;i++){
            var c=canopy[i];
            if(p.y>c.z)continue;
            var a=awning[i];
            float dx=p.x-c.x,dz=p.z-c.y;
            if(Abs(dx*a.x+dz*a.y)<a.z&&Abs(-dx*a.y+dz*a.x)<a.w)return true;
        }
        return false;
    }
    void MakeShower(){
        foreach(var stop in stops)SetShelter(roofs++,stop.layby+Vector3.up*2.271f,stop.yaw.eulerAngles.y,3.207f,1.866f);
        Roof(world,3.48f,8.974f,8.83f);Roof(house,3.1f,11.6f,9.12f);Roof(sauna,2.92f,6.54f,5.41f);
        Roof(depot,4.16f,7.226f,12.632f);SetShelter(roofs++,depot.TransformPoint(V(5.883f,3.211f,-.214f)),0,4.911f,9.162f);
        Roof(market,3.7f,12.95f,9.32f);Roof(station,3.94f,7.8f,7.1f);
        Roof(danceHall,3.68f,18.94f,12.958f);
        Roof(ailas,3.08f,8.6f,6.51f);Roof(tower,9.18f,4.01f,4.01f);Roof(camp,2.577f,5.648f,4.114f);
        const int n=11824;
        var indices=new int[n*6];var centres=new Vector3[4*n];var square=new Vector2[4*n];
        var extra=new Vector4[4*n];
        for(int k=0;k<n;k++){
            float span=k<n/4?13:k<3*n/5?27:45;
            var p=V(RangeFx(0,1),RangeFx(0,1),RangeFx(0,1));
            var q=new Vector4(RangeFx(0,1),RangeFx(0,1),span,RangeFx(0,1));
            int a=k*4,b=k*6;
            for(int i=0;i<4;i++){
                centres[a+i]=p;extra[a+i]=q;square[a+i]=new Vector2((i%2)*2-1,(i/2)*2-1);
            }
            indices[b]=a;indices[b+1]=a+1;indices[b+2]=a+2;
            indices[b+3]=a+1;indices[b+4]=a+3;indices[b+5]=a+2;
        }
        rainDrops=new Mesh{name="Sadekuuro"};
        rainDrops.vertices=centres;rainDrops.SetUVs(0,square);rainDrops.SetUVs(1,extra);
        rainDrops.triangles=indices;rainDrops.bounds=new Bounds(default,Vector3.one*3600);
        rainDrops.UploadMeshData(true);
        showerMat=new Material(Resources.Load<Shader>("Drizzle"));
        showerMat.SetVectorArray("_Canopy",canopy);showerMat.SetVectorArray("_Awning",awning);
        showerMat.SetInt("_Canopies",roofs);
        var node=Root("Shower",world,default).gameObject;
        node.AddComponent<MeshFilter>().sharedMesh=rainDrops;
        showerBody=node.AddComponent<MeshRenderer>();
        showerBody.sharedMaterial=showerMat;showerBody.shadowCastingMode=ShadowCastingMode.Off;showerBody.receiveShadows=false;
        showerBody.enabled=false;
        prevEye=cam.transform.position;
    }
    partial void FallRain(){
        var p=cam.transform.position;
        under=onBus||UnderRoof(p);carUnder=UnderRoof(car.position+Vector3.up);
        var delta=p-prevEye;prevEye=p;
        smear=delta.sqrMagnitude>6?default:Vector3.Lerp(smear,delta/Max(dt,.004f),1-Exp(-dt*21));
        bool falling=wetSky>.011f;
        if(showerBody.enabled!=falling)showerBody.enabled=falling;
        if(falling){
            var flow=new Vector2(breeze.x*1.386f,breeze.z*1.386f);
            accumulated+=flow*dt;
            showerMat.SetVector("_Prevailing",new Vector4(accumulated.x,accumulated.y,flow.x,flow.y));
            showerMat.SetVector("_RelativeAir",Vector3.ClampMagnitude(smear,24));
            showerMat.SetVector("_RainAnchor",cam.transform.position);
        }
        StormStep();
    }
    partial void StormStep();
    void ReleaseShower(){
        if(showerMat)Destroy(showerMat);
        if(rainDrops)Destroy(rainDrops);
        EndShowers();
    }
    partial void EndShowers();
}
}
