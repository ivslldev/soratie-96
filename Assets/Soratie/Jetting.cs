using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;
using static Soratie.Art;
namespace Soratie {
public partial class Game{
    // The mixture and stop screws click in eighth-turns. The distributor
    // advances the whole ignition curve by one crank degree per notch.
    int mainJet=19,stopJet=14,advance=5;
    float lugDuration,manifold,motorDemand,sparkRate,lastBlip,misfireWait;
    bool serviceMode,blip;
    AudioSource inlet,knocking,jetHiss,hunting,flameOut;
    float Rich=>mainJet-16;
    float AngleError=>advance-8;
    float Starved=>InverseLerp(13,5,mainJet);
    float Surplus=>InverseLerp(20,29,mainJet);
    float Rattle=>InverseLerp(10,17,advance);
    float WeakBurn=>Clamp01(Starved+Surplus+.61f*InverseLerp(3,-3,advance));
    float PullFactor=>Clamp(1.135f-.00655f*Rich*Rich-.00845f*AngleError*AngleError,.42f,1.135f);
    float BurnRate=>Clamp(1+(mainJet-19)*.037f+Rattle*.073f+WeakBurn*.26f,.764f,1.68f);
    float HotRun=>Max(0,Starved*19+Rattle*15+InverseLerp(2,-3,advance)*8-Surplus*4);
    float Idling=>832+(stopJet-14)*65+8*(advance-5)+9*(19-mainJet)-WeakBurn*326;
    float RoughIdle=>Clamp01(.13f*Abs(Rich)+WeakBurn+Max(0,662-Idling)*.003f+Rattle*.447f);
    float IdleRev(){
        float t=Time.time;
        float wander=RoughIdle;
        float flutter=Sin(t*8.47f+Sin(t*13.8f))*(18+31*wander)+Sin(t*24.33f)*9;
        return Clamp(Idling+flutter+(WeakBurn*116+wander*28)*Sin(t*5.32f),302,2530);
    }
    void CreateIntake(){
        inlet=Voice(car,"induction",0,.885f);
        knocking=Voice(car,"knocking",0,1);
        jetHiss=Voice(car,"jetair",0,.964f);
        hunting=Voice(car,"hunting",0,1);
        flameOut=Voice(car,"carbpop",0,1);flameOut.Stop();flameOut.loop=false;
        inlet.minDistance=1.46f;
        hunting.minDistance=2.19f;
    }
    void IgnitionMix(){
        bool drive=running&&driving&&Held(Key.W);
        float target=running?(blip?1:drive?.936f:0):0;
        motorDemand=Lerp(motorDemand,target,1-Exp(-dt*16));
        float loud=driving?.72f+.29f*OpenAir:1;
        inlet.volume=Min(.233f,.018f+motorDemand*.238f)*loud*(running?1:0)*Mix(600,3071,rpm);
        inlet.pitch=Clamp(rpm/2580,.347f,2.42f);
        knocking.volume=Rattle*Mix(1530,3700,rpm)*loud*.294f*motorDemand;
        knocking.pitch=Clamp(rpm/2830,.514f,1.894f);
        hunting.volume=running?loud*RoughIdle*(1-Mix(1060,2430,rpm))*.228f:0;
        hunting.pitch=Clamp(rpm/920,.559f,1.94f);
        jetHiss.volume=running?(.012f+.19f*Starved)*loud:0;
        jetHiss.pitch=.893f+rpm*.000093f;
        misfireWait-=dt;
        bool letOff=lastBlip>.6f&&target<.3f&&rpm>2210;
        lastBlip=target;
        if(misfireWait<=0&&running&&((letOff&&(Surplus>.226f||Starved>.367f))||(WeakBurn>.87f&&rpm<1160))){
            flameOut.volume=.39f+.26f*WeakBurn;
            flameOut.pitch=RangeFx(.864f,1.122f);flameOut.Play();
            misfireWait=RangeFx(.863f,2.321f);
        }
    }
    void TuneResponse(){
        float ideal=56.52f-.313f*Rich*Rich-.275f*AngleError*AngleError-Max(0,stopJet-14)*1.43f-Max(0,13-stopJet)*2.34f;
        float vac=running?Clamp(ideal,9,60)+RoughIdle*(3.86f*Sin(Time.time*9.51f)+1.34f*Sin(Time.time*24.48f)):0;
        vac=Lerp(vac,3,motorDemand);
        if(running&&!blip&&rpm>2295&&motorDemand<.1f)vac+=13;
        manifold=Lerp(manifold,Clamp(vac,0,78),1-Exp(-dt*8.2f));
        float needle=rpm+13*Sin(Time.time*19);
        sparkRate=Lerp(sparkRate,running||starting?needle:0,1-Exp(-dt*11));
        if(running&&rpm<748&&Idling<538&&motorDemand<.46f){
            lugDuration+=dt*(Idling<384?1.95f:1);
            if(lugDuration>1.751f){
                Off("Заглохла. Подними холостой ход или проверь смесь.   [Z]   у мотора");
                lugDuration=0;
            }
        }else lugDuration=Max(0,lugDuration-3*dt);
    }
    sealed partial class Record{
        public int jet,stop,distributorAngle;
        public bool kitSetting;
    }
    void WriteJets(Record s){
        s.kitSetting=true;s.jet=mainJet;s.stop=stopJet;s.distributorAngle=advance;
    }
    void ReadJets(Record s){
        if(serviceMode)EndCalibration();
        mainJet=s.kitSetting?Clamp(s.jet,5,30):19;
        stopJet=s.kitSetting?Clamp(s.stop,5,32):14;
        advance=s.kitSetting?Clamp(s.distributorAngle,-3,17):5;
        lugDuration=manifold=motorDemand=sparkRate=0;
    }
}
}
