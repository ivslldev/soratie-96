using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using static Soratie.Art;

namespace Soratie {
public partial class Game
{
    sealed class Stand
    {
        public Vector3 origin;
        public int species;
        public Matrix4x4 matrix;
        public bool regrowth;
        public int level=-1;
    }
    sealed class GroveBatch
    {
        public readonly Mesh mesh;
        public readonly RenderParams draw;
        public readonly List<Matrix4x4> instances=new();
        public GroveBatch(Mesh mesh,Material m,bool shadows){
            this.mesh=mesh;
            draw=new RenderParams(m){receiveShadows=true,shadowCastingMode=shadows?ShadowCastingMode.On:ShadowCastingMode.Off,
                layer=0,lightProbeUsage=LightProbeUsage.Off,reflectionProbeUsage=ReflectionProbeUsage.Off};
        }
        readonly Matrix4x4[] scratch=new Matrix4x4[500];
        public void Submit(){
            for(int begin=0;begin<instances.Count;begin+=500){
                int n=Min(500,instances.Count-begin);
                instances.CopyTo(begin,scratch,0,n);
                Graphics.RenderMeshInstanced(draw,mesh,0,scratch,n);
            }
        }
    }
    readonly string[] trees={"Birch","Spruce","Pine","BirchMid","SpruceMid","PineMid","BirchFar","SpruceFar","PineFar","Grass","Lupin","Straw","Daisy","Fern","Bush","Boulder","Fireweed","Parsley","Timothy"};
    readonly List<Stand> forest=new();
    readonly List<GroveBatch> groups=new();
    readonly List<Transform> trunks=new();
    readonly List<Stand> nearTrees=new();
    readonly List<Stand> shrubs=new();
    Vector3 lastForest=Vector3.positiveInfinity,lastGrass=Vector3.positiveInfinity;
    const int raster=761;
    readonly float[] track=new float[raster*raster];
    static int MapI(float x)=>Clamp(RoundToInt(x*.5f)+380,0,raster-1);
    float RouteGap(float x,float z)=>track[MapI(z)*raster+MapI(x)];
    // Tree sites retain the original seed sequence. For small plants the distance
    // is measured to the polyline and sampled at the individual root.
    void DetailVerges(){
        foreach(var road in routes)for(int seg=1;seg<road.Length;seg++){
            Vector3 a=road[seg-1],v=road[seg]-a;
            float inv=1/Max(.0001f,v.sqrMagnitude);
            int x=MapI(a.x),z=MapI(a.z);
            for(int j=z-7;j<=z+7;j++)for(int i=x-7;i<=x+7;i++){
                float u=(i-380)*2-a.x,w=(j-380)*2-a.z;
                float f=Clamp01((u*v.x+w*v.z)*inv);
                u-=f*v.x;w-=f*v.z;
                int n=j*raster+i;
                track[n]=Min(track[n],Sqrt(u*u+w*w));
            }
        }
    }
    float GrassGap(float x,float z){
        float u=Clamp(x*.5f+380,0,759.998f),v=Clamp(z*.5f+380,0,759.998f);
        int i=(int)u+(int)v*raster;
        u-=(int)u;v-=(int)v;
        return Lerp(Lerp(track[i],track[i+1],u),Lerp(track[i+raster],track[i+raster+1],u),v);
    }
    void RoadsRaster(){
        System.Array.Fill(track,80);
        for(int lane=0;lane<4;lane++)foreach(var p in routes[lane]){
            int u=MapI(p.x),v=MapI(p.z);
            for(int y=v-10;y<=v+10;y++)for(int j=u-10;j<=u+10;j++){
                float x=(j-380)*2-p.x,z=(y-380)*2-p.z;
                int t=y*raster+j;
                track[t]=Min(track[t],Sqrt(x*x+z*z));
            }
        }
    }
    bool Clearing(float x,float z,float pad){
        bool Lot(float x0,float z0,float rx,float rz)=>Abs(x-x0)<rx+pad&&Abs(z-z0)<rz+pad;
        return TestingGround(x,z,pad+2)||AtHut(x,z,pad)||Lot(492,-201,29,19)||Lot(456,-201,15,4)||Lot(18,-201,11,9)||Lot(16,-187,3,9)||Lot(0,1,9,10)||Lot(13,-3,9,10)||Lot(-9,-15,7,7)||Lot(-10,-29,6,7)||Lot(2,-39,5,10)||Lot(204,151,28,28)||Lot(-137,166,23,21)||Lot(360,183,26,25)||
        Lot(104,-517,27,19)||Lot(-296,-216,19,23)||Lot(-10,295,16,19);
    }
    partial void DecorateLand(){
        DrawTransit();RoadsRaster();
        var tex=new Texture2D(2048,2048,TextureFormat.RGBA32,true,false){name="Kielo",filterMode=FilterMode.Trilinear,anisoLevel=2};
        tex.SetPixelData(Resources.Load<TextAsset>("Leaves").bytes,0);tex.Apply(true,true);
        Shader.SetGlobalTexture("_Leaves",tex);
        var bark=new Texture2D(768,2048,TextureFormat.RGBA32,true,true){name="Tuohi",filterMode=FilterMode.Trilinear,anisoLevel=8};
        bark.SetPixelData(Resources.Load<TextAsset>("Tuohi").bytes,0);bark.Apply(true,true);
        Shader.SetGlobalTexture("_Tuohi",bark);
        Material canopy=new Material(Resources.Load<Shader>("Foliage")){enableInstancing=true,name="Summer wind"};
        for(int i=0;i<trees.Length;i++)groups.Add(new GroveBatch(art.library[trees[i]],i==15?art.solid:canopy,i<6||i>=14));
        var rand=new System.Random(59212);
        float R()=>(float)rand.NextDouble();
        void Plant(int id,float x,float z,float size){
            var pos=E(x,z,-.04f);
            if(FieldVacancy(x,z,1.482f)||x>342&&x<402&&Abs(z-(.794f*x-89.11f))<8){R();return;}
            forest.Add(new Stand{origin=pos,species=id,matrix=Matrix4x4.TRS(pos,Q(0,360*R()),Vector3.one*size)});
        }
        for(int i=0;i<41769;i++){
            float x=R()*1490-745,z=R()*1490-745;
            if(Clearing(x,z,2)||Shore(x,z)<8||RouteGap(x,z)<7.3f)continue;
            float density=PerlinNoise(x*.014f+74,z*.014f+61);
            if(R()>.19f+.78f*Mix(.29f,.59f,density))continue;
            float choice=PerlinNoise(x*.023f+8,z*.023f+35)+R()*.18f;
            int id=choice<.46f?0:choice<.65f?1:2;
            float scale=Lerp(.51f,1.41f,R());
            Plant(id,x,z,scale);
            if(R()<.36f)Plant(R()<.17f?15:14,x+1.24f,z+1.37f,.49f+R()*1.36f);
        }
        foreach(var p in new[]{P(8.5f,8.9f),P(-11.4f,6),P(-7.21f,11.67f),P(10.41f,15.24f),P(-8.6f,20.6f),P(-7.7f,27.6f),P(10.4f,25),P(-13.4f,27),P(7.9f,36),P(-15.3f,39),P(5.7f,-12.8f),P(-5.4f,-10.1f),P(11.4f,-18.6f),P(-22.5f,-9.42f),P(21.2f,7.38f)}){
            Plant(R()>.31f?0:2,p.x,p.z,.74f+R()*.45f);
            Plant(14,p.x+1.56f,p.z-.72f,.54f+R()*.62f);
        }
        for(int j=0;j<221;j++){
            float x=19+(R()-.5f)*78,z=-206+(R()-.5f)*58;
            if(Shore(x,z)<4||Clearing(x,z,1.11f))continue;
            Plant(R()<.16f?15:R()<.37f?14:R()<.19f?0:R()<.67f?2:1,x,z,.58f+R()*.68f);
        }
        RallyClearing();DetailVerges();
        forest.RemoveAll(t=>t.origin.x> -21&&t.origin.x< -2&&t.origin.z>4&&t.origin.z<20);
        Debug.Log("Tree and shrub locations: "+forest.Count);
        PlaceVillage();Sow();BuildPihlaja();
    }
    partial void PlaceVillage();
    void UpdateForest(){
        if(groups.Count==0)return;
        Vector3 pos=cam.transform.position;
        if((lastForest-pos).sqrMagnitude>5f){
            lastForest=pos;nearTrees.Clear();
            for(int b=0;b<9;b++)groups[b].instances.Clear();
            groups[14].instances.Clear();groups[15].instances.Clear();
            foreach(var tree in forest){
                float sq=(tree.origin-pos).sqrMagnitude;
                if(sq>550*550)continue;
                int kind=tree.species;
                if(kind<3){
                    int lod=sq<39*39?0:sq<114*114?3:6;
                    groups[kind+lod].instances.Add(tree.matrix);
                    if(sq<33*33)nearTrees.Add(tree);
                }else if(sq<94*94){
                    groups[kind].instances.Add(tree.matrix);
                    if(kind==15&&sq<30*30)nearTrees.Add(tree);
                }
            }
            for(int j=0;j<Max(nearTrees.Count,trunks.Count);j++){
                if(j>=trunks.Count){
                    var t=Root("Trunk",world,default);
                    var col=t.gameObject.AddComponent<CapsuleCollider>();
                    col.center=V(0,2,0);col.height=4;col.radius=.18f;
                    trunks.Add(t);
                }
                var proxy=trunks[j];
                proxy.gameObject.SetActive(j<nearTrees.Count);
                if(j<nearTrees.Count){
                    var tree=nearTrees[j];proxy.position=tree.origin;
                    proxy.localScale=(tree.species==15?V(4.6f,.212f,4.6f):Vector3.one)*tree.matrix.lossyScale.x;
                }
            }
        }
        if((pos-lastGrass).sqrMagnitude>8.41f){
            lastGrass=pos;DustRoadside(pos);
            for(int b=9;b<14;b++)groups[b].instances.Clear();
            for(int b=16;b<19;b++)groups[b].instances.Clear();
            int cx=FloorToInt(pos.x),cz=FloorToInt(pos.z);
            for(int z=cz-52;z<cz+52;z++)for(int x=cx-52;x<cx+52;x++){
                int sq=(x-cx)*(x-cx)+(z-cz)*(z-cz);
                if(sq>52*52)continue;
                uint seed=unchecked((uint)(x*374761393+z*668265263+88177));
                float R(){
                    seed^=seed>>16;seed*=2146121005u;seed^=seed>>15;seed*=2221713035u;seed^=seed>>16;
                    return (seed&65535)/65535f;
                }
                float shore=Shore(x,z),road=RouteGap(x,z);
                bool grazed=(Abs(x-359)<14&&Abs(z-194)<13||Abs(x-418)<22&&Abs(z-241)<33);
                if(TestingGround(x,z,1.31f)||FieldVacancy(x,z,-.48f)&&!grazed||AtHut(x,z,.29f)||Abs(x-497)<23&&Abs(z+201)<14||Abs(x-467)<20&&Abs(z+201)<2.1f||road<2.13f||shore<1.2f||(Abs(x-18)<11&&Abs(z+201)<9)||(Abs(x-16)<2&&Abs(z+187)<9)||(x*x+(z-3)*(z-3))<99||Abs(x-204)<23&&Abs(z-155)<13||Abs(x+128)<5.2f&&Abs(z-166)<5.6f||Abs(x+134)<6&&Abs(z-166)<3.1f||Abs(x-14)<7&&Abs(z+1)<8||Abs(x+10)<4.7f&&Abs(z+29)<4.31f)continue;
                float noise=PerlinNoise(x*.079f+171,z*.079f+59);
                float patch=PerlinNoise(x*.166f+371,z*.166f+135);
                if(grazed&&(Abs(x-357)<3.5f&&Abs(z-194)<2.58f||Abs(x-407)<8&&Abs(z-243)<15||Abs(x-404)<12&&Abs(z-232)<4||Abs(x-363)<6&&Abs(z-194)<3.21f||Abs(x-418)<5&&Abs(z-243)<10||Abs(x-414)<7&&Abs(z-220)<7))continue;
                bool ditch=road<6.5f, reed=shore<10;
                int count=ditch?4:sq>36*36?1:noise>.55f?3:2;
                for(int j=0;j<count;j++){
                    float px=x+R(),pz=z+R();
                    int id=reed?11:ditch&&R()<.22f&&noise>.416f?10:R()<.071f?12:noise<.334f&&R()<.45f?13:9;
                    float scale=(.33f+.76f*noise)*(.59f+R()*.78f);
                    if(grazed){id=R()<.041f?12:9;scale*=.492f;}
                    if(reed)scale*=1.45f;
                    if(sq>41*41)scale*=Lerp(1,.06f,InverseLerp(1681,2704,sq));
                    if(px> -18.9f&&px< -3.1f&&pz>6.6f&&pz<16.6f)continue;
                    float gap=Rim(px,pz);
                    if(gap<(id==10?.296f:-.218f))continue;
                    if(gap<1.061f)scale*=.386f+.614f*Mix(-.211f,1.05f,gap);
                    if(px< -253&&pz< -11&&((stopwatchBox!=null&&(P(px,pz)-P(stopwatchBox.position.x,stopwatchBox.position.z)).sqrMagnitude<18)))continue;
                    if(!grazed&&!reed){
                        if(id==10){
                            if(patch<.43f)id=16;
                            else if(patch>.59f)id=17;
                        }
                        else if(id==12&&patch>.483f)id=17;
                        else if(id==9&&patch>.569f&&j==0)id=18;
                        if(id>=16&&id<=17)scale*=.84f;
                    }
                    var p=E(px,pz,-.019f);
                    groups[id].instances.Add(Matrix4x4.TRS(p,Q(0,360*R()),V(scale*1.63f,scale,scale*1.63f)));
                }
            }
        }
        foreach(var batch in groups)batch.Submit();
        foreach(var patch in shoulderGroups)patch.Submit();
    }
}
}
