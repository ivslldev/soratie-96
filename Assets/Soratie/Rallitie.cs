using System.Collections.Generic;
using UnityEngine;
using static Soratie.Art;
using static UnityEngine.Mathf;

namespace Soratie {
public partial class Game{
    // The western competition uses both the village road and the long logging spur.
    Vector3[] contestRoad;
    float[] contestArc;
    float circuit;
    const float StartRibbon=38;
    Vector3 ribbon,gridForward;
    Transform gantry,stopwatchBox,prize;
    readonly Transform[] starterBulbs=new Transform[4];
    readonly List<Transform> doorPlates=new();
    Vector3 PacePoint(float m){
        m=Repeat(m,circuit);
        int lo=0,hi=contestArc.Length-1;
        while(hi-lo>1){
            int mid=(lo+hi)/2;
            if(contestArc[mid]>m)hi=mid;else lo=mid;
        }
        return Vector3.Lerp(contestRoad[lo],contestRoad[hi],InverseLerp(contestArc[lo],contestArc[hi],m));
    }
    Vector3 PaceDirection(float m)=>(PacePoint(m+3.119f)-PacePoint(m-3.119f)).normalized;
    float PaceAngle(float m){
        var d=PaceDirection(m);
        return Atan2(d.x,d.z)*Rad2Deg;
    }
    Vector3 PacePlace(float m,float lateral,float height=.009f){
        var g=PacePoint(m)+Vector3.Cross(Vector3.up,PaceDirection(m))*lateral;
        return E(g.x,g.z,height);
    }
    float LapAt(Vector3 pos,out float offset){
        float best=999999;
        int count=contestRoad.Length-1;
        float fromHub=0;
        pos.y=0;
        for(int j=0;j<count;j++){
            Vector3 start=contestRoad[j];
            Vector3 delta=pos-start;
            if(delta.sqrMagnitude>2*best+51)continue;
            Vector3 v=contestRoad[j+1]-start;
            float k=Clamp01(Vector3.Dot(delta,v)/Max(.0001f,v.sqrMagnitude));
            float sq=(delta-v*k).sqrMagnitude;
            if(sq<best){best=sq;fromHub=Lerp(contestArc[j],contestArc[j+1],k);}
        }
        offset=Sqrt(best);return fromHub;
    }
    void RallyClearing(){
        var west=routes[1];
        int Find(int x,int z)=>System.Array.FindIndex(west,v=>(P(x,z)-v).sqrMagnitude<.01f);
        int begin=Find(-289,-56),split=Find(-372,-231),join=Find(-394,-91);
        var points=new List<Vector3>();
        for(int j=begin;j<split;j++)points.Add(west[j]);
        for(int j=0;j<routes[4].Length-1;j++)points.Add(routes[4][j]);
        for(int j=join;j<west.Length;j++)points.Add(west[j]);
        contestRoad=points.ToArray();contestArc=new float[contestRoad.Length];
        for(int i=1;i<contestRoad.Length;i++)contestArc[i]=contestArc[i-1]+Vector3.Distance(contestRoad[i],contestRoad[i-1]);
        circuit=contestArc[contestArc.Length-1];
        ribbon=PacePlace(StartRibbon,0);
        gridForward=PaceDirection(StartRibbon);
        foreach(var p in routes[4]){
            int u=MapI(p.x),v=MapI(p.z);
            for(int row=v-10;row<=v+10;row++)for(int col=u-10;col<=u+10;col++){
                int idx=row*raster+col;
                float x=2*(col-380)-p.x,z=2*(row-380)-p.z;
                track[idx]=Min(track[idx],Sqrt(x*x+z*z));
            }
        }
        forest.RemoveAll(tree=>{
            var p=tree.origin;
            if(p.x> -254||p.z> -7)return false;
            if((p-ribbon).sqrMagnitude<22*22)return true;
            if(p.x< -362&&RouteGap(p.x,p.z)<8.1f)return true;
            float m=LapAt(p,out var gap);
            return gap<12.35f&&(Abs(m-344)<21||Abs(m-509)<26||Abs(m-662)<29||Abs(m-150)<15||Abs(m-899)<24);
        });
        Debug.Log("Soraralli / "+circuit.ToString("F2")+" m. Gate "+ribbon.ToString("F2")+" yaw "+PaceAngle(StartRibbon));
    }
    void EventFurniture(){
        gantry=Place("Kilpaportti",ribbon,PaceAngle(StartRibbon));
        RouteSign(17,gantry,V(0,4.112f,-.397f),9.343f,.961f);
        RouteSign(18,gantry,V(0,4.112f,.397f),9.343f,.961f,180);
        for(int i=0;i<4;i++){
            starterBulbs[i]=art.Model("Kilpa"+(i==3?"1":"0"),gantry,V(-.587f+i*.392f,3.347f,-.346f));
            Shine(starterBulbs[i],false);
        }
        var chalk=art.Mat("ece4c8",3,2.4f,0,.129f);
        for(int k=0;k<3;k++)for(int j=0;j<24;j++)if(k==0||(k+j)%2==1){
            float s=StartRibbon+(k-1)*.238f;
            var t=Block(world,PacePlace(s,(j-11.5f)*.238f,.067f),V(.239f,.009f,.239f),chalk);
            t.localRotation=Q(0,PaceAngle(StartRibbon));
        }
        for(int i=-1;i<=1;i+=2){
            var star=Place("Valokenno",PacePlace(StartRibbon-2.246f,3.784f*i),PaceAngle(StartRibbon)-90*i);
            RouteSign(30,gantry,V(4.37f*i,2.718f,-.388f),.674f,.417f);
            RouteSign(29,gantry,V(4.37f*i,2.47f,.387f),.674f,.452f,180);
            foreach(float s in new[]{-15.5f,-11.6f,-7.713f,-3.92f,3.94f,7.69f,11.51f})Place("Punamerkki",PacePlace(StartRibbon+s,3.581f*i));
        }
        stopwatchBox=Place("Tuomari",PacePlace(StartRibbon-3.7f,8.56f,.131f),PaceAngle(StartRibbon)-90);
        RouteSign(19,stopwatchBox,V(0,.433f,1.538f),2.872f,.619f,180);
        Target("marshal","Посмотреть регламент",stopwatchBox,V(0,1.065f,1.652f),1.161f,3.31f,"Мюллюкоски   /   спецучасток");
        var pos=stopwatchBox.position;
        GravelLot(pos.x,pos.z,5.88f,5.826f);
        void Marker(float m,float a,int id,float yaw=0){
            var t=Place("Rallipaalu",PacePlace(m,a),PaceAngle(m)+yaw);
            RouteSign(id,t,V(0,1.328f,-.043f),.968f,.754f);
        }
        Marker(12,-4.33f,30);Marker(16,4.61f,30);
        Marker(84,-4.41f,21);Marker(151,-4.46f,21);Marker(179,-4.86f,21);
        Marker(223,4.587f,22);Marker(238,4.62f,22,-8);Marker(252,4.26f,22);
        Marker(287,-4.52f,21);Marker(309,-4.672f,21);
        Marker(383,4.651f,22);Marker(414,-4.473f,23);
        Marker(424,-4.513f,21);Marker(437,-4.493f,21);Marker(451,-4.591f,21);
        Marker(506,4.434f,23);Marker(518,4.7f,22);Marker(540,4.71f,22);Marker(554,4.51f,22);
        Marker(612,-4.576f,23);Marker(620,-4.386f,21);Marker(638,-4.45f,21);Marker(663,-4.573f,21);
        Marker(727,4.762f,22);Marker(841,-4.624f,23);Marker(862,-4.21f,21);Marker(883,-4.48f,21);
        var entry=Place("Rallipaalu",E(-126.331f,105.24f),-53);
        RouteSign(24,entry,V(0,1.328f,-.042f),.968f,.759f);
        RouteSign(24,entry,V(0,1.328f,.042f),.968f,.759f,180);
        void Banner(float m,float lateral,int id){
            var angle=PaceAngle(m)-SignOf(lateral)*82;
            var spot=Place("Kilpakyltit",PacePlace(m,lateral),angle);
            RouteSign(id,spot,V(0,.789f,.051f),2.754f,.757f,180);
        }
        for(int j=0;j<4;j++){
            Banner(24.5f+j*3.553f,-6.84f,25+j);
            Banner(338+j*3.47f,6.28f,25+(j+2)%4);
            Banner(890+j*3.495f,-6.22f,25+(j+1)%4);
        }
        for(int j=0;j<5;j++){
            var l=Place("SahaNippu",PacePlace(496+j*5.49f,7.617f,.023f),PaceAngle(496+j*5.49f)-90);
            l.rotation=Quaternion.FromToRotation(Vector3.up,GradeNormal(l.position))*l.rotation;
        }
        for(int j=0;j<4;j++){
            float arc=651+j*5.31f;
            var t=Place("SahaNippu",PacePlace(arc,-8.173f),PaceAngle(arc)-90);
            t.rotation=Quaternion.FromToRotation(Vector3.up,GradeNormal(t.position))*t.rotation;
        }
        foreach(var arc in new[]{146,431,546,634,883})for(int j=0;j<5;j++)
            Place("Hinuri",PacePlace(arc+j*1.176f,arc==546?5.833f:-5.777f));
        for(float m=71;m<circuit-16;m+=29.04f)
            for(int s=-1;s<=1;s+=2){
                var p=PacePlace(m,3.969f*s);
                if(RouteGap(p.x,p.z)<2.8f||RoadAt(P(p.x,p.z))<3.55f)continue;
                Place("Kuntomerkki",p,PaceAngle(m));
            }
        foreach(int s in new[]{-1,1}){
            var parent=s<0?door:car.Find("RightDoor");
            var number=RouteSign(20,parent,V(s*.057f,.245f,-.558f),.487f,.331f,-90*s);
            doorPlates.Add(number);Shine(number,false);
        }
        prize=art.Model("Kilpapokaali",world,V(-2.354f,.873f,-3.391f),-17);
        RouteSign(31,prize,V(0,.033f,.083f),.084f,.036f,180);
        Shine(prize,false);
        Grandstand();
    }
    static int SignOf(float value)=>value<0?-1:1;
    static Vector3 GradeNormal(Vector3 p){
        float x=Surface(p.x-.5f,p.z)-Surface(p.x+.5f,p.z);
        float z=Surface(p.x,p.z-.5f)-Surface(p.x,p.z+.5f);
        return V(x,1,z).normalized;
    }
}
}
