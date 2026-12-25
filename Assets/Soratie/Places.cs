using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;
using static Soratie.Art;

namespace Soratie {
public partial class Game
{
#pragma warning disable CS0649
    [Serializable] sealed class Library {public Plan[] groups;}
    [Serializable] sealed class Plan {public string name;public Point[] items;}
    [Serializable] sealed class Point {public string kind,id; public Vector3 p,d; public float yaw,value;}
#pragma warning restore CS0649
    sealed class Spot
    {
        public string key,title,detail;
        public Transform parent;
        public Vector3 point;
        public float radius,reach;
        public Swing door;
        public bool active=true;
        public Vector3 Position=>parent.TransformPoint(point);
    }
    sealed class Swing
    {
        public Transform leaf;
        public BoxCollider collision;
        public bool ajar;
        public float t,baseYaw,angle;
        public Vector3 closed;
    }
    readonly Dictionary<string,Plan> plans=new();
    readonly List<Spot> spots=new();
    readonly List<Swing> doors=new();
    readonly List<Light> cabinLights=new();
    Spot activeSpot;
    Transform house,sauna;
    Light SpotLight(Transform parent,Vector3 p,Color color,float power,float radius){
        var lt=Root("Lamp",parent,p).gameObject.AddComponent<Light>();
        lt.type=LightType.Point;lt.range=radius;lt.color=color;lt.intensity=power;
        cabinLights.Add(lt);return lt;
    }
    Spot Target(string key,string title,Transform tr,Vector3 p,float radius=.35f,float reach=2.35f,string detail=""){
        var spot=new Spot{key=key,title=title,parent=tr,point=p,radius=radius,reach=reach,detail=detail};spots.Add(spot);
        return spot;
    }
    Transform Place(string name,Vector3 pos,float yaw=0,Transform parent=null,bool actions=true){
        var t=art.Model(name,parent?parent:world,pos,yaw);
        if(!plans.TryGetValue(name,out var plan))return t;
        foreach(var a in plan.items){
            switch(a.kind){
                case "wall":
                    if(Abs(a.yaw)<.01f)Box(t,a.p,a.d);
                    else Box(Root("Wall",t,a.p,a.yaw),default,a.d);
                    break;
                case "light":
                    SpotLight(t,a.p,ColorOf(a.id),a.value,a.d.x);
                    break;
                case "door":{
                    var leaf=art.Model(a.id,t,a.p,a.yaw);
                    var d=new Swing{leaf=leaf,baseYaw=a.yaw,angle=a.value,closed=t.TransformPoint(a.p+Q(0,a.yaw)*V(.575f,1,0))};
                    d.collision=Box(leaf,V(.55f,1.05f,0),a.d);
                    var spot=Target("hinge","Открыть дверь",leaf,V(.669f,1.107f,.01f),.736f,2.54f);
                    spot.door=d;doors.Add(d);
                    break;
                }
                case "use":
                    if(actions)Target(a.id,LabelFor(a.id),t,a.p,a.d.x,a.d.y);
                    break;
                default:DecoratePoint(t,a.id,a.kind,a.p,a.d,a.yaw,a.value);break;
            }
        }
        return t;
    }
    partial void DecoratePoint(Transform tr,string id,string kind,Vector3 p,Vector3 d,float yaw,float value);
    string LabelFor(string key){
        switch(key){
            case "fridge":return "Открыть холодильник";
            case "tap":return "Попить из крана";
            case "cooker":return "Поджарить колбаски";
            case "coffee":return "Налить кофе";
            case "bread":return "Съесть бутерброд";
            case "phone":return "Позвонить тёте Айле";
            case "bed":return "Поспать 6 часов";
            case "steam":return "Попариться";
            case "stove":return "Поддать пару";
            case "firewood":return "Взять дрова";
            case "water":return "Набрать воды в ковш";
            case "diary":return "Сохранить игру в дневнике";
            case "television":return "Канал       [Alt]   Смотреть";
            default:return key;
        }
    }
    partial void PlaceVillage(){
        foreach(var json in Resources.LoadAll<TextAsset>("Blueprints"))
            foreach(var p in JsonUtility.FromJson<Library>(json.text).groups)plans[p.name]=p;
        house=Place("House",V(14,.314f,-1),-24);
        sauna=Place("Sauna",V(-10,.261f,-29),16);
        MakeYard();MakeCommerce();MakeOutposts();
    }
    partial void MakeYard();
    partial void MakeCommerce();
    partial void MakeOutposts();

