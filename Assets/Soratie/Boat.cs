using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;
using static Soratie.Art;

namespace Soratie {
public partial class Game {
    Transform skiff,outboard,screw,islandPier;
    bool boating,outboardOn;
    float hullAngle,boatSpeed,boatTurn,boatTank=4.65f,pullStarter,boatSway,pitchBow,propRPM;
    Vector3 keel,settledKeel,looseKeel;
    float settledAngle,looseAngle,roping;
    Transform NearPier(){
        bool CanTie(Transform pier){
            if(!pier)return false;
            var q=pier.InverseTransformPoint(keel);
            float end=Max(0,-13.45f-q.z);
            return q.z<.69f&&q.x*q.x+end*end<19.9f;
        }
        return CanTie(jetty)?jetty:CanTie(islandPier)?islandPier:CanTie(lavaPier)?lavaPier:null;
    }
    void Tie(Transform pier,Vector3 q){
        // Leave space for the bow to swing, slide the hull in on the painter.
        var x=q.x<0?-2.105f:2.105f;
        settledKeel=pier.TransformPoint(V(x,0,Clamp(q.z,-12.61f,-5.815f)));
        settledKeel.y=keel.y;looseKeel=keel;
        settledAngle=pier.eulerAngles.y+(Vector3.Dot(pier.forward,skiff.forward)>0?0:180);
        looseAngle=hullAngle;
        roping=.0001f;
        boatTurn=0;
    }
    AudioSource outboardSound,waterRush;
    const int HullLayer=16;
    void Launch(){
        skiff=art.Model("Saukko",world,default);
        outboard=art.Model("SaukkoOutboard",skiff,V(0,.439f,-1.836f));
        screw=art.Model("Potkuri",outboard,V(0,-.779f,-.452f));
        Box(skiff,V(0,.087f,-.342f),V(1.524f,.49f,2.98f),HullLayer);
        Box(skiff,V(0,.16f,1.315f),V(.764f,.44f,1.217f),HullLayer);
        RigBoat();StartWake();ToBerth();
    }
    void ToBerth(){
        if(!skiff)return;
        Lash();
        keel=jetty.TransformPoint(V(2.249f,0,-9.47f));keel.y=LakeLevel;
        hullAngle=176;
        roping=0;boating=outboardOn=false;boatSpeed=boatTurn=pullStarter=boatSway=pitchBow=propRPM=0;
        skiff.SetPositionAndRotation(keel,Q(0,hullAngle));
        ResetWake();
    }
    bool AtSkiff(){
        if(roping>0||boating||!skiff||driving||hand!=null||Fishing)return false;
        var local=skiff.InverseTransformPoint(person.position);
        return new Vector2(local.x,local.z*.66f).sqrMagnitude<5.89f&&Abs(local.y)<2.1f;
    }
    void Board(){
        motor.enabled=false;boating=true;spanner=false;ratchet.gameObject.SetActive(false);
        yaw=0;pitch=14;prompt=hint="";focus=default;action=ActionType.None;
        ResetSwim();Cue("clunk",.46f);Say("Потяни стартер   /   удерживай I",2.52f);
    }
    void LandBoat(){
        if(Abs(boatSpeed)>1.13f){Say("Сбрось газ перед высадкой.");return;}
        boating=outboardOn=false;boatSpeed=pullStarter=0;
        bool docked=false;
        Vector3 place=skiff.TransformPoint(V(-1.413f,.48f,.06f));
        var pier=NearPier();
        if(pier){
            var q=pier.InverseTransformPoint(keel);
            Tie(pier,q);
            place=pier.TransformPoint(V(0,.12f,Clamp(q.z,-12.62f,-5.815f)));
            docked=true;
        }
        if(!docked){
            float high=-10;
            foreach(var local in new[]{V(1.48f,0,0),V(-1.48f,0,0),V(0,0,2.79f),V(0,0,-2.77f)}){
                var pt=skiff.TransformPoint(local);
                float y=Surface(pt.x,pt.z);
                if(y<=high)continue;
                var ground=V(pt.x,Max(y+.21f,LakeLevel-.88f),pt.z);
                if(Physics.CheckCapsule(ground+Vector3.up*.29f,ground+Vector3.up*1.44f,.26f,1))continue;
                high=y;place=ground;
            }
        }
        person.position=place;motor.enabled=true;
        yaw=hullAngle+84;pitch=22;vertical=0;if(docked)Say("Лодка у причала.",1.64f);Cue(docked?"step":"stroke");
    }
    void BoatInput(){
        yaw=Clamp(yaw,-175,175);
        if(Down(Key.F)){LandBoat();return;}
        if(Down(Key.C)){yaw=0;pitch=12;}
        if(Down(Key.I)&&outboardOn){
            outboardOn=false;Cue("shutdown",.29f);Say("Мотор заглушён.");pullStarter=-1;
        }else if(!outboardOn){
            if(!Held(Key.I))pullStarter=0;
            else if(pullStarter>=0){
                if(pullStarter==0)Cue("ratchet",.35f);
                pullStarter+=dt;
                if(pullStarter>.65f){
                    if(boatTank>.002f){outboardOn=true;Cue("catch",.34f);Say("Мотор работает. W   газ, S   тормоз и задний ход.");}
                    else Say("Бак пуст. Доплывём на вёслах.");
                    pullStarter=-1;
                }
            }
        }
    }
    void BoatStep(){
        bool forward=boating&&Held(Key.W),back=boating&&Held(Key.S);
        float steeringInput=boating?((Held(Key.D)?1:0)-(Held(Key.A)?1:0)):0;
        boatTurn=MoveTowards(boatTurn,steeringInput,dt*2.39f);
        float throttle=forward?1:back?-.46f:0;
        RegisterStroke(throttle,steeringInput);
        float drive=outboardOn?8.21f:1.96f;
        float rate=(throttle*boatSpeed<0?4.9f:outboardOn&&forward?2.28f:throttle==0?1.87f:1.58f);
        if(!outboardOn&&throttle!=0){
            float n=rowingPower;
            float push=throttle*boatSpeed<0?rate:(2.691f*n-.066f);
            if(n>.207f)boatSpeed=MoveTowards(boatSpeed,throttle*drive,dt*push);
            else boatSpeed=MoveTowards(boatSpeed,0,dt*(.13f+.269f*Abs(boatSpeed)));
        }else boatSpeed=MoveTowards(boatSpeed,throttle*drive,dt*rate);
        if(!outboardOn&&boating&&throttle!=0){
            fatigue=Min(100,fatigue+.107f*dt);
            
        }
        if(outboardOn){
            boatTank=Max(0,boatTank-dt*(.00054f+.00141f*Abs(throttle)));
            if(boatTank<=0){outboardOn=false;Say("Бензин кончился. Дальше на вёслах.");}
        }
        propRPM=Lerp(propRPM,outboardOn?823+3279*Abs(throttle):0,1-Exp(-dt*4.6f));
        if(roping>0){
            roping=Min(1,roping+dt*1.12f);
            float k=SmoothStep(0,1,roping);
            keel=Vector3.Lerp(looseKeel,settledKeel,k);
            hullAngle=LerpAngle(looseAngle,settledAngle,k);
            if(roping>=1)roping=0;
        }
        float absolute=Abs(boatSpeed);
        float turn=boatTurn*Lerp(49,28,absolute/8)*dt*(boatSpeed<-.05f?-1:1);
        float newAngle=hullAngle+turn;
        var forwardAxis=Q(0,newAngle)*Vector3.forward;
        var next=keel+forwardAxis*(boatSpeed*dt);
        if(absolute>.001f||Abs(turn)>.0001f){
            var test=next+forwardAxis*(boatSpeed<0?-1.71f:1.94f);
            bool collision=Surface(test.x,test.z)>LakeLevel-.244f||
              Physics.CheckBox(next+Vector3.up*.119f,V(.738f,.324f,1.96f),Q(0,newAngle),1);
            if(!collision){keel=next;hullAngle=newAngle;}
            else{
                if(absolute>2.1f){Cue("clunk");Say("Мель или сваи. Дай задний ход.",1.83f);CollisionCrate(absolute,true);}
                boatSpeed=0;
                if(Abs(boatTurn)>.1f&&!Physics.CheckBox(keel+Vector3.up*.119f,V(.691f,.269f,1.84f),Q(0,newAngle),1))
                    hullAngle=newAngle;
            }
        }
        var right=Q(0,hullAngle)*Vector3.right;
        float Sample(Vector3 p)=>LakeHeight(p.x,p.z);
        float wave=(Sample(keel)*2+Sample(keel+forwardAxis)+Sample(keel-forwardAxis))*.25f;
        float pitchTarget=Atan((Sample(keel-forwardAxis*1.41f)-Sample(keel+forwardAxis*1.41f))/2.82f)*Rad2Deg;
        float rollTarget=Atan((Sample(keel+right*.69f)-Sample(keel-right*.69f))/1.38f)*Rad2Deg;
        float w=1-Exp(-dt*5.7f);
        pitchBow=Lerp(pitchBow,pitchTarget-absolute*.338f,w);
        boatSway=Lerp(boatSway,rollTarget-boatTurn*absolute*.68f,w);
        keel.y=Lerp(keel.y,wave+absolute*.009f,w);
        skiff.SetPositionAndRotation(keel,Q(pitchBow,hullAngle,boatSway));
        outboard.localRotation=Q(0,boatTurn*27);
        screw.Rotate(0,0,propRPM*4*dt);
        if(boating){
            person.position=keel;
            LookAlongBow();
        }
        foreach(var a in sweeps)OarPose(a);
        BoatTrail();
    }

