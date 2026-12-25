using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;
using static Soratie.Art;

namespace Soratie {
public partial class Game {
    enum Control { None,Ignition,Light,Wipers,Brake,Horn,Radio,Gear,Window,PassengerWindow,Visor,PassengerVisor }
    Control dashAim;
    Transform lockKey,keyTag,tempPointer,fuelPointer,shift,parking;
    readonly Transform[] blades=new Transform[2], warnings=new Transform[7];
    readonly Transform[,] optics=new Transform[2,8];
    readonly Light[] beams=new Light[2];
    Light speedLamp;
    bool lights,wiping,blinking,turnLatched;
    int turnSignal;
    float wipeCycle,flasher,ringSwing,keyTwist;
    bool Power=>Connected;
    void InstallDashboard(){
        art.Model("Switchboard",car,default);
        lockKey=art.Model("Key",car,V(-.184f,.752f,.32f));
        keyTag=art.Model("Fob",car,V(-.184f,.728f,.269f));
        tempPointer=art.Model("Pointer",car,V(-.471f,.856f,.346f));
        fuelPointer=art.Model("Pointer",car,V(-.232f,.856f,.346f));
        shift=art.Model("ShiftLever",car,V(0,.56f,.162f));
        parking=art.Model("Handbrake",car,V(-.058f,.557f,-.255f));
        for(int i=0;i<7;i++)
            warnings[i]=art.Model(new[]{"GreenLamp","RedLamp","RedLamp","BlueLamp","OrangeLamp","RedLamp","GreenLamp"}[i],
                car,V(-.458f+i*.035f,.788f,.338f));
        for(int i=0;i<2;i++){
            int s=i*2-1;
            blades[i]=art.Model("Blade",car,V(i==0?-.147f:.507f,.902f,.73f));
            optics[i,0]=art.Model("LampGlass",car,V(s*.577f,.677f,2.026f));
            optics[i,1]=art.Model("FrontTurn",car,V(s*.577f,.32f,1.991f));
            optics[i,2]=art.Model("ReverseLamp",car,V(s*.378f,.68f,-1.995f));
            optics[i,3]=art.Model("RearTurn",car,V(s*.666f,.68f,-1.995f));
            for(int j=0;j<4;j++)
                optics[i,j+4]=art.Model(j<2?"TailLamp":"StopLamp",car,V(s*(.474f+(j%2)*.096f),.68f,j<2?-1.995f:-2));
            var a=Root("H4",car,V(s*.577f,.677f,2.07f));
            a.localRotation=Q(4.5f,s*4);
            var beam=beams[i]=a.gameObject.AddComponent<Light>();
            beam.type=LightType.Spot;beam.spotAngle=51;beam.innerSpotAngle=25;beam.range=62;
            beam.intensity=188;beam.color=ColorOf("ffe1a5");beam.enabled=false;
        }
        speedLamp=Root("Instrument backlight",car,V(-.35f,.887f,.255f)).gameObject.AddComponent<Light>();
        speedLamp.type=LightType.Point;speedLamp.range=.36f;speedLamp.color=ColorOf("ffc35f");speedLamp.intensity=.019f;
    }
    void DashTarget(){
        dashAim=Control.None;
        var eye=car.InverseTransformPoint(cam.transform.position);
        var gaze=car.InverseTransformDirection(cam.transform.forward);
        float best=1;
        void Spot(Control control,Vector3 point,float radius){
            var offset=point-eye;
            float depth=Vector3.Dot(offset,gaze);
            if(depth<=0)return;
            float gap=(offset-depth*gaze).sqrMagnitude/(radius*radius);
            if(gap<best){dashAim=control;best=gap;}
        }
        Spot(Control.Ignition,V(-.184f,.747f,.287f),.052f);
        Spot(Control.Light,V(-.084f,.802f,.35f),.036f);
        Spot(Control.Wipers,V(-.012f,.802f,.35f),.036f);
        Spot(Control.Brake,parking.localPosition+parking.localRotation*V(0,.045f,.266f),.048f);
        Spot(Control.Horn,steering.localPosition,.066f);
        Spot(Control.Gear,shift.localPosition+shift.localRotation*V(0,.165f,-.017f),.052f);
        Spot(Control.Radio,V(.12f,.713f,.385f),.118f);
        for(int k=0;k<2;k++){
            var w=windows[k];
            Spot(k==0?Control.Window:Control.PassengerWindow,car.InverseTransformPoint(w.crank.position),k==0?.101f:.132f);
            var visor=w.visor.TransformPoint(V(0,0,-.057f));
            Spot(k==0?Control.Visor:Control.PassengerVisor,car.InverseTransformPoint(visor),k==0?.068f:.094f);
        }
    }
    void SwitchTurn(int slot){
        turnSignal=turnSignal==slot?0:slot;
        flasher=0;turnLatched=false;blinking=false;
        if(turnSignal==0)Cue("click",.34f);
    }
    bool Clicked(Control a)=>dashAim==a&&Primary;
    partial void AdditionalDriveKeys(){
        if(Down(Key.L)||Clicked(Control.Light)){
            lights=!lights;Cue("click");Say(!Power?"Нет питания":lights?"Ближний свет":"Фары выключены",1.5f);
        }
        if(Down(Key.Y)||Clicked(Control.Wipers)){
            wiping=!wiping;Cue("click");Say(!Power?"Нет питания":wiping?"Дворники включены":"Дворники выключены",1.5f);
        }
        if(Down(Key.Z))SwitchTurn(2);
        if(Down(Key.Comma))SwitchTurn(-1);
        if(Down(Key.Period))SwitchTurn(1);
        ReachWindow();
        ShiftInput();
        RadioInput();
    }
    partial void RadioInput();
    partial void ShiftInput();
    static void Shine(Transform item,bool yes){
        if(item.gameObject.activeSelf!=yes)item.gameObject.SetActive(yes);
    }
    void DashboardFrame(){
        bool power=Power,lit=power&&lights;
        bool ignition=power&&(starting||running);
        keyTwist=MoveTowards(keyTwist,starting?-98:running?-50:0,550*dt);
        lockKey.localRotation=Q(0,0,keyTwist);
        keyTag.localPosition=lockKey.localPosition+lockKey.localRotation*V(0,-.024f,-.051f);
        ringSwing=Lerp(ringSwing,-steer*Abs(speed)*2+Sin(Time.time*7)*(running?1.5f:0)+bump*12,1-Exp(-dt*9));
        keyTag.localRotation=Q(7-surge*3,-keyTwist*.31f,ringSwing);
        shift.localRotation=Quaternion.Slerp(shift.localRotation,Q(gear==0?0:gear%2==1?14:-12,0,gear<=0?gear*18:gear<3?15:0),1-Exp(-dt*18));
        parking.localRotation=Quaternion.Slerp(parking.localRotation,Q(brake?-20:0),1-Exp(-dt*20));
        tempPointer.localRotation=Quaternion.Slerp(tempPointer.localRotation,Q(0,0,Lerp(119,-119,ignition?InverseLerp(45,125,heat):0)),1-Exp(-dt*4));
        fuelPointer.localRotation=Quaternion.Slerp(fuelPointer.localRotation,Q(0,0,Lerp(119,-119,ignition?fuel/32:0)),1-Exp(-dt*4));
        if(turnSignal!=0&&power){
            if(Abs(turnSignal)==1){
                if(steer*turnSignal>.54f)turnLatched=true;
                if(turnLatched&&Abs(steer)<.09f)turnSignal=0;
            }
            flasher=Repeat(flasher+dt,.76f);
            bool flash=flasher<.38f&&turnSignal!=0;
            if(flash!=blinking&&(driving||Vector3.Distance(cam.transform.position,car.position)<4))Cue("click",flash?.26f:.14f);
            blinking=flash;
        }else blinking=false;
        if(power&&(wiping||wipeCycle>0)){
            wipeCycle+=dt*.91f;
            if(wipeCycle>=1)wipeCycle=wiping?wipeCycle-1:0;
        }
        float angle=51*(1-Cos(wipeCycle*PI*2));
        var rotation=Q(-46.4f)*Q(0,0,-angle);
        bool stop=power&&driving&&(brake||Held(Key.S)&&speed>=0);
        for(int i=0;i<2;i++){
            blades[i].localRotation=rotation;
            bool flash=blinking&&(turnSignal==2||turnSignal==i*2-1);
            Shine(warnings[i*6],flash);
            bool headOK=LampOK(i),tailOK=LampOK(i+2);
            Shine(optics[i,0],lit&&headOK);Shine(optics[i,1],flash&&headOK);
            Shine(optics[i,2],tailOK&&ignition&&gear<0);Shine(optics[i,3],tailOK&&flash);
            for(int j=4;j<8;j++)Shine(optics[i,j],tailOK&&(j<6?lit&&!stop:stop));
            if(beams[i].enabled!=(lit&&headOK))beams[i].enabled=lit&&headOK;
        }
        speedLamp.enabled=lit;
        Shine(warnings[1],ignition&&(starting||!Charging));
        Shine(warnings[2],ignition&&(starting||oilLevel<2.25f||heat>107));
        Shine(warnings[3],lit);
        Shine(warnings[4],ignition&&(starting||fuel<3.6f));
        Shine(warnings[5],ignition&&brake);
    }
    void DrawControl(){
        if(dashAim==Control.None)return;
        string caption=dashAim switch{
            Control.Window=>"O    стекло   /   колёсико мыши    приоткрыть",
            Control.PassengerWindow=>"ЛКМ    окно пассажира    /    колёсико    приоткрыть",
            Control.Visor=>"Солнцезащитный козырёк    ·    J",
            Control.PassengerVisor=>"Козырёк пассажира    ·    ЛКМ",
            Control.Ignition=>running?"Выключить зажигание   ·   I":"Повернуть ключ   ·   удерживать ЛКМ или I",
            Control.Light=>"Фары   ·   L",Control.Wipers=>"Дворники   ·   Y", Control.Brake=>"Ручник   ·   Пробел",
            Control.Radio=>RadioTip, Control.Horn=>"Сигнал   ·   H",Control.Gear=>stickShift?"Автопереключение   ·   T":"Ручная коробка   ·   T",_=>""
        };
        float x=screenW*.5f,y=screenH*.5f;
        RectFill(x-3,y-3,6,6,Dark());RectFill(x-2,y-2,4,4,paper);
        Center(caption,y+36,16,paper,true);
    }
    sealed partial class Record {public bool lamps,wipers,hazard;}
    void SaveDashboard(Record r){SaveCabin(r);WriteIsland(r);WriteWeather(r);SaveLighting(r);SaveCargo(r);SaveRadio(r);SaveBoat(r);WriteFishing(r);r.electrical=true;r.batteryLevel=charge;r.manualGears=stickShift;r.lamps=lights;r.wipers=wiping;r.hazard=turnSignal==2;}
    void LoadDashboard(Record r){ReadCabin(r);ClearAir();ResetSwim();LoadIsland(r);LoadWeather(r);ReadLighting(r);LoadCargo(r);LoadRadio(r);ReadFishing(r);ReadBoat(r);charge=r.electrical?r.batteryLevel:.73f;boosting=false;stickShift=r.manualGears;slipTime=disengage=0;gear=0;lights=r.lamps;wiping=r.wipers;turnSignal=r.hazard?2:0;wipeCycle=0;turnLatched=false;}
}
}
