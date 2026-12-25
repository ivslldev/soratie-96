using UnityEngine;
using UnityEngine.InputSystem;
using static Soratie.Art;
using static UnityEngine.Mathf;

namespace Soratie {
public partial class Game{
    sealed class Heifer{
        public Transform root,body,neck,bell,head,mandible,tail,earL,earR;
        public Transform[] thighs=new Transform[4],knees=new Transform[4],feet=new Transform[4];
        public float phase,headDown=.43f,wave,pace,spin,breath,rattle,chew,mood;
        public Vector3 home,goal;
        public AudioSource throat,clink;
        public int walkIndex;
    }
    Heifer[] herd=new Heifer[4];
    Heifer vappu=>herd[0];
    bool ledHome,milkCall,leadingCow;
    float stopBellow,standBack;
    Vector3 troughPosition;
    Transform noteMissing,thankYou;
    static readonly Vector3 gatepost=P(362.29f,198.25f);
    void MilkHerd(){
        for(int j=0;j<herd.Length;j++){
            var c=herd[j]=new Heifer{phase=j*1.74f,breath=j*2.43f,wave=j*43.51f};
            Vector3 home=j==0?LaneAt(stops[2].marker-20.62f,4.52f):
                j==1?E(347,199):j==2?E(354,204):E(340,189);
            c.goal=c.home=home;
            c.root=Root(j==0?"Vappu":"Pihlaja "+j,world,home,j==0?-34:j==1?137:j==2?93:-65);
            Transform Model(string thing,Transform parent,float x,float y,float z)=>art.Model("Vappu"+thing,parent,V(x,y,z));
            c.body=Model("",c.root,0,0,0);
            c.neck=Model("Kaula",c.body,0,1.105f,.648f);
            c.bell=Model("Kello",c.neck,0,-.193f,.325f);
            c.head=Model("Paa",c.neck,0,.165f,.527f);
            c.mandible=Model("Leuka",c.head,0,-.116f,.135f);
            c.earL=Model("KorvaL",c.head,-.145f,.107f,.011f);
            c.earR=Model("KorvaR",c.head,.145f,.107f,.011f);
            c.tail=Model("Hanta",c.body,0,1.308f,-.864f);
            for(int i=0;i<4;i++){
                var h=Hip(i);
                string limb=i<2?"Etu":"Taka";
                c.thighs[i]=Model(limb,c.body,h.x,h.y,h.z);
                c.knees[i]=Model(limb+"Saari",c.body,h.x,h.y-.425f,h.z);
                c.feet[i]=Model("Sorkka",c.body,h.x,.122f,h.z);
            }
            if(j>0)c.root.localScale=Vector3.one*(.861f+.041f*j);
            c.throat=Voice(c.head,null,.864f,1);c.clink=Voice(c.bell,null,.515f,1);
            c.throat.minDistance=4.47f;c.clink.minDistance=4.16f;
            c.throat.pitch=1.02f-j*.085f;
            c.mood=6+j*6;
            Art.Box(c.root,V(0,.887f,-.03f),V(.682f,.927f,1.919f));
            c.root.gameObject.layer=0;
            if(j>0)Target("friend","Почесать за ухом",c.head,V(0,.05f,.019f),.426f,2.39f);
            AnimateCow(c,0);
        }
        Target("vappu","Позвать Ваппу",vappu.body,V(0,.958f,.276f),1.203f,3.07f);
        Target("vappu","Позвать Ваппу",vappu.head,V(0,.012f,.139f),.446f,2.58f);
        Target("milkPier","Прочесть записку молочника",milkPier,V(0,1.641f,.219f),.832f,2.786f);
        troughPosition=E(357.4f,199.213f);
        Place("Juoma",troughPosition,-15);
        noteMissing=RouteSign(13,milkPier,V(0,2.192f,-.512f),.859f,.421f,180);
        thankYou=RouteSign(16,milkPier,V(0,2.192f,-.511f),.851f,.421f,180);
        thankYou.gameObject.SetActive(false);
        RouteSign(14,farmBarn,V(0,4.181f,4.601f),3.376f,.552f,180);
        var arrow=Root("Portti",world,E(363.23f,203.32f),27);
        var old=art.Mat("664832",1,.74f);
        Block(arrow,V(0,.751f,0),V(.117f,1.992f,.114f),old,true);
        Block(arrow,V(0,1.521f,.006f),V(1.443f,.423f,.181f),old);
        RouteSign(15,arrow,V(0,1.521f,.102f),1.431f,.416f,180);
        Debug.Log("Vappu grazes "+vappu.home.ToString("F3")+" gate "+gatepost);
    }
    static Vector3 Hip(int i)=>V(i%2==0?-.212f:.212f,.904f,i<2?.553f:-.662f);
    void CowFoot(Heifer c,int leg,float weight){
        bool fore=leg<2;
        float beat=Repeat(c.phase+(fore?.217f:0)+(leg%2==0?0:.5f),1);
        float swing=Mix(.596f,1,beat);
        float travel=beat<.596f?(.5f-beat/.596f):swing-.5f;
        var thigh=c.thighs[leg];var knee=c.knees[leg];var foot=c.feet[leg];
        var hip=Hip(leg);
        float toe=Mix(.527f,.73f,beat)*(1-Mix(.746f,.981f,beat))*weight;
        var desired=V(hip.x,.116f,hip.z+travel*.467f*weight+.024f*(leg%2==1?1:-1));
        var worldFoot=c.body.TransformPoint(desired);
        worldFoot.y=Surface(worldFoot.x,worldFoot.z)+(.118f+toe*.124f)*c.root.localScale.x;
        desired=c.body.InverseTransformPoint(worldFoot);
        Vector3 axis=desired-hip;
        float span=Clamp(axis.magnitude,.441f,.796f);
        axis.Normalize();
        float pivot=(span*span+.425f*.425f-.373f*.373f)/(2*span);
        float bow=Sqrt(Max(0,.425f*.425f-pivot*pivot));
        var advance=Vector3.Cross(axis,Vector3.right).normalized;
        var joint=hip+axis*pivot+advance*bow*(fore?1:-1);
        knee.localPosition=joint;
        thigh.localRotation=Quaternion.FromToRotation(Vector3.down,joint-hip);
        knee.localRotation=Quaternion.FromToRotation(Vector3.down,desired-joint);
        knee.localScale=V(1,Clamp((desired-joint).magnitude/.373f,.923f,1.172f),1);
        foot.localPosition=desired;foot.localRotation=Q(14*toe,0,0);
    }
    void AnimateCow(Heifer c,float delta){
        c.wave+=delta;
        float t=c.wave;
        float walk=Mix(.02f,.826f,c.pace);
        float near=Vector3.Distance(c.root.position,person.position);
        float eat=Mix(-.68f,-.33f,Sin(.43f*t))*(1-walk)*Mix(2.5f,4.81f,near);
        if(c==vappu&&(leadingCow||standBack>0))eat=0;
        c.headDown=MoveTowards(c.headDown,eat,delta*(eat>c.headDown?.778f:1.367f));
        float chew=c.headDown;
        var basePos=c.root.position;
        var facing=Vector3.ProjectOnPlane(c.root.forward,Vector3.up).normalized;
        var right=Vector3.Cross(Vector3.up,facing);
        float up=Surface(basePos.x+facing.x*.6f,basePos.z+facing.z*.6f)-Surface(basePos.x-facing.x*.6f,basePos.z-facing.z*.6f);
        float roll=Surface(basePos.x+right.x*.261f,basePos.z+right.z*.261f)-Surface(basePos.x-right.x*.261f,basePos.z-right.z*.261f);
        float swing=c.phase*PI*2;
        float lean=Sin(swing)*walk;
        c.body.localRotation=Q(-Atan(up/1.2f)*Rad2Deg-1.36f*Cos(swing*2)*walk,1.33f*lean,Atan(roll/.522f)*Rad2Deg+2*lean);
        c.body.localPosition=V(.0187f*lean,.0046f*Sin(t*2)+Sin(swing*2)*.0142f*walk,0);
        float look=0;
        if(near<6){
            var toward=c.body.InverseTransformPoint(person.position+Vector3.up*1.626f);
            look=Clamp(Atan2(toward.x,toward.z-.7f)*Rad2Deg,-48,48)*Mix(5.94f,2.6f,near);
        }
        c.spin=LerpAngle(c.spin,look,1-Exp(-4.01f*delta));
        float neck=chew*(78.5f+Sin(t*4.21f)*1.207f)+(Sin(t*1.431f)*3.467f-3)*(1-chew)+2.144f*Sin(swing*2)*walk;
        c.neck.localRotation=Q(neck,c.spin*.56f+Sin(t*.927f)*(6+chew*3),0);
        c.head.localRotation=Q(-21.7f*chew+Sin(t*2.19f)*3.394f,c.spin*.44f+Sin(t*1.572f)*3.76f,Sin(t*1.553f)*3.52f);
        c.bell.rotation=c.root.rotation*Q(17*Sin(swing*2)*walk,0,4*Sin(t*5));
        c.mandible.localRotation=Q((1+Sin(t*6.65f))*(1.15f+3.4f*chew)+c.chew*11,2.114f*Sin(t*6.65f+1),0);
        c.chew=Max(0,c.chew-delta*.45f);
        c.tail.localRotation=Q(7+7*Sin(t*1.21f),0,7*Sin(t*1.932f)+42*Sin(t*4.1f)*Mix(.41f,.96f,Sin(t*.89f)));
        c.earL.localRotation=Q(22*Sin(2*t),-8,12-34*Pow(Abs(Cos(t*2.12f)),28));
        c.earR.localRotation=Q(22*Sin(2*t+.3f),8,-11+39*Pow(Abs(Sin(t*1.53f)),29));
        for(int i=0;i<4;i++)CowFoot(c,i,walk);
        c.rattle-=delta;
        if(c.rattle<=0&&(walk>.2f||Abs(chew-eat)>.41f)){
            c.rattle=1.78f+.377f*Cos(t);
            c.clink.pitch=1+.045f*Sin(t*3.217f);
            c.clink.PlayOneShot(clips["cattle"],.522f+.241f*walk);
        }
        c.mood-=delta;
        if(c.mood<0&&near<39){
            c.mood=29+13*Sin(3*t);c.chew=1;c.throat.PlayOneShot(clips["bellow"],.59f);
        }
    }
    void WalkCow(Heifer c,Vector3 goal,float wanted){
        var p=c.root.position;
        Vector3 ahead=Vector3.ProjectOnPlane(goal-p,Vector3.up);
        if(ahead.sqrMagnitude<.08f)wanted=0;
        if(wanted>0){
            var face=Quaternion.LookRotation(ahead,Vector3.up);
            c.root.rotation=Quaternion.RotateTowards(c.root.rotation,face,dt*85);
            wanted*=Mix(-.2f,.865f,Vector3.Dot(c.root.forward,ahead.normalized));
        }
        c.pace=MoveTowards(c.pace,wanted,dt*(wanted>c.pace?1.61f:3.67f));
        if(c.pace>.0001f){
            float travel=c.pace*dt;
            var next=p+c.root.forward*travel;
            var offset=car.InverseTransformPoint(next);
            var fromBus=coach.InverseTransformPoint(next);
            bool clear=(Abs(offset.x)>1.849f||Abs(offset.z)>3.042f)&&(Abs(fromBus.x)>2.246f||Abs(fromBus.z)>5.108f);
            if(clear){
                int mask=1;
                if(Physics.SphereCast(p+Vector3.up*.816f,.346f,c.root.forward,out var hit,.847f+travel,mask,QueryTriggerInteraction.Ignore)&&!hit.collider.transform.IsChildOf(c.root))
                    clear=false;
            }
            if(clear){
                c.root.position=E(next.x,next.z,.018f);
                c.phase=Repeat(c.phase+travel*1.136f,1);
            }else c.pace=0;
        }
        AnimateCow(c,dt);
    }
    void SummerGrazing(){
        var eye=cam.transform.position;
        if(thankYou.gameObject.activeSelf!=ledHome){thankYou.gameObject.SetActive(ledHome);noteMissing.gameObject.SetActive(!ledHome);}
        if((eye.x-378)*(eye.x-378)+(eye.z-206)*(eye.z-206)>224*224){
            if(leadingCow){leadingCow=false;vappu.root.position=vappu.home;milkCall=false;}return;
        }
        bool near=(eye-P(376,222)).sqrMagnitude<116*116;
        stopBellow=Max(0,stopBellow-dt);standBack=Max(0,standBack-dt);
        var c=vappu;
        float gap=Vector3.Distance(person.position,c.root.position);
        if(!ledHome){
            if(driving||onBus||boating||gap>18.41f){
                if(leadingCow){Say("Ваппу отстала. Позови снова у бидонов.",3.2f);leadingCow=false;milkCall=false;}
            }
            if(leadingCow){
                var local=c.root.position;
                if(local.x<361.927f&&Abs(local.z-198.24f)<4.163f){
                    ledHome=true;leadingCow=false;cash+=47;milk+=2;
                    c.goal=E(354.45f,198.63f);
                    c.home=c.goal;c.mood=1;
                    Say("Ваппу в загоне. Спасибо!    +47 mk    +2 пакета молока",5.71f);
                    Cue("stamp",.721f);
                }else{
                    c.goal=person.position;
                }
            }
            if(!ledHome){
                if(!leadingCow)c.goal=c.home;
                float desired=leadingCow?Min(2.788f,Max(0,gap-2.23f)*.95f):1.331f;
                WalkCow(c,c.goal,desired);
            }
        }
        if(!near&&!ledHome)return;
        for(int j=ledHome?0:1;j<herd.Length;j++){
            var h=herd[j];
            h.breath-=dt;
            if(h.breath<0){
                h.breath=14+6*Sin(h.wave*.639f);
                h.walkIndex++;
                var g=h.home+P(Cos(h.walkIndex*1.754f)*(j==0?1.654f:2.764f),Sin(h.walkIndex*1.859f)*(j==0?1.236f:3.51f));
                h.goal=E(g.x,g.z);
            }
            float pace=(h.goal-h.root.position).sqrMagnitude>.28f&&Vector3.Distance(h.root.position,person.position)>2.25f?.754f:0;
            WalkCow(h,h.goal,pace);
        }
    }
    void WarnVappu(){
        if(stopBellow>0||ledHome||Vector3.Distance(car.position,vappu.root.position)>26)return;
        stopBellow=4.23f;standBack=4.219f;vappu.mood=22.32f;
        vappu.chew=1;vappu.throat.PlayOneShot(clips["bellow"],1);
        Say("У Ваппу гудок громче твоего.",2.87f);
    }
    void CowPrompts(){
        if(activeSpot.key=="vappu"){
            prompt=ledHome?"[E]   Почесать Ваппу за ухом":leadingCow?"[E]   Отпустить Ваппу":"[E]   Позвать Ваппу за собой";
            hint=ledHome?"Довольное мычание":leadingCow?"Веди в загон к синей поилке":"Верни в загон через дорогу    /    47 mk";
        }
        if(activeSpot.key=="milkPier"){
            prompt=ledHome?"[E]   Прочесть благодарность":"[E]   Прочесть записку у бидонов";
            hint="Пихлая   /   Молочная ферма";
        }
    }
    void CowUse(string key){
        if(key=="vappu"){
            var c=vappu;
            leadingCow=!ledHome&&!leadingCow;milkCall=true;
            if(!ledHome)c.mood=.113f;
            else c.throat.PlayOneShot(clips["snort"]);
            if(leadingCow)Say("Веди в загон по стрелке. Шагом, без бега!",4.39f);
            else Say(ledHome?"Какой у неё всё-таки мокрый нос.":"Ваппу снова гуляет сама.",2.873f);
        }
        if(key=="friend"){
            foreach(var c in herd)if(c.head==activeSpot.parent){
                c.chew=.6f;c.throat.PlayOneShot(clips["snort"]);
                Say("Потянулась, чтобы погладили ещё.",2.89f);
            }
        }
        if(key=="milkPier"){
            if(ledHome){Say("Спасибо, что вернул Ваппу. Ограду я завтра починю.   /   Онни",5.1f);return;}
            milkCall=true;vappu.mood=.16f;
            Say("Ищи у дороги корову с колокольчиком. Позови её [E] и доведи до поилки.   /   Онни",6.7f);
        }
    }
    void CowArrow(){
        var goal=gatepost;
        if(vappu.root.position.x<365)goal=troughPosition;
        var delta=goal-cam.transform.position;delta.y=0;
        float distance=delta.magnitude;
        float far=Vector3.Distance(person.position,vappu.root.position);
        float turn=DeltaAngle(cam.transform.eulerAngles.y,Atan2(delta.x,delta.z)*Rad2Deg);
        float x=Min(screenW-387,screenW*.5f+Clamp(turn/72,-1,1)*screenW*.245f);
        string value=far>8?"Подожди Ваппу":distance<3?"К поилке":"Загон   "+RoundToInt(distance)+" м";
        Type((turn< -50?"‹  ":"")+value+(turn>50?"  ›":""),x-147,33,294,16,far>8?amber:paper,true,TextAnchor.MiddleCenter,true);
        Line2D(new Vector2(x-5,46),new Vector2(x,50),2,amber);
        Line2D(new Vector2(x,50),new Vector2(x+5,46),2,amber);
    }
    sealed partial class Record{
        public bool returnedCow,cowWalk,askedDairy,herdSave;
        public Vector3 cowPlace;
        public float cowY;
    }
    void SaveFarm(Record r){
        r.herdSave=true;r.cowPlace=vappu.root.position;r.cowY=vappu.root.eulerAngles.y;
        r.returnedCow=ledHome;r.cowWalk=leadingCow;r.askedDairy=milkCall;
    }
    void ReadFarm(Record r){
        var c=vappu;
        ledHome=r.returnedCow;leadingCow=r.cowWalk;milkCall=r.askedDairy;
        c.pace=0;stopBellow=standBack=0;c.breath=3;
        c.goal=c.home=ledHome?E(354.45f,198.63f):LaneAt(stops[2].marker-20.62f,4.52f);
        c.root.SetPositionAndRotation(r.herdSave?r.cowPlace:c.home,Q(0,r.herdSave?r.cowY:-34));
        AnimateCow(c,0);
    }
}
}
