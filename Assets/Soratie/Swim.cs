using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

namespace Soratie {
public partial class Game {
    bool afloat,wetFeet,atLadder;
    float strokePhase,strokeWait,swimBlend,ladderT;
    Vector3 stepFrom;
    Transform ladderDock;
    const int ripples=9;
    readonly Vector4[] rings=new Vector4[ripples];
    int ringHead;
    AudioSource lakeSound,steamHiss;
    int bladeDir;
    void Ripple(Vector3 where,float size){
        if(reducedMotion)return;
        rings[ringHead]=new Vector4(where.x,where.z,0,size);
        ringHead=(ringHead+1)%ripples;
    }
    void WaterRings(){
        int count=0;
        for(int i=0;i<ripples;i++){
            if(rings[i].w==0)continue;
            rings[i].z+=dt;
            if(rings[i].z>2.49f)rings[i].w=0;else count++;
        }
        if(count>0)lakeSkin.SetVectorArray("_Rings",rings);
        lakeSkin.SetFloat("_ActiveRings",count);
    }
    void ResetSwim(){
        afloat=wetFeet=atLadder=false;strokePhase=strokeWait=swimBlend=ladderT=0;
        System.Array.Clear(rings,0,rings.Length);
    }
    void SwimStep(ref float pace,Vector3 axes){
        Vector3 p=person.position;
        float depth=LakeLevel-p.y;
        bool wading=depth>.024f;
        if(!wetFeet&&wading){
            Cue(vertical< -3?"splash":"stroke",.57f);Ripple(p,1.44f);strokeWait=.22f;
            if(vertical< -3)Say("Холодная! Даже в июне."); 
        }
        wetFeet=wading;
        afloat=depth>(afloat?.85f:1.003f);
        if(wading){
            if(afloat){
                float water=LakeHeight(p.x,p.z);
                float offset=reducedMotion?0:.037f*Sin(strokePhase*2);
                vertical=Clamp((water+offset-1.286f-p.y)*8,-3.1f,2.43f);
                pace=hand!=null?.93f:Held(Key.LeftShift)?2.62f:1.81f;
                float effort=axes.sqrMagnitude;
                swimBlend=MoveTowards(swimBlend,effort,dt*3);
                strokePhase+=dt*(.78f+pace*swimBlend*1.62f);
                dirt=Max(0,dirt-dt*1.23f);stress=Max(0,stress-dt*.79f);
                fatigue=Min(100,fatigue+dt*effort*pace*.12f);
            }else pace*=Lerp(1,.43f,InverseLerp(.03f,1.07f,depth));
            strokeWait-=dt;
            if(strokeWait<=0&&axes.sqrMagnitude>.1f){
                var front=Q(0,yaw)*Vector3.forward;
                var at=p+front*.4f;
                Ripple(at,afloat?1.16f:.73f);
                Cue("stroke",afloat?.31f:.24f);strokeWait=afloat?1.52f/pace:.48f;
            }
        }else swimBlend=0;
    }
    bool LadderStep(){
        if(ladderT>0){
            ladderT+=dt*1.64f;
            var goal=ladderDock.TransformPoint(V(0,.081f,-12.15f));
            var above=V(stepFrom.x,goal.y+.06f,stepFrom.z);
            if(ladderT<.58f)person.position=Vector3.Lerp(stepFrom,above,Mix(0,.58f,ladderT));
            else person.position=Vector3.Lerp(above,goal,Mix(.58f,1,ladderT));
            cam.transform.SetPositionAndRotation(person.position+Vector3.up*1.617f,Q(pitch,yaw));
            if(ladderT>=1){ResetSwim();motor.enabled=true;vertical=0;Cue("step",.42f);}
            return true;
        }
        ladderDock=person.position.x>300?lavaPier:person.position.z< -114?islandPier:jetty;
        var local=ladderDock.InverseTransformPoint(person.position);
        atLadder=local.y<-.54f&&Abs(local.x)<1.36f&&local.z< -12.37f&&local.z> -15.56f;
        if(!atLadder||!(Down(Key.Space)||Down(Key.E)))return false;
        stepFrom=person.position;ladderT=.0001f;motor.enabled=false;
        Cue("clunk",.47f);return true;
    }
    void SwimPrompt(){
        if(atLadder){prompt="[Пробел]   Подняться по лестнице";hint="";}
    }
    void SwimHand(Glove glove){
        int side=glove.side;
        float phase=strokePhase;
        float reach=Cos(phase)*swimBlend;
        float wide=Sin(phase)*swimBlend;
        var handQ=Q(0,yaw);
        var local=V((.285f+.147f*wide)*side,1.289f+.071f*reach,.31f+.23f*reach);
        var elbow=V(.31f*side,1.26f,.012f);
        glove.Grip(person.position+handQ*local,handQ*Q(16-reach*20,side*(12+32*wide),side*18),.154f,
            person.position+handQ*elbow,dt,false);
    }
    void WaterSound(){
        lakeSound=Voice(cam.transform,"laps",0,0);
        steamHiss=Voice(car,"hiss",0,.91f);
    }
    void ShoreMix(){
        var p=cam.transform.position;
        float near=Mix(19,1,Shore(p.x,p.z));
        var volume=near*(driving?.042f:afloat?.18f:.103f);
        lakeSound.volume=MoveTowards(lakeSound.volume,volume,dt*.28f);
        float steam=InverseLerp(104,124,heat)*.34f;
        steamHiss.volume=MoveTowards(steamHiss.volume,steam,dt*.43f);
        int dir=wipeCycle>.5f?2:wipeCycle>0?1:0;
        if(dir!=bladeDir&&(p-car.position).sqrMagnitude<25&&dir!=0)Cue("wipe",.16f);
        bladeDir=dir;
    }
}
}
