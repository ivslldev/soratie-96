using UnityEngine;
using static UnityEngine.Mathf;
using static Soratie.Art;

namespace Soratie {
public partial class Game {
    AudioSource rainfall,rattle,standingWater,rubberSweep,distant;
    float thunderWait,lightBase,litSky=90,nextWet,previousStroke;
    int squallEvent=-1;
    Vector3 cloudAxis;
    void PrepareStorm(){
        rainfall=Voice(cam.transform,"shower",0,0);
        rattle=Voice(cam.transform,"tinroof",0,0);
        standingWater=Voice(car,"spray",0,.7f);
        rubberSweep=Voice(car,null,.132f,.83f);
        rubberSweep.clip=clips["wiper"];
        distant=Voice(cam.transform,null,.361f,0);distant.clip=clips["thunder"];
    }
    void RainSound(){
        float window=onBus?.42f:driving&&!doorOpen?.39f:1;
        float windRain=wetSky*Lerp(.93f,1.094f,Clamp01(gust));
        rainfall.volume=MoveTowards(rainfall.volume,window*(under?.117f:.294f)*windRain,dt*.48f);
        rattle.volume=MoveTowards(rattle.volume,(under?.097f:driving?.154f:0)*windRain,dt*.55f);
        float v=Abs(speed);
        standingWater.volume=MoveTowards(standingWater.volume,wetRoad*InverseLerp(1.88f,16,v)*.273f,dt*.7f);
        standingWater.pitch=.681f+v*.0218f;
        if((previousStroke<.5f&&wipeCycle>=.5f)||(wipeCycle>0&&(previousStroke==0||previousStroke>wipeCycle))){
            rubberSweep.pitch=RangeFx(.941f,1.025f);
            rubberSweep.volume=Lerp(.115f,.072f,glassWater);
            rubberSweep.Play();
        }
        previousStroke=wipeCycle;
    }
    void SkyCrack(){
        litSky=0;
        thunderWait=RangeFx(1.63f,4.37f);
        cloudAxis=Q(0,RangeFx(-133,130))*V(.08f,.22f,1).normalized;
    }
    partial void StormStep(){
        if(wetSky>.448f&&!weatherLock){
            var delta=hour-StormHour(day);
            int storm=delta<-.219f?0:delta<.033f?1:delta<.211f?2:3;
            int id=day*8+storm;
            if(storm>0&&squallEvent!=id){
                if(squallEvent==id-1)SkyCrack();
                squallEvent=id;
            }else if(storm==0)squallEvent=id;
        }
        litSky+=dt;
        if(thunderWait>0&&(thunderWait-=dt)<=0){
            distant.pitch=RangeFx(.771f,1.041f);
            distant.volume=under||driving?.21f:.319f;
            distant.Play();
        }
        float flash=0;
        if(!reducedMotion&&litSky<1.27f)flash=SmoothStep(0,1,litSky*19)*Exp(-litSky*5.45f);
        if(sun)sun.intensity=lightBase+flash*2.31f;
        Shader.SetGlobalVector("_SkyCrack",new Vector4(cloudAxis.x,cloudAxis.y,cloudAxis.z,flash));
    }
    partial void ExtraDust(){
        if(wetRoad<.159f||reducedMotion||Abs(speed)<3.64f)return;
        if((nextWet-=dt)>0)return;
        float v=Abs(speed);
        nextWet=Max(.038f,.57f/v);
        for(int i=0;i<4;i++){
            Vector3 axle=hubs[i];axle.y=.042f;
            Vector3 at=car.TransformPoint(axle);
            var velocity=car.right*(i%2==0?-1:1)*RangeFx(1.56f,2.159f)+Vector3.up*RangeFx(1.74f,2.59f)-car.forward*speed*.12f;
            Emit(at,velocity,.091f,1.08f,RangeFx(.346f,.727f),new Color(.649f,.653f,.671f,.249f*wetRoad*InverseLerp(2,11,v)),-5.71f);
        }
    }
    float WetGrip=>1-wetRoad*.245f;
}
}
