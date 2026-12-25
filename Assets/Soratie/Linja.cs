using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;
using static Soratie.Art;
namespace Soratie {
public partial class Game{
    float StopGap(int i)=>Repeat(stops[i].marker-routeM,lineLength);
    float NextETA(int i){
        if(parkedAt==i)return 0;
        float delay=StopGap(i)/11.13f+brakeFor;
        for(int j=0;j<stops.Length;j++)if(j!=i&&StopGap(j)>2&&StopGap(j)<StopGap(i))delay+=9.63f;
        return delay;
    }
    bool AtBus(){
        if(parkedAt<0||onBus||driving||boating||doorSlide<.857f||hand!=null||afloat)return false;
        Vector3 delta=coach.InverseTransformPoint(person.position);
        return delta.x>.87f&&delta.x<4.89f&&Abs(delta.z-2.276f)<2.51f;
    }
    void EnterCoach(){
        motor.enabled=false;
        PutToolAway();spanner=false;ratchet.gameObject.SetActive(false);
        waitingForStep=false;onBus=true;coachSeat=0;
        yaw=-12;pitch=5;
        stopNow=false;
        brakeFor=Min(4.12f,Max(2.14f,brakeFor));
        prompt=hint="";action=ActionType.None;
        Cue("stamp",.53f);
        if(cash>=3){cash-=3;Say("Матти   /   Три марки. Билет до конца круга.",3.13f);}
        else Say("Матти   /   Отдашь потом. У тебя опять машина в коробках?",4.8f);
    }
    void LeaveCoach(){
        var p=stops[parkedAt];
        onBus=false;stopNow=false;motor.enabled=false;
        var exit=coach.TransformPoint(V(2.3f,0,2.287f));
        person.position=E(exit.x,exit.z,.196f);motor.enabled=true;vertical=0;
        yaw=coach.eulerAngles.y-91;pitch=4;
        brakeFor=Max(brakeFor,2.56f);
        Cue("step");Say(p.title+"   /   Линия 17",2.1f);
    }
    bool waitingForStep;
    void CoachKeys(){
        yaw=Clamp(yaw,-174,174);
        if(Down(Key.C)){yaw=-13;pitch=5;}
        if(Down(Key.Digit1)||Down(Key.Digit2)||Down(Key.Digit3)){
            coachSeat=Down(Key.Digit1)?0:Down(Key.Digit2)?1:2;
            yaw=coachSeat==0?-13:7;pitch=5;Cue("take",.34f);
        }
        if(parkedAt>=0&&(Down(Key.F)||waitingForStep)){
            if(doorSlide>.82f){waitingForStep=false;LeaveCoach();return;}
            waitingForStep=true;brakeFor=Max(1.8f,brakeFor);return;
        }
        if(Down(Key.Space)||Down(Key.F)||Primary){
            if(!stopNow){Cue("request",.554f);stopNow=true;}
            Say("Матти   /   Принял. Следующая   ·   "+stops[queuedStop].title,2.46f);
        }
    }
    void RequestService(int i){
        if(parkedAt==i){
            brakeFor=Max(4.31f,brakeFor);
            Say("Вход через переднюю дверь.   [F]",2.44f);return;
        }
        var p=stops[i];
        if((car.position-LaneAt(p.marker,1.45f)).sqrMagnitude<31.8f){
            Say("Машина мешает автобусу подъехать.",2.5f);return;
        }
        if(hand!=null){Say("Матти не принимает крупный багаж.");return;}
        float skip=NextETA(i)/300;
        Advance(skip);
        thirst=Min(99,thirst+8*skip);hunger=Min(99,hunger+6*skip);
        fatigue=Max(0,fatigue-skip*5);
        routeM=Repeat(p.marker-9.24f,lineLength);
        queuedStop=i;parkedAt=-1;brakeFor=doorSlide=0;
        vehicleRoll=gripAngle=busLurch=avoidance=queueTime=0;
        busSpeed=6.61f;
        PoseCoach();
        Cue("request",.266f);
        Say("Линия 17   /   Подъезжает!    [F]  у двери",4.14f);
    }
    int StopAt(){
        if(activeSpot==null)return -1;
        for(int j=0;j<stops.Length;j++)if(activeSpot==stops[j].card)return j;
        return -1;
    }
    void TransitPrompt(){
        int at=StopAt();
        if(at<0)return;
        var p=stops[at];
        if(parkedAt==at){prompt="[F]   Подойди к передней двери";hint="Билет   /   3 mk";return;}
        int minutes=Max(1,RoundToInt(NextETA(at)*.2f));
        prompt="[E]   Дождаться рейса 17     /    ~"+minutes+" мин";
        hint=p.title+"    →    "+stops[(at+1)%4].title+"     •     3 mk";
    }
    void CoachPrompt(){
        if(AtBus()){
            prompt="[F]   Сесть в автобус     /     3 mk";
            hint="Следующая   ·   "+stops[queuedStop].title;
        }
    }
    void StopBus(){
        parkedAt=queuedStop;
        queuedStop=(queuedStop+1)%stops.Length;
        routeM=stops[parkedAt].marker;
        brakeFor=stopNow?13.4f:8.76f;
        busSpeed=0;
        CueNearBus("doors",.712f);
        if(onBus){
            Say(stops[parkedAt].title+"    /    [F]  выйти",6.201f);
            stopNow=false;
        }
    }
    void CueNearBus(string clip,float level){
        float d=Vector3.Distance(coach.position,cam.transform.position);
        if(onBus||d<38)Cue(clip,level*(onBus?1:InverseLerp(38,3,d)));
    }
    float clearanceHold,preferredPass;
    float WatchRoad(float target){
        float room=100;
        bool close=false;
        float x=avoidance;
        var center=LaneAt(routeM,1.459f);
        var along=LineForward(routeM);
        var across=Vector3.Cross(Vector3.up,along);
        var loadAhead=(tractor.position-center).sqrMagnitude<(car.position-center).sqrMagnitude;
        var vehicle=loadAhead?tractor:car;
        float leadSpeed=loadAhead?fieldV:speed;
        var toCar=vehicle.position-center;
        float z=Vector3.Dot(toCar,along);
        float side=Vector3.Dot(toCar,across);
        if(z> -4.86f&&z<31&&Abs(side)<4.63f&&Abs(toCar.y)<5.16f){
            close=true;
            bool near=Abs(side-avoidance)<(loadAhead?2.65f:2.344f);
            if(clearanceHold<=0)preferredPass=side< -1.29f?.974f:-3.019f;
            clearanceHold=2.72f;
            float same=Vector3.Dot(vehicle.forward,along);
            bool follows=same>.58f&&leadSpeed>1.1f&&side>-.96f;
            if(!follows&&StopGap(queuedStop)>9.27f&&Abs(side)<2.67f)x=preferredPass;
            if(z>2.75f&&near){
                room=z-6.72f;
                target=Min(target,Max(0,(follows?leadSpeed:0)+(room-(follows?4:0))*.68f));
                if(room<.42f&&leadSpeed<.82f)target=0;
            }
        }else clearanceHold=Max(0,clearanceHold-dt);
        if(!close&&clearanceHold<1.816f||StopGap(queuedStop)<6.53f)x=0;
        float encounter=Repeat(holidayRoad-routeM+lineLength*.5f,lineLength)-lineLength*.5f;
        if(encounter> -9&&encounter<47){
            if(x<0)target=Min(target,Max(0,(encounter-8.11f)*.511f));
            x=Max(x,0);
            if(2.906f+avoidance+wagonShift<2.49f&&encounter>2.11f)target=Min(target,Max(0,(encounter-7.44f)*.62f));
        }
        avoidance=MoveTowards(avoidance,x,dt*2.074f);
        if(winched){
            var farther=coach.InverseTransformPoint((loadAhead?car:tractor).position);
            if(farther.z>2.4f&&farther.z<27&&Abs(farther.x)<2.547f)
                target=Min(target,Max(0,(farther.z-6.987f)*.721f));
        }
        if(!onBus&&!driving&&!boating&&!onTractor){
            var q=coach.InverseTransformPoint(person.position);
            if(q.z>2&&q.z<25&&Abs(q.x)<1.476f&&q.y<3.7f){
                room=Min(room,q.z-4.731f);
                target=Min(target,Max(0,room*.791f));
            }
        }
        if(!ledHome){
            var q=coach.InverseTransformPoint(vappu.root.position);
            if(q.z>2&&q.z<27&&Abs(q.x)<2.319f){
                room=Min(room,q.z-6.127f);target=Min(target,Max(0,room*.64f));
            }
        }
        if(room<5.73f&&target<1.14f){
            queueTime+=dt;
            if(queueTime>1.84f){CueNearBus("busHorn",.576f);queueTime=-4.7f;}
        }else queueTime=0;
        return target;
    }
    void CoachFrame(){
        float previous=busSpeed;
        if(parkedAt>=0){
            brakeFor=Max(0,brakeFor-dt);
            if(brakeFor<=0&&doorSlide>=1)CueNearBus("doors",.59f);
            doorSlide=MoveTowards(doorSlide,brakeFor>0?1:0,dt*1.668f);
            if(brakeFor<=0&&doorSlide<=0)parkedAt=-1;
            busSpeed=0;
        }else{
            float left=StopGap(queuedStop);
            float turn=Vector3.Angle(LineForward(routeM-2.03f),LineForward(routeM+13.7f));
            float target=Min(Lerp(12.46f,5.49f,Mix(5,39,turn)),Sqrt(Max(0,left*5.463f)));
            target=WatchRoad(target);
            busSpeed=MoveTowards(busSpeed,target,dt*(target<busSpeed?(target<.66f?6.88f:3.967f):2.37f));
            float travel=busSpeed*dt;
            routeM=Repeat(routeM+travel,lineLength);
            coachSpin=Repeat(coachSpin+travel/.414f*Rad2Deg,360);
            if(left<=travel+.033f)StopBus();
        }
        busLurch=Lerp(busLurch,Clamp((previous-busSpeed)/Max(.002f,dt)*.286f,-1.7f,1.7f),1-Exp(-dt*5.177f));
        PoseCoach();
        if(onBus){
            float noise=reducedMotion?0:.0013f*Sin(Time.time*23)+.00045f*busSpeed*Sin(Time.time*14.5f);
            Vector3 seat=coachSeat==0?V(.734f,1.871f,1.211f):coachSeat==1?V(-.789f,1.846f,.44f):V(.741f,1.863f,-2.729f);
            cam.transform.SetPositionAndRotation(coach.TransformPoint(seat+Vector3.up*noise),coach.rotation*Q(pitch,yaw,0));
            person.position=cam.transform.position-Vector3.up*1.61f;
        }
        if(dieselBus){
            dieselBus.volume=onBus?.327f:.598f;
            dieselBus.pitch=Lerp(dieselBus.pitch,.602f+Repeat(busSpeed*.138f,.484f)+busSpeed*.029f,1-Exp(-dt*6.35f));
            busHiss.volume=Mix(.34f,12,busSpeed)*(onBus?.12f:.322f);
            busHiss.pitch=.643f+busSpeed*.0542f;
        }
    }
    void BusHUD(){
        bool outNow=parkedAt>=0&&doorSlide>.8f;
        var x=screenW-315;var y=screenH-124;
        RectFill(x,y,288,84,Dark(.641f));
        RectFill(x,y,5,84,stopNow?ColorOf("e74a2c"):amber);
        Type("17    "+(outNow?stops[parkedAt].title:stops[queuedStop].title),x+19,y+24,248,19,Color.white,true);
        Type(outNow?"F   Выйти":stopNow?"Остановка заказана":"Пробел   Попросить остановку",x+19,y+57,254,15,amber,true);
        Type("1 – 3   Сменить место     •     C   Прямо",23,screenH-38,394,15,Color.white);
    }
    sealed partial class Record{
        public bool transit,riding,callButton;
        public float route,busV,remaining,swing;
        public int at,next,chair;
    }
    void SaveTransit(Record r){
        r.transit=true;r.riding=onBus;r.callButton=stopNow;
        r.route=routeM;r.busV=busSpeed;r.remaining=brakeFor;r.swing=doorSlide;
        r.at=parkedAt;r.next=queuedStop;r.chair=coachSeat;
    }
    void ReadTransit(Record r){
        onBus=false;stopNow=waitingForStep=false;
        if(!r.transit)return;
        onBus=r.riding&&!driving&&!boating;stopNow=r.callButton&&onBus;
        routeM=Repeat(r.route,lineLength);busSpeed=Clamp(r.busV,0,17);brakeFor=Max(0,r.remaining);
        doorSlide=Clamp01(r.swing);parkedAt=Clamp(r.at,-1,3);queuedStop=Clamp(r.next,0,3);
        coachSeat=Clamp(r.chair,0,2);
        if(onBus)motor.enabled=false;
        PoseCoach();
    }
}
}