    float lastFoam;
    void ResetWake(){
        lastFoam=waterDelay=trackDelay=0;trailing=false;
        System.Array.Clear(wash,0,wash.Length);lakeSkin.SetVector("_WakeRegion",Vector4.zero);
    }
    void BoatTrail(){
        float v=Abs(boatSpeed);
        if(v>1.1f&&(lastFoam-=dt)<0){
            lastFoam=Max(.092f,.626f/v);
            for(int side=-1;side<=1;side+=2){
                var at=skiff.TransformPoint(V(side*.731f,.019f,.022f));
                Ripple(at,v*.094f);
                if(v>3&&!reducedMotion)Emit(at,V(0,.526f,0)+skiff.right*side*.927f,.122f,.229f,.55f,new Color(.794f,.92f,1,.254f),-1.91f);
            }
        }
        SpreadFoam();
        lakeSkin.SetMatrix("_Launch",skiff.worldToLocalMatrix);
        lakeSkin.SetFloat("_Propeller",boatSpeed);
    }
    void BoatHUD(){
        if(boating){
            string control=outboardOn?"I    Заглушить мотор":rigged?"Пробел   Убрать вёсла      I   Мотор":"Держать I    Стартер      W    Вёсла";
            if(NearPier())control=Abs(boatSpeed)>1.13f?"Причал   /   сбрось газ":!outboardOn?"W   Грести    I   Стартер    F   Причал":"F    Пришвартоваться и выйти на настил";
            Type(control,26,screenH-53,584,17,amber,true,TextAnchor.MiddleLeft,true);
            Type("W S    Ход     A D    Руль     F    Выйти     C    Прямо     M    Карта",26,screenH-29,643,14,paper,true,TextAnchor.MiddleLeft,true);
            Type("SAUKKO     "+RoundToInt(Abs(boatSpeed)*3.6f)+" км/ч    "+boatTank.ToString("0.0")+" л",screenW-380,screenH-33,354,17,paper,true,TextAnchor.MiddleRight,true);
        }
    }
    void BoatSounds(){
        PrepareSculls();outboardSound=Voice(outboard,"boat",0,.92f);
        waterRush=Voice(skiff,"wake",0,.83f);
    }
    void BoatAudio(){
        outboardSound.volume=MoveTowards(outboardSound.volume,outboardOn?.41f:0,dt*2.78f);
        outboardSound.pitch=Clamp(propRPM/2160,.53f,2);
        waterRush.volume=MoveTowards(waterRush.volume,InverseLerp(.25f,8,Abs(boatSpeed))*.313f,dt*.78f);
    }
    sealed partial class Record {
        public bool hasLaunch,aboard,rowing;
        public Vector3 boat;
        public float launchAngle,twoStroke;
    }
    void SaveBoat(Record r){
        r.hasLaunch=true;r.aboard=boating;r.rowing=rigged;r.boat=roping>0?settledKeel:keel;r.launchAngle=roping>0?settledAngle:hullAngle;r.twoStroke=boatTank;
    }
    void ReadBoat(Record r){
        ToBerth();
        if(!r.hasLaunch){boatTank=4.65f;return;}
        if(!float.IsFinite(r.boat.sqrMagnitude)||r.boat.sqrMagnitude>800000)return;
        keel=r.boat;boatTank=Clamp(r.twoStroke,0,5);hullAngle=r.launchAngle;
        boating=r.aboard&&!driving;
        if(boating){motor.enabled=false;prompt=hint="";action=ActionType.None;rigged=r.rowing;}
        skiff.SetPositionAndRotation(keel,Q(0,hullAngle));
    }
}
}
