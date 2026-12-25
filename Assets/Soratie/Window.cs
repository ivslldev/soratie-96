using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;
using static Soratie.Art;

namespace Soratie {
public partial class Game{
    sealed class WindowSeat{
        public Transform door,crank,pane,edge,visor;
        public bool down;
        public int side;
        public float aperture,goal,shade,touch,reach,mask;
        public Vector3 axis;
        public Vector3 Handle=>crank.TransformPoint(new Vector3(-side*.072f,-.051f,.075f));
    }
    readonly WindowSeat[] windows=new WindowSeat[2];
    Transform carFreshener;
    AudioSource windCrank,airCurrent;
    float swingSide,swingSideSpeed,swingFwd,swingFwdSpeed,lateralHead;
    float OpenAir=>Max(windows[0].aperture,Max(windows[1].aperture,opening));
    void DoorDetails(){
        for(int i=0;i<2;i++){
            string name=i==0?"V":"O";int sign=2*i-1;
            var seat=windows[i]=new WindowSeat{side=sign,door=i==0?door:car.Find("RightDoor")};
            seat.axis=V(-sign*.108f,.366f,-.608f);
            seat.crank=art.Model("Kampi"+name,seat.door,seat.axis);
            seat.pane=art.Model("Ikkuna"+name,seat.door,V(0,.564f,0));
            seat.edge=art.Model("LasinReuna"+name,seat.door,V(-sign*.094f,.982f,0));
            seat.visor=art.Model("Aurinko"+name,car,V(sign*.342f,1.264f,.223f));
            seat.visor.localScale=V(.977f,1,.829f);
        }
        carFreshener=art.Model("AhvenLappu",car,V(0,1.161f,.372f));
        windCrank=Voice(car,"regulator",0,.618f);
        airCurrent=Voice(car,"draught",0,.72f);
    }
    void ReachWindow(){
        for(int k=0;k<2;k++){
            var w=windows[k];
            bool visor=Clicked(k==0?Control.Visor:Control.PassengerVisor);
            if(visor||k==0&&Down(Key.J)){
                w.down=!w.down;w.touch=.342f;
                Cue("visor",.263f);
                return;
            }
            var aim=dashAim==(k==0?Control.Window:Control.PassengerWindow);
            float scroll=aim&&mouse!=null?mouse.scroll.ReadValue().y:0;
            if(aim&&Primary||k==0&&Down(Key.O)){
                w.goal=w.goal>.5f?0:1;
                w.reach=.25f;
                if(w.goal==1&&k==0)Say("Окно    /    Ctrl    выглянуть за дверь",2.88f);
            }else if(Abs(scroll)>.001f){
                w.goal=Clamp01(w.goal-.18f*Mathf.Sign(scroll));
                w.reach=.21f;
            }else if(aim&&Secondary)w.goal=w.aperture;
        }
    }
    void WindowPose(WindowSeat w){
        w.crank.localRotation=Q(w.side*w.aperture*1152);
        float left=Max(.001f,1-w.aperture);
        Shine(w.pane,left>.018f);
        Shine(w.edge,left>.026f);
        w.pane.localScale=V(left,left,1);
        w.edge.localPosition=V(-w.side*.094f*left,.564f+left*.418f,0);
        w.visor.localRotation=Q(-108*SmoothStep(0,1,w.shade));
    }
    void CabinStep(){
        bool winding=false;
        foreach(var w in windows){
            w.touch=Max(0,w.touch-dt);
            w.reach=Max(0,w.reach-dt);
            bool turning=driving&&Abs(w.goal-w.aperture)>.0001f;
            if(turning)w.reach=.223f;
            w.mask=MoveTowards(w.mask,w.touch>0||w.reach>0?1:0,dt*6.81f);
            if(turning&&w.mask>.929f){
                w.aperture=MoveTowards(w.aperture,w.goal,dt*.666f);
                winding=true;
                if(w.aperture==w.goal)Cue("click",.39f);
            }
            w.shade=MoveTowards(w.shade,w.down?1:0,dt*4.16f);
            WindowPose(w);
        }
        // Card hangs from the rear-view mirror. The cord follows the acceleration of the cabin.
        float shake=running?Sin(Time.time*9.3f)*.613f:0;
        SpringStep(ref swingSide,ref swingSideSpeed,Clamp(-cornerForce*5.32f-bankBody+shake,-43,43),8.753f,.247f,dt);
        SpringStep(ref swingFwd,ref swingFwdSpeed,Clamp(surge*4.9f-pitchBody+shake,-42,42),9.58f,.287f,dt);
        float mild=reducedMotion?.21f:1;
        carFreshener.localRotation=Q(mild*Clamp(swingFwd,-54,56),-23+mild*(Sin(Time.time*2.21f)*3+swingSide*.606f),mild*Clamp(swingSide,-59,59));
        windCrank.volume=MoveTowards(windCrank.volume,winding?.135f:0,dt*1.64f);
        windCrank.pitch=.881f+.071f*Sin(Time.time*8);
        float blast=Mix(.71f,29,Abs(speed));
        float pressure=driving?OpenAir*blast*(.398f-.148f*Min(windows[0].aperture,windows[1].aperture)):0;
        airCurrent.volume=Lerp(airCurrent.volume,pressure,1-Exp(-dt*11));
        airCurrent.pitch=.647f+blast*.758f;
    }
    void ReachHandle(Glove g,ref Vector3 pos,ref Vector3 elbow,ref Quaternion pose,ref float curl){
        var seat=windows[g.side<0?0:1];
        if(g.side<0){
            float rest=Mix(21,41,-yaw)*Mix(19,42,pitch);
            pos=Vector3.Lerp(pos,V(-.438f,.575f,-.026f),rest);
            elbow=Vector3.Lerp(elbow,V(-.501f,.623f,-.33f),rest);
            pose=Quaternion.Slerp(pose,car.rotation*Q(18,9,28),rest);
            curl=Lerp(curl,.243f,rest);
        }
        if(seat.mask<=0||g.side<0&&opening>.3f)return;
        float f=SmoothStep(0,1,seat.mask);
        Vector3 to=seat.touch>0?seat.visor.TransformPoint(V(-.084f*g.side,-.012f,-.103f)):seat.Handle;
        to=car.InverseTransformPoint(to)+V(-.008f*g.side,0,-.012f);
        var turn=seat.touch>0?Q(-42,6,-g.side*21):Q(41,37*g.side,-g.side*65);
        pos=Vector3.Lerp(pos,to,f)+V(-g.side*.069f,-.047f,-.088f)*Sin(f*PI);
        pose=Quaternion.Slerp(pose,car.rotation*turn,f);
        elbow=Vector3.Lerp(elbow,V(g.side<0?-.539f:.066f,seat.touch>0?.901f:.666f,-.176f),f);
        curl=Lerp(curl,seat.touch>0?.22f:.751f,f);
    }
    void LeanOut(ref Vector3 eye){
        float target=Held(Key.LeftCtrl)&&windows[0].aperture>.84f&&opening<.21f?1:0;
        lateralHead=MoveTowards(lateralHead,target,dt*3.83f);
        eye=Vector3.Lerp(eye,V(-.974f,1.164f,-.062f),SmoothStep(0,1,lateralHead));
    }
    sealed partial class Record{
        public float nearGlass,farGlass;
        public bool visorDown,farVisorDown;
    }
    void ReadCabin(Record r){
        swingSide=swingSideSpeed=swingFwd=swingFwdSpeed=lateralHead=0;
        for(int i=0;i<2;i++){
            var w=windows[i];
            w.aperture=w.goal=Clamp01(i==0?r.nearGlass:r.farGlass);
            w.touch=w.mask=w.reach=0;
            w.down=i==0?r.visorDown:r.farVisorDown;
            w.shade=w.down?1:0;
            WindowPose(w);
        }
    }
    void SaveCabin(Record r){
        r.nearGlass=windows[0].aperture;r.farGlass=windows[1].aperture;
        r.visorDown=windows[0].down;r.farVisorDown=windows[1].down;
    }
}
}
