using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;
using static Soratie.Art;

namespace Soratie {
public partial class Game {
    sealed class Halt{
        public string title;
        public float marker;
        public Vector3 layby,step;
        public Quaternion yaw;
        public Transform hut;
        public Spot card;
    }
    readonly Halt[] stops=new Halt[4];
    Vector3[] ringRoad;
    float[] ringDist;
    float lineLength;
    Texture2D printedRoutes;
    Material coachInk,coachLit;
    Transform coach,driverWheel,busStopLamp,brakeStrip,matti,eljas;
    Transform[] folds=new Transform[2],busTyres=new Transform[4],upperArms=new Transform[2],forearms=new Transform[2];
    Light[] busHead=new Light[2];
    Transform[] bigBlades=new Transform[2];
    float coachSweep,coachWater,sweepAge;
    static readonly float[] tyreX={-1.027f,1.027f,-1.027f,1.027f};
    static readonly float[] tyreZ={1.117f,1.117f,-2.105f,-2.105f};
    float routeM,busSpeed,brakeFor,doorSlide,vehicleRoll,gripAngle,coachSpin,queueTime,avoidance,busLurch;
    int queuedStop,parkedAt=-1,coachSeat;
    bool onBus,stopNow;
    AudioSource dieselBus,busHiss;
    Vector3 CenterLine(float d){
        d=Repeat(d,lineLength);
        int a=0,b=ringDist.Length-1;
        while(b>a+1){int m=(a+b)>>1;if(d>=ringDist[m])a=m;else b=m;}
        return Vector3.Lerp(ringRoad[a],ringRoad[b],InverseLerp(ringDist[a],ringDist[b],d));
    }
    Vector3 LineForward(float d)=>(CenterLine(d+4.063f)-CenterLine(d-4.063f)).normalized;
    Vector3 LaneAt(float distance,float offset){
        var a=(CenterLine(distance-2.38f)+CenterLine(distance)*2+CenterLine(distance+2.38f))*.25f;
        var fw=LineForward(distance);
        var p=a+V(fw.z,0,-fw.x)*offset;
        return E(p.x,p.z,.056f);
    }
    void DrawTransit(){
        var road=routes[0];
        int first=0;
        for(int i=0;i<road.Length-1;i++)if((road[i]-P(4,55)).sqrMagnitude<.001f){first=i;break;}
        int n=road.Length-first;
        ringRoad=new Vector3[n];ringDist=new float[n];
        for(int j=0;j<n;j++){
            ringRoad[j]=road[first+j];
            if(j>0)ringDist[j]=ringDist[j-1]+(ringRoad[j]-ringRoad[j-1]).magnitude;
        }
        lineLength=ringDist[n-1];
        void AddStop(int i,string label,float x,float z){
            float best=9999,mark=0;
            for(int j=0;j<n-1;j++){
                float d=(ringRoad[j]-P(x,z)).sqrMagnitude;
                if(d<best){best=d;mark=ringDist[j];}
            }
            var d1=LineForward(mark);
            var anchor=LaneAt(mark,5.496f);
            var step=LaneAt(mark,3.847f);
            stops[i]=new Halt{title=label,marker=mark-2.273f,layby=anchor,step=step,
                yaw=Q(0,Atan2(d1.x,d1.z)*Rad2Deg-90)};
        }
        AddStop(0,"Сувиниеми",15.67f,74.2f);
        AddStop(1,"Куйкка",208,145);
        AddStop(2,"Пихлая",381,242);
        AddStop(3,"Ахо",-139.63f,176.84f);
    }
    bool AtHut(float x,float z,float pad){
        foreach(var p in stops)if(p!=null&&Abs(p.layby.x-x)<2.56f+pad&&Abs(p.layby.z-z)<2.56f+pad)return true;
        return false;
    }
    Transform RouteSign(int id,Transform owner,Vector3 where,float w,float h,float angle=0,bool lit=false){
        var item=Print(owner,id,where,w,h,angle);
        item.GetComponent<MeshRenderer>().sharedMaterial=lit?coachLit:coachInk;
        return item;
    }
    void ServiceLine(){
        printedRoutes=new Texture2D(2048,2048,TextureFormat.RGBA32,true,false){name="Kairan Liikenne",filterMode=FilterMode.Trilinear,anisoLevel=6};
        printedRoutes.SetPixelData(Resources.Load<TextAsset>("Lines").bytes,0);printedRoutes.Apply(true,true);
        Shader.SetGlobalTexture("_Posters",printedRoutes);
        coachInk=new Material(labels){name="Posters"};coachInk.SetFloat("_Paper",2);coachInk.SetFloat("_Lamp",.128f);
        coachLit=new Material(coachInk){name="Roller blind"};coachLit.SetFloat("_Lamp",1.1f);
        for(int i=0;i<4;i++){
            var p=stops[i];
            var hut=p.hut=art.Model("Pysakki",world,p.layby-V(0,.092f,0));
            hut.rotation=p.yaw;
            Box(hut,V(0,.056f,0),V(2.697f,.253f,1.381f));
            Box(hut,V(0,1.271f,-.522f),V(2.77f,2.305f,.167f));
            Box(hut,V(0,.389f,-.159f),V(2.51f,.461f,.486f));
            for(int j=-1;j<=1;j+=2)Box(hut,V(1.355f*j,1.139f,0),V(.117f,2.24f,1.101f));
            Box(hut,V(-1.844f,1.06f,.779f),V(.157f,2.893f,.179f));
            RouteSign(4+i,hut,V(0,2.15f,.638f),1.843f,.257f,180);
            RouteSign(8+i,hut,V(.31f,1.694f,-.458f),.636f,.784f,180);
            p.card=Target("stop"+i,"Дождаться автобуса",hut,V(.23f,1.526f,-.441f),.832f,3.68f,"KAIRAN LIIKENNE   /   №17");
            Debug.Log("Vellamo "+i+" "+p.title+" "+p.marker.ToString("F2")+" "+p.layby.ToString("F2")+" step "+p.step.ToString("F2"));
        }
        coach=art.Model("Vellamo",world,default);
        Box(coach,V(0,1.071f,0),V(2.277f,1.698f,7.032f));
        RouteSign(0,coach,V(0,2.28f,3.452f),1.514f,.178f,180,true);
        RouteSign(1,coach,V(0,.465f,3.581f),.441f,.111f,180);
        RouteSign(1,coach,V(0,.393f,-3.571f),.442f,.116f);
        RouteSign(12,coach,V(.697f,1.486f,-3.407f),.336f,.23f);
        RouteSign(2,coach,V(-1.141f,.703f,-.484f),1.68f,.162f,90);
        RouteSign(2,coach,V(1.142f,.703f,-.484f),1.68f,.162f,-90);
        for(int r=0;r<6;r++)foreach(float x in new[]{-.788f,-.34f,.755f})
            art.Model("LinjaSeat",coach,V(x,0,1.132f-r*.787f));
        art.Model("LinjaSeat",coach,V(-.631f,0,2.266f));
        for(int j=0;j<4;j++)busTyres[j]=art.Model("LinjaTyre",coach,V(tyreX[j],.414f,tyreZ[j]));
        driverWheel=art.Model("VellamoWheel",coach,V(-.631f,1.232f,2.621f));
        var driver=art.Model("Matti",coach,V(-.631f,.312f,2.266f));
        matti=art.Model("MattiFace",driver,V(0,1.513f,0));
        var rider=art.Model("Eljas",coach,V(-.788f,.312f,-1.229f));
        eljas=art.Model("EljasFace",rider,V(0,1.513f,0));
        for(int i=0;i<2;i++){
            int s=i*2-1;
            bigBlades[i]=art.Model("PyyhinLinja",coach,V(s*.512f-.379f,1.182f,3.437f));
            folds[i]=art.Model(i==0?"LinjaBack":"LinjaFront",coach,V(1.106f,0,2.275f+s*.55f));
            upperArms[i]=art.Model("MattiArm",coach,V(-.631f+s*.216f,1.687f,2.266f));
            forearms[i]=art.Model("MattiWrist",coach,default);
            var lamp=busHead[i]=Root("Hella",coach,V(.831f*s,.657f,3.644f)).gameObject.AddComponent<Light>();
            lamp.type=LightType.Spot;lamp.range=43;lamp.spotAngle=42;lamp.innerSpotAngle=23;
            lamp.intensity=93;lamp.color=ColorOf("ffe4ac");lamp.transform.localRotation=Q(4,s*3.2f);
        }
        busStopLamp=art.Model("Pysaytys",coach,V(.28f,2.039f,2.939f));
        RouteSign(3,busStopLamp,V(0,0,-.014f),.345f,.11f,0,true);
        brakeStrip=art.Model("BusBrake",coach,V(0,.771f,-3.557f));
        routeM=stops[2].marker+45;queuedStop=3;busSpeed=10;
        PoseCoach();
    }
    void PoseCoach(){
        var p=LaneAt(routeM,1.459f+avoidance);
        var front=LaneAt(routeM+2.26f,1.459f+avoidance);
        var rear=LaneAt(routeM-2.26f,1.459f+avoidance);
        var f=(front-rear).normalized;
        Vector3 side=Vector3.Cross(Vector3.up,f).normalized;
        Vector3 l=p-side,r=p+side;
        float camber=Atan2(Surface(r.x,r.z)-Surface(l.x,l.z),2)*Rad2Deg;
        p.y=Lerp(p.y,(front.y+rear.y)*.5f,.762f)+.009f;
        coach.SetPositionAndRotation(p,Quaternion.LookRotation(f)*Q(busLurch,0,camber+vehicleRoll));
        float steerAngle=Vector3.SignedAngle(LineForward(routeM-3.71f),LineForward(routeM+3.71f),Vector3.up);
        gripAngle=Lerp(gripAngle,steerAngle,1-Exp(-dt*8.31f));
        vehicleRoll=Lerp(vehicleRoll,Clamp(gripAngle*busSpeed*.013f,-3.88f,3.88f),1-Exp(-dt*5));
        for(int i=0;i<4;i++){
            busTyres[i].localRotation=Q(0,(i%2==1?180:0)+(i<2?.51f*gripAngle:0))*Q((i%2==1?-1:1)*coachSpin);
        }
        Shine(brakeStrip,busSpeed<.33f||busLurch>.42f);
        Shine(busStopLamp,stopNow);
        bool day=dayPhase>.58f;
        float oldSweep=coachSweep;
        if(wetSky>.066f||coachSweep>0){
            coachSweep+=dt*.744f;
            if(coachSweep>1)coachSweep=wetSky>.066f?coachSweep-1:0;
        }
        if(coachSweep>0||oldSweep>0){
            for(int n=0;n<2;n++)bigBlades[n].localRotation=Q(-8.26f)*Q(0,0,41.8f*(1-Cos(coachSweep*PI*2)));
            sweepAge=0;
        }else sweepAge+=dt;
        coachWater=Clamp01(coachWater+dt*(wetSky*(.345f+.0097f*busSpeed)-(1-wetSky)*.017f));
        Shader.SetGlobalMatrix("_CoachInverse",coach.worldToLocalMatrix);
        Shader.SetGlobalVector("_CoachRain",new Vector4(coachWater,coachSweep,sweepAge,wetSky));
        driverWheel.localRotation=Quaternion.AngleAxis(Clamp(gripAngle*2.14f,-41,41),V(0,.827f,-.562f).normalized);
        for(int j=0;j<2;j++){
            int s=j*2-1;
            folds[j].localRotation=Q(0,82*s*SmoothStep(0,1,doorSlide));
            busHead[j].enabled=!day&&(cam.transform.position-p).sqrMagnitude<125*125;
            var end=driverWheel.TransformPoint(V(.188f*s,.052f,.077f));
            var start=upperArms[j].position;
            Vector3 reach=end-start;
            var hint=Vector3.ProjectOnPlane(coach.TransformDirection(V(.55f*s,-1,-.811f)),reach).normalized;
            var elbow=start+.491f*reach+hint*Sqrt(Max(.00089f,.319f*.319f-reach.sqrMagnitude*.25f));
            void Link(Transform t,Vector3 a,Vector3 b){
                t.SetPositionAndRotation(a,Quaternion.LookRotation(b-a,coach.up));
                t.localScale=V(1,1,(b-a).magnitude/.316f);
            }
            Link(upperArms[j],start,elbow);Link(forearms[j],elbow,end);
        }
        float phase=Time.time;
        matti.localRotation=Q(3+Sin(phase*1.423f)*1.48f,doorSlide*65f+gripAngle*.468f+Sin(phase)*3);
        eljas.localRotation=Q(4+Sin(phase*.621f)*5,-21+21*Sin(phase*.51f));
    }
    void RemoveTransit(){
        if(printedRoutes)Destroy(printedRoutes);
        if(coachInk)Destroy(coachInk);
        if(coachLit)Destroy(coachLit);
    }
}
}
