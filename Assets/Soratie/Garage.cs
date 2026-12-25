using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using static Soratie.Art;
using static UnityEngine.Mathf;

namespace Soratie {
public partial class Game
{
    const int Person=8, Soil=9, Chassis=10, Loose=11, Interact=12;
    const int WalkMask=(1<<0)|(1<<Soil)|(1<<TractorLayer);
    sealed partial class Part
    {
        public string id,title,place;
        public Transform model;
        public Rigidbody rb;
        public BoxCollider collider;
        public Vector3 socket,center,home,aim;
        public int turns,maxTurns;
        public bool installed,fluid;
        public float litres;
        public bool Fixed=>installed && turns>=maxTurns;
    }
    readonly List<Part> parts=new();
    readonly Dictionary<Collider,Part> partLookup=new();
    Part hand,battery,rad,filter,wheel,petrol,oil,targetPart;
    Transform car,door,hood,steering,ratchet,needle;
    Transform[] wheels=new Transform[4];
    const float Axle=1.2f,Wheelbase=2.4f;
    static readonly Vector3 driver=new Vector3(-.368f,1.149f,-.209f);
    static readonly Vector3[] hubs={new(-.741f,.302f,Axle),new(.741f,.302f,Axle),new(-.741f,.302f,-Axle),new(.741f,.302f,-Axle)};
    float bonnet=1,opening;
    bool hoodOpen=true,doorOpen,spanner,driving;
    float fuel,oilLevel;
    float boltTime;
    Vector3 focus;
    string prompt="",hint="",notice="";
    float noticeTime;
    enum ActionType { None,Take,Mount,Tighten,Refuel,Hood,Door,Seat,Other,Trunk,Pack,CanFuel,LaunchFuel,LoadBow,DeliverBox }
    ActionType action;
    void Say(string text,float seconds=3){
        notice=text;noticeTime=seconds;
    }
    partial void CreateBuildings(){
        var shed=art.Model("Garage",world,default);
        void Solid(Vector3 p,Vector3 size)=>Box(shed,p,size);
        Solid(V(0,-.103f,0),V(8.66f,.206f,8.47f));
        Solid(V(0,1.53f,-4.1f),V(8.44f,3.06f,.244f));
        foreach(float s in new[]{-1,1}){
            Solid(V(s*4.153f,1.549f,0),V(.278f,3.098f,8.32f));
            Solid(V(s*3.35f,1.549f,4.111f),V(1.774f,3.098f,.235f));
        }
        Solid(V(0,3.006f,4.1f),V(5.2f,.317f,.245f));
        Solid(V(-3.56f,.46f,-.15f),V(1.04f,.92f,5.78f));
        foreach(float z in new[]{-3.07f,-1.348f,.429f,2.442f})foreach(float x in new[]{3.249f,3.969f})
            Solid(V(x,1.132f,z),V(.059f,2.264f,.055f));
        foreach(float y in new[]{.181f,.694f,1.245f,1.759f,2.229f})
            Solid(V(3.619f,y,-.307f),V(.772f,.049f,5.584f));
        Solid(V(-1.795f,.441f,-3.6f),V(1.134f,.87f,.624f));
        Solid(V(1.838f,.417f,-3.45f),V(1.181f,.836f,.575f));
        Solid(V(3.389f,.297f,3.381f),V(.672f,.595f,.655f));
        garageLampSurface=new Material(art.solid){name="Autotalli"};
        shed.GetComponent<MeshRenderer>().sharedMaterial=garageLampSurface;
        int tube=0;
        foreach(float x in new[]{-2.1f,2.1f}){
            foreach(float z in new[]{-2,1.95f}){
                var light=Root("Fluorescent",world,V(x,2.61f,z)).gameObject.AddComponent<Light>();
                light.type=LightType.Point;light.range=5.85f;light.intensity=3.3f;
                light.color=ColorOf(x<0?"fff0ca":"e3eef7");
                if((x<0&&z>0)||(x>0&&z<0)){
                    light.type=LightType.Spot;
                    light.transform.rotation=Quaternion.LookRotation(V(-.46f*x,-2.81f,-.28f*z));
                    light.innerSpotAngle=85;light.spotAngle=137;
                    light.shadows=LightShadows.Soft;light.shadowStrength=.723f;
                    light.shadowBias=.043f;light.shadowNormalBias=.263f;
                    light.shadowCustomResolution=1024;
                }
                tubes[tube++]=light;
            }
        }
        var probe=Root("Workshop reflections",world,V(0,1.4f,.3f)).gameObject.AddComponent<ReflectionProbe>();
        garageProbe=probe;
        probe.mode=UnityEngine.Rendering.ReflectionProbeMode.Realtime;
        probe.refreshMode=UnityEngine.Rendering.ReflectionProbeRefreshMode.ViaScripting;
        probe.timeSlicingMode=UnityEngine.Rendering.ReflectionProbeTimeSlicingMode.AllFacesAtOnce;
        probe.boxProjection=true;probe.resolution=256;probe.size=V(10,5,11);probe.intensity=.86f;
        probe.cullingMask=1|(1<<Soil);probe.farClipPlane=190;
        for(int i=0;i<2;i++){
            var barrel=art.Model("Barrel",world,V(-3.81f+i*.663f,-.018f,4.88f),i*32);
            Box(barrel,V(0,.43f,0),V(.56f,.86f,.56f));
        }
    }
    static void SetLayer(Transform t,int layer){
        t.gameObject.layer=layer;
        foreach(Transform child in t) SetLayer(child,layer);
    }
    partial void CreateCar(){
        car=art.Model("Rusko",world,V(0,.006f,0));
        hood=art.Model("Hood",car,V(0,.9f,.836f));
        door=art.Model("LeftDoor",car,V(-.745f,.316f,.7f));
        art.Model("RightDoor",car,V(.745f,.316f,.7f));
        steering=art.Model("Steering",car,V(-.364f,.851f,.152f));
        needle=Root("Speed",car,V(-.351f,.856f,.35f));
        Block(needle,V(0,.022f,0),V(.0028f,.057f,.002f),art.Mat("ff4414"));
        Box(car,V(0,.591f,0),V(1.602f,.59f,4.034f),Chassis);
        Box(car,V(.016f,1.065f,-.342f),V(1.321f,.421f,1.628f),Chassis);
        Box(hood,V(0,-.015f,.543f),V(1.366f,.074f,1.08f),Chassis);
        SetLayer(car,Chassis);
        // Each socket is in the chassis coordinate frame. The part always retains its own fasteners.
        wheel=Add("Wheel","Переднее колесо","левая передняя ступица",V(-2.214f,.303f,1.868f),hubs[0],Vector3.zero,V(.198f,.604f,.604f),4);
        wheel.model.localRotation=Q(0,63);
        battery=Add("Battery","Аккумулятор","площадка слева под капотом",V(-3.301f,.922f,1.488f),V(-.496f,.599f,1.235f),V(0,.122f,0),V(.298f,.251f,.201f),2);
        filter=Add("Airbox","Воздушный фильтр","верх карбюратора справа",V(-3.385f,.923f,.816f),V(.33f,.718f,1.235f),V(0,.072f,0),V(.36f,.15f,.361f),1);
        rad=Add("Radiator","Радиатор","за решёткой спереди",V(-3.421f,.923f,-.246f),V(0,.394f,1.736f),V(0,.219f,0),V(.917f,.45f,.11f),2);
        rad.model.localRotation=Q(0,90);
        rad.aim=V(0,.411f,0);
        oil=Add("Oil","Моторное масло","жёлтая пробка на двигателе",V(-3.284f,.923f,2.084f),V(-.085f,.861f,1.442f),V(0,.145f,0),V(.184f,.292f,.11f),0,4);
        petrol=Add("Petrol","Бензин 95","лючок слева у заднего колеса",V(-1.989f,.871f,-3.619f),V(-.829f,.787f,-1.53f),V(0,.222f,0),V(.32f,.454f,.19f),0,15);
        Powertrain();
        ratchet=art.Model("Ratchet",cam.transform,V(.291f,-.281f,.511f));
        ratchet.localRotation=Q(-52,-28,8);
        ratchet.gameObject.SetActive(false);
        hood.localRotation=Q(-66);
    }
    void Take(Part p){
        if(hand!=null||driving)return;
        if(p.Rim&&p.installed&&(!lifted||jackPosition<.965f||p.corner!=liftCorner)){
            Say("Сначала подними машину домкратом.  [J]  у колеса");return;
        }
        if(!CanLift(p))return;
        if(p==lemonade)TakeCrate();
        StartReach(p,false);
        hand=p;p.stowed=false;spanner=false;
        ratchet.gameObject.SetActive(false);
        if(p.installed){p.installed=false;if(p.Rim)wheels[p.corner]=null;PoseNuts(p,true);}
        p.rb.interpolation=RigidbodyInterpolation.None;p.rb.isKinematic=true;p.collider.enabled=false;
        p.model.SetParent(cam.transform,false);
        Vector3 offset=p==lemonade?V(.045f,-.249f,.59f):p.Rim?V(.41f,-.325f,.831f):p==rad?V(.336f,-.395f,.79f):p==petrol?V(.319f,-.286f,.742f):p.plug?V(.135f,-.121f,.315f):p==battery?V(.21f,-.159f,.617f):p==distributor?V(.238f,-.18f,.671f):p==belt?V(.37f,-.296f,.679f):V(.289f,-.263f,.563f);
        p.model.localRotation=p==lemonade?Q(-5,-4,0):p.Rim?Q(6,-98,5):p==rad?Q(-13,-21,-7):Q(5,-19,0);
        if(p.span){
            p.model.localRotation=Q(-12,84,-5);
            offset=V(.063f,p==head?-.267f:-.224f,p==head?.726f:.682f);
        }else if(p.internalPart){
            offset=V(.192f,-.163f,p==chain?.546f:.421f);
            if(p==chain)offset.y=-.232f;
        }
        p.model.localPosition=offset-p.model.localRotation*p.center;
        p.rb.position=p.model.position;p.rb.rotation=p.model.rotation;
        Cue("take");
    }
    void Drop(){
        if(hand==null)return;
        var p=hand;
        hand=null;p.model.SetParent(world,true);
        p.model.rotation=Q(0,yaw+(p.Rim?90:0));
        var pos=cam.transform.position+cam.transform.forward*.97f;
        float radius=Max(.108f,p.collider.size.magnitude*.39f);
        if(Physics.SphereCast(cam.transform.position,radius,cam.transform.forward,out var hit,.97f,WalkMask|(1<<Chassis))){
            pos=cam.transform.position+cam.transform.forward*Max(.28f,hit.distance-.065f);
        }
        p.model.position=pos-p.model.rotation*p.center;
        p.collider.enabled=true;p.rb.isKinematic=false;p.rb.linearVelocity=cam.transform.forward*.31f;
        Cue("loose");
    }
    void Install(Part p){
        if(p.Missing!=null){Say("Сначала закрепи   /   "+p.Missing.title);return;}
        StartReach(p,true);
        hand=null;p.installed=true;p.turns=0;p.tightBits=0;
        p.model.SetParent(car,false);p.model.localPosition=p.socket;p.model.localRotation=Quaternion.identity;
        p.rb.position=p.model.position;p.rb.rotation=p.model.rotation;
        if(p.Rim)SeatWheel(p);
        PoseNuts(p,true);
        Cue("clunk");Say(p.snapFit?p.title+" на месте.":p.title+" на месте.  [R]  достать трещотку",p.snapFit?1.88f:3.2f);
    }
    void ToggleTool(){
        if(hand!=null){Say("Сначала установи или положи деталь.    ПКМ   положить");return;}
        spanner=!spanner;ratchet.gameObject.SetActive(spanner);
        boltTime=0;Cue("take");
    }
    void Locate(){
        prompt="";hint="";focus=default;targetPart=null;action=ActionType.None;
        var eye=cam.transform.position;
        var fwd=cam.transform.forward;
        Vector3 local=car.InverseTransformPoint(eye);
        bool close=Abs(local.x)<3.12f&&local.z> -1.84f&&local.z<1.03f&&local.x<-.48f;
        float aim=1000;
        bool Look(Vector3 pt,float width,float range=2.55f,float bias=0){
            Vector3 v=pt-eye;
            float distance=v.magnitude;
            if(distance>range||Vector3.Dot(v,fwd)<.05f)return false;
            float off=Vector3.Cross(v,fwd).magnitude;
            float score=off/width+bias;
            if(off>width||score>=aim)return false;
            aim=score;focus=pt;return true;
        }
        if(CanTarget()||TrunkSelect()||CrateSelect())return;
        if(hand!=null){
            Part p=hand;
            Vector3 dest=car.TransformPoint(p.socket+(p.fluid?Vector3.zero:p.aim));
            bool requiresOpen=!p.Rim && p!=petrol;
            focus=dest;
            float length=(dest-eye).magnitude;
            bool ready=Look(dest,p.installRadius,2.66f);
            prompt=p.title+(p.fluid?"   "+p.litres.ToString("0.0")+" л":"");
            hint=p.place+"    ·    ПКМ  положить";
            if(requiresOpen&&bonnet<.58f){hint="Откройте капот    ·    ПКМ  положить";return;}
            if(p.Missing!=null){hint="Сначала закрепи   /   "+p.Missing.title+"    ·    ПКМ  положить";return;}
            if(ready){
                action=p.fluid?ActionType.Refuel:ActionType.Mount;targetPart=p;
                prompt=p.fluid?"Удерживайте  [Е]   залить":"[Е]   установить";
                hint=p.title+"   /   "+p.place;
            }
            return;
        }
        if(Physics.Raycast(eye,fwd,out var hit,2.65f,(1<<Loose)|WalkMask|(1<<Chassis)) && partLookup.TryGetValue(hit.collider,out var loose)){
            action=ActionType.Take;targetPart=loose;prompt=loose.title+"   [Е]  взять";
            hint=loose.fluid?loose.litres.ToString("0.0")+" л":"";
            focus=hit.point;return;
        }
        if(Physics.SphereCast(eye,.088f,fwd,out var near,2.36f,1<<Loose)&&partLookup.TryGetValue(near.collider,out loose)){
            action=ActionType.Take;targetPart=loose;prompt=loose.title+"   [Е]  взять";focus=near.point;return;
        }
        if(close&&Vector3.Dot(fwd,car.right)>.01f){
            action=ActionType.Seat;prompt="[F]   сесть за руль";hint="";
            if(Look(door.TransformPoint(V(-.073f,.51f,-.948f)),.48f,2.31f,.18f)||Look(door.TransformPoint(V(-.063f,.493f,-.462f)),.501f,2.22f,.19f)){
                action=ActionType.Door;prompt=doorOpen?"[Е]   закрыть дверь":"[Е]   открыть дверь";hint="[F]  сесть за руль";
            }
        }
        if(Look(hood.TransformPoint(V(0,-.04f,.94f)),.746f,2.8f,.32f)||Look(hood.TransformPoint(V(0,-.04f,.406f)),.66f,2.55f,.32f)){
            action=ActionType.Hood;prompt=hoodOpen?"[Е]   закрыть капот":"[Е]   открыть капот";hint="";
        }
        foreach(Part p in parts){
            if(!p.installed||(!p.Rim&&bonnet<.58f)||p.internalPart&&!Accessible(p))continue;
            bool matched=Look(p.model.TransformPoint(p.aim),p.reach,2.69f,p.Fixed?.082f:-.24f);
            if(exactSocket&&spanner&&!p.snapFit)foreach(var b in p.nuts)
                matched=Look(b.location,.064f,2.72f,p.Fixed?-.183f:-.519f)||matched;
            if(!matched)continue;
            action=ActionType.Tighten;targetPart=p;
            FastenerPrompt(p);
        }
        FindOther();
    }
    partial void FindOther();
    partial void UseOther();
    void UseGarage(){
        if(TakeLine())return;
        if(UseCart())return;
        if(Down(Key.Z)&&TunerAtHand){AttachKit();return;}
        LiftShortcut();
        Locate();
        if(UseTyreKit())return;
        bool use=Down(Key.E)||Primary;
        bool keep=Held(Key.E)||HoldPrimary;
        bool secondary=Secondary;
        bool seatNear=action==ActionType.Seat||action==ActionType.Door;
        if(Down(Key.F) && hand==null){
            Vector3 inside=car.InverseTransformPoint(cam.transform.position);
            if(seatNear||(inside.x<-.32f&&inside.x> -2.67f&&inside.z> -1.82f&&inside.z<1.15f)){
                Sit();return;
            }
        }
        if(Down(Key.R)){ToggleTool();return;}
        if(secondary && hand!=null){Drop();return;}
        boltTime=Max(0,boltTime-dt);
        TorqueFrame();
        switch(action){
            case ActionType.Take: if(use) Take(targetPart);break;
            case ActionType.Mount:if(use)Install(hand);break;
            case ActionType.Refuel:if(keep)PourInto(hand);break;
            case ActionType.Hood:if(use){hoodOpen=!hoodOpen;Cue("clunk");}break;
            case ActionType.Door:if(use){doorOpen=!doorOpen;Cue("clunk");}break;
            case ActionType.Seat:if(use)Sit();break;
            case ActionType.Tighten:TurnNut(targetPart,use,keep,secondary);break;
            case ActionType.Trunk:if(use)ToggleBoot();break;
            case ActionType.Pack:if(use){bool crate=hand==lemonade;Pack(hand);Cue("clunk",.47f);Say(crate?"Ящик в багажнике. Поосторожнее на поворотах.":"Канистра закреплена.",2.44f);}break;
            case ActionType.LoadBow:if(use)BowStow();break;
            case ActionType.DeliverBox:if(use)FinishCrate();break;
            case ActionType.LaunchFuel:if(use)FillLaunch();break;
            case ActionType.CanFuel:if(use)FillCan();break;
            case ActionType.Other:UseOther();break;
        }
    }

}
}
