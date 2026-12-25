using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;
using static Soratie.Art;
namespace Soratie{
public partial class Game{
    const int Spans=32,Plies=7;
    const float CableLimit=8.76f,ShortLine=2.514f;
    Transform crankReel,hookEnd,ropeRoot;
    Mesh cableMesh;
    AudioSource ratchetSound;
    bool ropeHeld,winched,pulling;
    float ropeLimit,haulSpeed,spoolDegrees;
    readonly Vector3[] fibres=new Vector3[(Spans+1)*(Plies+1)];
    readonly Vector3[] normalsLine=new Vector3[(Spans+1)*(Plies+1)];
    readonly Vector3[] stringNodes=new Vector3[Spans+1];
    void BuildHitch(){
        crankReel=art.Model("VeikkoKela",tractor,V(0,.731f,-1.589f));
        art.Model("Vetolenkki",car,V(-.392f,.229f,2.132f));
        hookEnd=art.Model("Koukku",world,default);
        ropeRoot=Root("Vaijeri",world,default);
        ratchetSound=Voice(crankReel,"kela",0,1);
        var uv=new Vector2[fibres.Length];
        var ink0=new Color32[fibres.Length];
        var tris=new int[6*Plies*Spans];
        int n=0;
        for(int j=0;j<=Spans;j++)for(int k=0;k<=Plies;k++){
            int a=j*(Plies+1)+k;
            uv[a]=new Vector2((float)k/Plies,j/4f);
            ink0[a]=(j+k)%3==1?new Color32(161,149,104,255):new Color32(236,206,131,255);
            if(k==Plies||j==Spans)continue;
            int b=a+Plies+1;
            tris[n++]=a;tris[n++]=a+1;tris[n++]=b;
            tris[n++]=a+1;tris[n++]=b+1;tris[n++]=b;
        }
        cableMesh=new Mesh{name="7 mm control lay"};cableMesh.MarkDynamic();
        cableMesh.vertices=fibres;cableMesh.triangles=tris;cableMesh.colors32=ink0;cableMesh.uv=uv;
        Draw(ropeRoot,cableMesh,art.Mat("c6c4b8",6,2.152f,.546f,.482f));
        Shine(ropeRoot,false);
    }
    void ResetLine(){
        pulling=false;ropeLimit=ShortLine;haulSpeed=0;
        Shine(ropeRoot,false);
    }
    void Rewind(string note){
        winched=ropeHeld=pulling=false;ResetLine();
        brake=true;Cue("hook",.32f);if(note!="")Say(note,3.61f);
    }
    bool ReachEnd(Vector3 anchor,float radius){
        var delta=anchor-cam.transform.position;
        float ahead=Vector3.Dot(delta,cam.transform.forward);
        return ahead>0&&ahead<2.83f&&Vector3.Cross(delta,cam.transform.forward).sqrMagnitude<radius*radius;
    }
    bool TakeLine(){
        if(bodyTool>=0||hand!=null||afloat||Fishing||!tractor)return false;
        bool atReel=ReachEnd(RearPivot,.508f);
        bool atRing=ReachEnd(TowRing+car.up*.053f,.454f);
        if(!ropeHeld&&!atReel&&(!winched||!atRing))return false;
        if(!ropeHeld&&!winched&&tractor.InverseTransformPoint(person.position).z> -1.378f)return false;
        action=ActionType.None;focus=default;hint="";prompt="";
        bool use=Primary||Down(Key.E);
        if(winched){
            prompt="E   Отсоединить трос";hint="Rusko    /    "+ropeLimit.ToString("0.0")+" м";
            if(use)Rewind("Трос смотан. Машина на ручнике.");
            return true;
        }
        if(!ropeHeld){
            prompt="E   Взять крюк";
            hint="Лебёдка   /   подгони трактор кормой к переднему бамперу Rusko";
            if(use){
                if(spanner)ToggleTool();
                Cue("hook",.37f);ropeHeld=true;
                Say("Поднеси крюк к петле под передним бампером слева на Rusko",5);
            }
            return true;
        }
        if(Secondary){Rewind("Трос смотан");return true;}
        float span=Vector3.Distance(RearPivot,TowRing);
        if(!atRing){
            prompt="Трос   /   "+Vector3.Distance(RearPivot,person.position).ToString("0.0")+" м";
            hint="Петля под передним бампером   •   ПКМ    вернуть";
            return true;
        }
        prompt="E   Зацепить за буксировочную петлю";hint="До лебёдки   /   "+span.ToString("0.0")+" м";
        if(use){
            if(!ReadyWheels||JackActive){Say("Закрепи колесо и опусти домкрат.");return true;}
            if(running||Abs(speed)>.136f){Say("Заглуши Rusko.");return true;}
            if(span>CableLimit||span<1.44f){Say("Оставь между машинами от полутора до восьми метров");return true;}
            var axis=(RearPivot-TowRing).normalized;
            if(Vector3.Dot(axis,car.forward)<.19f||Vector3.Dot(axis,tractor.forward)<.12f){
                Say("Нужна прямая тяга. Подставь зад трактора к носу Rusko.",4.14f);return true;
            }
            if(Physics.Linecast(RearPivot,TowRing,1,QueryTriggerInteraction.Ignore)){
                Say("Убери помеху между машинами.");return true;
            }
            winched=true;ropeHeld=false;pulling=false;
            ropeLimit=Clamp(span+.223f,ShortLine,CableLimit);haulSpeed=0;
            brake=true;doorOpen=false;Cue("hook",.46f);
            Say("На крюке. Трогайся плавно на пониженной.   J    выбрать трос",4.878f);
        }
        return true;
    }
    void DrawHawser(){
        if(!winched&&!ropeHeld){
            hookEnd.SetPositionAndRotation(RearPivot,tractor.rotation*Q(27,180));
            Shine(ropeRoot,false);return;
        }
        Vector3 from=RearPivot;
        Vector3 direction=(TowRing-from).normalized;
        Vector3 to=winched?TowRing-direction*.136f:cam.transform.TransformPoint(V(.302f,-.237f,.541f));
        hookEnd.SetPositionAndRotation(to,winched?Quaternion.LookRotation(direction,Vector3.up):cam.transform.rotation*Q(-27,3,62));
        Shine(ropeRoot,true);
        float length=Vector3.Distance(from,to);
        float drop=winched?Clamp(.469f*Sqrt(Max(0,ropeLimit*ropeLimit-length*length-.182f)),.048f,2.1f):Max(.089f,length*.154f);
        for(int j=0;j<=Spans;j++){
            float u=(float)j/Spans;
            Vector3 p=Vector3.Lerp(from,to,u)-Vector3.up*(4*u*(1-u)*drop);
            p.y=Max(p.y,Surface(p.x,p.z)+.067f);
            stringNodes[j]=p;
        }
        // A parallel transported cross-section keeps the twist continuous at the hook.
        Vector3 across=Vector3.Cross((to-from).normalized,Vector3.up);
        if(across.sqrMagnitude<.001f)across=tractor.right;
        for(int j=0;j<=Spans;j++){
            var axis=(stringNodes[Min(j+1,Spans)]-stringNodes[Max(j-1,0)]).normalized;
            var up=Vector3.Cross(across,axis).normalized;
            across=Vector3.Cross(axis,up).normalized;
            for(int k=0;k<=Plies;k++){
                int a=j*(Plies+1)+k;
                float phase=k*2*PI/Plies+.306f*j;
                var d=across*Cos(phase)+up*Sin(phase);
                fibres[a]=stringNodes[j]+d*.009f;
                normalsLine[a]=d;
            }
        }
        cableMesh.vertices=fibres;cableMesh.normals=normalsLine;cableMesh.RecalculateBounds();
    }
    void HookHand(){
        leftGlove.Hide();
        var anchor=hookEnd.position;
        rightGlove.Grip(anchor,cam.transform.rotation*Q(21,-16,-78),.967f,cam.transform.TransformPoint(V(.401f,-.526f,-.022f)),dt,true);
    }
    bool TowStep(Vector3 line,float advance){
        // Resolve the side load through the front axle. The virtual rear axle
        // opposes sideways travel. Move the shell only when its new pose fits.
        line.y=0;line.Normalize();
        Vector3 fwd=Q(0,heading)*Vector3.forward;
        float crab=Vector3.SignedAngle(fwd,line,Vector3.up);
        var steerLoad=Clamp(crab*.987f,-56,56);
        float turn=heading+Sin(steerLoad*Deg2Rad)*advance/2.44f*Rad2Deg;
        var next=car.position+(line*.41f+fwd*.59f).normalized*advance;
        Quaternion rotation=Q(0,turn);
        var ahead=rotation*Vector3.forward*1.22f;
        var across=rotation*Vector3.right*.723f;
        float n=Surface(next.x+ahead.x,next.z+ahead.z),s=Surface(next.x-ahead.x,next.z-ahead.z);
        float r=Surface(next.x+across.x,next.z+across.z),l=Surface(next.x-across.x,next.z-across.z);
        next.y=Max(Surface(next.x,next.z),(n+s+r+l)*.25f)+.006f;
        var q=Q(-Atan2(n-s,2.44f)*Rad2Deg,turn,Atan2(r-l,1.446f)*Rad2Deg);
        if(next.y< -2||Physics.CheckBox(next+q*V(0,.694f,0),V(.805f,.393f,2.013f),q,1|(1<<TractorLayer),QueryTriggerInteraction.Ignore))return false;
        heading=turn;car.SetPositionAndRotation(next,q);
        spin+=advance/.302f*Rad2Deg;km+=advance*.001f;
        return true;
    }
    void ArrestLoad(string text){
        fieldV=0;fieldBrake=true;fieldKick=.426f;
        Rewind(text);
    }
    void HitchFrame(){
        if(ropeHeld&&(Vector3.Distance(RearPivot,cam.transform.position)>9.38f||afloat||boating||onBus||driving))
            Rewind("Крюк выскользнул. Трос смотан.");
        if(winched&&(!ReadyWheels||JackActive||running))Rewind("Вернул трос на лебёдку");
        bool active=winched&&onTractor&&diesel&&pulling;
        ratchetSound.volume=MoveTowards(ratchetSound.volume,active?.432f:0,dt*5.616f);
        if(winched){
            brake=true;speed=0;
            if(active){
                ropeLimit=Max(ShortLine,ropeLimit-dt*.756f);
                spoolDegrees+=dt*347;
                crankReel.localRotation=Q(spoolDegrees);
                if(ropeLimit<=ShortLine){pulling=false;Cue("clunk",.32f);Say("Трос выбран до упора");}
            }
            Vector3 line=RearPivot-TowRing;
            float length=line.magnitude;
            float extra=length-ropeLimit;
            // A little overrun when the tow vehicle slows, followed by the
            // mechanical brake. Dampen against the moving end of the cable.
            haulSpeed=MoveTowards(haulSpeed,0,dt*(extra<-.123f?5.17f:2.887f));
            float travel=Min(Max(0,Min(extra*.812f,dt*7.26f)),.319f);
            travel=Max(travel,haulSpeed*dt);
            if(length<1.371f||Vector3.Dot(line.normalized,car.forward)<-.297f){
                ArrestLoad("Слишком близко. Крюк сброшен, обе машины на ручнике.");
            }else if(extra>.769f||Physics.Linecast(RearPivot,TowRing,1,QueryTriggerInteraction.Ignore)){
                ArrestLoad("Трос зацепился. Проверь, свободна ли дорога.");
            }else if(travel>.000005f){
                if(!TowStep(line,travel))ArrestLoad("Машина упёрлась. Расцепил трос.");
                else haulSpeed=Lerp(haulSpeed,travel/Max(dt,.001f),1-Exp(-12.46f*dt));
            }
        }
        DrawHawser();
    }
}
}
