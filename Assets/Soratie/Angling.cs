using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using static Soratie.Art;

namespace Soratie {
public partial class Game {
    enum CastState {Stored, Ready, Casting, Waiting, Strike, Fighting, Landed}
    CastState cast;
    Transform pole,reel,bobber,perch,caudal;
    LineRenderer stringLine;
    Material twine;
    float castFor,biteAt,lineOut,strain,catchWeight,spool,splashWait,fishPull;
    int fishBasket,recordGrams;
    Vector3 bobRest,castOrigin,castForward;
    bool Fishing=>cast!=CastState.Stored;
    void RigRod(){
        pole=art.Model("Vapa",jetty,default);
        reel=art.Model("Kela",pole,V(-.033f,-.093f,.146f));
        bobber=art.Model("Koho",world,default);
        perch=art.Model("Ahven",world,default);
        caudal=art.Model("Pyrsto",perch,V(.129f,-.004f,0));
        stringLine=Root("Nylon",world,default).gameObject.AddComponent<LineRenderer>();
        twine=art.Mat("b1afa0");
        stringLine.sharedMaterial=twine;stringLine.useWorldSpace=true;
        stringLine.positionCount=15;stringLine.generateLightingData=true;
        stringLine.startWidth=.0029f;stringLine.endWidth=.0039f;
        stringLine.shadowCastingMode=ShadowCastingMode.Off;
        StoreRod();
    }
    void StoreRod(){
        cast=CastState.Stored;
        if(!pole)return;
        pole.SetParent(jetty,false);pole.localPosition=V(-.664f,.092f,-11.691f);
        pole.localRotation=Q(-12,180);
        bobber.gameObject.SetActive(false);perch.gameObject.SetActive(false);
        stringLine.enabled=false;
    }
    void StartFishing(){
        if(spanner){ToggleTool();}
        cast=CastState.Ready;castFor=0;
        pole.SetParent(world,false);
        yaw=176;pitch=11;
        action=ActionType.None;prompt=hint="";
        Cue("take");Say("Наживка от Пекки. Если не клюёт, он просил не винить червей.",3);
    }
    void DoCast(){
        cast=CastState.Casting;castFor=0;lineOut=RangeFx(7.3f,10.1f);
        castOrigin=person.position;
        castForward=Q(0,yaw)*Vector3.forward;
        bobRest=castOrigin+castForward*lineOut;
        bobRest.y=LakeHeight(bobRest.x,bobRest.z);
        catchWeight=RangeFx(.178f,.698f);
        biteAt=RangeFx(2.38f,6.14f);
        strain=.26f;fishPull=0;splashWait=0;
        bobber.gameObject.SetActive(true);stringLine.enabled=true;
        Cue("wipe",.35f);
    }
    void RetryCast(string message){
        cast=CastState.Ready;castFor=0;
        bobber.gameObject.SetActive(false);perch.gameObject.SetActive(false);stringLine.enabled=false;
        Say(message,2.46f);
    }
    void FishCaught(){
        cast=CastState.Landed;castFor=0;
        bobber.gameObject.SetActive(false);perch.gameObject.SetActive(true);
        fishBasket++;int grams=RoundToInt(catchWeight*1000);
        recordGrams=Max(recordGrams,grams);stress=Max(0,stress-9);
        Cue("take");Say("Окунь   /   "+grams+" г.  В ведре   "+fishBasket,2.91f);
    }
    void FishInput(){
        if(Down(Key.F)||Secondary||Down(Key.W)||Down(Key.S)||Down(Key.A)||Down(Key.D)||Down(Key.Space)){
            StoreRod();prompt=hint="";Cue("set");return;
        }
        yaw=176+Clamp(DeltaAngle(176,yaw),-54,54);pitch=Clamp(pitch,-14,51);
        cam.transform.SetPositionAndRotation(person.position+Vector3.up*1.614f,Q(pitch,yaw));
        bool pressed=Primary||Down(Key.E);
        bool holding=HoldPrimary||Held(Key.E);
        castFor+=dt;splashWait-=dt;
        hint="F или ПКМ   положить удочку";
        switch(cast){
            case CastState.Ready:
                prompt="[Е]   Забросить";
                if(pressed)DoCast();
                break;
            case CastState.Casting:
                prompt="";
                if(castFor>.73f){
                   cast=CastState.Waiting;castFor=0;Cue("cast",.46f);Ripple(bobRest,.91f);
                }
                break;
            case CastState.Waiting:
                prompt="Жди, когда поплавок нырнёт";hint="Alt   приглядеться     •     F   положить удочку";
                if(pressed){RetryCast("Слишком рано. Крючок пуст.");break;}
                if(castFor>biteAt){
                    cast=CastState.Strike;castFor=0;Cue("cast",.42f);Ripple(bobRest,1.19f);
                }
                break;
            case CastState.Strike:
                prompt="[Е]   Подсекай!";
                if(pressed){cast=CastState.Fighting;castFor=0;Cue("click");}
                else if(castFor>1.76f)RetryCast("Съела червя и ушла.");
                break;
            case CastState.Fighting:
                fishPull=SmoothStep(0,1,Sin(castFor*4.6f+1.54f)+.26f);
                if(holding){
                    lineOut-=dt*(2.77f-fishPull*.91f);
                    strain+=dt*(.203f+fishPull*(.33f+catchWeight*.22f));
                    spool+=dt*654;
                    if(splashWait<=0){Cue("ratchet",.16f);splashWait=.33f;Ripple(bobRest,.52f);}
                }else{
                    strain=Max(0,strain-dt*.688f);lineOut=Min(12,lineOut+dt*.42f);
                }
                if(strain>=1){RetryCast("Оборвала леску. Подматывай с паузами.");break;}
                if(castFor>17){RetryCast("Сошла с крючка.");break;}
                if(lineOut<1.87f){FishCaught();break;}
                bobRest=castOrigin+castForward*lineOut+Vector3.Cross(castForward,Vector3.up)*(.31f*Sin(castFor*4));
                prompt=strain>.72f?"Отпусти   ·   леска натянута!":"Удерживай Е, чтобы подматывать";
                hint="До берега   "+lineOut.ToString("0.0")+" м";
                break;
            case CastState.Landed:
                prompt="[Е]   В ведро";
                if(pressed||castFor>4.07f)RetryCast("Можно пожарить на кухне или продать в магазине.");
                break;
        }
        PosePole();
    }

