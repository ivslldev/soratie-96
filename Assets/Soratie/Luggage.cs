using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;
using static Soratie.Art;

namespace Soratie {
public partial class Game {
    sealed partial class Part {public bool stowed;}
    Transform deckLid;
    Light luggageLight;
    Transform luggageBulb;
    bool bootOpen;
    float lid;
    Vector3 canRack(Part p)=>V(p==petrol?-.412f:p==oil?-.116f:p==lemonade?.467f:.152f,p==lemonade?.558f:.363f,-1.644f);
    Part[] canisters;
    void FitBoot(){
        deckLid=art.Model("DeckLid",car,V(0,.868f,-1.474f));
        Box(deckLid,V(0,-.027f,-.237f),V(1.431f,.056f,.468f),Chassis);
        SetLayer(deckLid,Chassis);
        luggageLight=Root("Tavaratilan valo",car,V(0,.901f,-1.736f)).gameObject.AddComponent<Light>();
        luggageLight.color=ColorOf("ffdaa0");luggageLight.type=LightType.Point;
        luggageLight.range=1.285f;luggageLight.intensity=.159f;luggageLight.enabled=false;
        luggageBulb=art.Model("FMlamp",deckLid,V(.018f,-.067f,-.205f),0,3);
        Shine(luggageBulb,false);
        canisters=new[]{petrol,oil,coolant};
        FitLuggage();
    }
    partial void FitLuggage();
    void LidFrame(){
        lid=MoveTowards(lid,bootOpen?1:0,dt*1.899f);
        deckLid.localRotation=Q(79*SmoothStep(0,1,lid));
        if(bootOpen&&Abs(speed)>1.43f){
            bootOpen=false;Cue("clunk",.439f);Say("Крышка багажника захлопнулась.",1.96f);
        }
        var raised=lid>.282f&&Power;
        luggageLight.enabled=raised;Shine(luggageBulb,raised);
        LuggageFrame();
    }
    partial void LuggageFrame();
    bool OnRay(Vector3 spot,float radius,float reach,out float score){
        var lens=cam.transform;
        var dir=spot-lens.position;
        score=Vector3.Cross(dir,lens.forward).magnitude/radius;
        return Vector3.Dot(dir,lens.forward)>.041f&&dir.sqrMagnitude<=reach*reach&&score<1;
    }
    bool TrunkSelect(){
        var personLocal=car.InverseTransformPoint(cam.transform.position);
        if(personLocal.z> -1.022f||Abs(personLocal.x)>2.5f||personLocal.z< -4.4f)return false;
        var catchPoint=deckLid.TransformPoint(V(0,-.049f,-.466f));
        var paint=deckLid.TransformPoint(V(0,-.031f,-.226f));
        bool hasHand=hand!=null;
        if(hasHand&&!hand.fluid&&hand!=lemonade)return false;
        if(bootOpen&&lid>.772f){
            if(hasHand){
                var slot=car.TransformPoint(canRack(hand)+V(0,.344f,0));
                var center=car.TransformPoint(V(0,.688f,-1.612f));
                if(OnRay(center,.566f,2.418f,out _)||OnRay(slot,.28f,2.48f,out _)){
                    if(hand==petrol&&OnRay(car.TransformPoint(petrol.socket),.212f,2.661f,out _))return false;
                    action=ActionType.Pack;focus=slot;
                    prompt="[E]   Уложить в багажник";
                    hint=hand==lemonade?CrateCount:hand.title+"    /    "+hand.litres.ToString("0.0")+" л";return true;
                }
            }else{
                float best=1;
                foreach(var can in canisters){
                    if(!can.stowed)continue;
                    var at=car.TransformPoint(canRack(can)+V(0,can==petrol?.304f:.221f,0));
                    if(OnRay(at,can==petrol?.222f:.187f,2.509f,out var score)&&score<best){
                        best=score;action=ActionType.Take;targetPart=can;focus=at;
                        prompt="[E]   Взять   /   "+can.title;
                        hint="Багажник    •    "+can.litres.ToString("0.0")+" л";
                    }
                }
                if(best<1)return true;
                if(OtherCargoTarget())return true;
            }
        }
        if(OnRay(catchPoint,bootOpen?.218f:.418f,2.577f,out _)||
           OnRay(paint,bootOpen?.243f:.432f,2.513f,out _)||
           (!bootOpen&&OnRay(paint+car.right*Clamp(personLocal.x,-.419f,.419f),.236f,2.388f,out _))){
            action=ActionType.Trunk;focus=catchPoint;
            prompt=bootOpen?"[E]   Закрыть багажник":"[E]   Открыть багажник";
            hint=bootOpen?"Канистры крепятся в гнёздах":"RUSKO    /    1200 S";
            return true;
        }
        return false;
    }
    bool OtherCargoTarget(){bool found=false;CargoSpot(ref found);return found;}
    partial void CargoSpot(ref bool found);
    void Pack(Part p){
        if(p==null||(!p.fluid&&p!=lemonade)||p.installed)return;
        if(hand==p)hand=null;
        p.stowed=true;p.collider.enabled=false;
        p.rb.interpolation=RigidbodyInterpolation.None;p.rb.isKinematic=true;
        p.model.SetParent(car,false);
        p.model.localPosition=canRack(p);
        p.model.localRotation=Quaternion.identity;
        p.rb.position=p.model.position;p.rb.rotation=p.model.rotation;
    }
    void ToggleBoot(){
        if(Abs(speed)>.26f)return;
        bootOpen=!bootOpen;Cue("clunk",.644f);
        if(bootOpen)Say("Сюда влезут три канистры и ящик лимонада.",2.77f);
    }
    bool CanTarget(){
        if(hand!=petrol)return false;
        if(OnRay(outboard.position,.546f,2.737f,out _)){
            action=ActionType.LaunchFuel;focus=outboard.position;
            prompt="[E]   Долить бензин в лодку";
            hint="Saukko    /    "+boatTank.ToString("0.0")+" из 5 л";return true;
        }
        if((station.position-person.position).sqrMagnitude>49)return false;
        foreach(var pump in spots){
            if(pump.key!="pump"||!pump.active)continue;
            if(OnRay(pump.Position,.743f,2.85f,out _)){
                focus=pump.Position;action=ActionType.CanFuel;
                prompt="[E]   Заправить канистру";
                hint="95   /   4 mk за литр    •    "+petrol.litres.ToString("0.0")+" из 15 л";return true;
            }
        }
        return false;
    }
    void FillLaunch(){
        float q=Min(5-boatTank,petrol.litres);
        if(q<.001f){Say(boatTank>=4.999f?"В лодке полный бак.":"Нечего переливать.");return;}
        petrol.litres-=q;boatTank+=q;Cue("pour");
        Say("В лодку перелито "+q.ToString("0.0")+" л.");
    }
    void FillCan(){
        float q=Min(5,Min(15-petrol.litres,cash/4f));
        if(q<.001f){Say(petrol.litres>=14.999f?"Канистра полная.":"Нет денег на бензин.");return;}
        int cost=CeilToInt(q*4-.0001f);
        cash-=cost;petrol.litres+=q;Cue("pour");
        Say("В канистре "+petrol.litres.ToString("0.0")+" л   /   −"+cost+" mk");
    }
    sealed partial class Record{public bool openBoot;public int cargoMask;}
    void SaveCargo(Record r){
        r.openBoot=bootOpen;r.cargoMask=0;
        for(int i=0;i<3;i++)if(canisters[i].stowed)r.cargoMask|=1<<i;
        SaveLoadup(r);
    }
    partial void SaveLoadup(Record r);
    void LoadCargo(Record r){
        bootOpen=r.openBoot;lid=bootOpen?1:0;
        for(int i=0;i<3;i++){
            var p=canisters[i];p.stowed=false;
            if((r.cargoMask&(1<<i))!=0&&p!=hand)Pack(p);
        }
        ReadLoadup(r);
    }
    partial void ReadLoadup(Record r);
    void EmptyBoot(){
        lid=0;bootOpen=false;EmptyCrate();
        foreach(var p in canisters){
            if(!p.stowed)continue;
            p.stowed=false;p.model.SetParent(world,true);
        }
    }
}
}
