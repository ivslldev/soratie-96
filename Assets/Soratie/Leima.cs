using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;
using static Soratie.Art;
namespace Soratie{
public partial class Game {
    enum Survey {Wait,Glow,Alarm,Stop,Rev,Idle,Fault,Award}
    Survey testState;
    bool approved,stamped,bayNear,bayAligned,heardHorn,seenBlink,seenWipe;
    float bayError,offsetX,offsetZ,testRatio,brakeNeedle,rollMotor,rollAngle,inspectionTravel,measuredCO;
    int inspectionTry,concern,testDay,clubCompleted;
    int Inspected=>approved?4:Examining?TestPage:clubCompleted;
    string testFault="";
    bool Examining=>testState>=Survey.Glow&&testState<=Survey.Idle;
    int TestPage=>testState switch {
        Survey.Glow=>0,Survey.Alarm=>1,Survey.Stop=>2,Survey.Rev or Survey.Idle=>3,
        Survey.Award=>4,Survey.Fault=>concern,_=>0
    };
    float ExhaustReading=>.843f+Max(0,Rich)*.663f+WeakBurn*5.1f+.0176f*AngleError*AngleError;
    void Rejected(int which,string problem){
        clubCompleted=Examining?TestPage:0;
        concern=which;testFault=problem;testState=Survey.Fault;testRatio=0;
        Cue("rejected",.398f);
        if(driving)Say("Олави   «Сейчас нельзя. Исправь и приезжай ещё».",4);
        ShowTestLights();
    }
    bool SafeForTest(){
        for(int i=0;i<4;i++)if(!LampOK(i)){
            Rejected(0,"Разбит фонарь. Выправь угол кузова молотком.");return false;
        }
        if(!ReadyWheels||JackActive){Rejected(2,"Проверь гайки и убери домкрат.");return false;}
        for(int i=0;i<4;i++){
            if(Leaks(i)){Rejected(2,"Прокол. Установи жгут и накачай колесо.");return false;}
            if(bar[i]<TargetBar(i)-.36f||bar[i]>TargetBar(i)+.51f){
                Rejected(2,"Шина №"+(i+1)+"    "+bar[i].ToString("0.0")+" бар. Нужно "+TargetBar(i).ToString("0.0")+".");return false;
            }
        }
        if(!hose.Fixed||coolantLevel<3.28f){Rejected(3,"Проверь патрубок. Долей антифриз до 3,3 л.");return false;}
        if(oilLevel<2.66f){Rejected(3,"Долей масло. На щупе должно быть 2,7 л.");return false;}
        if(heat>108){Rejected(3,"Дай двигателю остыть. Проверь радиатор.");return false;}
        if(!Connected||Voltage<12.74f){Rejected(3,"Слабая зарядка. Проверь генератор и его ремень.");return false;}
        return true;
    }
    void NextInstrument(Survey next){
        testState=next;testRatio=0;
        if(next==Survey.Alarm){seenWipe=false;heardHorn=false;seenBlink=false;}
        if(next!=Survey.Award)Cue("lampcheck",.245f);
        ShowTestLights();
    }
    void TestControls(){
        if(approved)return;
        if(!Examining){
            if(driving&&bayAligned&&Down(Key.Enter)){
                if(!brake||Abs(speed)>.11f){Say("Остановись и затяни ручник.");return;}
                if(!running){Say("Заведи двигатель.   I");return;}
                if(hoodOpen||doorOpen||bootOpen){Say("Закрой капот, дверь и багажник.");return;}
                if(InGear){Say("Выжми сцепление и включи нейтраль.   Shift + N");return;}
                if(rally!=RallyPhase.Idle){Say("Сначала заверши заезд.");return;}
                inspectionTry++;clubCompleted=0;
                if(!SafeForTest())return;
                NextInstrument(Survey.Glow);
                olavi.talk=1.47f;testFault="";
            }
            return;
        }
        if(!driving||!bayAligned||!brake||Abs(speed)>.117f||!running||hoodOpen||doorOpen||bootOpen||InGear||Down(Key.Enter)){
            testState=Survey.Wait;testRatio=0;ShowTestLights();Cue("click",.39f);
            if(driving)Say("Осмотр прерван.   Enter   начать заново.");return;
        }
        bool Rise(bool active,float seconds){
            testRatio=MoveTowards(testRatio,active?1:0,dt/(active?seconds:.359f));return testRatio>=1;
        }
        switch(testState){
            case Survey.Glow:
                if(Rise(lights&&Power,.98f))NextInstrument(Survey.Alarm);
                break;
            case Survey.Alarm:
                seenBlink|=turnSignal==2&&blinking&&Power;
                seenWipe|=wipeCycle>.48f&&Power;
                if(Rise(seenBlink&&seenWipe&&heardHorn,.376f))NextInstrument(Survey.Stop);
                break;
            case Survey.Stop:
                if(Rise(Held(Key.S)&&rollMotor>.67f,1.49f)){
                    if(!SafeForTest())return;
                    NextInstrument(Survey.Rev);
                }
                break;
            case Survey.Rev:
                if(Rise(rpm>2700&&Held(Key.W),.848f))NextInstrument(Survey.Idle);
                break;
            case Survey.Idle:
                if(Rise(!Held(Key.W)&&!Held(Key.S)&&Abs(rpm-IdleRev())<219,1.901f)){
                    if(!SafeForTest())return;
                    if(Idling<643||Idling>1170){Rejected(3,"Холостой ход. В гараже нажми Z и проверь винт №2.");return;}
                    if(ExhaustReading>3.94f||WeakBurn>.27f){Rejected(3,"Смесь. В гараже нажми Z. Проверь винты №1 и №3.");return;}
                    measuredCO=ExhaustReading;testDay=day;approved=true;inspectionTravel=km;
                    NextInstrument(Survey.Award);
                    pickupSheet.gameObject.SetActive(true);Cue("inspection",.451f);
                    Say("Олави   «В конторе на столе твой протокол. И да, она живая!»",5.646f);
                    olavi.talk=3.46f;
                }
                break;
        }
    }
    void SurveyFrame(){
        Vector3 q=depot.InverseTransformPoint(car.position);
        offsetX=q.x;offsetZ=q.z;bayError=DeltaAngle(0,heading);
        bool near=Abs(q.x)<4.4f&&q.z>-11.8f&&q.z<7.64f;
        bayNear=near&&driving&&rally==RallyPhase.Idle;
        bayAligned=Abs(offsetX)<.724f&&Abs(offsetZ)<1.241f&&Abs(bayError)<15.8f;
        if(Examining||near)TestControls();
        if(testState==Survey.Fault&&!near){testState=Survey.Wait;ShowTestLights();}
        float speedTest=testState==Survey.Stop?(Held(Key.S)?.823f:1):0;
        rollMotor=MoveTowards(rollMotor,speedTest,dt*(speedTest>0?1.86f:2.143f));
        roadRoll.volume=.242f*rollMotor;
        roadRoll.pitch=Max(.56f,rollMotor*1.096f);
        if(rollMotor>0){
            rollAngle=Repeat(rollAngle-763*dt*rollMotor,360);
            for(int i=0;i<2;i++)for(int j=0;j<2;j++)for(int k=0;k<2;k++)
                rolling[i,j,k].localRotation=Q(rollAngle);
        }
        float gauge=testState==Survey.Stop?testRatio:Examining?Clamp01(rpm/5800):0;
        if(gauge>.001f||brakeNeedle>.001f){
            brakeNeedle=MoveTowards(brakeNeedle,gauge,dt*3.16f);
            for(int i=0;i<2;i++)checkDial[i].localRotation=Q(0,0,116-234*brakeNeedle);
        }
        if((cam.transform.position-depot.position).sqrMagnitude<700){
            float wave=bayNear&&q.z<-.88f?-66f+21*Sin(5.22f*showerTime):
                Examining?-77+26*Sin(showerTime*3.34f):bayNear&&approved?-127+24*Sin(showerTime*4.61f):0;
            if(wave<0)olavi.rarm.localRotation=Q(wave,12,23+14*Cos(4.7f*showerTime));
        }
    }
    void DeskPrompt(){
        if(activeSpot==chit||activeSpot==staff){
            hint=approved?(stamped?"Техосмотр пройден":"Протокол на столе в конторе"):"Въезд с дороги   /   Tab  6";
        }
        if(activeSpot==stationDesk){
            prompt=stamped?"Техосмотр   /   протокол получен":approved?"[E]   Забрать протокол и 60 mk":"[E]   Узнать о техосмотре";
            hint="AUTOKERHO   •   RSK-396";
        }
    }
    bool UseDesk(){
        if(activeSpot!=chit&&activeSpot!=stationDesk&&activeSpot!=staff)return false;
        if(activeSpot==staff)olavi.talk=3.4f;
        if(!approved){
            Say(testFault.Length>0?"Олави   «"+testFault+"»":"Техосмотр клуба. Заведи машину между линиями. Ручник и Enter. За успех 60 mk.",6.1f);
        }else if(stamped)Say("Олави   «Мы оба удивлены, но второй раз за это не платим».",4.8f);
        else if(activeSpot==stationDesk){
            cash+=60;stamped=true;Cue("inspection",.535f);pickupSheet.gameObject.SetActive(false);windBadge.gameObject.SetActive(true);
            Say("Талон 1996   /   Наклейка на стекле   •   клуб выплатил 60 mk.",5.11f);
        }else Say("Контора справа от въезда. Вход со стороны магазина. Забери протокол со стола.",5.4f);
        return true;
    }
    sealed partial class Record {public bool clubPass,clubStamp; public int clubDay,clubVisits,clubCompleted;public float clubKm,clubCO;public string clubFail;}
    void RecordInspection(Record r){
        r.clubPass=approved;r.clubStamp=stamped;r.clubDay=testDay;r.clubVisits=inspectionTry;
        r.clubKm=inspectionTravel;r.clubCO=measuredCO;r.clubFail=testFault;r.clubCompleted=approved?4:clubCompleted;
    }
    void RestoreInspection(Record r){
        approved=r.clubPass;stamped=approved&&r.clubStamp;testDay=Max(0,r.clubDay);inspectionTry=r.clubVisits;
        inspectionTravel=r.clubKm;measuredCO=r.clubCO;testFault=r.clubFail??"";
        clubCompleted=Clamp(r.clubCompleted,0,4);
        testState=approved?Survey.Award:Survey.Wait;
        rollMotor=brakeNeedle=testRatio=0;bayNear=bayAligned=false;
        windBadge.gameObject.SetActive(stamped);pickupSheet.gameObject.SetActive(approved&&!stamped);
        ShowTestLights();
    }
}
}