    partial void FindOther(){
        activeSpot=null;
        var eye=cam.transform.position;
        var fwd=cam.transform.forward;
        float best=1.2f;
        float block=Physics.Raycast(eye,fwd,out var hit,4f,1|(1<<Chassis),QueryTriggerInteraction.Ignore)?hit.distance:4;
        foreach(var spot in spots){
            if(!spot.active||!spot.parent||!spot.parent.gameObject.activeInHierarchy)continue;
            var v=spot.Position-eye;
            if(v.sqrMagnitude>spot.reach*spot.reach)continue;
            float ahead=Vector3.Dot(v,fwd);
            if(ahead<.01f||ahead>block+Max(.18f,spot.radius*.78f))continue;
            float miss=Vector3.Cross(v,fwd).magnitude/spot.radius;
            float score=miss+ahead*.052f;
            if(miss>1||score>=best)continue;
            activeSpot=spot;best=score;
        }
        if(activeSpot==null)return;
        var s=activeSpot;
        if(s.door!=null)s.title=s.door.ajar?"Закрыть дверь":"Открыть дверь";
        if(s.key=="cooker")s.title=fishBasket>0?"Пожарить окуня":"Поджарить колбаски";
        if(s.key=="stove")s.title=fireSeconds>0?"Поддать пару":"Растопить печь";
        if(s.key=="steam"||s.key=="stove")s.detail="Баня   /   "+RoundToInt(saunaTemp)+" °C";
        if(s.key=="bed")s.detail="До "+FloorToInt((hour+6)%24).ToString("00")+":"+FloorToInt(hour*60%60).ToString("00");
        if(s.key=="phone")s.detail=errand==0?"Междугородний звонок за счёт тёти":errand==1?"Айла ждёт покупки":"Всё на месте";
        focus=s.Position;action=ActionType.Other;
        prompt="[E]   "+s.title;hint=s.detail;
        AdjustPrompt();WorkshopPrompt(s.key);TransitPrompt();CowPrompts();TourPrompt();ContestPrompt();DeskPrompt();PanPrompt();
    }
    partial void AdjustPrompt();
    partial void UseOther(){
        if(Secondary){PutBack();return;}
        if(!Down(Key.E)&&!Primary)return;
        if(activeSpot==null)return;
        if(UseTireStation()||CheckPrints()||UseDesk())return;
        int stop=StopAt();
        if(stop>=0){RequestService(stop);return;}
        if(GetBodyTool())return;
        var d=activeSpot.door;
        if(d!=null){
            if(d.ajar){
                var p=person.position+Vector3.up;
                var v=d.closed-p;
                if(v.sqrMagnitude<.42f){Say("Сначала отойдите от порога.");return;}
            }
            d.ajar=!d.ajar;BellOnDoor(d);Cue("clunk",.52f);return;
        }
        GiveDirections();PaceMarshal();CowUse(activeSpot.key);UseHome(activeSpot.key);
        UseBusiness(activeSpot.key);
        OtherPlaces(activeSpot.key);
    }
    partial void UseBusiness(string key);
    partial void OtherPlaces(string key);
    void MoveDoors(){
        foreach(var d in doors){
            float target=d.ajar?1:0;
            if(Approximately(d.t,target))continue;
            d.t=MoveTowards(d.t,target,2.08f*dt);
            d.leaf.localRotation=Q(0,d.baseYaw+d.angle*SmoothStep(0,1,d.t));
            d.collision.enabled=d.t<.02f||d.t>.98f;
        }
    }
}
}
