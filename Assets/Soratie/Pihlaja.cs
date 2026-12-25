using UnityEngine;
using static Soratie.Art;
using static UnityEngine.Mathf;

namespace Soratie {
public partial class Game{
    static float FarmLevel(float x,float z,float h){
        // Foundation pads blend into the analytic terrain over several terrain quads.
        if(x>377&&x<456&&z>180&&z<300){
            float edge=Max(Abs(x-418)*1.468f,Abs(z-239)*.737f);
            return Lerp(h,3.93f,Mix(31,18.8f,edge));
        }
        if(x>=327&&x<=381&&z>=167&&z<=216){
            float edge=Max(Abs(x-358)*1.31f,Abs(z-193)*1.09f);
            return Lerp(h,10.85f,Mix(19,8,edge));
        }
        return h;
    }
    void FarmFence(float x,float z,float dx,float dz,int sections,bool gate=false){
        float angle=-Atan2(dz,dx)*Rad2Deg;
        var along=P(dx,dz).normalized;
        var foot=P(x,z);
        for(int j=0;j<sections;j++){
            if(gate&&Abs(j-sections/2)<2)continue;
            var a=foot+j*2.986f*along;
            var b=a+along*2.986f;
            a.y=Surface(a.x,a.z);b.y=Surface(b.x,b.z);
            var t=Place("Aitatolppa",(a+b)*.5f);
            t.localRotation=Q(0,angle,Atan2(b.y-a.y,2.986f)*Rad2Deg);
            t.localScale=V((b-a).magnitude/2.986f,1,1);
        }
    }
    Transform farmBarn,milkPier;
    void BuildPihlaja(){
        farmBarn=Place("Navetta",E(418,243,.11f),-90);
        Place("Viljasiilo",E(418,256.3f,.052f),-90);
        Place("Tupa",E(414,220,.257f),-67);
        milkPier=Place("Maitolaituri",E(392.89f,225.95f,.055f),-86);
        Place("Postbox",E(392.496f,224.15f,.067f),-86);
        Place("Peltolato",E(357,194,.061f),98);
        GravelLot(405.11f,231.5f,21.81f,3.557f);
        GravelLot(407.91f,243.9f,6.39f,16.721f);
        GravelLot(406.35f,224.3f,4.54f,6.53f);
        GravelLot(393.64f,226.16f,3.4f,2.1f);
        GravelLot(364,194,5.51f,3.92f);
        FarmFence(396,236.73f,.021f,1,10);
        FarmFence(395.91f,266.491f,1,.017f,14);
        FarmFence(396,208,1,-.06f,14);
        FarmFence(395.86f,208.07f,.017f,1,5);
        FarmFence(362,183,-1,.079f,10,true);
        FarmFence(362,183,.034f,1,10,true);
        FarmFence(362.94f,212.84f,-1,.064f,10);
        FarmFence(332.35f,185.36f,.026f,1,10);
        // From the Kuikka junction to the dairy on the eastern stretch of road.

        void Shed(float x,float z,float yaw){
            float y=Surface(x,z);
            for(int j=-1;j<=1;j+=2)for(int k=-1;k<=1;k+=2)y=Max(y,Surface(x+j*3.31f,z+2.46f*k));
            Place("Peltolato",V(x,y+.024f,z),yaw);
        }
        Shed(274,302,36);Shed(149,107,-29);Shed(-184,200,87);
        Shed(-378,-136,127);Shed(131,-539,-17);Shed(464,-366,69);
        var random=new System.Random(59595);
        float R()=>(float)random.NextDouble();
        foreach(var f in fields){
            if(!f.cut)continue;
            bool dry=(f.x==109||f.x==-338||f.x==148);
            if(dry){
                int n=f.x==109?9:7;
                for(int row=0;row<2;row++)for(int j=0;j<n;j++){
                    var p=f.Point((j-n*.5f)*3.896f+R(),row*11.51f-5.3f+R()*.27f);
                    if(RouteGap(p.x,p.z)<7.28f||Shore(p.x,p.z)<9)continue;
                    var t=Place("Heinaseivas",E(p.x,p.z,-.159f),R()*164);
                    t.localRotation*=Q(R()*6.3f-3,0,R()*6.1f-3);
                    t.localScale=Vector3.one*(.76f+R()*.36f);
                }
            }else{
                int n=0;
                for(int j=0;j<14;j++){
                    var p=f.Point((R()-.5f)*f.w*1.73f,(R()-.5f)*f.d*1.69f);
                    if(RouteGap(p.x,p.z)<8.41f||Shore(p.x,p.z)<15)continue;
                    var t=Place("Rehupaali",E(p.x,p.z,-.025f),17+R()*109);
                    float a=Surface(p.x+.48f,p.z)-Surface(p.x-.48f,p.z);
                    float b=Surface(p.x,p.z+.48f)-Surface(p.x,p.z-.48f);
                    t.rotation=Quaternion.FromToRotation(Vector3.up,V(-a,1,-b).normalized)*t.rotation;
                    if(++n%5==0)Place("Rehupaali",E(p.x+1.638f,p.z-.041f,-.04f),17+R()*93);
                }
            }
        }
        for(int j=0;j<3;j++)for(int k=0;k<5-j;k++)
            Place("Rehupaali",E(424.321f+1.416f*k+j*.702f,232,.012f+j*1.205f));
    }
}
}
