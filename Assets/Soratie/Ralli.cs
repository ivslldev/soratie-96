using UnityEngine;
using UnityEngine.InputSystem;
using static Soratie.Art;
using static UnityEngine.Mathf;

namespace Soratie {
public partial class Game{
    enum RallyPhase { Idle, Staged, Roll, Timed, Posted }
    RallyPhase rally;
    bool InHeat=>rally==RallyPhase.Timed||rally==RallyPhase.Staged||rally==RallyPhase.Roll;
    bool gridNear,gridLegal;
    int lightsOn=-1,rallyNextDay,sector;
    float stageClock,stageDistance,priorMetres,stageOffset,offLine,highPoint,signalTime,postedFor,recordTime;
    float sectorA,sectorB,sectorC,comparisonTime,splitUntil;
    float[] personalSplits=new float[3];
    string splitName="",headline="",paidText="";
    AudioSource roadside;
    // Location of the apex, then the short notes pencilled by the organiser.
    readonly float[] apex={172,218,260,317,400,446,504,546,597,654,706,790,888,966.255f};
    readonly string[] code={"ПРАВЫЙ   4","ПРАВЫЙ   3","НАЛЕВО   3","ПРАВЫЙ   3","ЛЕВЫЙ   3","ПРАВЫЙ   1","ПРАВЫЙ   3","ЛЕВЫЙ   1","ЛЕВЫЙ   4","ПРАВЫЙ   1","ПРАВЫЙ   3","НАЛЕВО   2","ПРАВЫЙ   2","ФИНИШ"};
    readonly int[] tight={0,0,0,0,0,1,0,1,0,1,0,1,1,0};
    string LapTime(float seconds){
        int ms=RoundToInt(seconds*100);
        return (ms/6000).ToString("0")+":"+((ms%6000)/100).ToString("00")+"."+(ms%100).ToString("00");
    }
    void SetLights(int state){
        if(lightsOn==state)return;
        lightsOn=state;
        for(int i=0;i<4;i++)Shine(starterBulbs[i],i<3?state>i&&state<4:state==4);
    }
    void Numbered(bool active){
        foreach(var p in doorPlates)Shine(p,active||recordTime>0);
        Shine(prize,recordTime>0);
    }
    void EnterRace(float m){
        rally=RallyPhase.Staged;
        signalTime=3;
        brake=true;speed=0;
        Numbered(true);
        SetLights(1);
        priorMetres=m;
        offLine=stageClock=stageDistance=stageOffset=postedFor=highPoint=0;
        sector=0;sectorA=sectorB=sectorC=0;
        splitUntil=0;
        Cue("ralliwait",.48f);
        noticeTime=0;
    }
    void CancelRace(string reason){
        rally=RallyPhase.Idle;postedFor=0;
        Numbered(false);SetLights(0);
        Cue("clunk",.531f);
        Say(reason+"   /   Заезд снят",4.04f);
    }
    void PaceMarshal(){
        if(activeSpot.key!="marshal")return;
        pageLine=9;listOpen=true;
        bookpage=5;InitLedger();SyncModal();
    }
    void PostRace(){
        bool improved=recordTime<=0||stageClock<recordTime;
        comparisonTime=recordTime;
        if(improved){
            recordTime=stageClock;
            personalSplits[0]=sectorA;personalSplits[1]=sectorB;personalSplits[2]=sectorC;
        }
        headline=improved?"РЕКОРД":"ФИНИШ";
        rally=RallyPhase.Posted;
        if(day>=rallyNextDay){
            int award=stageClock<=90?120:70;
            cash+=award;rallyNextDay=day+1;
            paidText="+"+award+" mk";
        }else paidText="вне зачёта";
        Numbered(false);
        SetLights(4);
        postedFor=10;
        Cue("rallicrowd",.58f);
        Cue("ralligo",.51f);
        Say("Арне     /     Кубок твой! И номер на дверях тоже можешь оставить.",5.09f);
    }
    void SplitLap(){
        float prev=personalSplits[sector];
        if(sector==0)sectorA=stageClock;else if(sector==1)sectorB=stageClock;else sectorC=stageClock;
        splitName="КП "+(sector+1)+"     "+LapTime(stageClock);
        if(prev>0)splitName+="    "+(stageClock>prev?"+":"")+ (stageClock-prev).ToString("0.00");
        splitUntil=stageClock+3.2f;
        sector++;
        if(roadside){
            roadside.transform.position=PacePlace(sector==1?345:sector==2?509:895,sector==1?7:-7);
            roadside.Play();
        }
    }
    void RaceFrame(){
        if(!roadside){
            roadside=Voice(world,"rallicrowd",.59f,1);
            roadside.loop=false;roadside.Stop();
            roadside.minDistance=9;roadside.maxDistance=72;
        }
        RaceCrowd(InHeat||rally==RallyPhase.Posted,rally==RallyPhase.Roll||rally==RallyPhase.Posted?1:.127f);
        float delta=Time.deltaTime;
        gridNear=gridLegal=false;
        if(rally==RallyPhase.Posted){
            postedFor-=delta;
            if(postedFor<7)SetLights(0);
            if(postedFor<=0)rally=RallyPhase.Idle;
            return;
        }
        if(!driving){
            if(InHeat)CancelRace("Пилот вышел");
            return;
        }
        if(!InHeat&&(car.position-ribbon).sqrMagnitude>42*42)return;
        float m=LapAt(car.position,out stageOffset);
        if(!InHeat){
            gridNear=stageOffset<4.41f&&m>5&&m<StartRibbon+2&&Abs(speed)<8;
            gridLegal=gridNear&&m<StartRibbon-.35f&&m>16&&stageOffset<2.91f&&Vector3.Dot(car.forward,gridForward)>.835f&&Abs(speed)<.47f&&running;
            if(gridLegal&&Down(Key.Enter))EnterRace(m);
            return;
        }
        if(Down(Key.Enter)){CancelRace("Отказ от старта");return;}
        if(rally==RallyPhase.Staged){
            if(!running){CancelRace("Мотор заглох на старте");return;}
            speed=0;brake=true;
            signalTime-=delta;
            int lamps=Clamp(4-CeilToInt(signalTime),1,4);
            if(lamps!=lightsOn&&lamps<4)Cue("ralliwait",.481f);
            SetLights(lamps);
            if(signalTime<=0){
                brake=false;rally=RallyPhase.Roll;
                Cue("brake",.317f);Cue("ralligo",.632f);
            }
            return;
        }
        float progress=Repeat(m-priorMetres+circuit*.5f,circuit)-circuit*.5f;
        priorMetres=m;
        if(rally==RallyPhase.Roll){
            signalTime-=delta;
            if(signalTime< -18||stageOffset>4.1f||m<7||m>90){CancelRace("Вышел из стартовой зоны");return;}
            if(m<StartRibbon)return;
            stageDistance=highPoint=m-StartRibbon;
            stageClock=delta*Clamp01(stageDistance/Max(.001f,progress));
            rally=RallyPhase.Timed;
            return;
        }
        stageDistance+=progress;
        highPoint=Max(highPoint,stageDistance);
        stageClock+=delta;
        if(stageClock>3)SetLights(0);
        if(Abs(progress)>11.37f||stageOffset>13.7f||highPoint-stageDistance>34||stageDistance< -12){
            CancelRace("Ушёл с трассы");return;
        }
        offLine=stageOffset>5.07f?offLine+delta:Max(0,offLine-delta*2);
        if(offLine>2.65f){CancelRace("Слишком далеко от дороги");return;}
        if(sector<3&&stageDistance>=circuit*(sector+1)*.25f)SplitLap();
        if(stageDistance>=circuit){
            if(sector!=3||stageOffset>3.933f||Vector3.Dot(car.forward,gridForward)<.46f){CancelRace("Не попал в створ");return;}
            stageClock-=delta*Clamp01((stageDistance-circuit)/Max(.001f,progress));
            PostRace();
        }
    }
    void RaceHUD(){
        const float y=32;
        float mid=screenW*.5f;
        if(rally==RallyPhase.Idle){
            if(!gridNear)return;
            Center("MYLLYKOSKI      /      928 м",y+3,18,amber,true);
            string ask=gridLegal?"ENTER    Старт заезда":!running?"Заведи двигатель":Abs(speed)>.47f?"Остановись перед аркой":"Встань по центру перед линией, лицом к огням";
            Center(ask,y+29,19,paper,true);return;
        }
        if(rally==RallyPhase.Staged||rally==RallyPhase.Roll){
            bool go=rally==RallyPhase.Roll;
            Center(go?"СТАРТ":"НА СТАРТ      "+CeilToInt(signalTime),y+10,23,go?mint:amber,true);
            Center(go?"W    газ     /     Секундомер включится на линии":"Ручник отпустится на зелёный.    ENTER    отмена",y+39,17,paper,true);
            return;
        }
        if(rally==RallyPhase.Posted){
            RectFill(mid-182,y-12,364,84,Dark(.83f));RectFill(mid-182,y-12,6,84,mint);
            Center(headline+"      "+LapTime(stageClock)+"      "+paidText,y+14,20,mint,true);
            Center(comparisonTime>0?"Прежний рекорд      "+LapTime(comparisonTime):"Первое время      /      Мюллюкоски",y+45,17,paper,true);return;
        }
        int next=0;
        float route=Max(0,stageDistance)+StartRibbon;
        while(next<apex.Length-1&&route>apex[next]+3)next++;
        float range=Max(0,apex[next]-route);
        string read=code[next]+"     "+RoundToInt(range/5)*5+" м";
        if(offLine>.05f)read="ВЕРНИСЬ НА ДОРОГУ";
        if(highPoint-stageDistance>6)read="РАЗВОРОТ";
        float x=mid-163;
        RectFill(x,y-12,326,48,Dark(.813f));
        Type(LapTime(stageClock),x+10,y+10,109,21,mint,true,TextAnchor.MiddleLeft,false,true);
        Type(read,x+110,y+10,204,17,tight[next]==1||offLine>.05f?amber:paper,true,TextAnchor.MiddleRight);
        RectFill(x,y+32,326,4,Dark(.7f));RectFill(x,y+32,326*Clamp01(stageDistance/circuit),4,mint);
        if(splitUntil>stageClock)Center(splitName,y+58,18,mint,true);
        if(stageClock<2.24f)Center("ENTER     прервать заезд",y+57,15,paper,true);
    }
    sealed partial class Record{
        public float myllyBest;
        public int myllyDay;
        public float[] myllyTimes;
    }
    void SaveTrial(Record s){
        s.myllyBest=recordTime;s.myllyDay=rallyNextDay;s.myllyTimes=personalSplits;
    }
    void ReadTrial(Record s){
        rally=RallyPhase.Idle;SetLights(0);stageClock=stageDistance=0;sector=0;
        recordTime=s.myllyBest;rallyNextDay=s.myllyDay;
        personalSplits=s.myllyTimes?.Length==3?s.myllyTimes:new float[3];
        Numbered(false);gridNear=gridLegal=false;
    }
}
}
