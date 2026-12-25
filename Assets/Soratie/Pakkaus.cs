using System.IO;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Soratie.Art;

namespace Soratie {
public partial class Game {
    Texture2D printWrappers;
    Material groceryInk;
    readonly List<Mesh> wrapperMeshes=new();
    readonly Mesh[] packPrint=new Mesh[7];
    sealed class Strip {
        readonly List<Vector3> pos=new(),norm=new();
        readonly List<Vector2> coord=new();
        readonly List<int> triangles=new();
        public void Add(int id,Vector3 p,float w,float h,float yaw=0,float radius=0){
            var axis=Q(0,yaw);
            int steps=radius>0?18:1;
            for(int j=0;j<=steps;j++){
                float f=j/(float)steps,x=(f-.5f)*w;
                float angle=radius>0?-x/radius:0;
                Vector3 n=axis*V(Sin(angle),0,Cos(angle));
                Vector3 center=p+(radius>0?n*radius:axis*V(-x,0,0));
                int k=pos.Count;
                for(int l=0;l<2;l++){
                    pos.Add(center+Vector3.up*((l-.5f)*h));norm.Add(n);
                    coord.Add(new Vector2((id%8+.018f+f*.964f)*.125f,1-(id/8+.961f-l*.922f)*.125f));
                }
                if(j>0){
                    triangles.Add(k-2);triangles.Add(k-1);triangles.Add(k);
                    triangles.Add(k);triangles.Add(k-1);triangles.Add(k+1);
                }
            }
        }
        public Mesh Mesh(string id){
            var mesh=new Mesh{name=id+" printed labels"};
            mesh.SetVertices(pos);mesh.SetNormals(norm);mesh.SetUVs(0,coord);mesh.SetTriangles(triangles,0);
            mesh.UploadMeshData(true);return mesh;
        }
    }
    Mesh PrintBatch(Strip s,string id){
        var mesh=s.Mesh(id);wrapperMeshes.Add(mesh);
        return mesh;
    }
    static readonly string[] products={"MaitoPakkaus","Grillipaketti","Kahvipussi","Limsa0","TuliOljy","Limsa1","KuikkaKori"};
    Transform Package(int item,Transform parent,Vector3 p,float yaw=0){
        var ob=art.Model(products[item],parent,p,yaw);
        var label=Root("Price and package",ob,default);
        Draw(label,packPrint[item==5?3:item],groceryInk,false);
        return ob;
    }
    void ImprintGoods(){
        for(int k=0;k<7;k++){
            if(k==5)continue;
            Strip s=new();
            foreach(float yaw in new[]{0f,180f}){
                var q=Q(0,yaw);
                switch(k){
                    case 0:s.Add(22,q*V(0,.108f,.0705f),.128f,.127f,yaw);break;
                    case 1:s.Add(23,q*V(0,.04f,.177f),.191f,.039f,yaw);break;
                    case 2:s.Add(24,q*V(0,.134f,.0873f),.141f,.178f,yaw);break;
                    case 3:s.Add(25,V(0,.093f,0),.119f,.074f,yaw,.0433f);break;
                    case 4:s.Add(26,q*V(0,.125f,.0846f),.141f,.119f,yaw);break;
                    case 6:s.Add(42,q*V(0,.125f,.245f),.167f,.071f,yaw);break;
                }
            }
            packPrint[k]=PrintBatch(s,products[k]);
        }
    }
    void ApplyShelf(string file,Transform parent){
        var data=Resources.Load<TextAsset>(file);
        using var r=new BinaryReader(new MemoryStream(data.bytes));
        int prints=r.ReadInt32(),goodsCount=r.ReadInt32();
        float F()=>r.ReadSingle();
        Vector3 P()=>V(F(),F(),F());
        Strip s=new();
        for(int i=0;i<prints;i++)s.Add(r.ReadInt32(),P(),F(),F(),F(),F());
        Draw(Root(file,parent,default),PrintBatch(s,file),groceryInk,false);
        for(int i=0;i<goodsCount;i++){
            int index=r.ReadInt32();var p=P();float yaw=F();
            var stack=shelves[index];
            var model=Package(index==3&&stack.Count%2==0?5:index,parent,p,yaw);
            stack.Add(model);
        }
    }
    void PackStore(){
        printWrappers=new Texture2D(2048,1024,TextureFormat.RGB24,true,false){
            name="Kylän kauppa",filterMode=FilterMode.Trilinear,anisoLevel=8};
        printWrappers.SetPixelData(Resources.Load<TextAsset>("Pakkaus").bytes,0);printWrappers.Apply(true,true);
        groceryInk=new Material(Resources.Load<Shader>("Pakkaus")){mainTexture=printWrappers};
        ImprintGoods();
        ApplyShelf("Varasto",world);ApplyShelf("Kauppalista",market);
        FitKori();RegisterDisplay();TestSignage();
    }
    void ReleaseStore(){
        foreach(var m in wrapperMeshes)if(m)Destroy(m);
        wrapperMeshes.Clear();
        if(tillDisplay)Destroy(tillDisplay);
        if(printWrappers)Destroy(printWrappers);if(groceryInk)Destroy(groceryInk);
    }
}
}
