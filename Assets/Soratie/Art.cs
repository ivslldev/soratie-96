using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Soratie
{
public sealed class Art
{
    public readonly Dictionary<string, Mesh> library=new();
    public readonly Material solid,glass;
    readonly Dictionary<string,Material> finishes=new();
    public int sourceTriangles;
    public static Color ColorOf(string hex){
        if(!ColorUtility.TryParseHtmlString("#"+hex,out var c)) return Color.magenta;
        return c;
    }
    public Art(){
        var noise=new Texture2D(1024,1024,TextureFormat.RGBA32,true,true){name="Lapped noise",wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Trilinear,anisoLevel=4};
        noise.SetPixelData(Resources.Load<TextAsset>("Field").bytes,0);
        noise.Apply(true,true);
        Shader.SetGlobalTexture("_NoiseTex",noise);
        var aggregate=new Texture2D(2048,2048,TextureFormat.RGBA32,true,true){
            name="Graded gravel",wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Trilinear,anisoLevel=8};
        aggregate.SetPixelData(Resources.Load<TextAsset>("Sora").bytes,0);
        aggregate.Apply(true,true);
        Shader.SetGlobalTexture("_Gravel",aggregate);
        solid=new Material(Resources.Load<Shader>("Workshop")){name="Workshop",enableInstancing=true};
        solid.SetFloat("_Cull",0);
        glass=new Material(Resources.Load<Shader>("Glass")){name="Slightly smoked"};
        foreach(var blob in Resources.LoadAll<TextAsset>("Models")){
            using var rd=new BinaryReader(new MemoryStream(blob.bytes));
            if(rd.ReadUInt32()!=0x36395253)throw new InvalidDataException(blob.name);
            int groups=rd.ReadInt32();
            for(int group=0;group<groups;group++){
                var key=rd.ReadString();
                int count=rd.ReadInt32(),numIndices=rd.ReadInt32();
                if(count<1||count>3000000||numIndices<=0||numIndices%3!=0||rd.BaseStream.Length-rd.BaseStream.Position<40L*count+4L*numIndices)throw new InvalidDataException(blob.name+" / "+key);
                Vector3[] v=new Vector3[count],n=new Vector3[count];
                Vector2[] u=new Vector2[count],ms=new Vector2[count],style=new Vector2[count];
                Color32[] colors=new Color32[count];
                for(int k=0;k<count;k++){
                    v[k]=new Vector3(rd.ReadSingle(),rd.ReadSingle(),rd.ReadSingle());
                    n[k]=new Vector3(rd.ReadSingle(),rd.ReadSingle(),rd.ReadSingle());
                    u[k]=new Vector2(rd.ReadSingle(),rd.ReadSingle());
                    colors[k]=new Color32(rd.ReadByte(),rd.ReadByte(),rd.ReadByte(),rd.ReadByte());
                    ms[k]=new Vector2(rd.ReadByte()/255f,rd.ReadByte()/255f);
                    style[k]=new Vector2(rd.ReadByte(),rd.ReadByte()/32f);
                }
                int[] idx=new int[numIndices];
                Buffer.BlockCopy(rd.ReadBytes(numIndices*4),0,idx,0,numIndices*4);
                var mesh=new Mesh{name=key,indexFormat=count>65534?IndexFormat.UInt32:IndexFormat.UInt16};
                mesh.vertices=v;mesh.normals=n;mesh.colors32=colors;mesh.uv=u;mesh.uv2=ms;mesh.uv3=style;
                mesh.triangles=idx;mesh.RecalculateBounds();
                library.Add(key,mesh);
                sourceTriangles+=numIndices/3;
            }
        }
        Debug.Log("Blender models: "+library.Count+" meshes, "+sourceTriangles+" triangles in library");
    }
    public static Transform Root(string name,Transform parent,Vector3 p,float yaw=0){
        var t=new GameObject(name).transform;
        t.SetParent(parent,false);t.localPosition=p;t.localRotation=Quaternion.Euler(0,yaw,0);
        return t;
    }
    public static MeshRenderer Draw(Transform t,Mesh mesh,Material mat,bool shadow=true){
        t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        var renderer=t.gameObject.AddComponent<MeshRenderer>();
        renderer.sharedMaterial=mat;
        if(!shadow)renderer.shadowCastingMode=ShadowCastingMode.Off;
        return renderer;
    }
    public Transform Model(string name,Transform parent,Vector3 p,float yaw=0,float scale=1){
        Transform t=Root(name,parent,p,yaw);
        if(library.TryGetValue(name,out var m)) Draw(t,m,solid);
        else Debug.LogError("Missing model "+name);
        if(library.TryGetValue(name+"_glass",out var gl)) Draw(Root("glass",t,default),gl,glass,false);
        t.localScale=Vector3.one*scale;return t;
    }
    public Material Mat(string tint,int kind=0,float size=1,float metal=0,float smooth=.28f){
        string key=tint+"_"+kind+"_"+size+"_"+metal+"_"+smooth;
        if(!finishes.TryGetValue(key,out var m)){
            m=new Material(solid){name=key};
            m.SetColor("_Tint",ColorOf(tint));m.SetFloat("_Surface",kind);
            m.SetFloat("_Metal",metal);m.SetFloat("_Smooth",smooth);m.SetFloat("_Size",size);
            finishes.Add(key,m);
        }
        return m;
    }
    public static BoxCollider Box(Transform t,Vector3 center,Vector3 size,int layer=0){
        var c=t.gameObject.AddComponent<BoxCollider>();
        t.gameObject.layer=layer;
        c.center=center;c.size=size;return c;
    }
    public static Transform Block(Transform parent,Vector3 p,Vector3 size,Material mat,bool solid=false,float yaw=0){
        var go=GameObject.CreatePrimitive(PrimitiveType.Cube);
        var t=go.transform;t.SetParent(parent,false);t.localPosition=p;t.localScale=size;
        t.localRotation=Quaternion.Euler(0,yaw,0);
        go.GetComponent<MeshRenderer>().sharedMaterial=mat;
        if(!solid){var col=go.GetComponent<BoxCollider>();col.enabled=false;Object.Destroy(col);}
        return t;
    }
}
}
