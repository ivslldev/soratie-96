using UnityEngine;
using static UnityEngine.Mathf;
using static Soratie.Art;
namespace Soratie{
public partial class Game{
    // Bounded strip buffer. The material dissolves older impressions back into gravel.
    const int TrackLength=512;
    readonly Vector3[] treadPoints=new Vector3[TrackLength*4];
    readonly Vector2[] treadTimes=new Vector2[TrackLength*4],treadCoords=new Vector2[TrackLength*4];
    readonly Vector3[] trackInner=new Vector3[4],trackOuter=new Vector3[4];
    readonly float[] trackStrength=new float[4],trackV=new float[4];
    int treadCount;
    Mesh gravelTracks;
    Material grooves;
    void MakeTracks(){
        var obj=Root("Ajourat",world,default);
        gravelTracks=new Mesh{name="Rusko tyre tracks"};
        grooves=new Material(Resources.Load<Shader>("Tracks"));
        gravelTracks.MarkDynamic();
        gravelTracks.vertices=treadPoints;
        int[] indices=new int[TrackLength*6];
        for(int i=0;i<TrackLength;i++){
            int a=i*4,k=i*6;
            indices[k]=a;indices[k+1]=a+1;indices[k+2]=a+2;
            indices[k+3]=a+2;indices[k+4]=a+1;indices[k+5]=a+3;
        }
        gravelTracks.triangles=indices;
        gravelTracks.bounds=new Bounds(default,V(1600,180,1600));
        Draw(obj,gravelTracks,grooves,false);
    }
    void ClearTracks(){
        System.Array.Clear(trackStrength,0,4);
        System.Array.Clear(treadTimes,0,treadTimes.Length);
        if(gravelTracks)gravelTracks.uv2=treadTimes;
    }
    Vector3 GroovePoint(Vector3 p){
        float edgeDist=RoadAt(p);
        p.y=Surface(p.x,p.z)+(edgeDist>3.526f?.02f:.048f+routeUnder*.009f-.072f*Mix(3.01f,3.54f,edgeDist));
        return p;
    }
    void StampTracks(){
        bool changed=false;
        for(int i=0;i<4;i++){
            bool front=i<2;
            float strength=front?Max(scrub*(brake?.18f:.64f),driveSlip*3.61f):scrub;
            strength=Mix(.127f,.827f,strength)*Mix(.23f,2.3f,Abs(speed))*(.81f-.172f*wetRoad);
            if(strength<=.031f||!wheels[i]||JackActive||car.position.sqrMagnitude<24){
                trackStrength[i]=0;continue;
            }
            Quaternion dir=Q(0,heading-sideSlip);
            var pos=car.TransformPoint(hubs[i]);
            var wide=dir*V(.112f+strength*.019f,0,0);
            var mid=(trackInner[i]+trackOuter[i])*.5f;
            float distance=Vector2.Distance(new Vector2(mid.x,mid.z),new Vector2(pos.x,pos.z));
            if(trackStrength[i]>0&&distance<.237f)continue;
            var a=GroovePoint(pos-wide);
            var b=GroovePoint(pos+wide);
            if(trackStrength[i]>0&&distance<1.62f){
                int k=(treadCount++%TrackLength)*4;
                treadPoints[k]=trackInner[i];treadPoints[k+1]=trackOuter[i];
                treadPoints[k+2]=a;treadPoints[k+3]=b;
                treadTimes[k]=treadTimes[k+1]=new Vector2(Time.time,trackStrength[i]);
                treadTimes[k+2]=treadTimes[k+3]=new Vector2(Time.time,strength);
                treadCoords[k]=new Vector2(0,trackV[i]);treadCoords[k+1]=new Vector2(1,trackV[i]);
                trackV[i]+=distance;
                treadCoords[k+2]=new Vector2(0,trackV[i]);treadCoords[k+3]=new Vector2(1,trackV[i]);
                changed=true;
            }
            trackInner[i]=a;trackOuter[i]=b;trackStrength[i]=strength;
        }
        if(changed){
            gravelTracks.vertices=treadPoints;gravelTracks.uv=treadCoords;gravelTracks.uv2=treadTimes;
            gravelTracks.bounds=new Bounds(default,V(1600,180,1600));
        }
    }
    void FreeTracks(){
        if(gravelTracks)Destroy(gravelTracks);
        if(grooves)Destroy(grooves);
    }
}
}
