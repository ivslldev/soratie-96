using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;
using static Soratie.Art;
namespace Soratie {
public partial class Game {
    Material garageLampSurface;
    ReflectionProbe garageProbe;
    Light[] tubes=new Light[4],workStrips=new Light[3];
    Light headtorch,bayLight;
    Material bayFrost;
    float bayGlow;
    bool workshopLit=true,torch;
    Transform lever;
    float ballast=1,glow=1,exposeWorkshop;
    AudioSource hum;
    void FitLightSwitch(){
        var node=Root("Pääkatkaisin",world,V(-2.87f,1.456f,3.832f));
        lever=Block(node,default,V(.067f,.103f,.032f),art.Mat("a34529",2));
        Target("lightsGarage","Выключить свет",node,default,.215f,2.54f,"МАСТЕРСКАЯ");
        var lamp=Root("Inspection light",cam.transform,V(.073f,.051f,.012f));
        headtorch=lamp.gameObject.AddComponent<Light>();
        headtorch.type=LightType.Spot;headtorch.range=16.7f;
        headtorch.intensity=18.7f;headtorch.spotAngle=64;headtorch.innerSpotAngle=32;
        headtorch.shadows=LightShadows.Soft;headtorch.shadowStrength=.78f;
        headtorch.shadowBias=.063f;headtorch.shadowNormalBias=.199f;
        headtorch.shadowCustomResolution=1024;
        headtorch.cullingMask=~(1<<Interact);
        headtorch.color=ColorOf("ffe6b2");headtorch.enabled=false;
        art.Model("Haku",hood,default);
        var diffuser=art.Model("HakuLight",hood,default);
        bayFrost=new Material(art.solid){name="Haku 8 W"};
        diffuser.GetComponent<MeshRenderer>().sharedMaterial=bayFrost;
        bayLight=Root("Konepelti",hood,V(-.048f,-.181f,.768f)).gameObject.AddComponent<Light>();
        bayLight.type=LightType.Spot;
        bayLight.color=ColorOf("fff2d2");bayLight.range=1.878f;
        bayLight.innerSpotAngle=49;bayLight.spotAngle=99;
        bayLight.shadows=LightShadows.None;
        bayLight.renderMode=LightRenderMode.ForcePixel;
        bayLight.cullingMask=~(1<<Interact);
        FurnishShed();
    }
    partial void FurnishShed();
    void GaragePrompts(string key){
        if(key=="lightsGarage"){
            prompt=workshopLit?"[E]   Погасить свет в гараже":"[E]   Включить свет в гараже";
            hint="Люминесцентные лампы     /     N    налобный фонарь";
        }
        WorkshopText(key);
    }
    partial void WorkshopText(string key);
    void GarageAction(string key){
        if(key=="lightsGarage"){
            workshopLit=!workshopLit;ballast=0;Cue("click",.716f);
            exposeWorkshop=.76f;
            if(!workshopLit&&hour>21)Say("[N]    Налобный фонарь");
        }
        MoreGarageControls(key);
    }
    partial void MoreGarageControls(string key);
    void ShedSounds(){
        hum=Voice(Root("Ballast",world,V(-.41f,2.644f,1.911f)),"hum",.021f,1);
    }
    void ShedLightFrame(){
        if(Down(Key.N)&&!driving){
            torch=!torch;Cue("click",.45f);
            Say(torch?"Налобный фонарь включён":"Фонарь выключен",1.68f);
        }
        bool enabledTorch=torch&&!driving&&!boating;
        if(headtorch.enabled!=enabledTorch)headtorch.enabled=enabledTorch;
        if(enabledTorch){
            float range=Physics.Raycast(cam.transform.position,cam.transform.forward,out var check,4.21f,WalkMask|(1<<Loose)|(1<<Chassis))?check.distance:4.21f;
            float lightPower=Lerp(2.97f,10.28f+9.3f*(1-dayPhase),Mix(.69f,3.65f,range));
            headtorch.intensity=Lerp(headtorch.intensity,lightPower,1-Exp(-8*dt));
        }
        float level=workshopLit?1:0;
        if(workshopLit&&ballast<.59f&&!reducedMotion){
            level=ballast<.181f?.391f:SmoothStep(.211f,1,InverseLerp(.201f,.413f,ballast));
        }
        ballast+=dt;
        glow=MoveTowards(glow,level,dt*8.78f);
        lever.localRotation=Q(workshopLit?-19:19);
        if(glow!=level||ballast<1.47f){
            garageLampSurface.SetFloat("_Glow",glow);
            for(int i=0;i<3;i++){
                var light=workStrips[i];light.enabled=glow>.01f;
                light.intensity=glow*(i==2?1.96f:.48f);
            }
            for(int i=0;i<4;i++){
                var light=tubes[i];
                if(light.enabled!=(glow>.005f))light.enabled=glow>.005f;
                light.intensity=glow*(light.type==LightType.Spot?(i==1?5.41f:4.51f):2.698f);
            }
        }
        if(hum)hum.volume=glow*.019f;
        if(exposeWorkshop>0&&(exposeWorkshop-=dt)<=0)insideCoat.sunHour=-10;
        // The travel switch opens when the lid meets the front crossmember.
        float supply=car.position.sqrMagnitude<20?glow:Power?1:0;
        bayGlow=MoveTowards(bayGlow,supply*Mix(.721f,.96f,bonnet),dt*8.2f);
        bayFrost.SetFloat("_Glow",bayGlow);
        bool work=bayGlow>.004f;
        if(bayLight.enabled!=work)bayLight.enabled=work;
        if(work){
            bayLight.intensity=2.49f*bayGlow;
            bayLight.transform.rotation=Quaternion.LookRotation(car.TransformPoint(V(0,.5f,1.296f))-bayLight.transform.position,car.forward);
        }
        FinishLighting();
    }
    partial void FinishLighting();
    sealed partial class Record{public bool tubesOff,torch;}
    void SaveLighting(Record r){r.tubesOff=!workshopLit;r.torch=torch;}
    void ReadLighting(Record r){
        torch=r.torch;
        if(workshopLit!=!r.tubesOff)exposeWorkshop=.83f;
        workshopLit=!r.tubesOff;ballast=.6f;glow=workshopLit?1:0;
    }
    void ReleaseShed(){if(bayFrost)Destroy(bayFrost);ReleaseShedGraphics();if(garageLampSurface)Destroy(garageLampSurface);}
}
}
