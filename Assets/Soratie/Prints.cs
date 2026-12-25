using UnityEngine;
using static UnityEngine.Mathf;
using static Soratie.Art;

namespace Soratie {
public partial class Game
{
    Material labels,luminescent;
    Mesh[] prints=new Mesh[64];
    void LoadLettering(){
        var tex=new Texture2D(2048,2048,TextureFormat.RGBA32,true,false){name="Shop lettering",filterMode=FilterMode.Trilinear,anisoLevel=8};
        tex.SetPixelData(Resources.Load<TextAsset>("Printed").bytes,0);
        tex.Apply(true,true);Shader.SetGlobalTexture("_Ink",tex);
        labels=new Material(Resources.Load<Shader>("Print")){name="Enamel labels"};
        luminescent=new Material(labels);luminescent.SetFloat("_Lamp",.73f);
    }
    Transform Print(Transform parent,int id,Vector3 center,float w,float h,float yaw=0,bool lit=false,bool circle=false){
        int key=id+(circle?32:0);
        if(!prints[key]){
            int n=circle?48:4;
            var pts=new Vector3[n+1];var uv=new Vector2[n+1];var tri=new int[n*3];
            Vector2 Tex(float x,float y)=>new Vector2((id%4+.5f+x*.987f)*.25f,1-(id/4+.5f-y*.989f)*.125f);
            uv[n]=Tex(0,0);
            for(int i=0;i<n;i++){
                float angle=(i+(circle?0:.5f))*2*PI/n;
                float size=circle?.5f:.70710678f;
                var p=V(size*Sin(angle),size*Cos(angle),0);
                pts[i]=p;uv[i]=Tex(p.x,p.y);
                tri[3*i]=i;tri[3*i+1]=(i+1)%n;tri[3*i+2]=n;
            }
            var m=new Mesh{name="Printed "+id};m.vertices=pts;m.uv=uv;m.triangles=tri;m.RecalculateNormals();
            prints[key]=m;
        }
        var tr=Root("Print "+id,parent,center,yaw);
        tr.localScale=V(w,h,1);Draw(tr,prints[key],lit?luminescent:labels,false);return tr;
    }
    void GarageSigns(){
        Print(world,1,V(0,2.66f,-3.939f),1.981f,.425f,180,true);
        Print(world,8,V(-3.887f,1.802f,-1.989f),.512f,.72f,-90);
        Print(world,9,V(0,3.306f,4.246f),1.712f,.42f,180);
        Print(car,0,V(0,.48f,2.0897f),.475f,.105f,180);
        Print(car,0,V(0,.48f,-2.0897f),.475f,.105f);
        Print(car,7,V(.421f,.753f,.41f),.15f,.052f);
        Print(car,4,V(-.351f,.856f,.352f),.123f,.123f,0,true,true);
        Print(car,5,V(-.471f,.856f,.352f),.086f,.086f,0,true,true);
        Print(car,6,V(-.232f,.856f,.352f),.082f,.082f,0,true,true);
        Print(battery.model,2,V(0,.112f,.097f),.221f,.091f,180);
        Print(battery.model,2,V(0,.112f,-.091f),.221f,.091f);
        Print(oil.model,3,V(0,.115f,.06f),.14f,.139f,180);
        Print(oil.model,3,V(0,.115f,-.055f),.14f,.139f);
        Print(petrol.model,13,V(0,.189f,.105f),.246f,.116f,180);
        Print(petrol.model,13,V(0,.189f,-.105f),.246f,.116f);
    }
}
}
