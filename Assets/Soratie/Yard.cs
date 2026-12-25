using System.Collections.Generic;
using UnityEngine;
using static Soratie.Art;
using static UnityEngine.Mathf;

namespace Soratie {
public partial class Game
{
    void GravelLot(float cx,float cz,float rx,float rz){
        aprons.Add(new Vector4(cx,cz,rx,rz));
        int cols=CeilToInt(rx*2.8f)+1,rows=CeilToInt(rz*2.8f)+1;
        var grade=new Vector3[rows*cols];Vector3[] pts=new Vector3[rows*cols];Vector2[] uv=new Vector2[pts.Length];Color32[] color=new Color32[pts.Length];
        for(int i=0;i<rows;i++)for(int j=0;j<cols;j++){
            float u=j*2f/(cols-1)-1,v=i*2f/(rows-1)-1;
            float x=cx+rx*u,z=cz+rz*v;
            float k=Pow(Pow(u,4)+Pow(v,4),.25f)+.029f*Sin(x+z*.73f);
            int idx=i*cols+j;
            grade[idx]=E(x,z);pts[idx]=grade[idx]+Vector3.up*(.021f-.18f*Mix(.89f,1,k));
            uv[idx]=new Vector2(x,z)*.446f;
            color[idx]=new Color(.895f,.895f,.895f,1);
        }
        Draw(Root("Gravel",world,default),Grid("Parking",pts,uv,color,rows,cols,grade),art.Mat("b89d7e",4,1,0,.215f),false);
    }
    Transform Sign(float x,float z,int code,float yaw){
        var t=Place("Sign",E(x,z),yaw);
        Print(t,code,V(0,2.041f,.059f),2.128f,.495f,180);
        Box(t,V(0,1.005f,0),V(.131f,2.186f,.143f));
        return t;
    }
    void Lines(params Vector3[] points){
        var poles=new List<Transform>();
        for(int i=0;i<points.Length;i++){
            var fwd=points[Min(i+1,points.Length-1)]-points[Max(0,i-1)];
            var p=points[i];
            var t=Place("PowerPole",E(p.x,p.z),Atan2(fwd.x,fwd.z)*Rad2Deg);
            Box(t,V(0,3.902f,0),V(.279f,8.32f,.279f));
            poles.Add(t);
        }
        var mat=art.Mat("282721",0,1,.45f,.22f);
        foreach(float x in new[]{-.972f,-.39f,.39f,.972f}){
            int n=(poles.Count-1)*12+1;
            Vector3[] verts=new Vector3[n*4];Vector2[] uv=new Vector2[n*4];Color32[] colors=new Color32[n*4];
            for(int i=0;i<n;i++){
                int j=Min(i/12,poles.Count-2);float t=(i-j*12)/12f;
                var a=poles[j].TransformPoint(V(x,8.341f,0));var b=poles[j+1].TransformPoint(V(x,8.341f,0));
                var p=Vector3.Lerp(a,b,t)-Vector3.up*(t*(1-t)*.107f*Vector3.Distance(a,b));
                Vector3 right=Vector3.Cross((b-a).normalized,Vector3.up);
                for(int k=0;k<4;k++){
                    int q=i*4+k;
                    float ang=k*2*PI/3;
                    verts[q]=p+.021f*(right*Sin(ang)+Vector3.up*Cos(ang));
                    colors[q]=Color.white;
                }
            }
            Draw(Root("Cable",world,default),Grid("Telephone line",verts,uv,colors,n,4),mat,false);
        }
    }
    partial void MakeYard(){
        jetty=Place("Jetty",V(2,-.775f,-37.25f),-4);
        RigRod();
        var post=Place("Postbox",E(-4.51f,18.81f),84);
        Print(post,21,V(0,1.212f,.291f),.29f,.079f,180);
        Target("mail","Заглянуть в почтовый ящик",post,V(0,1.292f,.21f),.337f);
        Place("LeanTo",E(-10,.01f-14.02f,.164f),90);
        for(int i=0;i<3;i++)Place("Fence",E(9.35f+i*2.82f,8.082f+i*.25f),-5);
        Sign(8.69f,53.11f,10,195);
        Sign(-3.52f,48.45f,31,9);
        Sign(171.69f,139.68f,9,-74);
        Sign(232,140.09f,9,78);
        Sign(-132,105,30,80);
        Sign(-135.62f,178.72f,31,-24);
        Sign(-136.04f,158.74f,30,171);
        Sign(325.48f,120.63f,19,-69);
        Lines(P(-8.93f,5.03f),P(-7.2f,31),P(-7.819f,52),P(1.25f,69),P(22.53f,87.528f),P(55.83f,94.33f),P(79.16f,104.82f),P(103.15f,122.42f),P(129.04f,138.06f),P(152.43f,148.63f),P(175.98f,158.79f),P(181.677f,178.628f),P(205.188f,171.422f),P(239,152),P(266,139),P(291,130.5f),P(322.3f,133.37f),P(344.8f,161.31f),P(362.42f,178.92f),P(379.4f,209),P(398.81f,229.12f),P(409.37f,250.62f));
    }
    partial void MoreLocalPrompts(){
        if(activeSpot.key=="fishing"){
            prompt="[E]   Взять удочку";
            hint="Куйккаярви   /   частный причал";
        }
        if(activeSpot.key=="homeRadio"){
            prompt="[E]   Переключить радиостанцию";hint=Station(portable.selected);
        }
        GaragePrompts(activeSpot.key);
        IslandHint(activeSpot.key);OutpostPrompts();
    }
    partial void OutpostPrompts();
    partial void OtherPlaces(string key){
        if(key=="jack")ChangeLift();
        if(key=="mail")Say("В ящике листовка. «Лимонад по 6 марок. Магазин KUIKKA, сразу направо у развилки».",5.2f);
        if(key=="fishing")StartFishing();
        if(key=="homeRadio")TurnDial(portable);
        GarageAction(key);WorkshopAction(key);IslandUse(key);AdditionalPlaceAction(key);
    }
    partial void AdditionalPlaceAction(string key);
}
}
