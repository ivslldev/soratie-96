using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;
using static Soratie.Art;
namespace Soratie {
public partial class Game {
    Transform airPump,airHandle,pressureNeedle,reamer,pincers,seizedNail;
    float pumpSide;
    Transform[] airHose=new Transform[18];
    int airTask,previousTask,airWheel=-1;
    float workingFor,pistonPhase;
    AudioSource valveWhistle;
    void MakePump(){
        airPump=art.Model("Ilma",world,default);
        airHandle=art.Model("IlmaKahva",airPump,V(0,.672f,0));
        pressureNeedle=art.Model("IlmaViisari",airPump,V(0,.448f,-.057f));
        reamer=art.Model("Paikkain",world,default);
        pincers=art.Model("RekaPihdit",world,default);
        seizedNail=art.Model("Naula",pincers,V(0,-.014f,0));
        Material airline=art.Mat("2d2627",7,1.75f,0,.28f);
        for(int i=0;i<airHose.Length;i++)
            airHose[i]=Block(airPump,default,Vector3.one,i>=airHose.Length-2?art.Mat("dcb972",6,1,.67f,.51f):airline);
        valveWhistle=Voice(airPump,"suhaus",0,1);
        EndPump();
    }
    void EndPump(){
        airWheel=-1;airTask=previousTask=0;workingFor=0;
        airPump.gameObject.SetActive(false);reamer.gameObject.SetActive(false);pincers.gameObject.SetActive(false);
        valveWhistle.volume=0;
    }
    void StartingPumpFrame(){previousTask=airTask;airTask=0;}
    bool UseTyreKit(){
        var p=hand!=null&&hand.Rim?hand:action==ActionType.Tighten&&targetPart!=null&&targetPart.Rim?targetPart:null;
        if(p==null)return false;
        int i=p.corner;
        bool patching=hand!=null&&Leaks(i);
        bool needAir=bar[i]<TargetBar(i)-.08f;
        if(patching){
            hint="[G]  держать, чтобы заделать прокол   •   Жгуты   "+stringsLeft;
            prompt=p.title+"   /   в протекторе гвоздь";
        }else if(hand==null&&!spanner&&Leaks(i)){
            hint="[J]  домкрат   •   [R] трещотка   •   ПКМ × 5   снять колесо";
        }else if(hand==null&&!spanner&&needAir&&p.Fixed){
            hint="[G]   держать, чтобы накачать до "+TargetBar(i).ToString("0.0")+" бар";
        }
        if(!Held(Key.G)||hand!=null&&!patching)return false;
        if(running||Abs(speed)>.075f||!brake){
            if(Down(Key.G))Say("Заглуши двигатель и затяни ручник.");
            return false;
        }
        if(!patching&&Leaks(i)){
            if(Down(Key.G))Say("В шине гвоздь. Сними колесо, затем держи G, пока оно в руках.",4);
            return true;
        }
        if(patching&&stringsLeft<1){
            if(Down(Key.G))Say("Жгуты закончились. Три штуки за 15 mk в автомате REKA у заправки.",5.5f);
            return true;
        }
        if(spanner)ToggleTool();
        int mode=patching?2:Held(Key.LeftShift)?3:1;
        if(previousTask!=mode||airWheel!=i){
            workingFor=pistonPhase=0;
            var side=i%2==0?-1:1;
            pumpSide=side*(i<2?1:-1);
            noticeTime=0;Cue("click",.52f);
        }
        airWheel=i;airTask=mode;
        workingFor+=dt;
        if(mode==1){
            float old=pistonPhase;
            pistonPhase+=dt*1.76f;
            float phase=Repeat(pistonPhase,1);
            if(FloorToInt(old+.5f)!=FloorToInt(pistonPhase+.5f)&&bar[i]<TargetBar(i)){
                Cue("pumppaus",.593f);
            }
            if(phase>.5f)bar[i]=Min(TargetBar(i),bar[i]+dt*1.062f);
            if(bar[i]>=TargetBar(i)){
                bar[i]=TargetBar(i);
                if(old>0&&old<120){Cue("set",.422f);pistonPhase=121;}
                prompt="Шина накачана";
                hint="Отпусти G";
            }else{
                prompt="Качаю   /   "+wheelNames[i].ToLowerInvariant()+" колесо";
                hint="Держи G до "+TargetBar(i).ToString("0.0")+" бар";
            }
        }else if(mode==3){
            bar[i]=Max(.025f,bar[i]-.816f*dt);
            prompt="Стравливаю воздух";hint="Отпусти Shift и G, чтобы остановиться";
        }else{
            prompt=workingFor<1.073f?"Вынимаю гвоздь":workingFor<1.56f?"Зачищаю отверстие":"Ставлю жгут";
            hint="Держи G    /    "+Min(100,FloorToInt(workingFor*40))+" %";
            if(workingFor>=.67f&&workingFor-dt<.67f)Cue("loose",.53f);
            if(workingFor>=1.48f&&workingFor-dt<1.48f)Cue("kirsk",.6f);
            if(workingFor>=2.5f){
                pierced&=~(1<<i);plugged|=1<<i;
                stringsLeft--;bar[i]=.113f;Cue("set");
                Say("Жгут установлен. Закрепи колесо и накачай его клавишей G.",5.3f);
            }
        }
        return true;
    }
    void PoseTyreKit(){
        bool pumping=airTask==1||airTask==3;
        if(airPump.gameObject.activeSelf!=pumping)airPump.gameObject.SetActive(pumping);
        bool extract=airTask==2&&workingFor<1.073f,insert=airTask==2&&!extract;
        if(reamer.gameObject.activeSelf!=insert)reamer.gameObject.SetActive(insert);
        if(pincers.gameObject.activeSelf!=extract)pincers.gameObject.SetActive(extract);
        valveWhistle.volume=airTask==3&&bar[airWheel]>.08f?.391f:0;
        if(hand!=null&&hand.Rim){
            float mix=airTask==2?Mix(0,.399f,workingFor):0;
            Vector3 local=car.InverseTransformPoint(cam.transform.position);
            bool nearDoor=opening>.317f&&local.x<-.644f&&local.x> -2.725f&&local.z<1.966f&&local.z> -1.721f;
            var carry=nearDoor?V(-.297f,-.324f,.752f):V(.41f,-.325f,.831f);
            hand.model.localPosition=Vector3.Lerp(carry,V(nearDoor?-.082f:.012f,-.317f,.704f),mix);
            hand.model.localRotation=Quaternion.Slerp(Q(6,-98,5),Q(-27,-82,3),mix);
        }
        if(airTask==2){
            var tr=hubParts[airWheel].model;
            var pos=tr.TransformPoint(NailPos);
            float h=workingFor;
            if(h>.57f)nails[airWheel].gameObject.SetActive(false);
            if(extract){
                var axes=cam.transform.rotation*Q(-24,14,-16-11*Sin(h*7));
                float lifted=Mix(.57f,.896f,h);
                var pivot=pos+axes*V(.044f*lifted,.014f+.118f*lifted+.076f*(1-Mix(.093f,.37f,h)),0);
                pincers.SetPositionAndRotation(pivot,axes);
                seizedNail.gameObject.SetActive(h>.57f);
                return;
            }
            var rot=cam.transform.rotation*Q(-24,0,-13)*Q(0,64*Sin(h*18),0);
            float stroke=.05f*(1-Mix(1.53f,1.98f,h))+.21f*Mix(2.22f,2.5f,h)-.036f;
            reamer.SetPositionAndRotation(pos+rot*V(0,stroke,0),rot);
            return;
        }
        if(!pumping)return;
        float value=bar[airWheel];
        var swivel=Q(0,yaw);
        Vector3 at=person.position+swivel*V(.282f*pumpSide,0,.571f);
        at.y=car.position.sqrMagnitude<34?.014f:Surface(at.x,at.z)+.008f;
        airPump.SetPositionAndRotation(at,swivel);
        float raise=airTask==1&&value<TargetBar(airWheel)?.5f-.5f*Cos(pistonPhase*PI*2):.012f;
        airHandle.localPosition=V(0,.643f+raise*.413f,0);
        pressureNeedle.localRotation=Q(0,0,Lerp(136,-136,value/4));
        var rim=hubParts[airWheel].model;
        Vector3 from=airPump.TransformPoint(V(-.054f,.083f,0)),to=rim.TransformPoint(ValvePos);
        Vector3 low=from-airPump.right*.276f+Vector3.up*.082f;
        Vector3 high=to-rim.right*.382f+Vector3.up*.057f;
        var a=from;
        for(int j=0;j<airHose.Length;j++){
            float u=(j+1f)/airHose.Length,v=1-u;
            var b=from*v*v*v+low*3*u*v*v+high*3*u*u*v+to*u*u*u;
            var section=airHose[j];
            float w=j>=airHose.Length-2?.018f:.013f;
            section.SetPositionAndRotation((a+b)*.5f,Quaternion.LookRotation((b-a).normalized));
            section.localScale=V(w,w,(b-a).magnitude+.0027f);
            a=b;
        }
    }
    void TyreHands(){
        var eye=cam.transform;
        if(airTask==2&&hand!=null){
            CarryGrip(leftGlove);
            bool pullingNail=pincers.gameObject.activeSelf;
            Vector3 grip=pullingNail?pincers.TransformPoint(V(.015f,.143f,0)):reamer.TransformPoint(V(.036f,.147f,0));
            rightGlove.Grip(grip,eye.rotation*Q(22,-11,pullingNail?-98:-155),.87f,eye.TransformPoint(V(.412f,-.174f,-.076f)),dt,true);
            return;
        }
        foreach(var g in new[]{leftGlove,rightGlove}){
            int s=g.side;
            Vector3 elbow=eye.TransformPoint(V(.433f*s,-.454f,-.149f));
            g.Grip(airHandle.TransformPoint(V(.083f*s,0,0)),airHandle.rotation*Q(69,0,-19*s),.914f,elbow,dt,true);
        }
    }
    void TyreReadout(){
        if(driving||onBus||onTractor||boating||serviceMode)return;
        Part part=hand!=null&&hand.Rim?hand:action==ActionType.Tighten&&targetPart!=null&&targetPart.Rim?targetPart:null;
        if(part==null)return;
        int i=part.corner;
        bool low=bar[i]<TargetBar(i)-.19f;
        if(airTask==0&&!low&&!Leaks(i)&&!didDrive)return;
        float x=screenW-319,y=screenH-147;
        var color=low||Leaks(i)?amber:mint;
        RectFill(x,y,293,117,Dark(.81f));
        Type("REKA   /   155 R13",x+16,y+23,192,15,paper,true);
        Type(bar[i].ToString("0.00")+" бар",x+174,y+23,103,17,color,true,TextAnchor.MiddleRight,false,true);
        RectFill(x+16,y+45,260,6,Dark());
        RectFill(x+16,y+45,260*bar[i]/3,6,color);
        RectFill(x+15+260*TargetBar(i)/3,y+41,2,14,paper);
        Type(Leaks(i)?"Прокол   /   сними колесо":"Норма   "+TargetBar(i).ToString("0.0")+" бар",x+16,y+73,266,15,paper,true);
        string tip=Leaks(i)?"G в руках   /   жгуты   "+stringsLeft:part.installed?"G   насос      Shift + G   спустить":"Установи на ступицу";
        Type(tip,x+16,y+96,266,14,color,true);
    }
}
}
