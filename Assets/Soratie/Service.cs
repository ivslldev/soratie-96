using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;
using static Soratie.Art;

namespace Soratie {
public partial class Game {
    float charge=.73f,serviceAdvisory,boilAlarm,sputter;
    bool boosting;
    Transform voltmeter;
    Spot workshopPower,workshopWater;
    bool Connected=>battery.Fixed&&charge>.015f;
    bool Flat=>charge<.074f;
    float Voltage=>running&&Charging?14.15f:Max(8.4f,11.04f+charge*1.68f-(starting?1.32f:0)-(lights?.08f:0));
    void MakeServices(){
        var unit=art.Model("Charger",world,V(-3.453f,.924f,-1.345f));
        voltmeter=art.Model("Ammeter",unit,V(.161f,.111f,-.066f));
        var drum=art.Model("WaterDrum",world,V(-3.417f,.924f,-1.963f));
        Box(unit,V(0,.114f,0),V(.27f,.209f,.345f));
        Box(drum,V(0,.217f,0),V(.29f,.43f,.29f));
        workshopPower=Target("boost","Зарядник",unit,V(.152f,.153f,0),.233f);
        workshopWater=Target("drum","Пополнить канистру водой",drum,V(.147f,.19f,0),.249f);
    }
    void WorkshopPrompt(string key){
        if(key=="boost"){
            prompt=boosting?"[E]   Отключить зарядник":"[E]   Зарядить аккумулятор";
            hint="12 В   /   заряд "+RoundToInt(charge*100)+"%   •   "+(boosting?"идёт зарядка":"длина проводов 5 м");
        }
        if(key=="drum"){
            prompt="[E]   Набрать воды для радиатора";
            hint="Канистра антифриза   /   "+coolant.litres.ToString("0.0")+" л";
        }
    }
    void WorkshopAction(string key){
        if(key=="boost"){
            if(boosting){boosting=false;Say("Провода сняты.");Cue("click");return;}
            if(running||starting){Say("Сначала заглуши машину.");return;}
            if(charge>.998f){Say("Уже заряжен.");return;}
            if(Vector3.Distance(workshopPower.Position,battery.model.position)>5f){
                Say("Далековато. Подгони машину в гараж или принеси аккумулятор.");return;
            }
            boosting=true;Cue("click");Say("Стрелка дрогнула. Заряжает.");return;
        }
        if(key=="drum"){
            if(Vector3.Distance(coolant.model.position,workshopWater.Position)>8){
                Say("Принеси канистру в гараж.");return;
            }
            if(coolant.litres>=4.99f){Say("Канистра и так полная.");return;}
            coolant.litres=5;Cue("pour");Say("До зимы сойдёт. В канистре 5 л.");
        }
    }
    void BatteryStep(){
        serviceAdvisory=Max(0,serviceAdvisory-dt);
        if(boosting){
            if(running||starting||Vector3.Distance(workshopPower.Position,battery.model.position)>5.08f)boosting=false;
            else{
                charge=Min(1,charge+dt*.077f);
                if(charge>=1){boosting=false;Cue("click");Say("Аккумулятор заряжен. Провода сняты.");}
            }
        }
        if(voltmeter){
            float load=boosting?Lerp(42,-18,charge):-52;
            voltmeter.localRotation=Quaternion.Slerp(voltmeter.localRotation,Q(load),1-Exp(-13*dt));
        }
        if(!battery.Fixed)return;
        float use=Connected?((lights?.00205f:0)+(wiping?.00033f:0)+(turnSignal!=0?.00012f:0)+RadioDraw):0;
        if(starting&&CrankPower)use+=.0097f;
        float supply=running&&Charging?Lerp(.0036f,.0083f,InverseLerp(865,3000,rpm)):0;
        charge=Clamp01(charge+(supply-use)*dt);
        if(!running&&charge<.139f&&lights&&serviceAdvisory<=0){
            serviceAdvisory=29;Say("Фары высаживают аккумулятор. Выключи их клавишей L.",4);
        }
        if(!Connected){lights=false;wiping=false;turnSignal=0;}
        if(!running&&Flat&&crank>.03f&&starting){starting=false;crank=-1;rpm=0;Cue("click");Say("Разряжен аккумулятор. Зарядник у тисков.",4);}
    }
    float RadioDraw=>(deck.selected>0?.000269f:0)+(bootOpen?.000124f:0);
    void TimeAtRest(float hours){
        if(hours<.1f)return;
        heat=19;damage=0;boilAlarm=sputter=0;
        if(boosting){boosting=false;charge=1;}
        else if(battery.Fixed)charge=Clamp01(charge-hours*300*((lights?.00205f:0)+(wiping?.00033f:0)+(turnSignal!=0?.00012f:0)+RadioDraw));
    }
    void EngineHeat(){
        float air=InverseLerp(1.4f,27,Abs(speed));
        float load=InverseLerp(800,5500,rpm);
        float cooling=rad.Fixed&&hose.Fixed&&belt.Fixed?InverseLerp(.85f,3.42f,coolantLevel):0;
        float normal=86+load*8.1f-air*3.7f+HotRun;
        float target=running?Lerp(139+load*21,normal,cooling):19;
        float rate=running?Lerp(1.52f+load*1.67f,.76f+load*.42f,cooling)
                          :heat>84?(hoodOpen?.71f:.47f):.186f;
        if(heat>target&&running)rate=1.42f+air*.59f;
        heat=MoveTowards(heat,target,dt*rate);
        if(!hose.Fixed||!rad.Fixed){
            if(coolantLevel>.01f){
                if(sputter<=0&&Vector3.Distance(car.position,cam.transform.position)<5){
                    sputter=3.2f;Cue("pour",.43f);Say("Антифриз течёт. Проверь патрубок и хомуты.");
                }
                coolantLevel=Max(0,coolantLevel-dt*(running?.49f:.27f));
            }
        }
        sputter=Max(0,sputter-dt);boilAlarm=Max(0,boilAlarm-dt);
        if(running&&heat>106){
            coolantLevel=Max(0,coolantLevel-dt*(heat-106)*.0017f);
            if(boilAlarm<=0){boilAlarm=4.6f;Say("Кипит! Заглуши мотор, остуди и долей жидкость.",3.7f);}
        }
        if(running&&heat>=124){
            damage=1;Off("Перегрев. Открой капот, дай остыть до 95 °C.");stress=Min(100,stress+13);
        }
        if(heat<95)damage=0;
    }
    partial void CoolantFrame(){BatteryStep();EngineHeat();EngineEffects();}
    partial void EngineEffects();
    void ServiceHUD(){
        if(!driving&&!boosting)return;
        if(boosting&&Vector3.Distance(cam.transform.position,workshopPower.Position)<6)
            Center("Зарядка    "+RoundToInt(charge*100)+" %",screenH-149,16,mint,true);
        if(!driving)return;
        float y=screenH-(stickShift?143:110);
        if(heat>101||damage>=1)Type("Перегрев   "+RoundToInt(heat)+" °C",screenW-263,y,235,17,amber,true,TextAnchor.MiddleRight,true);
        else if(running&&(!hose.Fixed||coolantLevel<3.2f))
            Type("Охлаждение   "+coolantLevel.ToString("0.0")+" л    "+RoundToInt(heat)+" °C",screenW-287,y,261,16,amber,true,TextAnchor.MiddleRight,true);
        else if(battery.Fixed&&charge<.17f)Type("Аккумулятор    "+RoundToInt(charge*100)+" %",screenW-263,y,235,16,amber,true,TextAnchor.MiddleRight,true);
    }
    sealed partial class Record {public float batteryLevel;public bool electrical;}
}
}
