using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;
using static Soratie.Art;
namespace Soratie {
public partial class Game {
    const int Hammer=6,Brush=7;
    readonly Transform[] cartTools=new Transform[8];
    readonly Spot[] toolSites=new Spot[8];
    readonly Vector3[] cartHome=new Vector3[8];
    readonly Quaternion[] cartPose=new Quaternion[8];
    Transform cart;
    int bodyTool=-1,selectedPanel=-1;
    float jobTime,jobPulse,lastStrike,sprayTick;
    bool wholeBody,surfaceContact,toolLatch;
    Vector3 toolPosition,impactPoint,surfaceNormal;
    Quaternion toolRotation;
    AudioSource sprayNoise,brushNoise;
    void MakeCart(){
        cart=art.Model("Maalaamo",world,E(-5.957f,4.914f,.012f),13);
        Box(cart,V(0,.49f,0),V(1.94f,.98f,.76f));
        Box(cart,V(0,1.443f,-.284f),V(1.918f,.974f,.096f));
        Imprint(19,cart,V(0,1.831f,-.224f),.392f,.155f,180);
        for(int i=0;i<8;i++){
            cartHome[i]=i<Hammer?V((i-2.5f)*.304f,1.338f,-.048f):i==Hammer?V(-.436f,1.028f,.117f):V(.41f,1.072f,.088f);
            cartTools[i]=art.Model(i<Hammer?"Lakka"+i:i==Hammer?"Lommo":"Harja",cart,cartHome[i]);
            cartPose[i]=cartTools[i].localRotation=i<Hammer?Quaternion.identity:i==Hammer?Q(0,104,0):Q(0,13);
            string key=i<Hammer?"spray"+i:i==Hammer?"hammer":"scrub";
            string label=i<Hammer?"Эмаль   /   "+colourNames[i]:i==Hammer?"Рихтовочный молоток":"Щётка с мылом";
            var detail=i<Hammer?"Покрасить деталь или весь кузов":i==Hammer?"Выправить вмятину и восстановить фонарь":"Вымыть машину";
            toolSites[i]=Target(key,label,cart,cartHome[i]+(i<Hammer?V(0,.147f,0):default),i<Hammer?.148f:.239f,2.643f,detail);
        }
    }
    bool GetBodyTool(){
        int k=System.Array.IndexOf(toolSites,activeSpot);
        if(k<0)return false;
        if(hand!=null){Say("Сначала освободи руки.");return true;}
        spanner=false;ratchet.gameObject.SetActive(false);
        bodyTool=k;toolSites[k].active=false;
        cartTools[k].SetParent(cam.transform,false);
        toolRotation=k<Hammer?Q(-6,-11,4):k==Hammer?Q(-49,-66,26):Q(-20,-33,58);
        toolPosition=k<Hammer?V(.201f,-.289f,.44f):k==Hammer?V(.236f,-.158f,.516f):V(.236f,-.17f,.445f);
        cartTools[k].localPosition=toolPosition;cartTools[k].localRotation=toolRotation;
        Cue("take",.69f);toolLatch=true;
        Say(k==Hammer?"Наведи на помятый угол. Удерживай E.":k==Brush?"Удерживай E на кузове. Shift + E   /   вся машина.":"Баллон   /   "+colourNames[k]+". Shift + E   /   вся машина.");
        return true;
    }
    void PutToolAway(){
        if(bodyTool<0)return;
        var k=bodyTool;
        var t=cartTools[k];
        t.SetParent(cart,false);t.localPosition=cartHome[k];t.localRotation=cartPose[k];
        toolSites[k].active=true;bodyTool=selectedPanel=-1;
        jobTime=jobPulse=sprayTick=lastStrike=0;
        toolLatch=surfaceContact=wholeBody=false;
    }
    int PickPanel(RaycastHit hit){
        if(hit.transform==hood)return 3;
        if(hit.transform==deckLid)return 4;
        if(hit.transform==door)return 1;
        var p=car.InverseTransformPoint(hit.point);
        if(p.y>.79f&&p.z>.789f&&Abs(p.x)<.71f)return 3;
        if(p.y>.794f&&p.z< -1.387f&&Abs(p.x)<.73f)return 4;
        if(Abs(p.x)>.589f&&p.z<.688f&&p.z>-.428f&&p.y<1.28f)return p.x<0?1:2;
        return 0;
    }
    bool UseCart(){
        if(bodyTool<0)return false;
        if(Secondary||Down(Key.F)||Down(Key.R)||afloat||Fishing){
            PutToolAway();Cue("clunk",.32f);
            return !Down(Key.F);
        }
        action=ActionType.None;
        targetPart=null;activeSpot=null;focus=default;
        var eye=cam.transform;
        bool hammer=bodyTool==Hammer,brush=bodyTool==Brush;
        bool trigger=Held(Key.E)||HoldPrimary;
        if(!trigger)toolLatch=false;
        string item=hammer?"Молоток":brush?"Щётка":colourNames[bodyTool];
        prompt=item;
        hint=hammer?"Наведи на повреждённый угол    /    ПКМ   убрать":"Наведи на машину    /    ПКМ   убрать";
        surfaceContact=Physics.Raycast(eye.position,eye.forward,out var hit,2.72f,(1<<Chassis)|1,QueryTriggerInteraction.Ignore)
            &&(hit.transform==car||hit.transform.IsChildOf(car));
        int chosen=-1;
        bool all=Held(Key.LeftShift)&&!hammer;
        if(surfaceContact){
            focus=impactPoint=hit.point;surfaceNormal=hit.normal;
            Vector3 p=car.InverseTransformPoint(impactPoint);
            chosen=hammer?(p.z>=0?0:2)+(p.x<0?0:1):PickPanel(hit);
            if(hammer&&hits[chosen]<=.003f){
                int index=-1;
                for(int n=0;n<4;n++)if(hits[n]>.003f){index=n;break;}
                prompt=index<0?"Вмятин нет":"Вмятина   ·   "+corners[index];
                surfaceContact=false;
            }else{
                int value=RoundToInt((hammer?hits[chosen]:mud[chosen])*100);
                prompt=hammer?corners[chosen]+"   ·   вмятина "+value+"%":(all?"Вся машина":sectionNames[chosen])+(brush?"   ·   грязь "+value+"%":"   ·   "+item);
                hint=hammer?"[E]    рихтовать     /     ПКМ   убрать":brush?"[E]    мыть    ·    Shift   всё    ·    ПКМ   убрать":"[E]   красить    ·    Shift   всё    ·    ПКМ   убрать";
                if(running){hint="Заглуши двигатель.";surfaceContact=false;}
            }
        }
        if(!surfaceContact||!trigger||toolLatch||wholeBody!=all||(!all&&chosen!=selectedPanel)){
            jobTime=0;lastStrike=-1;
        }
        selectedPanel=chosen;wholeBody=all;
        if(surfaceContact&&trigger&&!toolLatch){
            float span=hammer?1.31f+hits[chosen]*.84f:brush?1.26f:1.08f;
            if(all)span*=2.19f;
            jobTime=Min(1,jobTime+dt/span);
            hint=(hammer?"Рихтовка":brush?"Мойка":"Эмаль")+"    /    "+CeilToInt(jobTime*100)+"%";
            jobPulse+=dt;
            BodyParticles(hammer,brush,span);
            if(jobTime>=1){
                if(hammer){
                    hits[chosen]=0;RepairShell();Say("Выправлено   /   "+corners[chosen]);Cue("clunk",.7f);
                }else{
                    for(int i=0;i<5;i++)if(all||i==chosen){
                        if(!brush)liveries[i]=bodyTool;
                        mud[i]=0;washed[i]=brush?1:0;
                    }
                    Cue("set",.42f);Say((all?"Машина":sectionNames[chosen])+"   /   "+(brush?"Чисто":item));
                }
                jobTime=0;toolLatch=true;
            }
        }
        CartPose();
        return true;
    }
    void CartPose(){
        var t=cartTools[bodyTool];var eye=cam.transform;
        Vector3 p=toolPosition;
        Quaternion q=toolRotation;
        if(jobTime>0){
            var forward=eye.InverseTransformPoint(impactPoint);
            float wave=Sin(jobPulse*14.15f);
            if(bodyTool==Hammer){
                float stroke=Pow(.5f+.5f*Cos(PI*2*jobPulse/.324f),4);
                q=Q(Lerp(-72,-23,stroke),-66,Lerp(34,12,stroke));
                p=Vector3.Lerp(toolPosition,forward-q*V(.092f,0,.128f),.176f+stroke*.81f);
            }else if(bodyTool==Brush){
                var up=eye.InverseTransformDirection(surfaceNormal);
                var dir=Vector3.ProjectOnPlane(Vector3.up,up);
                if(dir.sqrMagnitude>.01f)q=Quaternion.LookRotation(dir,up);
                p=forward+.089f*up+q*V(0,0,wave*.078f);
                if(p.magnitude>1.266f)p=p.normalized*1.266f;
            }else{
                p+=V(.052f*wave-.07f,.018f*Cos(jobPulse*7)+.027f,.09f);
                q=Q(3,-13+7*wave,-8*wave);
            }
        }
        float weight=1-Exp(-dt*29);
        t.localRotation=Quaternion.Slerp(t.localRotation,q,weight);
        t.localPosition=Vector3.Lerp(t.localPosition,p,weight);
    }
    void BodyParticles(bool hammer,bool brush,float span){
        if(hammer){
            float stroke=Floor(jobTime*span/.324f);
            if(lastStrike<stroke){lastStrike=stroke;Cue("panel",.697f);}
            return;
        }
        if((sprayTick-=dt)>0||reducedMotion)return;
        sprayTick=.023f;
        Vector3 spot=impactPoint+surfaceNormal*.025f;
        if(brush){
            for(int i=0;i<2;i++)Emit(spot,V(RangeFx(-.3f,.3f),RangeFx(.21f,.67f),RangeFx(-.3f,.3f))+surfaceNormal*.086f,
                    .019f,.056f,.372f,new Color(.64f,.8f,.88f,.86f),-4.14f);
        }else{
            var tip=cartTools[bodyTool].TransformPoint(V(0,.287f,.025f));
            var tone=pigment[bodyTool];tone.a=.193f;
            var ray=spot-tip;
            Emit(tip,ray*6,.031f,.83f,.215f,tone,.026f);
            tone.a=.213f;
            Emit(spot,Vector3.up*.114f+surfaceNormal*.16f,.083f,.19f,.296f,tone,.05f);
        }
    }
    void ToolHand(){
        var t=cartTools[bodyTool];
        bool brush=bodyTool==Brush,hammer=bodyTool==Hammer;
        var p=t.TransformPoint(hammer?V(0,0,-.098f):brush?V(0,.088f,0):V(.031f,.15f,-.021f));
        var q=hammer?t.rotation*Q(14,72,41):brush?t.rotation*Q(-4,39,21):t.rotation*Q(-61,1,-49);
        leftGlove.Hide();
        rightGlove.Grip(p,q,hammer?.972f:brush?.764f:.386f,cam.transform.TransformPoint(V(.38f,-.453f,-.147f)),dt,true);
    }
    void PaintSound(){
        sprayNoise.volume=MoveTowards(sprayNoise.volume,jobTime>0&&bodyTool>=0&&bodyTool<6?.126f:0,dt*2.48f);
        brushNoise.volume=MoveTowards(brushNoise.volume,jobTime>0&&bodyTool==Brush?.218f:0,dt*1.124f);
    }
}
}
