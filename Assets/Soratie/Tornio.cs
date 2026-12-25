using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using static Soratie.Art;
using static UnityEngine.Mathf;
namespace Soratie {
public partial class Game {
    const float crankHeight=.497f,borePitch=.149f,crankThrow=.03485f,rodLength=.0916f;
    readonly List<Part> motorKit=new();
    readonly Part[] pistons=new Part[4];
    sealed partial class Part {
        public bool internalPart;
        public string fitting;
        public bool snapFit=>internalPart&&maxTurns==0;
        public bool span=>internalPart&&collider.size.z>.393f;
    }
    Part mainShaft,liners,seal,head,camshaft,rockers,chain,camLid,intake,headers,oilSpin;
    Transform engineBench,sheave,crankshaft;
    readonly Transform[] rods=new Transform[4];
    bool overhaul;
    float shaftAngle;
    Light standLamp;
    int kitBolts;
    bool BlockDone {
        get{foreach(var p in motorKit)if(!p.Fixed)return false;return true;}
    }
    string TornioFault(){
        foreach(var p in motorKit){
            if(!p.Fixed)return "Мотор разобран. Проверь деталь   /   "+p.title;
        }
        return "";
    }
    void BuildTornio(){
        art.Model("Sump",car,V(0,.406f,1.235f));
        sheave=art.Model("CrankSheave",car,V(0,.497f,1.595f));
        engineBench=Place("Pukki",V(2.402f,0,5.204f));
        standLamp=SpotLight(engineBench,V(-.231f,1.984f,-.331f),ColorOf("ffedc1"),1.12f,2.96f);
        engineBench.gameObject.SetActive(false);
        Part Core(string key,string label,string detail,Vector3 home,Vector3 socket,Vector3 centre,Vector3 size,int socketMm,float reach,string mesh=null){
            var p=Add(key,label,"Двигатель   •   "+label,home,socket,centre,size,0,0,mesh);
            p.reach=reach;p.installRadius=Max(.209f,reach);p.fitting=detail;
            p.size=socketMm;p.shelf="у ворот";p.internalPart=true;
            p.homeRotation=p.span?Q(0,90):Quaternion.identity;
            motorKit.Add(p);return p;
        }
        Vector3 up=Vector3.up;
        mainShaft=Core("Crank","Коленвал","Уложи в пять опор картера.|Затяни крышки коренных подшипников.",
            V(1.684f,1.001f,4.612f),V(0,.497f,1.235f),V(0,0,.021f),V(.129f,.124f,.699f),17,.308f,"MainCaps");
        crankshaft=art.Model("Crank",mainShaft.model,default);
        for(int j=0;j<5;j++)foreach(int s in new[]{-1,1})
            F(mainShaft,V(.048f*s,.024f,(2-j)*borePitch),up);
        mainShaft.aim=V(0,.035f,0);
        liners=Core("Liners","Блок цилиндров","На коленвал, открытой стороной вверх.|После четырёх болтов вставь поршни.",
            V(1.684f,.924f,4.936f),V(0,.509f,1.235f),V(0,.072f,0),V(.327f,.145f,.609f),17,.353f);
        liners.needs=new[]{mainShaft};liners.aim=V(0,.146f,0);
        foreach(int s in new[]{-1,1})foreach(int b in new[]{-1,1})F(liners,V(s*.141f,.146f,b*.275f),up);
        for(int i=0;i<4;i++){
            var p=Core("Piston"+(i+1),"Поршень №"+(i+1),"Цилиндры считаются от радиатора.|Нажми E, чтобы посадить шатун на шейку.",
                V(1.442f+.151f*i,1.038f,5.716f),V(0,crankHeight+rodLength+(i==0||i==3?crankThrow:-crankThrow),1.235f+(1.5f-i)*borePitch),
                V(0,-.041f,0),V(.076f,.139f,.076f),0,.078f,"Piston");
            p.aim=V(0,.019f,0);p.installRadius=.112f;p.needs=new[]{liners};
            rods[i]=art.Model("Conrod",p.model,default);pistons[i]=p;
        }
        seal=Core("HeadSeal","Прокладка ГБЦ","Тонкая пластина с четырьмя отверстиями.|Установи на блок поверх поршней.",
            V(2.44f,.921f,5.336f),V(0,.6532f,1.235f),V(0,.004f,0),V(.317f,.024f,.598f),0,.219f);
        seal.needs=pistons;
        head=Core("CylinderHead","Головка блока","Положи головку на прокладку.|Болты затягивай от середины к краям.",
            V(2.432f,.925f,4.818f),V(0,.6565f,1.235f),V(0,.057f,0),V(.451f,.126f,.623f),17,.319f);
        head.aim=V(0,.101f,0);head.needs=new[]{seal};
        foreach(int i in new[]{0,1,-1,2,-2})foreach(int s in new[]{1,-1})
            F(head,V(s*.115f,.088f,i*.944f*borePitch),up);
        camshaft=Core("Camshaft","Распредвал","Тонкий стальной вал с кулачками.|Встаёт на головку блока.",
            V(1.676f,.942f,5.243f),V(0,.753f,1.235f),V(0,.005f,0),V(.069f,.05f,.649f),12,.214f);
        camshaft.needs=new[]{head};camshaft.aim=V(0,.023f,0);
        foreach(int j in new[]{0,1,-1,2,-2})F(camshaft,V(0,.029f,j*borePitch),up);
        rockers=Core("RockerBar","Оси коромысел","Рамка с восемью коромыслами.|Затяни четыре болта на концах осей.",
            V(1.676f,.94f,5.435f),V(0,.774f,1.235f),V(0,.003f,0),V(.172f,.041f,.586f),10,.244f);
        rockers.needs=new[]{camshaft};
        foreach(int s in new[]{-1,1})foreach(int k in new[]{-1,1})F(rockers,V(s*.054f,.012f,k*.265f),up);
        chain=Core("CamChain","Цепь ГРМ","Звёздочки с цепью между ними.|За передним шкивом. Болты смотрят вперёд.",
            V(3.313f,.947f,5.185f),V(0,.497f,1.549f),V(0,.134f,0),V(.154f,.358f,.046f),12,.172f);
        chain.homeRotation=Q(90);chain.needs=new[]{mainShaft,camshaft};chain.aim=V(0,.146f,.019f);
        foreach(int s in new[]{-1,1})F(chain,V(.066f*s,.116f,.021f),Vector3.forward);
        camLid=Core("RockerLid","Клапанная крышка","Красная крышка с маслозаливной пробкой.|Затяни восемь гаек по периметру.",
            V(3.15f,.926f,4.815f),V(0,.735f,1.235f),V(0,.061f,.017f),V(.336f,.119f,.646f),10,.265f);
        camLid.needs=new[]{rockers,chain};camLid.aim=V(0,.085f,0);
        foreach(float k in new[]{.5f,-.5f,1.5f,-1.5f})foreach(int s in new[]{1,-1})
            F(camLid,V(s*.143f,.046f,k*borePitch),up);
        intake=Core("Intake","Впускной коллектор","Серый коллектор. Встань справа.|Здесь потом крепится карбюратор.",
            V(2.433f,1.117f,5.774f),V(.224f,.689f,1.235f),V(.091f,-.084f,0),V(.21f,.233f,.579f),13,.216f);
        intake.needs=new[]{head};intake.aim=V(.097f,-.038f,0);
        headers=Core("Exhaust","Выпускной коллектор","Четыре ржавые трубы с фланцем.|Слева на головке, со стороны свечей.",
            V(3.112f,1.177f,5.641f),V(-.224f,.689f,1.235f),V(-.046f,-.091f,0),V(.126f,.28f,.568f),13,.21f);
        headers.needs=new[]{head};headers.aim=V(-.066f,-.043f,0);
        for(int i=0;i<4;i++){
            float z=(1.5f-i)*borePitch+.041f;
            F(intake,V(.009f,.04f,z),up);F(headers,V(-.013f,.04f,z),up);
        }
        oilSpin=Core("OilSpin","Масляный фильтр","Синий цилиндр на резьбе.|Установи слева у переднего шкива.",
            V(2.945f,.966f,5.296f),V(-.235f,.546f,1.451f),V(-.052f,0,0),V(.114f,.086f,.086f),17,.119f);
        oilSpin.needs=new[]{liners};F(oilSpin,V(-.109f,0,0),Vector3.left);
        foreach(var p in motorKit){
            p.maxTurns=p.nuts.Count;kitBolts+=p.maxTurns;SetLayer(p.model,Loose);FactoryFit(p);
        }
        foreach(var plug in plugs)plug.needs=new[]{head};
        starterMotor.needs=new[]{liners};alternator.needs=new[]{liners};carb.needs=new[]{intake};
        oil.needs=new[]{camLid,oilSpin};
        belt.needs=new[]{alternator,chain};
    }
    void FactoryFit(Part p){
        p.installed=true;p.turns=p.maxTurns;p.tightBits=(1<<p.maxTurns)-1;
        p.collider.enabled=false;p.rb.isKinematic=true;
        p.model.SetParent(car,false);p.model.localPosition=p.socket;p.model.localRotation=Quaternion.identity;
        p.rb.position=p.model.position;p.rb.rotation=p.model.rotation;
        PoseNuts(p,true);
    }
    bool Accessible(Part p){
        if(!overhaul)return false;
        if(!p.Fixed)return true;
        foreach(var other in parts)
            if(other.installed&&System.Array.IndexOf(other.needs,p)>=0)return false;
        return true;
    }
    float leaning;
    // Preserve the point under the reticle as the player raises their shoulders.
    void LeanOverWing(){
        var eye=cam.transform;
        Vector3 a=car.InverseTransformPoint(eye.position),f=car.InverseTransformDirection(eye.forward);
        if(a.y<1.08f||bonnet<.683f||Abs(a.x)<.842f||Abs(a.x)>2.41f||a.z<.235f||a.z>2.789f||f.y>-.129f){
            leaning=0;return;
        }
        float height=.706f;
        if(hand!=null&&(hand.internalPart||hand.plug))height=hand.socket.y+hand.aim.y;
        float t=(height-a.y)/f.y;
        Vector3 aim=a+f*t;
        float lean=Held(Key.LeftAlt)&&!reducedMotion?
            Mix(1.162f,.786f,Abs(aim.x))*Mix(.529f,.892f,aim.z)*Mix(2.293f,1.921f,aim.z):0;
        leaning=Lerp(leaning,lean,1-Exp(-dt*9.34f));
        if(leaning<.001f)return;
        var move=V(-Mathf.Sign(a.x)*Min(Abs(a.x)-.742f,.409f),.196f,0);
        var pos=car.TransformPoint(a+move*leaning);
        eye.SetPositionAndRotation(pos,Quaternion.LookRotation(car.TransformPoint(aim)-pos));
    }
    void AnimateTornio(){
        if(!sheave)return;
        if(sheave.gameObject.activeSelf!=mainShaft.installed)sheave.gameObject.SetActive(mainShaft.installed);
        if(!mainShaft.installed){crankshaft.localRotation=Quaternion.identity;return;}
        shaftAngle=Repeat(shaftAngle+dt*6*(running?rpm:starting&&CrankPower?216:0),360);
        sheave.localRotation=crankshaft.localRotation=Q(0,0,shaftAngle);
        float a=shaftAngle*Deg2Rad;
        for(int i=0;i<4;i++){
            var piston=pistons[i];
            if(!piston.installed){rods[i].localRotation=Quaternion.identity;continue;}
            float s=i==0||i==3?1:-1;
            float x=-s*crankThrow*Sin(a),h=crankHeight+s*crankThrow*Cos(a)+Sqrt(rodLength*rodLength-x*x);
            piston.model.localPosition=V(0,h,piston.socket.z);
            rods[i].localRotation=Q(0,0,Asin(x/rodLength)*Rad2Deg);
        }
    }
    sealed partial class Record{public bool overhaul;}
    void LoadCore(Record r){
        overhaul=r.overhaul;engineBench.gameObject.SetActive(overhaul);
        shaftAngle=0;
        foreach(var p in motorKit)if(!r.parts.Exists(q=>q.id==p.id))FactoryFit(p);
    }
}
}
