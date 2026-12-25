using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static Soratie.Art;
using static UnityEngine.Mathf;

namespace Soratie {
public partial class Game
{
    readonly List<Vector3[]> routes=new();
    static Vector3 P(float x,float z)=>V(x,0,z);
    static Vector3 E(float x,float z,float add=0)=>V(x,Surface(x,z)+add,z);
    static float Mix(float a,float b,float v)=>SmoothStep(0,1,InverseLerp(a,b,v));
    static float Shore(float x,float z){
        float u=(x-142)*.703f,v=z+242;
        float edge=Sqrt(u*u+v*v)-221+Sin(x*.036f+z*.017f)*4.6f+Sin(x*.079f-z*.071f)*1.75f;
        if(Abs(x-19)<67&&Abs(z+206)<53){
            float i=(x-19)*.86f,j=(z+206)*1.115f;
            float island=31-Sqrt(i*i+j*j)+(1.63f*Sin(.379f*x+.264f*z)+.716f*Sin(.427f*z))*Mix(5,17,Abs(i));
            edge=Max(edge,island);
        }
        return edge;
    }
    static float Surface(float x,float z){
        float d=Shore(x,z);
        float hills=3.21f*Sin(x*.0181f+z*.013f)+2.31f*Sin(z*.033f)*Cos(x*.025f)+4.096f*Sin(z*.0136f-x*.022f)+.44f*Sin(x*.059f+z*.064f);
        float dist=Sqrt(x*x+z*z);
        float h=Max(-.02f,(hills+5.91f)*Mix(12,115,dist));
        h*=Mix(0,62,d);
        h=Lerp(h,6.68f,Mix(51,27,Sqrt((x-204)*(x-204)+(z-154)*(z-154))));
        if(TestingGround(x,z,13)){
            float dx=Max(0,Abs(x-yardX)-8.88f),dz=Max(0,Abs(z-yardZ-.4f)-12.82f);
            h=Lerp(h,6.68f,Mix(12.4f,0,Sqrt(dx*dx+dz*dz)));
        }
        h=Lerp(h,3.276f,Mix(24,9,Sqrt((x+128)*(x+128)+(z-166)*(z-166))));
        h=Lerp(h,1.287f,Mix(37,20,Sqrt((x-497)*(x-497)*.813f+(z+201)*(z+201))));
        if(Abs(x-19)<67&&Abs(z+206)<53)h=2.15f*Mix(5.1f,14,d);
        return FarmLevel(x,z,h)-3.84f*Mix(14,-18,d)-.019f;
    }
    void Route(params Vector3[] control){
        var pts=new List<Vector3>();
        for(int i=1;i<control.Length;i++){
            var a=control[Max(i-2,0)];var b=control[i-1];var c=control[i];var d=control[Min(i+1,control.Length-1)];
            int count=CeilToInt(Vector3.Distance(b,c)/4.2f);
            for(int k=0;k<count;k++){
                float u=k/(float)count;
                Vector3 point=.5f*((2*b)+(-a+c)*u+(2*a-5*b+4*c-d)*u*u+(-a+3*b-3*c+d)*u*u*u);
                pts.Add(point);
            }
        }
        pts.Add(control[control.Length-1]);routes.Add(pts.ToArray());
    }
    int routeUnder;
    float RoadAt(Vector3 q){
        float min=999999;
        int lane=-1;routeUnder=0;
        foreach(var route in routes){
            lane++;
            for(int j=1;j<route.Length;j++){
                Vector3 p=route[j-1],v=route[j]-p;
                float x=q.x-p.x,z=q.z-p.z;
                if(x*x+z*z>min+15*Sqrt(min)+64)continue;
                float t=Clamp01((x*v.x+z*v.z)/(v.x*v.x+v.z*v.z+.00001f));
                x-=v.x*t;z-=v.z*t;
                float norm=x*x+z*z;
                if(norm<min){min=norm;routeUnder=lane;}
            }
        }
        if(TestingGround(q.x,q.z))return Min(Sqrt(min),1.61f);
        return Min(Sqrt(min),Max(0,Sqrt(q.x*q.x+q.z*q.z)-11f));
    }
    static int[] Faces(int rows,int columns){
        int[] triangles=new int[(rows-1)*(columns-1)*6];int t=0;
        for(int y=0;y<rows-1;y++)for(int x=0;x<columns-1;x++){
            int i=y*columns+x;
            triangles[t++]=i;triangles[t++]=i+columns;triangles[t++]=i+1;
            triangles[t++]=i+1;triangles[t++]=i+columns;triangles[t++]=i+columns+1;
        }
        return triangles;
    }
    static Mesh Grid(string name,Vector3[] pos,Vector2[] uv,Color32[] colors,int rows,int columns,Vector3[] grade=null){
        var mesh=new Mesh{name=name,indexFormat=pos.Length>65000?IndexFormat.UInt32:IndexFormat.UInt16};
        mesh.vertices=grade??pos;mesh.uv=uv;mesh.uv2=new Vector2[pos.Length];mesh.uv3=new Vector2[pos.Length];mesh.colors32=colors;mesh.triangles=Faces(rows,columns);
        // Reuse the ground samples when lighting the gravel apron. Its rim
        // turns down into the heath only to hide the coarse terrain mesh.
        mesh.RecalculateNormals();
        if(grade!=null)mesh.vertices=pos;
        mesh.RecalculateBounds();return mesh;
    }
    partial void CreateLand(){
        Route(P(0,3.9f),P(0,31),P(4,55),P(24,81),P(69,89),P(110,117),P(155,142),P(197,145),P(238,145),P(293,122),P(332,129),P(381,197),P(381,268),P(311,342),P(202,372),P(86,361),P(15,309),P(-32,296),P(-86,307),P(-112,262),P(-140,171),P(-120,100),P(-57,72),P(4,55));
        Route(P(-120,100),P(-162,81),P(-238,25),P(-289,-56),P(-278,-153),P(-308,-219),P(-372,-231),P(-419,-188),P(-394,-91),P(-325,-30),P(-289,-56));
        Route(P(332,129),P(377,82),P(460,55),P(514,-8),P(527,-89),P(566,-141),P(586,-221),P(536,-294),P(501,-354),P(448,-410),P(359,-449),P(272,-515),P(134,-519),P(38,-513),P(-143,-468),P(-207,-378),P(-253,-292),P(-308,-219));
        Route(P(580.19f,-175.48f),P(562,-182),P(547,-195),P(530,-205),P(511,-203));
        Route(P(-372,-231),P(-396,-235),P(-420,-256),P(-450,-261),P(-485,-235),P(-505,-214),P(-532,-210),P(-544,-188),P(-521,-166),P(-478,-170),P(-461,-148),P(-479,-115),P(-510,-99),P(-507,-73),P(-477,-56),P(-428,-78),P(-394,-91));
        const int width=80;
        var terrain=art.Mat("77844b",5,1,0,.12f);
        var olive=ColorOf("ddd9a8");var sand=ColorOf("ffecce");
        for(int rz=-5;rz<5;rz++)for(int rx=-5;rx<5;rx++){
            int count=(width+1)*(width+1);
            var pos=new Vector3[count];var uv=new Vector2[count];var colors=new Color32[count];
            int t=0;
            for(int iz=0;iz<=width;iz++)for(int ix=0;ix<=width;ix++){
                float x=(rx*width+ix)*2,z=(rz*width+iz)*2;
                pos[t]=E(x,z);uv[t]=new Vector2(x,z)*.278f;
                float sh=Shore(x,z);
                float noise=PerlinNoise(x*.083f+23,z*.083f+17);
                var tone=Color.Lerp(olive,Color.white,noise);
                tone=Color.Lerp(tone,sand,Mix(16,1,sh));
                colors[t++]=tone*(.64f+.36f*noise);
            }
            var m=Grid("Suviniemi ground",pos,uv,colors,width+1,width+1);
            var obj=Root("Heath",world,default);obj.gameObject.layer=Soil;
            Draw(obj,m,terrain,false);
            obj.gameObject.AddComponent<MeshCollider>().sharedMesh=m;
        }
        var dirt=art.Mat("b89d7e",4,1,0,.215f);
        int pass=0;
        foreach(var route in routes){
            float[] edge={-3.62f,-3.09f,-2.58f,-1.69f,-.96f,-.59f,0,.59f,.96f,1.69f,2.58f,3.09f,3.62f};
            int count=(route.Length*3-2)*edge.Length;
            Vector2[] lane=new Vector2[count];float along=1;
            var grade=new Vector3[count];
            Vector3 prev=route[0];
            Vector3[] pos=new Vector3[count];Vector2[] uv=new Vector2[count];Color32[] colors=new Color32[count];
            int k=0;
            for(int i=0;i<route.Length*3-2;i++){
                int j=i/3;float f=(i%3)/3f;
                Vector3 center=Vector3.Lerp(route[j],route[Min(j+1,route.Length-1)],f);
                Vector3 dir=(route[Min(j+1,route.Length-1)]-route[Max(0,j-1)]).normalized;
                if(i>0)along+=Vector3.Distance(prev,center);
                prev=center;
                var right=Vector3.Cross(Vector3.up,dir);
                foreach(float offset in edge){
                    float x=Abs(offset);
                    Vector3 a=center+right*offset;
                    a.y=Surface(a.x,a.z);grade[k]=a;
                    a.y+=.039f+(pass==4?.004f:pass*.009f)-.138f*Mix(3.05f,3.62f,x);
                    pos[k]=a;uv[k]=new Vector2(a.x,a.z)*.446f;lane[k]=new Vector2(offset,along);
                    float tint=x>2.54f?.895f:x<.59f?.853f:x>.69f&&x<1.7f?1:.88f;
                    colors[k++]=new Color(tint,tint,tint,1);
                }
            }
            var m=Grid("Soratiet",pos,uv,colors,route.Length*3-2,edge.Length,grade);
            m.uv2=lane;
            Draw(Root("Gravel road",world,default),m,dirt,false);pass++;
        }
        CreateWater();
        var yard=Root("Driveway",world,default);
        int size=49;var yardGrade=new Vector3[size*size];Vector3[] yardP=new Vector3[size*size];Vector2[] yardUV=new Vector2[size*size];Color32[] yardC=new Color32[size*size];
        for(int j=0;j<size;j++)for(int i=0;i<size;i++){
            float x=(i-24)*.55f,z=(j-24)*.55f+3;
            float radius=Sqrt(x*x+(z-3)*(z-3))+.63f*Sin(x+z*.73f);
            int idx=j*size+i;
            yardGrade[idx]=E(x,z);yardP[idx]=yardGrade[idx]+Vector3.up*(.011f-Mix(10,12,radius)*.15f);
            yardUV[idx]=new Vector2(x,z)*.446f;yardC[idx]=new Color(.895f,.895f,.895f,1);
        }
        Draw(yard,Grid("Driveway",yardP,yardUV,yardC,size,size,yardGrade),dirt,false);
        DecorateLand();
    }
    partial void DecorateLand();
}
}
