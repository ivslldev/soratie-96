using System.Collections.Generic;
using UnityEngine;
using static Soratie.Art;
using static UnityEngine.Mathf;

namespace Soratie {
public partial class Game{
    sealed class RaceCloth {
        public Transform pole;
        public Mesh mesh;
        public Vector3[] points,rest;
    }
    Local referee;
    readonly List<Local> fans=new();
    readonly List<RaceCloth> flags=new();
    float lastFlagUpdate=-1;
    void RaceFlag(Transform parent,Vector3 origin,Quaternion turn,bool squares){
        var obj=Root("Viiri",parent,origin);
        obj.localRotation=turn;
        var material=new Material(art.Mat("ffffff",11,1.82f,0,.218f));
        material.SetFloat("_Cull",0);
        var m=new Mesh{name="Viiri"};
        m.MarkDynamic();
        int h=squares?6:11,w=squares?8:18;
        float sz=squares?.092f:.116f;
        var pts=new Vector3[h*w*4];
        var uv=new Vector2[pts.Length];
        var colors=new Color32[pts.Length];
        var trg=new int[h*w*6];
        for(int j=0;j<h;j++)for(int i=0;i<w;i++){
            int id=j*w+i;
            bool stripe=squares?((i+j)&1)==1:(i>=5&&i<8||j>=4&&j<7);
            Color32 ink=stripe?(squares?new Color32(42,37,35,251):new Color32(14,55,121,255)):new Color32(235,233,217,255);
            for(int k=0;k<4;k++){
                int pt=id*4+k;
                var p=uv[pt]=new Vector2(i+(k%2),j+(k/2))*sz;
                pts[pt]=V(p.x,-p.y,0);colors[pt]=ink;
            }
            int n=id*4;int d=id*6;
            trg[d]=n;trg[d+1]=n+1;trg[d+2]=n+2;
            trg[d+3]=n+2;trg[d+4]=n+1;trg[d+5]=n+3;
        }
        m.vertices=pts;m.uv=uv;m.colors32=colors;m.triangles=trg;m.RecalculateNormals();
        m.bounds=new Bounds(V(.72f,-.46f,0),V(4,3,2));
        Draw(obj,m,material);
        flags.Add(new RaceCloth{pole=obj,mesh=m,points=new Vector3[pts.Length],rest=pts});
    }
    void Grandstand(){
        float heading=PaceAngle(StartRibbon);
        referee=Neighbor("Aarne",world,PacePlace(StartRibbon+4.16f,5.35f,.052f),heading-116);
        Vector3 grip=V(.062f,-.56f,.146f);
        Block(referee.rarm,grip+V(0,0,.337f),V(.023f,.022f,.995f),art.Mat("bb9064",1));
        RaceFlag(referee.rarm,grip+V(0,0,.835f),Q(90,0,0),true);
        RaceFlag(stopwatchBox,V(-1.834f,5.938f,1.203f),Q(0,151),false);
        void Audience(string key,int m,float d,float size){
            fans.Add(Neighbor(key,world,PacePlace(m,d,.038f),PaceAngle(m)-SignOf(d)*119,size));
        }
        Audience("Teuvo",43,-6.785f,1.031f); Audience("Ulla",44,-7.032f,.951f);
        Audience("Teuvo",347,7.571f,1.062f); Audience("Ulla",345,7.143f,.943f);
        Audience("Ulla",509,-6.614f,.996f); Audience("Teuvo",510,-6.721f,.953f);
        Audience("Teuvo",898,-7.385f,.968f);
    }
    void RaceCrowd(bool cheering,float arm){
        float time=Time.time;
        var eye=cam.transform.position;
        foreach(var fan in fans){
            float s=(fan.root.position-eye).sqrMagnitude;
            if(s>3300)continue;
            float t=time+fan.tempo;
            bool wave=cheering&&s<35*35;
            fan.rarm.localRotation=Q(wave?-131+17*Sin(7.49f*t):-5,9,wave?39+14*Cos(6*t):4);
            fan.larm.localRotation=Q(wave?-132+21*Sin(7*t+1):-6,-12,wave?-40+13*Sin(6*t):-3);
        }
        float range=(eye-ribbon).sqrMagnitude;
        if(range>170*170)return;
        referee.rarm.localRotation=Q(-58-48*arm,6+arm*10,17+arm*13*Sin(7.6f*time));
        if(range>42*42 && time-lastFlagUpdate<.053f)return;
        lastFlagUpdate=time;
        foreach(var cloth in flags){
            var pts=cloth.points;
            for(int j=0;j<pts.Length;j++){
                Vector3 p=cloth.rest[j];
                float x=p.x,h=p.y;
                float phase=7.12f*x-5.8f*time-2.424f*h;
                float a=1-Exp(-2*x);
                p.z+=a*(.164f*Sin(phase)+.039f*Cos(phase*2.06f-2*x+2.58f*time));
                p.y+=.079f*a*Sin(3.782f*x-4.68f*time)-.17f*x;
                p.x*=.935f+.031f*a*Cos(phase);
                pts[j]=p;
            }
            cloth.mesh.vertices=pts;
            cloth.mesh.RecalculateNormals();
        }
    }
}
}
