using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;
using static Soratie.Art;

namespace Soratie {
public partial class Game {
    Transform tower,camp,bell,tape;
    Light hearthLight;
    Spot tapePoint;
    Vector3 climbsFrom,climbsTo;
    float bellClock=99,ladderTrip,climbAngle,climbPitch,campEmbers,campPuff;
    bool haveTape,descending;
    AudioSource bellRing,embers;
    partial void MakeOutposts(){
        islandPier=Place("Jetty",V(15.86f,-.775f,-182.21f),180,world,false);
        tower=Place("Kellotorni",E(12,-202.4f));
        bell=art.Model("Kello",tower,V(0,7.781f,-1.221f));
        Target("bell","Позвонить в колокол",bell,V(0,-.429f,0),.43f,2.316f,"Келлосаари");
        Target("climbDown","Спуститься",tower,V(0,6.719f,1.443f),.719f,2.34f);
        foreach(int s in new[]{-1,1}){
            Box(tower,V(1.48f*s,6.564f,0),V(.135f,.991f,3.26f));
            Box(tower,V(0,6.564f,1.47f*s),V(3.26f,.991f,.143f));
        }
        camp=Place("Katos",E(24,-200.7f));
        tape=art.Model("Kasetti",camp,V(-.166f,.877f,-.397f),-12,1.31f);
        tapePoint=Target("tape","Забрать кассету",tape,Vector3.up*.02f,.276f,2.39f,"Сторона Б   /   KESÄ ’93");
        hearthLight=SpotLight(camp,V(0,.543f,3.62f),ColorOf("ff8835"),0,6.5f);
        hearthLight.enabled=false;
        PlaceIslandExtras();
    }
    partial void PlaceIslandExtras();
    void IslandSounds(){
        bellRing=Voice(bell,null,.68f,.78f);
        bellRing.minDistance=4;bellRing.maxDistance=276;bellRing.clip=clips["tower"];
        embers=Voice(hearthLight.transform,"embers",0,1);
    }
    void IslandHint(string key){
        LavaHint(key);
        switch(key){
            case "climbDown":hint="Вернуться к подножию";break;
            case "lookout":prompt="[E]   Подняться на смотровую вышку";hint="Келлосаари   /   6 м";break;
            case "campfire":
                prompt=campEmbers<=0?"[E]   Разжечь костёр":fishBasket>0?"[E]   Запечь окуня":sausages>0?"[E]   Поджарить колбаску":"[E]   Посидеть у огня";
                hint=campEmbers>0?CeilToInt(campEmbers/60)+" мин до углей":"Рядом лежит сухая береста";
                break;
        }
    }
    void StartClimbing(bool down){
        if(!tower||ladderTrip>0)return;
        motor.enabled=false;descending=down;
        climbsFrom=person.position;climbingNoise=0;
        climbsTo=tower.TransformPoint(down?V(0,.055f,2.777f):V(0,6.153f,.612f));
        ladderTrip=.00001f;climbAngle=yaw;climbPitch=pitch;
        action=ActionType.None;hint=prompt="";Cue("clunk",.27f);
    }
    float climbingNoise;
    bool TripStep(){
        if(ladderTrip<=0)return false;
        float f=ladderTrip=Min(1,ladderTrip+dt*.332f);
        float up=descending?1-f:f;
        float side=Mix(.718f,1,up);
        Vector3 a=descending?climbsTo:climbsFrom;
        Vector3 b=descending?climbsFrom:climbsTo;
        var p=Vector3.Lerp(a,tower.TransformPoint(V(0,.07f,2.55f)),Mix(0,.167f,up));
        p.y=Lerp(a.y,b.y,Mix(.074f,.836f,up));
        person.position=Vector3.Lerp(p,b,side);
        yaw=LerpAngle(climbAngle,180,Mix(0,.186f,f));
        pitch=Lerp(climbPitch,descending?36:-23,Mix(0,.223f,f));
        pitch=Lerp(pitch,11,Mix(.79f,1,f));
        var bob=reducedMotion?0:Sin(f*PI*13)*.021f;
        cam.transform.SetPositionAndRotation(person.position+V(0,1.62f+bob,0),Q(pitch,yaw));
        if((climbingNoise-=dt)<=0){climbingNoise=.324f;Cue("step",.54f);}
        if(f>=1){
            ladderTrip=0;motor.enabled=true;vertical=0;
            if(!descending)Say("Внизу озеро. Обернись к лестнице, чтобы спуститься.",3.13f);
        }
        return true;
    }
    void IslandUse(string key){
        LavaUse(key);
        switch(key){
            case "lookout":StartClimbing(false);break;
            case "climbDown":StartClimbing(true);break;
            case "bell":
                if(bellClock<.78f)return;
                bellClock=0;bellRing.Play();stress=Max(0,stress-4);
                Say("Отец говорил, этим звоном звали лодку в туман.",4);break;
            case "tape":
                haveTape=true;tapePoint.active=false;tape.gameObject.SetActive(false);
                Cue("take");Say("Кассета «Kesä ’93». На обороте написано «вернуть до августа».",5);break;
            case "campfire":
                if(campEmbers<=0){campEmbers=281;Cue("click");Say("Разгорелось. Можно жарить рыбу и колбаски.");}
                else if(fishBasket>0){fishBasket--;Eat(61,"Окунь на углях. Даже соль не нужна.");}
                else if(sausages>0){sausages--;Eat(64,"Аромат дыма. Или всё-таки подгорело?",Snack.Grilled);}
                else {stress=Max(0,stress-18);fatigue=Max(0,fatigue-11);Say("Здесь хорошо. Никто не звонит.");}
                break;
        }
    }
    void IslandStep(){
        LavaStep();bellClock+=dt;
        if(bellClock<9)bell.localRotation=Q(38*Sin(bellClock*7.119f)*Exp(-.89f*bellClock));
        campEmbers=Max(0,campEmbers-dt);
        bool cooking=campEmbers>0;
        if(hearthLight.enabled!=cooking)hearthLight.enabled=cooking;
        embers.volume=MoveTowards(embers.volume,cooking?.319f:0,dt*.81f);
        if(cooking){
            hearthLight.intensity=3.48f+Sin(Time.time*19)*.91f+Sin(Time.time*27)*.74f;
            if((campPuff-=dt)<0){
                campPuff=.118f;
                Emit(camp.TransformPoint(V(0,.691f,3.62f)),breeze*.93f+Vector3.up*.76f,.161f,.243f,3.84f,new Color(.48f,.51f,.54f,.257f));
            }
        }
        FlamesFrame();
    }
    partial void FlamesFrame();
    sealed partial class Record{public float cooking;public bool tape;}
    void WriteIsland(Record r){r.cooking=campEmbers;r.tape=haveTape;}
    void LoadIsland(Record r){
        startShown=-20;ladderTrip=0;haveTape=r.tape;campEmbers=r.cooking;
        tapePoint.active=!haveTape;tape.gameObject.SetActive(!haveTape);
        bell.localRotation=Quaternion.identity;bellClock=99;bellRing.Stop();
    }
}
}
