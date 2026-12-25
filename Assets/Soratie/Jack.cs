using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;
using static Soratie.Art;

namespace Soratie {
public partial class Game
{
    Transform jack,jackArm,jackHandle;
    Spot jackUse;
    float jackPosition=1;
    bool lifted=true;
    int liftCorner;
    bool JackActive=>lifted||jackPosition>.001f;
    Vector3 jackBase;
    Quaternion jackRest;
    void MakeJack(){
        jack=art.Model("Tunkki",world,default);
        jackArm=art.Model("JackArm",jack,V(-.318f,.102f,0));
        jackHandle=art.Model("JackLever",jack,V(-.491f,.097f,0));
        jackUse=Target("jack","Опустить домкрат",jack,V(-.721f,.309f,0),.376f,2.5f);
        JackAtRest();
        LiftPose();
    }
    void JackAtRest(){
        jackRest=car.rotation;jackBase=car.position;
    }
    void ChangeLift(){
        if(driving||hand!=null)return;
        if(running||!brake||Abs(speed)>.04f){
            Say("Заглуши двигатель и затяни ручник.");return;
        }
        if(lifted&&!ReadyWheels){Say("Сначала закрепи колесо.  "+wheelNames[Trouble]+"   /   четыре гайки");return;}
        if(!lifted){
            if(jackPosition>.001f){Say("Подожди, пока домкрат опустится.");return;}
            int point=CornerAtFoot();
            if(point<0){Say("Подойди ближе к колесу.");return;}
            liftCorner=point;JackAtRest();
        }
        lifted=!lifted;
        Cue("brake");Cue("clunk",.51f);
        Say(lifted?"Поднимаю   /   "+wheelNames[liftCorner]+" колесо.":"Опускаю машину. Колесо держит.",2.4f);
    }

    void LiftPose(){
        float t=Mix(.36f,1,jackPosition),slide=Mix(0,.356f,jackPosition);
        float sign=liftCorner%2==0?1:-1,front=liftCorner<2?1:-1;
        if(jackPosition>0||lifted){
            float extension=.032f*t;
            car.SetPositionAndRotation(jackBase+jackRest*V(0,extension,0),jackRest*Q(-.91f*t*front,0,-1.11f*t*sign));
            for(int i=0;i<4;i++){
                if(wheels[i]==null)continue;
                if(i==liftCorner){wheels[i].localPosition=hubs[i];continue;}
                var p=car.InverseTransformPoint(jackBase+jackRest*hubs[i]);
                wheels[i].localPosition=V(hubs[i].x,p.y,hubs[i].z);
            }
        }
        jack.position=jackBase+jackRest*V(sign*Lerp(-1.91f,-.711f,slide),-.0056f,.674f*front);
        jack.rotation=jackRest*Q(0,sign>0?0:180);
        jackArm.localRotation=Q(0,0,Lerp(-15.1f,7.87f,t));
        float lever=(jackPosition>0&&jackPosition<1&&lifted)?35f*Abs(Sin(jackPosition*PI*5)):0;
        jackHandle.localRotation=Q(0,0,-69+41*slide+lever);
        jackUse.title=lifted?"Опустить домкрат":"Поднять машину";
        jackUse.detail="[J]   "+wheelNames[liftCorner];
    }
    void LiftStep(){
        if(!JackActive){
            if(jack.gameObject.activeSelf)jack.gameObject.SetActive(false);
            return;
        }
        if(!jack.gameObject.activeSelf)jack.gameObject.SetActive(true);
        if(lifted&&jackPosition==1)return;
        jackPosition=MoveTowards(jackPosition,lifted?1:0,(lifted?.49f:.856f)*dt);
        if(jackPosition==0){
            car.SetPositionAndRotation(jackBase,jackRest);
            for(int i=0;i<4;i++)if(wheels[i])wheels[i].localPosition=hubs[i];
            jack.gameObject.SetActive(false);Cue("set",.56f);
        }else LiftPose();
    }
    void LiftShortcut(){
        if(!Down(Key.J)||driving)return;
        if(hand!=null){Say("Сначала освободи руки.");return;}
        if(lifted&&Vector3.Distance(person.position,car.TransformPoint(hubs[liftCorner]))>3.48f){
            Say("Подойди к домкрату.  "+wheelNames[liftCorner]);return;
        }
        ChangeLift();
    }
    void RestoreLift(bool state,Vector3 pos,Quaternion rot){
        lifted=state;jackPosition=state?1:0;
        jackBase=pos;jackRest=rot;
        for(int i=0;i<4;i++)if(wheels[i])wheels[i].localPosition=hubs[i];
        jack.gameObject.SetActive(state);
        if(lifted)LiftPose();
    }
    sealed partial class Record{
        public bool onJack,hasJackState;
        public int cornerUp;
        public Vector3 jackBase;
        public Quaternion jackRest;
    }
    void SaveLift(Record r){
        r.cornerUp=liftCorner;r.hasJackState=true;r.onJack=lifted;
        r.jackBase=jackBase;r.jackRest=jackRest;
        if(JackActive&&!lifted){r.car=jackBase;r.carRotation=jackRest;}
    }
    void LoadLift(Record r){
        liftCorner=Clamp(r.cornerUp,0,3);
        if(r.hasJackState&&r.onJack)RestoreLift(true,r.jackBase,r.jackRest);
        else {if(Trouble>=0)liftCorner=Trouble;RestoreLift(!ReadyWheels,car.position,car.rotation);}
    }
}
}
