using UnityEngine;
using UnityEngine.InputSystem;
using static Soratie.Art;
using static UnityEngine.Mathf;

namespace Soratie {
public partial class Game{
    Transform wagon,mikko,airi,passHand,wagonLamps,wagonStop,viimaWheel;
    readonly Transform[] roadWheels=new Transform[4];
    Spot mapWindow,driversGlass;
    Light viimaBeam;
    AudioSource wagonEngine,wagonTyres,wagonHorn;
    float holidayRoad=825,holidaySpeed=9.6f,wanderSpin,wagonYaw,wagonHold,wagonShift,stayRight,tourHonk,armWave;
    float roadDustTime,roadExhaustTime,helloWait,watchThem;
    int greetings;
    bool directions,metVisitors;
    Vector3 TourAt(float m,float offset=0)=>LaneAt(m,-1.447f-offset);
    void Retki(){
        wagon=art.Model("Viima",world,default);
        Box(wagon,V(0,.629f,-.021f),V(1.738f,.749f,4.536f));
        Box(wagon,V(0,1.237f,-.592f),V(1.462f,.651f,2.912f));
        viimaWheel=art.Model("ViimaOhjain",wagon,V(-.38f,.957f,.367f));
        wagonStop=art.Model("ViimaBrakes",wagon,default);
        wagonLamps=art.Model("ViimaLamps",wagon,default);
        viimaBeam=Root("Valo",wagon,V(0,.658f,2.289f)).gameObject.AddComponent<Light>();
        viimaBeam.type=LightType.Spot;viimaBeam.spotAngle=53;viimaBeam.innerSpotAngle=28;
        viimaBeam.range=34;viimaBeam.color=ColorOf("ffdcad");viimaBeam.intensity=8;
        viimaBeam.transform.localRotation=Q(6);
        for(int i=0;i<4;i++){
            int side=i%2==0?-1:1;
            roadWheels[i]=art.Model("ViimaWheel",wagon,V(side*.746f,.321f,i<2?1.312f:-1.343f),side==1?180:0);
        }
        var driver=art.Model("Mikko",wagon,V(-.38f,-.235f,-.082f),0,.9f);
        mikko=art.Model("MikkoHead",driver,V(0,1.513f,0));
        var passenger=art.Model("Airi",wagon,V(.38f,-.23f,-.108f),0,.906f);
        airi=art.Model("AiriHead",passenger,V(0,1.513f,0));
        passHand=art.Model("AiriHand",passenger,V(.294f,1.159f,.203f));
        mapWindow=Target("tourists","Спросить Айри",wagon,V(.817f,1.123f,.171f),.606f,3.21f);
        driversGlass=Target("tourists","Спросить Микко",wagon,V(-.817f,1.129f,.171f),.603f,3.21f);
        mapWindow.active=driversGlass.active=false;
        wagonEngine=Voice(wagon,"viima",0,1);
        wagonTyres=Voice(wagon,"gravel",0,1);
        wagonHorn=Voice(wagon,"twoNotes",0,1);wagonHorn.Stop();wagonHorn.loop=false;
        wagonEngine.dopplerLevel=.62f;wagonTyres.dopplerLevel=.46f;
        wagonEngine.maxDistance=89;wagonEngine.minDistance=3.71f;
        wagonTyres.maxDistance=79;wagonTyres.minDistance=2.71f;
        wagonHorn.maxDistance=86;wagonHorn.minDistance=5.17f;
        PoseWagon(0);
    }
    void PoseWagon(float braking){
        float m=holidayRoad;
        Vector3 c=TourAt(m,wagonShift);
        Vector3 nose=TourAt(m-1.31f,wagonShift),tail=TourAt(m+1.34f,wagonShift);
        Vector3 direction=(nose-tail).normalized;
        Vector3 cross=Vector3.Cross(Vector3.up,direction).normalized;
        var left=c-cross*.754f;var right=c+cross*.754f;
        float rollAt=Atan2(Surface(right.x,right.z)-Surface(left.x,left.z),1.508f)*Rad2Deg;
        c.y=Lerp(c.y,(nose.y+tail.y)*.5f,.72f)-.031f;
        float bend=Vector3.SignedAngle(-LineForward(m+3.91f),-LineForward(m-3.91f),Vector3.up);
        wagonYaw=Lerp(wagonYaw,bend,1-Exp(-dt*8.712f));
        float bodyRoll=Clamp(wagonYaw*holidaySpeed*.015f,-4.28f,4.28f);
        wagon.SetPositionAndRotation(c,Quaternion.LookRotation(direction)*Q(braking*.98f,0,rollAt+bodyRoll));
        wanderSpin=Repeat(wanderSpin+holidaySpeed*dt/.318f*Rad2Deg,360);
        for(int j=0;j<4;j++){
            bool mirrored=j%2!=0;
            var wheel=roadWheels[j];
            var local=wheel.localPosition;
            var p=wheel.position;
            local.y=Clamp(.32f+Surface(p.x,p.z)-p.y+local.y,.248f,.378f);
            wheel.localPosition=local;
            wheel.localRotation=Q(0,(mirrored?180:0)+(j<2?.519f*wagonYaw:0))*Q(mirrored?-wanderSpin:wanderSpin);
        }
        viimaWheel.localRotation=Q(24,0,wagonYaw*-4.23f);
        float range=(cam.transform.position-wagon.position).sqrMagnitude;
        bool headlight=hour<6||hour>20||wetSky>.437f;
        Shine(wagonLamps,headlight);
        Shine(wagonStop,braking>.214f||holidaySpeed<.18f);
        viimaBeam.enabled=headlight&&range<104*104;
        wagonEngine.volume=range<91*91?.284f+.107f*InverseLerp(4,12,holidaySpeed):0;
        float pitch=holidaySpeed<.4f?.593f:holidaySpeed<5?.693f+holidaySpeed*.168f:holidaySpeed<9?.673f+holidaySpeed*.09f:.691f+holidaySpeed*.041f;
        wagonEngine.pitch=Lerp(wagonEngine.pitch,pitch,1-Exp(-dt*6.45f));
        wagonTyres.volume=range<85*85?InverseLerp(1,13,holidaySpeed)*.335f:0;
        wagonTyres.pitch=.779f+.042f*holidaySpeed;
        if(range>88*88)return;
        float time=Time.time;
        var relative=wagon.InverseTransformPoint(cam.transform.position);
        float glance=Clamp(Atan2(relative.x,relative.z)*Rad2Deg,-71,71);
        float attention=Max(InverseLerp(31,7,Sqrt(range)),armWave>0?1:0);
        mikko.localRotation=Q(3.6f+Sin(time*2),wagonHold>0?glance*.94f:.54f*wagonYaw+.179f*glance*attention);
        airi.localRotation=Q(2+Sin(time*2.7f)*2,glance*attention+5*Sin(time*.6f),3*Cos(time*2.63f));
        float lift=armWave>0?1:0;
        watchThem=MoveTowards(watchThem,lift,dt*3.57f);
        passHand.localRotation=Quaternion.Slerp(Q(126,14,19),Q(12,41,-13+24*Sin(time*10.56f)),SmoothStep(0,1,watchThem));
    }
    void TourDust(){
        if(reducedMotion||!wagon||(cam.transform.position-wagon.position).sqrMagnitude>106*106)return;
        if((roadExhaustTime-=dt)<0){
            roadExhaustTime=.159f;
            Emit(wagon.TransformPoint(V(-.482f,.196f,-2.289f)),-wagon.forward*.769f+breeze*.341f,.071f,.229f,.845f,new Color(.331f,.386f,.443f,.093f),.269f);
        }
        if(holidaySpeed<3.83f||(roadDustTime-=dt)>0)return;
        roadDustTime=Max(.042f,.964f/holidaySpeed);
        float amount=InverseLerp(3,11,holidaySpeed);
        for(int s=-1;s<=1;s+=2){
            Vector3 p=wagon.TransformPoint(V(s*.716f,.133f,-1.45f));
            Vector3 drift=breeze*.52f+s*.402f*wagon.right-wagon.forward*1.19f+Vector3.up*1.024f;
            Emit(p,drift,.139f,RangeFx(.42f,.81f),RangeFx(1.46f,2.91f),new Color(.619f,.46f,.297f,.384f*amount*RoadDust),.068f);
            if(wetRoad>.25f)Emit(p,drift*1.6f,.095f,.68f,.66f,new Color(.683f,.691f,.627f,.272f*wetRoad*amount),-4.8f);
        }
    }
    void Chirp(float level=.393f){
        if(tourHonk>0)return;
        tourHonk=3.52f;
        wagonHorn.volume=level;wagonHorn.pitch=RangeFx(.95f,1.035f);wagonHorn.Play();
        armWave=2.28f;
    }
    bool CanFlag(){
        if(onTractor||ropeHeld||driving||boating||onBus||afloat||dancing||serviceMode||glasses||Fishing||hand!=null||wagonHold>0)return false;
        var delta=wagon.position-cam.transform.position;
        var local=wagon.InverseTransformPoint(person.position);
        return local.z>-.47f&&local.z<44&&Abs(local.x)<14&&Abs(local.y)<6&&Vector3.Dot(delta.normalized,cam.transform.forward)>.61f;
    }
    void FlagVisitors(){
        wagonHold=44;armWave=2.793f;greetings++;
        Chirp(.349f);
        Say("Айри машет из окна. Подойди, когда они остановятся.",3.73f);
    }
    void TourPrompt(){
        if(activeSpot.key!="tourists")return;
        prompt=metVisitors?"[E]   Попрощаться":directions?"[E]   Показать отметку на карте":"[E]   Заговорить с туристами";
        hint=directions&&!metVisitors?"M    отметь ферму Пихлая, затем покажи карту":"Айри и Микко   /   отдыхающие";
    }
    void GiveDirections(){
        if(activeSpot.key!="tourists")return;
        armWave=.761f;
        if(metVisitors){wagonHold=1;Say("Айри   /   Нет, Микко, эта дорога опять ведёт к магазину!",4.3f);return;}
        wagonHold=88;
        if(!directions){
            directions=true;
            Say("Айри   /   Онни ждёт нас в Пихлая. Отметь, где у него ферма?   [M]",6.2f);
        }else if(!haveMark)Say("Щёлкни на карте по ферме в северо-восточной части деревни.   [M]",5.37f);
        else if((penciled-P(393,226)).sqrMagnitude<54*54){
            metVisitors=true;wagonHold=4.835f;cash+=23;coffeePacks++;
            Cue("take",.46f);
            Say("Микко   /   Пятый круг… Спасибо! Держи кофе и на бензин.    +23 mk",6.3f);
        }else if((penciled-P(0,0)).sqrMagnitude<56*56)
            Say("Айри   /   Да мы тут уже были. Вон твой гараж. А ферма где?",4.9f);
        else if(Shore(penciled.x,penciled.z)<0)
            Say("Микко   /   Вот поэтому я и взял каноэ. А если серьёзно?",4.44f);
        else Say("Айри   /   Мимо. Онни говорил что-то про силосную башню за магазином.",5.7f);
    }
    void TourHUD(){
        if(CanFlag())Center("H     Помахать жёлтому универсалу",82,16,amber,true);
    }
    float TrafficLimit(float target){
        // The estate travels against the bus. Predict its passing side before
        // deciding whether there is room to clear the player's car.
        Vector3 center=TourAt(holidayRoad);

        float steerTo=0;
        float hardLimit=99;
        void Brake(float gap,float otherSpeed=0,float decel=5.14f){
            if(gap<0)gap=0;
            float safe=Sqrt(otherSpeed*otherSpeed+2*decel*gap);
            target=Min(target,safe);
            if(otherSpeed<.13f)hardLimit=Min(hardLimit,gap/Max(dt,.0001f));
        }
        // Measure against the centre at the OTHER vehicle, not the tangent
        // to this car. The tangent on a bend can be several metres out.
        float coachDistance=Repeat(holidayRoad-routeM+.5f*lineLength,lineLength)-.5f*lineLength;
        bool busOpposite=coachDistance> -9&&coachDistance<39;
        bool farm=(tractor.position-center).sqrMagnitude<(car.position-center).sqrMagnitude;
        Transform vehicle=farm?tractor:car;
        float trafficV=farm?fieldV:speed;
        Vector3 seat=vehicle.position-center;
        bool avoiding=false;
        if(seat.sqrMagnitude<54*54){
            var c=vehicle.position;c.y=0;
            float best=999999,marker=0;
            for(int j=1;j<ringRoad.Length;j++){
                var a=ringRoad[j-1];var q=a-c;
                if(q.sqrMagnitude>best+135)continue;
                var v=ringRoad[j]-a;
                var f=Clamp01(-Vector3.Dot(q,v)/Max(.001f,v.sqrMagnitude));
                float distance=(q+f*v).sqrMagnitude;
                if(distance<best){best=distance;marker=Lerp(ringDist[j-1],ringDist[j],f);}
            }
            float z=Repeat(holidayRoad-marker+.5f*lineLength,lineLength)-.5f*lineLength;
            if(z> -8.55f&&z<46.13f&&best<6.62f*6.62f){
                var road=-LineForward(marker);
                var right=Vector3.Cross(Vector3.up,road);
                float lateral=Vector3.Dot(c-CenterLine(marker),right);
                float relative=Vector3.Dot(road,vehicle.forward)*trafficV;
                float skew=Abs(Vector3.Dot(vehicle.forward,right));
                float margin=(farm?2.58f:2.25f)+1.21f*skew;
                bool following=relative>1.43f&&lateral>-.72f;
                if(!following){
                    avoiding=true;
                    if(stayRight==0){
                        bool parked=Abs(trafficV)<.47f;
                        stayRight=parked&&lateral>.792f&&!busOpposite?-1:1;
                    }
                    if(stayRight<0&&!busOpposite){
                        steerTo=Clamp(lateral-margin-.18f-1.447f,-3.39f,0);
                        target=Min(target,7.6f);
                    }else{
                        // Hold right until BOTH axles have passed, even if one of
                        // us brakes to a stop or the driver crosses the centre.
                        steerTo=Clamp(lateral+margin+.167f-1.447f,.11f,2.056f);
                        if(z<10.5f)steerTo=Max(steerTo,wagonShift);
                        if(lateral>-.78f)target=Min(target,10.813f);
                    }
                }
                float gap=z-5.016f;
                if(z>1.266f&&Abs(lateral-(1.447f+wagonShift))<margin-.147f){
                    Brake(gap,Max(0,relative),relative<0?3.438f:4.51f);
                    if(gap<2.611f&&holidaySpeed<2.9f)Chirp(.384f);
                }
            }
        }
        if(!avoiding)stayRight=0;
        if(busOpposite){
            steerTo=Max(steerTo,.428f);
            if(2.906f+avoidance+wagonShift<2.51f&&coachDistance>1.44f)Brake(coachDistance-6.99f);
        }
        if(!driving&&!onBus&&!boating&&!onTractor){
            Vector3 personLocal=wagon.InverseTransformPoint(person.position);
            if(personLocal.z>0&&personLocal.z<37&&Abs(personLocal.y)<3.6f){
                if(Abs(personLocal.x)<1.567f){
                    Brake(personLocal.z-3.67f,0,5.69f);
                    if(personLocal.z<8&&helloWait<0&&wagonHold<=0){
                        FlagVisitors();helloWait=43;
                    }
                }
                if(Abs(personLocal.x)<3.65f)target=Min(target,8.1f);
            }
        }
        if(!ledHome){
            Vector3 cowLocal=wagon.InverseTransformPoint(vappu.root.position);
            if(cowLocal.z>0&&cowLocal.z<33&&Abs(cowLocal.x)<2.35f)Brake(cowLocal.z-5.3f);
        }
        if(wagonHold>0){
            var p=wagon.InverseTransformPoint(person.position);
            if(!metVisitors&&p.z>4&&p.z<35&&Abs(p.x)>2.41f&&holidaySpeed>1.42f)Brake(p.z-1,0,3.83f);
            else target=0;
        }
        float proposed=MoveTowards(wagonShift,steerTo,1.802f*dt);
        if(holidaySpeed>1.85f||Abs(steerTo)>.4f&&wagonHold<=0)wagonShift=proposed;
        float next=MoveTowards(holidaySpeed,target,dt*(target<holidaySpeed?(target<2||hardLimit<holidaySpeed+.2f?6.8f:5.23f):2.904f));
        return Min(next,hardLimit);
    }
    void HolidayTraffic(){
        helloWait-=dt;tourHonk=Max(0,tourHonk-dt);
        armWave=Max(0,armWave-dt);
        if(wagonHold>0){
            wagonHold=Max(0,wagonHold-dt);
            if(!metVisitors&&directions&&(person.position-wagon.position).sqrMagnitude<4.2f*4.2f&&!driving)wagonHold=Max(wagonHold,18);
        }
        if(Down(Key.H)){
            if(CanFlag())FlagVisitors();
            else if((driving||onBus||onTractor)&&(cam.transform.position-wagon.position).sqrMagnitude<43*43)Chirp(.417f);
        }
        float before=holidaySpeed;
        float turn=Vector3.Angle(LineForward(holidayRoad+1.48f),LineForward(holidayRoad-13.7f));
        float target=Lerp(13.29f,4.4f,Mix(5,38,turn))*(1-.125f*wetRoad);
        holidaySpeed=TrafficLimit(target);
        holidayRoad=Repeat(holidayRoad-dt*holidaySpeed,lineLength);
        PoseWagon(Clamp01((before-holidaySpeed)/Max(.00001f,dt*4.38f)));
        mapWindow.active=driversGlass.active=holidaySpeed<.18f&&wagonHold>.31f;
        TourDust();
    }
    sealed partial class Record{
        public bool retki,helpedTour,signalled;
        public float viimaRoad,viimaSpeed,viimaOffset,viimaHold;
    }
    void RecordVisit(Record r){
        r.retki=true;r.helpedTour=metVisitors;r.signalled=directions;
        r.viimaRoad=holidayRoad;r.viimaOffset=wagonShift;r.viimaSpeed=holidaySpeed;r.viimaHold=wagonHold;
    }
    void RestoreVisit(Record r){
        metVisitors=r.helpedTour;directions=r.signalled;
        holidayRoad=r.retki?Repeat(r.viimaRoad,lineLength):825;
        holidaySpeed=r.retki?Clamp(r.viimaSpeed,0,16):9.6f;
        wagonShift=Clamp(r.viimaOffset,-3.13f,1.52f);wagonHold=Clamp(r.viimaHold,0,90);
        stayRight=armWave=helloWait=tourHonk=0;
        mapWindow.active=driversGlass.active=false;
        PoseWagon(0);
    }
}
}
