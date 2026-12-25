using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;
using static Soratie.Art;

namespace Soratie {
public partial class Game
{
    Part carb,distributor,starterMotor,alternator,belt,hose,coolant;
    readonly Part[] plugs=new Part[4];
    Transform fan,shroud,outlet,leads;
    float coolantLevel;
    bool CrankPower=>Connected&&!Flat&&starterMotor.Fixed;
    bool Charging=>alternator.Fixed&&belt.Fixed;
    bool Ignition=>distributor.Fixed&&plugs[0].Fixed&&plugs[1].Fixed&&plugs[2].Fixed&&plugs[3].Fixed;
    sealed partial class Part {
        public int size;
        public Quaternion homeRotation=Quaternion.identity;
        public float reach=.355f;
        public float installRadius=.354f;
        public bool plug;
        public Part[] needs=Array.Empty<Part>();
        public string shelf;
        public Part Missing{
            get{foreach(var p in needs)if(!p.Fixed)return p;return null;}
        }
    }
    Part Add(string id,string name,string place,Vector3 home,Vector3 socket,Vector3 center,Vector3 size,int count,float litres=0,string mesh=null){
        var p=new Part{id=id,title=name,place=place,home=home,socket=socket,center=center,maxTurns=count,fluid=litres>0,litres=litres};
        p.model=art.Model(mesh??id,world,home);
        if(mesh!=null)p.model.name=id;
        p.collider=Box(p.model,center,size,Loose);
        p.rb=p.model.gameObject.AddComponent<Rigidbody>();
        p.rb.mass=id=="Wheel"?11:litres>0?4:Clamp(size.magnitude*4,.18f,6);
        p.rb.collisionDetectionMode=CollisionDetectionMode.ContinuousSpeculative;
        p.rb.interpolation=RigidbodyInterpolation.None;
        p.rb.isKinematic=true;p.aim=center;
        parts.Add(p);partLookup.Add(p.collider,p);
        return p;
    }
    void Powertrain(){
        for(int i=0;i<4;i++){
            var p=Add("Plug"+(i+1),"Свеча №"+(i+1),"цилиндр "+(i+1)+" слева на блоке",V(-3.305f,.964f,2.292f+i*.094f),
                      V(-.197f,.752f,1.453f-.149f*i),V(0,.04f,0),V(.047f,.085f,.049f),1,0,"Plug");
            p.plug=true;p.reach=.096f;p.installRadius=.269f;p.size=21;p.aim=V(0,.067f,0);
            plugs[i]=p;
        }
        Vector3 Rack(float z,float height=0)=>V(3.453f,.722f+height,z);
        carb=Add("Carb","Карбюратор","впускной коллектор справа",Rack(1.995f),V(.33f,.574f,1.235f),V(.016f,.071f,0),V(.247f,.149f,.186f),4);
        carb.reach=.197f;carb.size=12;
        distributor=Add("Distributor","Трамблёр и провода","четыре свечи и посадочное гнездо",Rack(1.043f),V(-.341f,.708f,.934f),V(.049f,.078f,.241f),V(.237f,.156f,.619f),2);
        distributor.aim=V(.038f,.12f,.048f);distributor.size=8;distributor.reach=.154f;
        starterMotor=Add("Starter","Стартер","справа у перегородки салона",Rack(.685f,.057f),V(.397f,.593f,.963f),V(0,.036f,0),V(.187f,.181f,.232f),2);
        starterMotor.size=13;starterMotor.reach=.143f;starterMotor.aim=V(0,.101f,-.01f);
        alternator=Add("Alternator","Генератор","кронштейн справа у шкива",Rack(.173f,.101f),V(.252f,.674f,1.493f),V(0,.005f,.021f),V(.211f,.218f,.248f),2);
        alternator.size=13;alternator.reach=.166f;alternator.aim=V(.012f,.09f,.012f);
        belt=Add("Belt","Ремень генератора","три шкива в передней части двигателя",Rack(-.308f,.173f),V(0,.58f,1.607f),V(.019f,0,0),V(.618f,.341f,.048f),1);
        belt.model.localRotation=Q(0,90);
        belt.size=12;belt.reach=.189f;belt.aim=V(.133f,.145f,0);
        hose=Add("Hose","Патрубок радиатора","от корпуса термостата к радиатору",Rack(-.862f,.034f),V(-.19f,.698f,1.524f),V(-.067f,.033f,.087f),V(.206f,.144f,.238f),2);
        hose.size=8;hose.reach=.156f;hose.aim=V(-.105f,.064f,.107f);
        coolant=Add("Coolant","Антифриз","латунная пробка на радиаторе",Rack(-1.177f),V(-.294f,.857f,1.736f),V(0,.165f,0),V(.27f,.352f,.149f),0,5);
        coolant.model.localRotation=Q(0,-90);
        wheel.size=17;wheel.installRadius=.51f;wheel.reach=.431f;
        rad.size=13;rad.installRadius=.62f;rad.reach=.412f;
        battery.size=10;battery.reach=.252f;battery.aim=V(0,.209f,.04f);
        filter.size=10;filter.reach=.224f;filter.aim=V(0,.125f,0);
        filter.needs=new[]{carb};belt.needs=new[]{alternator};
        hose.needs=new[]{rad};coolant.needs=new[]{rad,hose};
        distributor.needs=plugs;
        foreach(var p in parts){
            p.homeRotation=p.model.localRotation;
            p.shelf=p==wheel?"пол":p==petrol?"тумба":p.home.x>0?"стеллаж":p.plug?"лоток":"верстак";
        }
        workStrips[0]=SpotLight(world,V(3.113f,1.093f,1.376f),ColorOf("fff1cc"),.48f,1.89f);
        workStrips[1]=SpotLight(world,V(3.113f,1.093f,-.363f),ColorOf("fff1cc"),.48f,1.73f);
        workStrips[2]=SpotLight(world,V(-3.426f,1.896f,1.096f),ColorOf("ffeecd"),1.96f,2.73f);
        fan=art.Model("Fan",car,V(0,.595f,1.664f));
        shroud=art.Model("Shroud",car,V(0,.595f,1.664f));
        outlet=art.Model("Outlet",car,V(.232f,.536f,1.43f));
        leads=art.Model("Akkukaapeli",car,V(-.496f,.845f,1.286f));
        foreach(int sign in new[]{-1,1})art.Model("Lead",leads,V(.104f*sign,0,0),sign>0?0:180);
        SetLayer(car,Chassis);
        CreateFasteners();OtherWheels();
        FittingsFrame();
    }
    bool CanLift(Part part){
        if(!part.installed)return true;
        if(running){Say("Сначала заглуши двигатель.");return false;}
        foreach(var next in parts){
            if(!next.installed||Array.IndexOf(next.needs,part)<0)continue;
            Say("Мешает другая деталь   /   "+next.title);return false;
        }
        return true;
    }
    void FittingsFrame(){
        if(fan.gameObject.activeSelf!=rad.installed){
            fan.gameObject.SetActive(rad.installed);shroud.gameObject.SetActive(rad.installed);outlet.gameObject.SetActive(rad.installed);
        }
        if(belt.Fixed&&fan.gameObject.activeSelf)fan.Rotate(0,0,rpm*3.1f*dt);
        if(leads.gameObject.activeSelf!=battery.installed)leads.gameObject.SetActive(battery.installed);
        CoolantFrame();
    }
    partial void CoolantFrame();
    void PourInto(Part p){
        bool gas=p==petrol,water=p==coolant;
        float cap=gas?32:water?4.5f:3.5f;
        float amountNow=gas?fuel:water?coolantLevel:oilLevel;
        if(running){Say("Заглуши мотор перед заправкой.");return;}
        if(water&&heat>101){Say("Подожди, пока радиатор остынет.");return;}
        if(p.Missing!=null){Say("Сначала установи и закрепи   /   "+p.Missing.title);return;}
        float flow=gas?4.87f:water?1.954f:1.61f;
        float amount=Min(Min(p.litres,dt*flow),cap-amountNow);
        if(amount<=0){Say(p.litres<=0?"Канистра пуста":"Уже полный",1.2f);return;}
        if(!TiltForPour(p))return;
        p.litres-=amount;
        if(gas)fuel+=amount;
        else if(water)coolantLevel+=amount;
        else oilLevel+=amount;
        if(boltTime<=0){Cue("pour");boltTime=.24f;}
        Say(p.title+"   "+(amountNow+amount).ToString("0.0")+" / "+cap.ToString("0.0")+" л",1);
    }
    sealed partial class Record {public float coolant;public bool auxiliaries;}
    void WritePower(Record r){r.coolant=coolantLevel;r.auxiliaries=true;WriteFasteners(r);SaveDashboard(r);}
    void ReadPower(Record r){
        coolantLevel=r.coolant;
        // A completed car in an older save already had factory-fitted auxiliaries.
        if(!r.auxiliaries&&r.firstFire){
            foreach(var p in parts){
                if(p==lemonade||p.corner>0||p.internalPart||p.fluid||r.parts.Exists(x=>x.id==p.id))continue;
                p.installed=true;p.turns=p.maxTurns;
                p.rb.isKinematic=true;p.collider.enabled=false;
                p.model.SetParent(car,false);p.model.localPosition=p.socket;p.model.localRotation=Quaternion.identity;
            }
            coolantLevel=4.5f;
        }
        ReadFasteners(r);LoadDashboard(r);FittingsFrame();
    }
}
}
