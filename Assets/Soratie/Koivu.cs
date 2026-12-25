using UnityEngine;
using static UnityEngine.Mathf;
using static Soratie.Art;

namespace Soratie {
public partial class Game {
    Transform danceHall,lavaPier,stand,turnBoard;
    Part lemonade;
    Transform[] bottles=new Transform[12];
    Spot orderPoint;
    bool aboard,dispatched;
    int broken,nextDispatch;
    float shakeTime;
    Vector3 onBow=>V(0,.266f,1.167f);
    bool OrderAvailable=>day>=nextDispatch;
    string CrateCount=>"Лимонад   /   "+(12-broken)+" из 12 бутылок";
    int PayLimo=>6*(12-broken);
    partial void PlaceIslandExtras(){
        danceHall=Place("Koivulava",E(488,-201,.19f),90);
        lavaPier=Place("Jetty",V(457.285f,-.775f,-201),90,world,false);
        GravelLot(505,-201,12.9f,12.3f);
        foreach(var s in spots)if(s.key=="orderDesk")orderPoint=s;
        stand=Root("Kuljetus",market,V(1.816f,-.054f,5.186f));
        var wood=art.Mat("945933",1,.71f);
        var yellow=art.Mat("efa421",2,1.73f);
        var spruce=art.Mat("265346",1,.91f);
        for(int i=0;i<3;i++){
            float y=.14f+.28f*i;
            Block(stand,V(0,y,0),V(.71f,.259f,.562f),i==0?wood:spruce);
            for(int j=-1;j<2;j++)Block(stand,V(0,y+.081f*j,.292f),V(.752f,.073f,.041f),i==0?wood:yellow);
            for(int j=-1;j<2;j+=2)Block(stand,V(.33f*j,y,.319f),V(.039f,.249f,.031f),i==0?wood:yellow);
        }
        Block(stand,V(0,.857f,0),V(.828f,.062f,.663f),wood);
        Box(stand,V(0,.447f,0),V(.815f,.893f,.657f));
        foreach(int i in new[]{-1,1})Block(stand,V(i*.276f,1.176f,-.244f),V(.034f,.637f,.056f),wood);
        Block(stand,V(0,1.463f,-.216f),V(.814f,.358f,.03f),spruce);
        turnBoard=Root("Koivulavan tie",world,E(571.04f,-171.76f),-21);
        Block(turnBoard,V(0,1.149f,0),V(.123f,2.296f,.123f),wood,true);
        Block(turnBoard,V(0,2.046f,0),V(3.7f,.616f,.157f),spruce);
        foreach(int s in new[]{-1,1}){
            var stripe=Block(turnBoard,V(-1.571f,2.036f+s*.107f,0),V(.306f,.077f,.168f),art.Mat("f0dfbd"));
            stripe.localRotation=Q(0,0,44*s);
        }
        FurnishDance();
    }
    partial void FurnishDance();
    partial void PopulateAtelier(){
        Imprint(25,stand,V(0,1.463f,-.19f),.786f,.324f,180);
        Imprint(28,danceHall,V(0,3.238f,6.234f),5.524f,.935f,180);
        Imprint(26,danceHall,V(6.021f,2.971f,.711f),.931f,.382f,90);
        Imprint(27,danceHall,V(5.947f,.714f,2.692f),.948f,.396f,90);
        Imprint(28,turnBoard,V(.177f,2.049f,.088f),2.981f,.522f,180);
        Imprint(28,turnBoard,V(.177f,2.049f,-.088f),2.981f,.522f);
        ExtraStamps();
    }
    partial void ExtraStamps();
    partial void FitLuggage(){
        lemonade=Add("LimoCase","Ящик лимонада","Танцзал Koivulava",stand.TransformPoint(V(0,.893f,0)),default,V(0,.122f,0),V(.291f,.244f,.352f),0);
        lemonade.rb.mass=7.32f;
        // Low timber tool box supports the drinks above the offside well.
        Block(car,V(.467f,.448f,-1.636f),V(.316f,.176f,.371f),art.Mat("795437",1,.68f));
        Block(car,V(.467f,.545f,-1.636f),V(.323f,.026f,.375f),art.Mat("ad7641",1,.71f));
        for(int i=0;i<bottles.Length;i++){
            bottles[i]=art.Model("Limu",lemonade.model,V((i%3-1)*.085f,.016f,(i/3-1.5f)*.081f));
            SetLayer(bottles[i],Loose);
        }
        RestoreStand();
    }
    void RefreshCrate(){
        for(int i=0;i<12;i++)bottles[i].gameObject.SetActive((i*7+3)%12>=broken);
    }
    void RestoreStand(){
        var p=lemonade;
        if(hand==p)hand=null;
        dispatched=aboard=p.stowed=p.installed=false;shakeTime=0;broken=0;
        p.model.SetParent(world,false);
        p.rb.isKinematic=true;p.collider.enabled=true;
        p.model.SetPositionAndRotation(p.home,p.homeRotation);
        p.rb.position=p.home;p.rb.rotation=p.homeRotation;
        RefreshCrate();p.model.gameObject.SetActive(OrderAvailable);
    }
    void EmptyCrate(){
        if(lemonade!=null){lemonade.stowed=aboard=false;lemonade.model.SetParent(world,true);}
    }
    void TakeCrate(){
        aboard=false;
        if(dispatched)return;
        dispatched=true;
        Say("Сеппо   «На восточный берег, к Юсси. За каждую целую бутылку дам 6 марок!»",5.15f);
    }
    void BowStow(){
        var p=lemonade;
        if(hand==p)hand=null;
        p.stowed=false;aboard=true;
        p.collider.enabled=false;p.rb.isKinematic=true;
        p.model.SetParent(skiff,false);p.model.localPosition=onBow;p.model.localRotation=Q(0,90);
        p.rb.position=p.model.position;p.rb.rotation=p.model.rotation;
        Cue("clunk",.47f);Say("Ящик закреплён на носу.",2.28f);
    }
    void FinishCrate(){
        if(hand!=lemonade||!dispatched)return;
        int pay=PayLimo;
        cash+=pay;Cue("set",.468f);
        string line=broken==0?"«Все целы! Откуда ты такой взялся?»":broken==12?"«Отдай хоть ящик. Кот в нём спит».":"«Остальное, видимо, уже выпили?»";
        nextDispatch=day+1;RestoreStand();
        Say("Юсси   "+line+"    +"+pay+" mk",5);
        JussiReceipt();
    }
    partial void JussiReceipt();
    void CollisionCrate(float velocity,bool water){
        if(!dispatched||!(water?aboard:lemonade.stowed)||broken>=12||shakeTime>0||velocity<(water?3.38f:4.52f))return;
        int old=broken;
        broken=Min(12,broken+FloorToInt(velocity/(water?2.57f:3.407f)));
        shakeTime=1.68f;RefreshCrate();
        Cue("loose",.735f);BottleCrash();
        Say("Звон стекла!   −"+(broken-old)+"   /   осталось "+(12-broken)+" шт.",3.5f);
    }
    partial void BottleCrash();
    partial void CargoSpot(ref bool found){
        if(!lemonade.stowed)return;
        var at=car.TransformPoint(canRack(lemonade)+V(0,.184f,0));
        if(!OnRay(at,.234f,2.581f,out _))return;
        action=ActionType.Take;targetPart=lemonade;focus=at;
        prompt="[E]   Взять ящик";hint=CrateCount;found=true;
    }
    bool CrateSelect(){
        if(!lemonade.model.gameObject.activeSelf||lemonade.stowed)return false;
        if(hand==lemonade){
            var bow=skiff.TransformPoint(onBow+V(0,.14f,0));
            if(OnRay(orderPoint.Position,1.377f,2.935f,out _)){
                action=ActionType.DeliverBox;focus=orderPoint.Position;
                prompt="[E]   Отдать ящик Юсси";hint=CrateCount+"   •   "+PayLimo+" mk";return true;
            }
            if(OnRay(bow,.725f,3.549f,out _)){
                action=ActionType.LoadBow;focus=bow;
                prompt="[E]   Уложить в лодку";hint=CrateCount;return true;
            }
            prompt=CrateCount;hint="К стойке танцзала на востоке  /  ПКМ   положить";return true;
        }
        if(hand!=null)return false;
        var at=lemonade.model.TransformPoint(lemonade.center);
        if(!OnRay(at,aboard?.319f:.232f,aboard?3.645f:2.455f,out _))return false;
        if(!aboard&&Physics.Linecast(cam.transform.position,at,out var hit,1|(1<<Chassis))&&Vector3.Distance(at,hit.point)>.171f)return false;
        action=ActionType.Take;targetPart=lemonade;focus=at;
        prompt=dispatched?"[E]   Взять ящик":"[E]   Взять заказ на доставку";
        hint=dispatched?CrateCount:"В танцзал на восточном берегу   •   до 72 mk";return true;
    }
    void LavaHint(string key){
        if(key=="bar"){
            prompt="[E]   Холодный лимонад";hint="Буфет   •   4 mk";
        }else if(key=="orderDesk"){
            prompt="[E]   Юсси";
            hint=dispatched?"Ждёт ящик лимонада":OrderAvailable?"Ищет водителя":"Спасибо за помощь";
        }
        DanceHint(key);
    }
    partial void DanceHint(string key);
    void LavaUse(string key){
        if(key=="bar"){
            if(cash<4)Say("Цена вопроса — четыре марки.");
            else{cash-=4;Drink(44,"Ледяной лимонад. Ещё и без очереди.   −4 mk");}
        }else if(key=="orderDesk"){
            Say("Юсси   "+(dispatched?"«Поставь ящик у таблички KUORMA, пожалуйста».":OrderAvailable?"«У входа в магазин стоит жёлтый ящик для нас. Привезёшь?»":"«Давай ещё один завтра. Сегодня народ сам дойдёт».") ,4.8f);
            JussiReceipt();
        }
        DanceUse(key);
    }
    partial void DanceUse(string key);
    void LavaStep(){
        shakeTime=Max(0,shakeTime-dt);
        if(!lemonade.model.gameObject.activeSelf&&OrderAvailable)RestoreStand();
    }
    partial void DancersStep();
    sealed partial class Record{
        public bool limu,bootBox,bowBox;
        public int brokenLimu,nextOrder,prize;
    }
    partial void SaveLoadup(Record r){
        r.prize=awardDay;r.limu=dispatched;r.bootBox=lemonade.stowed;r.bowBox=aboard;
        r.brokenLimu=broken;r.nextOrder=nextDispatch;
    }
    partial void ReadLoadup(Record r){
        glasses=dancing=false;awardDay=r.prize;shakeTime=0;nextDispatch=Max(0,r.nextOrder);
        if(!r.limu){RestoreStand();return;}
        dispatched=true;aboard=lemonade.stowed=false;
        lemonade.model.gameObject.SetActive(true);
        broken=Clamp(r.brokenLimu,0,12);RefreshCrate();
        if(hand==lemonade)return;
        if(r.bootBox)Pack(lemonade);
        else if(r.bowBox)BowStow();
    }
}
}
