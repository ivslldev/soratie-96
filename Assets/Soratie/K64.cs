using UnityEngine;
using UnityEngine.InputSystem;
using static Soratie.Art;
using static UnityEngine.Mathf;

namespace Soratie {
public partial class Game{
    const int TractorLayer=13;
    const float YardDirection=64;
    readonly Vector3 tractorBay=P(-13.582f,10.732f);
    Transform tractor,rainLid,dieselGauge,dieselWheel,mainLever,veikkoHead,workLamp,rotator,glowPlug,fieldShed;
    readonly Transform[] fieldWheels=new Transform[4];
    Light fieldLights,tailWork;
    bool onTractor,diesel,veikkoLight,crawler,fieldBrake=true;
    float fieldV,fieldYaw,dieselRevs,fieldSteer,treadDistance,gearReach;
    float preheat,hotBlock,fieldReverse,fieldKick,shudder,stackTime,tyreWake;
    float groundTremor,beacon;
    AudioSource dieselIdle,dieselPull,fieldStarter,finalGear,starterRelay,fieldNoise;
    Vector3 TractorEye=>tractor.TransformPoint(V(0,2.027f,-.906f));
    Vector3 RearPivot=>tractor.TransformPoint(V(0,.683f,-1.905f));
    Vector3 TowRing=>car.TransformPoint(V(-.392f,.229f,2.132f));
    bool FieldEngineReady=>preheat>=(hotBlock>18?.46f:1.138f);
    float WarmStarter=>hotBlock>18?1.109f:2.084f;
    void TractorWorks(){
        fieldShed=Place("Konesuoja",E(tractorBay.x,tractorBay.z,-.029f),YardDirection);
        GravelLot(-11.013f,11.732f,8.927f,5.597f);
        tractor=art.Model("Veikko",world,default);
        art.Model("VeikkoKatos",tractor,default);
        art.Model("VeikkoVeto",tractor,default);
        Box(tractor,V(0,.947f,.766f),V(1.089f,1.204f,2.271f),TractorLayer);
        Box(tractor,V(0,.799f,1.169f),V(1.771f,.788f,.761f),TractorLayer);
        Box(tractor,V(0,.836f,-.856f),V(2.114f,1.372f,1.449f),TractorLayer);
        Box(tractor,V(0,.651f,-1.649f),V(.941f,.71f,.46f),TractorLayer);
        Box(tractor,V(0,1.911f,-.661f),V(1.363f,1.144f,1.488f),TractorLayer);
        Box(tractor,V(0,.669f,.093f),V(1.692f,.597f,.529f),TractorLayer);
        rainLid=art.Model("VeikkoLaippa",tractor,V(.236f,2.401f,.736f));
        dieselGauge=art.Model("VeikkoMittari",tractor,V(0,1.416f,-.102f));
        dieselWheel=art.Model("VeikkoRatti",tractor,V(0,1.538f,-.262f));
        mainLever=art.Model("VeikkoVaihe",tractor,V(.198f,.892f,-.333f));
        rotator=art.Model("VeikkoKeltainen",tractor,V(.563f,2.661f,-1.294f));
        veikkoHead=art.Model("VeikkoValot",tractor,default);
        workLamp=art.Model("VeikkoTaka",tractor,V(-.529f,2.282f,-1.416f));
        glowPlug=art.Model("OrangeLamp",tractor,V(-.157f,1.32f,-.105f),0,2.3f);
        for(int i=0;i<4;i++){
            int s=i%2==0?-1:1;
            Vector3 p=i<2?V(s*.762f,.426f,1.173f):V(s*.796f,.714f,-.868f);
            fieldWheels[i]=art.Model(i<2?"VeikkoPieni":"VeikkoIso",tractor,p,s<0?0:180);
        }
        Light WorkBeam(Vector3 p,float angle,float range,float cone,float power){
            var a=Root("K64 työvalo",tractor,p);
            a.localRotation=Q(angle==0?8:24,angle);
            var l=a.gameObject.AddComponent<Light>();
            l.type=LightType.Spot;l.range=range;l.spotAngle=cone;l.innerSpotAngle=cone*.64f;
            l.color=ColorOf("ffe3a8");l.intensity=power;
            return l;
        }
        fieldLights=WorkBeam(V(0,1.13f,1.99f),0,47,56,14.36f);
        tailWork=WorkBeam(V(-.43f,2.261f,-1.452f),180,18,77,4.668f);
        dieselIdle=Voice(tractor,"veikkoIdle",0,1);
        dieselPull=Voice(tractor,"veikkoLoad",0,1);
        fieldStarter=Voice(tractor,"veikkoStarter",0,1);
        finalGear=Voice(tractor,"veikkoWhine",0,1);
        fieldNoise=Voice(tractor,"gravel",0,1);
        starterRelay=Voice(tractor,"glowRelay",0,1);starterRelay.Stop();starterRelay.loop=false;
        foreach(var source in new[]{dieselIdle,dieselPull,fieldStarter,finalGear,starterRelay}){
            source.minDistance=2.88f;source.maxDistance=133;source.dopplerLevel=.137f;
        }
        BuildHitch();
        ResetField();
    }
    void ResetField(){
        if(onTractor){
            onTractor=false;motor.enabled=true;
        }
        diesel=veikkoLight=crawler=false;
        fieldV=fieldSteer=fieldReverse=hotBlock=dieselRevs=preheat=0;
        fieldBrake=true;fieldYaw=YardDirection;
        Vector3 p=tractorBay+Q(0,fieldYaw)*Vector3.forward*.59f;
        AlignImplement(p,fieldYaw,out var point,out var pose);
        tractor.SetPositionAndRotation(point,pose);
        winched=ropeHeld=false;
        ResetLine();
    }
    static void AlignImplement(Vector3 center,float dir,out Vector3 pos,out Quaternion align){
        var q=Q(0,dir);
        var f=q*Vector3.forward;
        var side=q*Vector3.right;
        float plane(float along,float across){
            Vector3 p=center+f*along+side*across;
            return Surface(p.x,p.z);
        }
        float a=plane(1.173f,-.762f),b=plane(1.173f,.762f);
        float c=plane(-.868f,-.796f),d=plane(-.868f,.796f);
        float front=(a+b)*.5f,rear=(c+d)*.5f;
        float pitchX=-Atan2(front-rear,2.041f)*Rad2Deg;
        float roll=Atan2((d-c)*.72f+(b-a)*.28f,1.57f)*Rad2Deg;
        align=Q(pitchX,dir,roll);
        center.y=Lerp(rear,front,.4253f)+.035f;pos=center;
    }
    bool BesideTractor(){
        if(onTractor||driving||onBus||boating||hand!=null||ropeHeld||afloat||Fishing||!tractor)return false;
        var p=tractor.InverseTransformPoint(person.position);
        return Abs(p.x)<2.43f&&Abs(p.x)>.61f&&p.z> -1.36f&&p.z<1.031f&&p.y> -1.04f&&p.y<1.42f;
    }
    void FieldSeat(){
        if(spanner)ToggleTool();
        PutToolAway();
        motor.enabled=false;onTractor=true;fieldBrake=true;fieldV=0;
        yaw=0;pitch=14;preheat=0;vertical=0;
        action=ActionType.None;prompt=hint="";focus=default;
        Cue("set",.49f);
        Say(diesel?winched?"J   Лебёдка      B   Назад      C   Прямо":"Пробел   Снять ручник":"VEIKKO   K64    /    Держи I для прогрева и запуска",3.5f);
    }
    void LeaveTractor(){
        if(Abs(fieldV)>.58f){Say("Сначала останови трактор");return;}
        foreach(var off in new[]{V(-1.454f,0,.173f),V(1.463f,0,.085f),V(-1.714f,0,-.68f),V(1.747f,0,-.582f),V(-1.13f,0,1.931f)}){
            var p=tractor.TransformPoint(off);
            p.y=Surface(p.x,p.z)+.109f;
            if(Physics.CheckCapsule(p+Vector3.up*.295f,p+Vector3.up*1.423f,.262f,WalkMask|(1<<Chassis)))continue;
            motor.enabled=false;person.position=p;motor.enabled=true;
            onTractor=false;pulling=false;preheat=fieldV=0;fieldBrake=true;
            yaw=fieldYaw+(off.x<0?92:-92);pitch=17;vertical=0;Cue("step",.64f);
            return;
        }
        Say("Мало места. Переставь трактор.");
    }
    void DieselKey(){
        if(Down(Key.I)&&diesel){
            diesel=false;dieselRevs=0;preheat=0;Cue("shudder",.527f);Say("Дизель заглушен");return;
        }
        if(!diesel&&Held(Key.I)){
            if(preheat==0){starterRelay.volume=.537f;starterRelay.Play();}
            preheat+=dt;
            if(preheat>=WarmStarter){
                diesel=true;preheat=0;dieselRevs=1356;hotBlock=48;
                fieldKick=.14f;Cue("catch",.364f);
                Say("Дизель работает    /    Пробел   снять ручник",3.11f);
            }
        }else preheat=0;
    }
    void TractorInput(){
        yaw=Clamp(yaw,-178,178);
        if(Down(Key.F)){LeaveTractor();return;}
        if(Down(Key.C)){yaw=0;pitch=14;}
        if(Down(Key.B)){yaw=173;pitch=21;}
        DieselKey();
        if(Down(Key.Space)){
            fieldBrake=!fieldBrake;Cue("brake",.491f);
            Say(fieldBrake?"Стояночный тормоз":"Тормоз отпущен",1.39f);
        }
        if(Down(Key.LeftShift)||Down(Key.RightShift)){
            if(Abs(fieldV)>2.06f)Say("Для смены диапазона сбрось скорость");
            else{
                crawler=!crawler;Cue("clunk",.433f);gearReach=.443f;
                Say(crawler?"Пониженный ряд   /   тяга":"Повышенный ряд   /   дорога");
            }
        }
        if(Down(Key.L)){veikkoLight=!veikkoLight;Cue("click");}
        if(Down(Key.H)){Cue("veikkoHorn",.451f);WarnVappu();}
        if(Down(Key.J)&&winched){
            if(!diesel)Say("Нужен работающий дизель");
            else if(ropeLimit<=ShortLine)Say("Трос уже выбран");
            else{pulling=!pulling;Cue("click");}
        }
        if(!diesel)pulling=false;
    }
    bool TractorObstacle(Vector3 p,Quaternion q){
        const int mask=1|(1<<Chassis);
        bool Test(Vector3 offset,Vector3 half)=>Physics.CheckBox(p+q*offset,half,q,mask,QueryTriggerInteraction.Ignore);
        return Test(V(0,1.193f,-.852f),V(1.048f,.817f,.821f))||
               Test(V(0,.942f,.709f),V(.859f,.549f,.892f))||
               Test(V(0,.822f,1.711f),V(.49f,.51f,.236f))||
               Test(V(0,.668f,-1.683f),V(.447f,.363f,.224f));
    }
    void FieldDrive(){
        float prior=fieldV;
        float sign=fieldV>=0?1:-1;
        bool forward=onTractor&&Held(Key.W);
        bool reverse=onTractor&&Held(Key.S);
        float aim=onTractor?(Held(Key.D)?1:0)-(Held(Key.A)?1:0):0;
        fieldSteer=MoveTowards(fieldSteer,aim,(aim==0?2.46f:1.832f)*dt);
        float v=Abs(fieldV);
        float angle=fieldSteer*Lerp(37,16,Clamp01(v/11));
        float slope=Clamp(tractor.forward.y,-.286f,.286f);
        float top=crawler?3.28f:9.71f;
        if(winched)top=Min(top,crawler?2.77f:6.14f);
        if(reverse&&fieldV<.22f)fieldReverse+=dt;else fieldReverse=0;
        if(fieldBrake||!onTractor)fieldV=MoveTowards(fieldV,0,7.46f*dt);
        else if(reverse&&fieldV>.06f||forward&&fieldV<-.06f)fieldV=MoveTowards(fieldV,0,5.95f*dt);
        else if(diesel&&(forward||fieldReverse>.284f)){
            float load=winched?crawler?.931f:.656f:1;
            float throttle=(crawler?2.872f:2.017f)*load;
            float limit=forward?top:-Min(top*.7f,3.755f);
            float climb=(forward?1:-1)*slope;
            fieldV=MoveTowards(fieldV,limit,dt*Max(.291f,throttle*(1-.45f*Clamp01(v/top))-climb*(crawler?2.19f:3.481f)));
        }else fieldV=MoveTowards(fieldV,0,dt*Max(.29f,1.64f+slope*sign*2));
        float rotation=Tan(angle*Deg2Rad)*fieldV/2.041f;
        float nextDir=fieldYaw+Rad2Deg*rotation*dt;
        if(Abs(fieldV)>.0001f){
            var oldQ=Q(0,fieldYaw);
            var newQ=Q(0,nextDir);
            Vector3 rear=tractor.position-oldQ*Vector3.forward*.868f;
            Vector3 target=rear+Q(0,(fieldYaw+nextDir)*.5f)*Vector3.forward*(fieldV*dt)+newQ*Vector3.forward*.868f;
            AlignImplement(target,nextDir,out var candidate,out var align);
            bool wet=candidate.y< -1.051f;
            bool outOfWorld=Abs(target.x)>703||Abs(target.z)>703;
            if(wet||outOfWorld||TractorObstacle(candidate,align)){
                if(v>1.69f){Cue("crash",.424f);fieldKick=.47f;Say("Уперлись. Попробуй сдать назад.");}
                if(wet||outOfWorld){Say("Дальше трактор не пройдёт.");fieldBrake=true;}
                fieldV=0;
            }else{
                fieldYaw=nextDir;
                tractor.SetPositionAndRotation(candidate,align);
                treadDistance+=fieldV*dt;
            }
        }
        groundTremor+=Abs(fieldV)*dt;
        float shock=SmoothStep(0,1,Clamp01((v-.7f)/6.718f));
        float hum=(Sin(groundTremor*6.7f)+.291f*Sin(groundTremor*18.21f))*shock;
        fieldKick=MoveTowards(fieldKick,0,dt*1.674f);
        shudder=Lerp(shudder,reducedMotion?0:hum*.0091f+fieldKick*.095f,1-Exp(-dt*19.42f));
        for(int i=0;i<4;i++){
            bool mirrored=i%2==1;
            float rad=i<2?.426f:.714f;
            float roll=treadDistance/rad*Rad2Deg;
            float turn=0;
            var w=fieldWheels[i];
            var pt=w.localPosition;
            if(i<2&&Abs(angle)>.001f)
                turn=Atan(2.041f/(2.041f/Tan(angle*Deg2Rad)-pt.x))*Rad2Deg;
            w.localRotation=Q(0,(mirrored?180:0)+turn)*Q(mirrored?-roll:roll);
            var sample=w.position;
            pt.y=rad+Clamp(pt.y-rad+Surface(sample.x,sample.z)+.019f-sample.y,-.111f,.105f);
            w.localPosition=pt;
        }
        dieselWheel.localRotation=Q(66,0,-417*fieldSteer);
        bool gas=forward||reverse;
        float vibration=Sin(Time.time*19.1f)*12+Sin(Time.time*6.613f)*18;
        float command=!diesel?FieldEngineReady?221:0:
            (gas&&fieldBrake?2071:gas?Lerp(1172,2240,Clamp01(v/top)):Lerp(739,1748,Clamp01(v/top)))+vibration;
        dieselRevs=Lerp(dieselRevs,command,1-Exp(-dt*5.17f));
        if(diesel)hotBlock=60;else hotBlock=Max(0,hotBlock-dt);
        float lift=diesel?22+InverseLerp(720,2176,dieselRevs)*38+Sin(Time.time*40.61f)*6+Cos(Time.time*17.64f)*4:0;
        rainLid.localRotation=Q(-lift);
        dieselGauge.localRotation=Q(0,0,128-256*Clamp01(dieselRevs/2500));
        mainLever.localRotation=Q(crawler?-26:18,0,Max(-18,Min(18,fieldV*4)));
        beacon+=dt*(winched?15.9f:10.26f);
        Shine(rotator,diesel&&(winched||veikkoLight)&&Cos(beacon)>.22f);
        Shine(glowPlug,preheat>0&&!FieldEngineReady);
        Shine(veikkoHead,veikkoLight);Shine(workLamp,veikkoLight);
        fieldLights.enabled=tailWork.enabled=veikkoLight&&(tractor.position-cam.transform.position).sqrMagnitude<141*141;
        gearReach=Max(0,gearReach-dt);
        if(onTractor){
            Vector3 eye=TractorEye;
            eye+=tractor.up*shudder;
            float shake=diesel&&!reducedMotion?.00161f*Sin(Time.time*43.116f):0;
            eye+=tractor.right*shake;
            float push=Clamp((fieldV-prior)/Max(dt,.001f),-6,3);
            var localTilt=Q(pitch-(reducedMotion?0:push*.218f),yaw,reducedMotion?0:rotation*fieldV*.19f);
            cam.transform.SetPositionAndRotation(eye,tractor.rotation*localTilt);
        }
    }
    void FieldSound(){
        float fast=Mix(793,1467,dieselRevs);
        float a=onTractor?.424f:.517f;
        dieselIdle.volume=diesel?a*(1-fast):0;
        dieselIdle.pitch=Clamp(dieselRevs/738,.44f,2.27f);
        dieselPull.volume=diesel?a*fast:0;
        dieselPull.pitch=Clamp(dieselRevs/1625,.33f,1.85f);
        fieldStarter.volume=FieldEngineReady?.42f:0;
        fieldNoise.volume=InverseLerp(.29f,9.5f,Abs(fieldV))*.32f;
        fieldNoise.pitch=.681f+Abs(fieldV)*.0581f;
        finalGear.volume=Abs(fieldV)>.23f?(crawler?.139f:.074f):0;
        finalGear.pitch=Clamp(.378f+Abs(fieldV)*(crawler?.471f:.129f),.439f,2.18f);
        if(reducedMotion||(tractor.position-cam.transform.position).sqrMagnitude>121*121)return;
        bool loaded=onTractor&&(Held(Key.W)||Held(Key.S));
        if((diesel||FieldEngineReady)&&(stackTime-=dt)<0){
            stackTime=Max(.034f,44/Max(611,dieselRevs));
            float strength=loaded?1:.38f;
            var dust=new Color(.159f,.164f,.177f,(loaded?.374f:.169f)+fieldKick*.3f);
            Vector3 windage=tractor.up*(1.085f+strength)+breeze*.822f+tractor.right*RangeFx(-.181f,.13f)-tractor.forward*.47f;
            Emit(tractor.TransformPoint(V(.236f,2.437f,.791f)),windage,.087f,RangeFx(.187f,.391f),RangeFx(.78f,1.701f),dust,.21f);
        }
        if(Abs(fieldV)>1.8f&&(tyreWake-=dt)<0){
            tyreWake=Min(.31f,.673f/Abs(fieldV));
            for(int i=2;i<4;i++){
                var at=fieldWheels[i].position-Vector3.up*.621f;
                var drift=tractor.right*(i==2?-1:1)*.561f+breeze*.44f+Vector3.up*1.1f-tractor.forward*.729f;
                Emit(at,drift,.23f,.67f,2.389f,new Color(.504f,.399f,.266f,.286f*RoadDust),.079f);
                if(wetRoad>.19f)Emit(at,drift*1.58f,.174f,.94f,.72f,new Color(.531f,.456f,.339f,.29f*wetRoad),-4.776f);
            }
        }
    }
    void VeikkoFrame(){
        FieldDrive();
        HitchFrame();
        FieldSound();
    }
    void FarmerGlove(Glove glove){
        int s=glove.side;
        var around=Q(66,0,-s*67-fieldSteer*42);
        var spot=dieselWheel.localPosition+around*Vector3.up*.245f;
        var elbow=V(s*.327f,1.312f,-.919f);
        var angle=tractor.rotation*around*Q(-46);
        float strength=.946f;
        if(s>0&&gearReach>0){
            float t=Min(Mix(0,.127f,gearReach),Mix(.443f,.314f,gearReach));
            spot=Vector3.Lerp(spot,mainLever.localPosition+mainLever.localRotation*V(0,.317f,0),t);
            angle=Quaternion.Slerp(angle,tractor.rotation*Q(17,21,-59),t);
            strength=.803f;
        }
        glove.Grip(tractor.TransformPoint(spot),angle,strength,tractor.TransformPoint(elbow),dt,true);
    }
    void TractorHUD(){
        string control=!diesel?(preheat>0?(FieldEngineReady?"Стартер":"Накал")+"    "+RoundToInt(preheat*100/WarmStarter)+" %":"Держать I    Накал и запуск"):
            fieldBrake?"Пробел    Снять ручник":"Пробел    Ручник      I    Заглушить";
        string row=crawler?"Пониженная":"Повышенная";
        if(fieldV< -.064f)row="Задний ход";
        if(winched){
            string mode=pulling&&diesel?"Тянет":ropeLimit<=ShortLine+.026f?"Трос выбран":"J   Лебёдка";
            Type("RUSKO       "+ropeLimit.ToString("0.0")+" м      "+mode,26,screenH-80,540,16,paper,true,TextAnchor.MiddleLeft,true);
        }
        Type(control+"      Shift    Диапазон",26,screenH-53,760,17,amber,true,TextAnchor.MiddleLeft,true);
        Type("W S   Ход     A D   Руль     F   Выйти     L   Фары     B   Назад     C   Прямо",26,screenH-29,698,14,paper,true,TextAnchor.MiddleLeft,true);
        Type("VEIKKO    K64",screenW-325,screenH-54,299,15,amber,true,TextAnchor.MiddleRight,true);
        Type(row+"       "+RoundToInt(Abs(fieldV)*3.6f)+" км/ч",screenW-391,screenH-30,365,18,paper,true,TextAnchor.MiddleRight,true);
    }
    sealed partial class Record{
        public bool veikko,onK64,rangeK64,lampsK64,coupled;
        public Vector3 field;
        public float travelYaw,towLen;
    }
    void FieldNote(Record s){
        s.veikko=true;s.onK64=onTractor;s.rangeK64=crawler;s.lampsK64=veikkoLight;
        s.travelYaw=fieldYaw;s.field=tractor.position;
        s.coupled=winched;s.towLen=ropeLimit;
    }
    void ReadField(Record s){
        onTractor=false;
        ResetField();
        if(!s.veikko)return;
        fieldYaw=s.travelYaw;veikkoLight=s.lampsK64;crawler=s.rangeK64;
        AlignImplement(s.field,fieldYaw,out var p,out var q);
        tractor.SetPositionAndRotation(p,q);
        if(s.coupled&&ReadyWheels&&!JackActive&&!driving&&Vector3.Distance(RearPivot,TowRing)<CableLimit+.679f){
            winched=true;ropeLimit=Clamp(s.towLen,ShortLine,CableLimit);brake=true;
        }
        onTractor=s.onK64&&!driving&&!boating&&!onBus;
        if(onTractor)motor.enabled=false;
    }
}
}
