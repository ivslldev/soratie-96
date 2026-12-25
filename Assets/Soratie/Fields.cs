using UnityEngine;
using System.Collections.Generic;
using static Soratie.Art;
using static UnityEngine.Mathf;
namespace Soratie {
public partial class Game{
    // A field owns a small soil-space pressure map. Resolution ~17 cm.
    // Distance canopy, stalks and the two separate tyre grooves share that map.
    sealed class Pelto{
        public readonly float x,z,w,d,a,b,height;
        public readonly Vector3 origin;
        public readonly string tone;
        public readonly bool cut;
        public Texture2D lies;
        public GroveBatch grain;
        public float lastPressure;
        public Vector3 lastStep=Vector3.positiveInfinity,lastTyre=Vector3.positiveInfinity;
        public bool dirty;
        public Pelto(int x,int z,int halfWidth,int halfDepth,int degrees,float h,string rgb){
            this.x=x;this.z=z;w=halfWidth;d=halfDepth;a=Cos(degrees*Deg2Rad);b=Sin(degrees*Deg2Rad);
            origin=P(x,z);tone=rgb;height=h;cut=h<.22f;
        }
        public Vector3 Point(float u,float v)=>P(x+u*a+v*b,z+v*a-u*b);
        public void Local(float px,float pz,out float u,out float v){
            float l=px-x,k=pz-z;
            u=a*l-b*k;v=b*l+a*k;
        }
        public bool Within(float px,float pz,float expand){
            Local(px,pz,out float u,out float v);
            return Abs(u)<w+expand&&Abs(v)<d+expand;
        }
        public float Edge(float u,float v){
            float sx=Abs(u)-w+3.58f,sz=Abs(v)-d+3.58f;
            if(sx<=0||sz<=0)return 3.58f-Max(sx,sz);
            return 3.58f-Sqrt(sx*sx+sz*sz);
        }
        public void Pressure(Vector3 p,float size,byte force){
            Local(p.x,p.z,out float u,out float v);
            if(Edge(u,v)<-.54f)return;
            var data=lies.GetRawTextureData<byte>();
            float fx=(u+w)*6-.5f,fy=(v+d)*6-.5f;
            int radius=CeilToInt(6*size);
            int j=RoundToInt(fy),k=RoundToInt(fx);
            for(int iz=Max(0,j-radius);iz<=Min(j+radius,lies.height-1);iz++)
                for(int ix=Max(0,k-radius);ix<=Min(k+radius,lies.width-1);ix++){
                    float sq=(ix-fx)*(ix-fx)+(iz-fy)*(iz-fy);
                    byte value=(byte)(force*Mix(size*size*36,1.14f,sq));
                    int index=iz*lies.width+ix;
                    if(value>data[index]){data[index]=value;dirty=true;}
                }
        }
    }
    readonly Pelto[] fields={
        new Pelto(80,65,29,13,-21,.76f,"bdbe5b"),
        new Pelto(109,151,47,17,-29,.128f,"a6ac58"),
        new Pelto(282,169,37,24,-6,.863f,"e1c566"),
        new Pelto(317,249,46,34,13,.807f,"b5bf60"),
        new Pelto(211,326,71,18,12,.836f,"d6bd5a"),
        new Pelto(112,326,24,14,-22,.153f,"b0ad53"),
        new Pelto(-72,209,37,43,-16,.762f,"bbbc61"),
        new Pelto(-168,242,24,37,-14,.127f,"acad6b"),
        new Pelto(426,164,24,33,-14,.944f,"ddc768"),
        new Pelto(467,242,23,49,9,.146f,"99ae69"),
        new Pelto(-235,-41,24,34,-27,.945f,"bac158"),
        new Pelto(-338,-154,25,31,13,.191f,"99ac69"),
        new Pelto(-243,-332,43,22,-39,.745f,"bece63"),
        new Pelto(148,-566,45,18,0,.153f,"b0ab56"),
        new Pelto(532,-321,34,17,34,.769f,"ccbc5b")
    };
    bool FieldVacancy(float x,float z,float pad){
        if(Abs(x-418)<22+pad&&Abs(z-241)<33+pad||Abs(x-397)<11+pad&&Abs(z-232)<4+pad
            ||Abs(x-359)<14+pad&&Abs(z-194)<13+pad
            ||Abs(x-274)<9+pad&&Abs(z-302)<8+pad||Abs(x-149)<8+pad&&Abs(z-107)<6+pad
            ||Abs(x+184)<10+pad&&Abs(z-200)<9+pad||Abs(x+378)<10+pad&&Abs(z+136)<7+pad
            ||Abs(x-131)<11+pad&&Abs(z+539)<9+pad||Abs(x-464)<9+pad&&Abs(z+366)<7+pad)return true;
        if(RouteGap(x,z)<6)return false;
        for(int j=0;j<fields.Length;j++)if(fields[j].Within(x,z,pad))return true;
        return false;
    }
    static Mesh Rye(){
        var pos=new List<Vector3>();var uv=new List<Vector2>();var c=new List<Color32>();var indices=new List<int>();
        var mode=new List<Vector2>();
        var rand=new System.Random(954);
        for(int j=0;j<3;j++){
            float a=j*PI/3+.372f;
            Vector3 v=P(Cos(a),Sin(a)),right=P(v.z,-v.x);
            int first=pos.Count;
            for(int i=0;i<4;i++){
                float u=i/3f;
                Vector3 p=v*((u-.5f)*1.589f)+right*(.171f+.22f*(float)rand.NextDouble());
                for(int k=0;k<2;k++){
                    pos.Add(p+Vector3.up*(k==1?1:-.145f));
                    mode.Add(new Vector2(.222f,2));
                    c.Add(Color.white);uv.Add(new Vector2(u*.997f+.0015f,k));
                }
                if(i==0)continue;
                int s=first+(i-1)*2;
                indices.Add(s);indices.Add(s+1);indices.Add(s+2);
                indices.Add(s+1);indices.Add(s+3);indices.Add(s+2);
            }
        }
        var m=new Mesh{name="Winter rye strips"};m.SetVertices(pos);m.SetUVs(0,uv);m.SetUVs(1,mode);
        m.SetColors(c);m.SetTriangles(indices,0);m.RecalculateBounds();return m;
    }
    void Sow(){
        var tex=new Texture2D(1024,512,TextureFormat.RGBA32,true){name="Ruis",filterMode=FilterMode.Trilinear,wrapMode=TextureWrapMode.Clamp,anisoLevel=2};
        tex.SetPixelData(Resources.Load<TextAsset>("Ruis").bytes,0);
        tex.Apply(true,true);Shader.SetGlobalTexture("_Ruis",tex);
        var rye=Rye();var crop=Resources.Load<Shader>("Pelto");
        foreach(var f in fields){
            var mat=new Material(crop){enableInstancing=true,name="Ruis "+f.x};
            mat.SetVector("_Location",new Vector4(f.x,f.z,f.a,f.b));
            mat.SetVector("_Plot",new Vector4(.5f/f.w,.5f/f.d,f.height,f.cut?1:0));
            mat.SetColor("_Hue",ColorOf(f.tone));
            f.lies=new Texture2D((int)(12*f.w),(int)(12*f.d),TextureFormat.R8,false,true){
                name="Wheel pressure",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
            var data=f.lies.GetRawTextureData<byte>();for(int j=0;j<data.Length;j++)data[j]=0;
            f.lies.Apply(false,false);mat.SetTexture("_Bends",f.lies);
            int rows=1+(int)(2*f.d),cols=1+(int)(2*f.w);
            var xyz=new Vector3[rows*cols];var uv=new Vector2[xyz.Length];var c=new Color32[xyz.Length];var mode=new Vector2[xyz.Length];
            for(int j=0;j<rows;j++)for(int k=0;k<cols;k++){
                int id=j*cols+k;
                float u=k-f.w,v=j-f.d;
                var p=f.Point(u,v);float t=StandFraction(f,p,u,v);
                xyz[id]=E(p.x,p.z,-.062f);
                mode[id]=new Vector2((f.height+.071f)*t,0);
                uv[id]=new Vector2(u,v);
                c[id]=Color.white;
            }
            var m=Grid("Vainio",xyz,uv,c,rows,cols);
            m.uv2=mode;m.bounds=new Bounds(m.bounds.center,m.bounds.size+V(0,2.4f,0));
            Draw(Root("Vainio",world,default),m,mat,false);
            if(!f.cut)f.grain=new GroveBatch(rye,mat,false);
        }
    }
    float StandFraction(Pelto f,Vector3 p,float u,float v){
        float bank=Min(f.Edge(u,v),Min(RouteGap(p.x,p.z)-5.7f,Shore(p.x,p.z)-10));
        float t=Mix(.17f,2.06f,bank);
        float wave=PerlinNoise(p.x*.218f+778,p.z*.218f+328);
        return t*(.87f+.215f*wave);
    }
    Vector3 lastCropBuild=Vector3.positiveInfinity;
    void TendFields(){
        Vector3 eye=cam.transform.position;
        bool move=(eye-lastCropBuild).sqrMagnitude>9;
        if(move)lastCropBuild=eye;
        foreach(var f in fields){
            if(!f.Within(eye.x,eye.z,68.1f))continue;
            if(f.Within(car.position.x,car.position.z,3)&&(f.lastTyre-car.position).sqrMagnitude>.0144f){
                if((car.position-f.lastTyre).sqrMagnitude>4)f.lastTyre=car.position;
                int n=Max(1,CeilToInt((car.position-f.lastTyre).magnitude*6));
                for(int j=1;j<=n;j++){
                    var center=Vector3.Lerp(f.lastTyre,car.position,j/(float)n);
                    var offset=.641f*car.right;
                    f.Pressure(center,1.015f,88);
                    f.Pressure(center-offset,.418f,255);f.Pressure(center+offset,.418f,255);
                }
                f.lastTyre=car.position;
            }
            if(!driving&&!boating&&!onBus&&f.Within(eye.x,eye.z,.68f)&&(f.lastStep-eye).sqrMagnitude>.0182f){
                f.Pressure(eye,.433f,183);f.lastStep=eye;
            }
            if(f.dirty&&(Time.time-f.lastPressure>.041f||Time.time<f.lastPressure)){
                f.lastPressure=Time.time;f.lies.Apply(false,false);f.dirty=false;
            }
            if(f.cut)continue;
            if(move){
                var batch=f.grain.instances;
                batch.Clear();
                int cx=FloorToInt(eye.x),cz=FloorToInt(eye.z);
                for(int i=cx-59;i<=cx+59;i++)for(int j=cz-59;j<=cz+59;j++){
                    int sq=(i-cx)*(i-cx)+(j-cz)*(j-cz);
                    if(sq>3350||!f.Within(i,j,1.61f))continue;
                    uint r=unchecked((uint)(i*374761393+j*668265263+71001));
                    float R(){
                        r^=r>>16;r*=2146121005u;r^=r>>15;r*=2221713035u;r^=r>>16;
                        return (r&65535)/65535f;
                    }
                    float x=i+.12f+R()*.76f,z=j+.12f+R()*.76f;f.Local(x,z,out float u,out float v);
                    var p=E(x,z,-.024f);
                    float scale=f.height*StandFraction(f,p,u,v);
                    if(scale<.09f)continue;
                    batch.Add(Matrix4x4.TRS(p,Q(0,360*R()),V(1.116f,scale*Lerp(1.024f,1.179f,R()),1.116f)));
                    if(sq<921){
                        float fade=1-Mix(296,921,sq);
                        Vector3 q=E(i+1.213f-(x-i),j+1.061f-(z-j),-.042f);
                        batch.Add(Matrix4x4.TRS(q,Q(0,360*R()),V(.91f,scale*(.33f+.669f*fade),.91f)));
                    }
                }
            }
            f.grain.Submit();
        }
    }
}
}
