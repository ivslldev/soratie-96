using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

namespace Soratie {
public partial class Game {
    // Optional four-speed box with a slightly forgiving clutch. Ratios express
    // revolutions per minute for each metre per second of wheel speed.
    static readonly float[] ratios={577,0,535,291,191,132};
    static readonly float[] pull={3.66f,0,5.08f,3.63f,2.37f,1.51f};
    bool stickShift;
    float disengage,slipTime,shiftTime,grindTime;
    int previousGear;
    bool InGear=>stickShift&&gear!=0;
    bool Pedal=>driving&&Held(Key.LeftShift);
    bool SafeCrank=>!InGear||Pedal||disengage>.82f;
    void ToggleManual(){
        if(Abs(speed)>1){Say("Остановись, чтобы сменить режим коробки.");return;}
        stickShift=!stickShift;gear=0;slipTime=0;disengage=0;Cue("clunk",.38f);
        Say(stickShift?"Ручная коробка   /   Shift — сцепление, 1–4, R, N":"Автоматическое переключение   /   W вперёд, S назад",4);
    }
    partial void ShiftInput(){
        if(Down(Key.T)||Clicked(Control.Gear))ToggleManual();
        if(!stickShift)return;
        int next=Down(Key.Digit1)?1:Down(Key.Digit2)?2:Down(Key.Digit3)?3:Down(Key.Digit4)?4:
                 Down(Key.R)?-1:Down(Key.N)?0:gear;
        if(next==gear)return;
        if(!Pedal&&next!=0&&running){
            grindTime=.38f;Cue("grind",.33f);Say("Хр-р-р! Выжми сцепление   /   Shift",2.5f);return;
        }
        if(next*speed<-.7f){Say("Сначала остановись.");return;}
        if(Abs(speed)*ratios[next+1]>6540){Say("Вой шестерён. Слишком низкая передача.");Cue("grind",.23f);return;}
        gear=next;slipTime=0;if(Pedal)disengage=1;
    }
    void ManualStep(bool gas,bool foot){
        float absolute=Abs(speed);
        float coupled=1-disengage;
        if(brake||foot)speed=MoveTowards(speed,0,(brake?10.3f:9.4f)*dt*WetGrip);
        else if(!InGear||!running||coupled<.01f)speed=MoveTowards(speed,0,dt*(.27f+absolute*.035f));
        else {
            float redline=gear<0?4480:6170;
            float revs=absolute*ratios[gear+1];
            float torque=1-.22f*InverseLerp(3400,redline,revs);
            float grab=SmoothStep(0,1,InverseLerp(.05f,.74f,coupled));
            float force=pull[gear+1]*torque*grab*PullFactor;
            if(gas&&revs<redline){
                if((gear>=2&&revs<1172)||speed*gear<-.04f)force*=.28f;
                speed+=Mathf.Sign(gear)*force*dt;
                speed=MoveTowards(speed,0,dt*(.25f+.00081f*absolute*absolute));
            }else speed=MoveTowards(speed,0,(.38f+Min(1.63f,absolute*ratios[gear+1]*.000386f)*grab)*dt);
        }
        if(!InGear||!running||coupled<.63f){slipTime=0;return;}
        bool labor=Abs(speed)*ratios[gear+1]<533&&(!gas||gear>1||brake||foot);
        slipTime=labor?slipTime+dt:Max(0,slipTime-2*dt);
        if(slipTime>.43f){
            Off("Заглохла. Выжми Shift, затем удерживай I.");slipTime=0;bump=.34f;
        }
    }
    float ManualRevs(float wheels,bool gas){
        float free=gas?5780+109*Sin(Time.time*29):IdleRev();
        float linked=Max(824,wheels*ratios[gear+1]+(gas?124:0));
        if(gear==0)return free;
        if(slipTime>0)linked=Max(200,linked-slipTime*1400)+53*Sin(Time.time*34);
        else if(gas&&linked<1470)linked=1420;
        return Lerp(linked,free,disengage);
    }
    void StepGearbox(){
        disengage=MoveTowards(disengage,stickShift&&Pedal?1:0,dt*(Pedal?11:3.21f));
        grindTime=Max(0,grindTime-dt);
        shiftTime=Max(0,shiftTime-dt);
        if(gear!=previousGear){
            if(driving){shiftTime=.65f;Cue("clunk",stickShift?.29f:.14f);}
            previousGear=gear;
        }
    }
    void ShiftHUD(){
        if(!stickShift)return;
        float x=screenW-265,y=screenH-106;
        Type("РКПП    Shift   сцепление    1–4   R   N",x,y,246,14,grindTime>0?amber:paper,true,TextAnchor.MiddleRight,true);
        RectFill(x+1,y+11,236,3,Dark());RectFill(x+1,y+11,236*disengage,3,mint);
    }
    sealed partial class Record {public bool manualGears;}
}
}
