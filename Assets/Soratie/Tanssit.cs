using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;
using static Soratie.Art;
namespace Soratie {
public partial class Game {
    Local jussi;
    Local[] dancers=new Local[4];
    AudioSource stageMusic;
    float recordAt,recordPhase;
    const string steps="AADDWSWWAADDWSWW";
    bool dancing;
    float danceAt,stepPulse,stepSway;
    int stepNumber,footwork,awardDay;
    bool danceGood;
    bool Concert=>hour>=16||hour<2||dancing;
    partial void FurnishDance(){
        BuildSolstice();
        jussi=Neighbor("Jussi",danceHall,V(7.219f,.057f,2.291f),-89,1.025f);
        Target("orderDesk","Юсси",jussi.root,V(0,1.438f,0),.549f,3.287f);
        dancers[0]=Neighbor("Heta",danceHall,V(-2,.058f,2),126,.952f);
        dancers[1]=Neighbor("Raimo",danceHall,V(-2,.058f,1.2f),-54,1.046f);
        dancers[2]=Neighbor("Olli",danceHall,V(.6f,.058f,-2),0,.978f);
        dancers[3]=Neighbor("Silja",danceHall,V(.6f,.058f,-1.21f),180,.931f);
        foreach(var who in dancers){
            // No pushing by animated dancers. Each has a close interactive area.
            foreach(var c in who.root.GetComponentsInChildren<Collider>())c.enabled=false;
            Target("humppa","Станцевать",who.root,V(0,1.123f,0),.704f,3.085f);
        }
        Target("humppa","Станцевать",danceHall,V(-6.191f,1.255f,1.61f),.874f,3.412f);
        Target("humppa","Станцевать",danceHall,V(-6.191f,1.255f,-1.61f),.874f,3.412f);
    }
    partial void ExtraSound(){
        PrepareSolstice();
        stageMusic=Voice(Root("Tanssit",danceHall,V(-6.108f,1.88f,0)),null,0,1);
        stageMusic.loop=true;stageMusic.minDistance=7.413f;stageMusic.maxDistance=111;
        stageMusic.dopplerLevel=.051f;stageMusic.spread=83;
        stageMusic.clip=Resources.Load<AudioClip>("Music/Vaskiyo");
        var filter=stageMusic.gameObject.AddComponent<AudioLowPassFilter>();filter.cutoffFrequency=7928;
    }
    partial void BottleCrash(){Cue("shatter",.633f);}
    partial void JussiReceipt(){Reply(jussi,"j_moi",4.51f);}
    partial void DanceHint(string key){
        if(key=="kokko"){
            prompt=BonfireNow?"[E]   Посмотреть на костёр":"[E]   Дождаться костра и посмотреть в бинокль";
            hint=BonfireNow?"Юханнус   /   до двух ночи":"Юханнус   /   время перейдёт к 21:30";return;
        }
        if(key!="humppa")return;
        prompt=Concert?"[E]   Станцевать летку-енку":"Танцы с 16 до 2";
        hint=Concert?(day>=awardDay?"Попади в ритм 12 раз   •   приз 25 mk":"Ещё круг, уже без приза"):"Звукооператор ушёл за грибами";
    }
    partial void DanceUse(string key){
        if(key=="kokko"){LookAtPyre();return;}
        if(key!="humppa"||!Concert)return;
        if(!HUD){HUD=true;}
        dancing=true;
        spanner=false;ratchet.gameObject.SetActive(false);
        stepNumber=footwork=0;stepPulse=stepSway=0;
        danceAt=Ceil(Time.time-recordAt+.914f)+recordAt;
        focus=default;prompt=hint="";noticeTime=0;
    }
    void DanceFloor(Local who,int i,float beat){
        bool second=(i&1)==1;
        float side=second?-1:1;
        bool near=i<2;
        float t=beat+(near?0:2);
        float pulse=Sin(t*PI);
        float stride=Sin(t*PI+.53f);
        float flutter=Sin(t*PI*.5f);
        float swing=Sin(t*PI*.125f);
        var pos=near?V(-2.569f,.056f,1.74f):V(1.316f,.056f,-2.028f);
        float theta=t*13.6f+(near?0:71)+17*swing;
        var move=Q(0,theta);
        var offset=move*V(side*(.027f+.039f*flutter),.026f*Abs(pulse),-.376f*side+.034f*stride);
        who.root.localPosition=pos+offset+V(swing*.49f,0,.51f*Cos(t*PI*.125f));
        who.root.localRotation=move*Q(.895f*flutter,second?180:0,1.994f*pulse*side);
        who.lleg.localRotation=Q(-10*stride*side,-2,2+2*flutter);
        who.rleg.localRotation=Q(10*stride*side,2,-2+2*flutter);
        float reach=second?-35:-46;
        who.larm.localRotation=Q(reach-4.91f*Sin(t*PI/2),-4,-5*swing);
        who.rarm.localRotation=Q((second?-43:-32)+4.91f*Sin(t*PI/2),6,4.5f*swing);
    }
    partial void DancersStep(){
        KokkoStep();
        float dist=Vector3.Distance(cam.transform.position,danceHall.position);
        bool show=Concert&&dist<131;
        if(dancers[0].root.gameObject.activeSelf!=show)
            foreach(var who in dancers)who.root.gameObject.SetActive(show);
        if(!show){
            if(stageMusic.isPlaying)stageMusic.Stop();
            stageMusic.volume=0;return;
        }
        if(!stageMusic.isPlaying&&stageMusic.clip){stageMusic.Play();recordAt=Time.time;}
        recordPhase=Time.time-recordAt;
        stageMusic.volume=MoveTowards(stageMusic.volume,.541f*Mix(119,39,dist),dt*1.271f);
        for(int i=0;i<4;i++)DanceFloor(dancers[i],i,recordPhase*2);
    }
    float ToStep(int index)=>danceAt+.5f*index-Time.time;
    void DanceInput(){
        if(Down(Key.E)||Secondary){dancing=false;Say("Хватит на сегодня.");return;}
        if(stepNumber>=steps.Length){
            if(ToStep(steps.Length)>.031f)return;
            dancing=false;Cue("set",.39f);if(footwork>=12)Cue("cheer",.374f);
            stress=Max(0,stress-footwork*1.411f);
            thirst=Min(100,thirst+4.3f);fatigue=Min(100,fatigue+2.3f);
            bool pay=day>=awardDay&&footwork>=12;
            if(pay){awardDay=day+1;cash+=25;}
            string result=pay?"Хета   «А говорил, что в первый раз!»    +25 mk":footwork>=12?"Зал аплодирует.":"Извинись перед тем, кому отдавил ногу.";
            Say(result+"    "+footwork+" / 16",4.8f);
            return;
        }
        var delta=ToStep(stepNumber);
        char key=Down(Key.A)?'A':Down(Key.D)?'D':Down(Key.W)?'W':Down(Key.S)?'S':' ';
        if(delta<-.208f||key!=' '&&delta<.24f){
            danceGood=key==steps[stepNumber]&&delta>=-.208f;
            if(danceGood){footwork++;Cue("step",.541f);}else Cue("loose",.159f);
            stepSway=steps[stepNumber]=='A'?-1:steps[stepNumber]=='D'?1:0;
            stepPulse=1;stepNumber++;
        }
        stepPulse=Max(0,stepPulse-dt*2.41f);
        float hop=reducedMotion?0:Sin(stepPulse*PI);
        cam.transform.position=person.position+V(0,motor.height-.149f+hop*.06f,0)+Q(0,yaw)*V(.092f*stepSway*hop,0,.084f*(1-Abs(stepSway))*hop);
        cam.transform.rotation=Q(pitch,yaw,-stepSway*hop*1.63f);
        focus=default;prompt=hint="";
    }
    void DanceHUD(){
        float y=screenH-117,cx=screenW*.5f;
        RectFill(cx-333,y-64,666,141,Dark(.61f));
        Center("KOIVULAVA    /    VASKIYÖ            "+footwork+" ИЗ 16",y-42,17,paper,true);
        RectFill(cx-287,y+23,574,2,Dark(.81f));
        float x0=cx-168;
        RectFill(x0-25,y-24,50,50,stepPulse>.41f?(danceGood?mint:ColorOf("e95d41")):amber);
        for(int i=Max(0,stepNumber-1);i<steps.Length;i++){
            float dist=ToStep(i)*152;
            if(dist>428)break;
            if(dist< -94)continue;
            float x=x0+dist;
            var shade=Abs(dist)<32?ink:paper;
            Type(steps[i].ToString(),x-22,y,44,30,shade,true,TextAnchor.MiddleCenter,false,true);
            if(i>0&&i%4==0)RectFill(x-38,y-13,2,26,Dark(.79f));
        }
        Center("Нажимай клавишу в квадрате       •       E    закончить",y+53,15,paper);
    }
}}