    void PosePole(){
        var eye=cam.transform;
        float sweep=cast==CastState.Casting?Sin(2*PI*castFor/.73f)*(1-castFor/.73f):0;
        bool caught=cast==CastState.Landed;
        float bend=cast==CastState.Fighting?strain*14:caught?29:0;
        Vector3 grip=eye.TransformPoint(V(.253f,-.226f,.404f));
        float up=(cast==CastState.Ready?14:7)+bend+57*sweep;
        var rot=Q(-up,yaw-8+1.4f*Sin(Time.time*2));
        pole.SetPositionAndRotation(grip,rot);
        reel.localRotation=Q(spool);
        Vector3 tip=pole.TransformPoint(V(0,-.009f,2.662f));
        Vector3 end=tip;
        if(caught){
            float size=.81f+catchWeight*.63f;
            perch.localScale=Vector3.one*size;
            var rr=eye.rotation*Q(7,-22+16*Sin(Time.time*5),-68+7*Sin(Time.time*9));
            end=eye.TransformPoint(V(-.13f,.099f,.695f));
            perch.SetPositionAndRotation(end+rr*V(.164f*size,0,0),rr);
            caudal.localRotation=Q(0,19*Sin(Time.time*21));
        }else if(bobber.gameObject.activeSelf){
            end=bobRest;
            end.y=LakeHeight(end.x,end.z);
            if(cast==CastState.Casting){
                float t=Clamp01(castFor/.73f);
                end=Vector3.Lerp(tip,bobRest,t)+Vector3.up*Sin(t*PI)*1.36f;
            }
            if(cast==CastState.Strike)end.y-=.198f+.075f*Sin(castFor*17);
            if(cast==CastState.Fighting)end.y-=fishPull*.063f;
            float read=InverseLerp(3.66f,9,lineOut);
            bobber.localScale=Vector3.one*(1+.48f*read);
            bobber.SetPositionAndRotation(end,Q(7*Sin(Time.time*3),0,cast==CastState.Strike?46:5));
        }


        for(int j=0;j<15;j++){
            float t=j/14f;
            stringLine.SetPosition(j,Vector3.Lerp(tip,end,t)-Vector3.up*(caught?.02f:.19f)*Sin(PI*t));
        }
    }

    void RodHands(){
        var elbow=cam.transform.TransformPoint(V(.302f,-.422f,-.084f));
        rightGlove.Grip(pole.TransformPoint(V(0,0,-.043f)),pole.rotation*Q(-7,9,-84),.895f,elbow,dt,true);
        if(cast==CastState.Fighting){
            var p=reel.TransformPoint(V(-.079f,.009f,.058f));
            var e=cam.transform.TransformPoint(V(-.154f,-.465f,-.086f));
            leftGlove.Grip(p,pole.rotation*Q(19,51,54),.82f,e,dt,false);
        }else leftGlove.Hide();
    }
    void AnglingHUD(){
        if(cast!=CastState.Fighting)return;
        float y=screenH-116;
        RectFill(screenW*.5f-105,y,210,8,Dark(.81f));
        RectFill(screenW*.5f-102,y+2,204*strain,4,strain>.72f?ColorOf("ff5d2b"):mint);
    }
    sealed partial class Record {public int fish,personalBest;}
    void WriteFishing(Record r){r.fish=fishBasket;r.personalBest=recordGrams;}
    void ReadFishing(Record r){fishBasket=r.fish;recordGrams=r.personalBest;StoreRod();}
}
}

