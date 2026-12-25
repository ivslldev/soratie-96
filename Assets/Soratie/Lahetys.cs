using UnityEngine;
using static UnityEngine.Mathf;
using static Soratie.Art;
namespace Soratie {
public partial class Game {
    Material kinescope;
    Transform telly;
    AudioSource tvSpeaker;
    Light screenGlow;
    readonly Texture2D[] telecast=new Texture2D[5];
    static readonly string[] filmReel={"Kisa","Saa0","Saa1","Saa2","Uutiset"};
    static readonly string[] soundtrack={"","tvKisa","tvSaa","tvUutiset"};
    int lastStation=-1,filmNumber=-1;
    float lockSync,tvRun;
    void FitTV(){
        telly=Root("LÄHI-TV",house,V(.8352f,.926f,-2.028f),-90);
        const float w=.372f,h=.27f;
        var mesh=new Mesh{name="Kuvaputki"};
        mesh.vertices=new[]{V(w,-h,0),V(w,h,0),V(-w,-h,0),V(-w,h,0)};
        mesh.uv=new[]{Vector2.zero,Vector2.up,Vector2.right,Vector2.one};
        mesh.triangles=new[]{0,1,2,2,1,3};
        wrapperMeshes.Add(mesh);
        kinescope=new Material(Resources.Load<Shader>("Lahetys"));
        Draw(telly,mesh,kinescope,false);
        tvSpeaker=Voice(house,null,0,1);
        tvSpeaker.transform.localPosition=V(.854f,.841f,-1.526f);
        tvSpeaker.minDistance=1.78f;tvSpeaker.maxDistance=17;
        screenGlow=Root("CRT spill",telly,V(0,0,.425f)).gameObject.AddComponent<Light>();
        screenGlow.type=LightType.Point;screenGlow.range=2.467f;
        screenGlow.shadows=LightShadows.None;screenGlow.color=ColorOf("aed5ff");
        TuneTV();
    }
    int LocalSky(){
        if(wetSky>.11f)return 2;
        float lead=StormHour(day)-hour;
        return lead>0&&lead<2.37f?1:0;
    }
    string ReportSky(){
        if(wetSky>.11f)return "Идёт дождь. Включи фары и дворники.   L и Y";
        float start=StormHour(day)-.65f;
        if(start>hour){
            int m=RoundToInt(start*60);
            return "Дождь с запада около "+(m/60).ToString("00")+":"+(m%60).ToString("00")+".";
        }
        return wetRoad>.38f?"Дождь прошёл. Осторожнее на мокром гравии.":"До полуночи без осадков. У озера комары.";
    }
    bool AtTV=>!driving&&!onTractor&&!onBus&&!boating&&!rangefinder&&!glasses&&hand==null&&action==ActionType.Other&&activeSpot!=null&&activeSpot.key=="television";
    float TVAngle(){
        // Keep the whole tube visible from any spot in front of the cabinet.
        Vector3 axis=telly.position-cam.transform.position;
        float ease=1-Exp(-13*dt);
        yaw=LerpAngle(yaw,Atan2(axis.x,axis.z)*Rad2Deg,ease);
        pitch=LerpAngle(pitch,-Asin(Clamp(axis.normalized.y,-1,1))*Rad2Deg,ease);
        return Clamp(2*Atan2(.436f,axis.magnitude)*Rad2Deg,18,53);
    }
    void ChangeStation(){
        tvChannel=(tvChannel+1)%4;Cue("click");if(tvChannel>0)Cue("tvSnow",.131f);
        TuneTV();
        string message=tvChannel switch{
            1=>"Спорт   •   Чемпионат района по метанию резинового сапога",
            2=>"Прогноз   •   "+ReportSky(),
            3=>"Новости   •   Ищут трактор. Тракториста уже нашли.",
            _=>"Телевизор выключен"
        };
        Say(message,4.12f);stress=Max(0,stress-8);
    }
    void TuneTV(){
        tvChannel=Clamp(tvChannel,0,3);
        lastStation=tvChannel;filmNumber=-1;
        tvSpeaker.Stop();tvSpeaker.volume=0;
        telly.gameObject.SetActive(tvChannel>0);
        if(tvChannel==0)return;
        tvRun=0;lockSync=.276f;
        if(clips.TryGetValue(soundtrack[tvChannel],out AudioClip audio)){
            tvSpeaker.clip=audio;tvSpeaker.loop=true;tvSpeaker.Play();
        }
    }
    void TVFrame(){
        if(lastStation!=tvChannel)TuneTV();
        if(tvChannel==0)return;
        float d=Vector3.Distance(cam.transform.position,telly.position);
        tvRun+=dt;lockSync=Max(0,lockSync-dt);
        tvSpeaker.volume=.306f*Mix(16,6.04f,d);
        if(d>23.42f)return;
        int film=tvChannel==1?0:tvChannel==2?LocalSky()+1:4;
        if(film!=filmNumber){
            var tex=telecast[film];
            if(!tex){
                tex=new Texture2D(2,2,TextureFormat.RGB24,false,false);
                var data=Resources.Load<TextAsset>("Lahetys"+filmReel[film]);
                tex.LoadImage(data.bytes,true);
                tex.wrapMode=TextureWrapMode.Clamp;tex.filterMode=FilterMode.Bilinear;
                tex.name="UHF "+filmReel[film];
                telecast[film]=tex;
            }
            kinescope.mainTexture=tex;filmNumber=film;
        }
        float time=tvSpeaker.isPlaying?tvSpeaker.time:tvRun;
        int rows=tvChannel==1?12:tvChannel==2?4:8;
        int rate=tvChannel==1?12:tvChannel==2?8:10;
        int frame=FloorToInt(time*rate)%(8*rows);
        kinescope.SetVector("_Signal",new Vector4(frame,rows,Mix(0,.249f,lockSync),Repeat(tvRun,151)));
        screenGlow.intensity=(tvChannel==1?.71f:.529f)+.089f*Sin(14*time)+.046f*Sin(29*time);
    }
    void ReleaseTV(){
        if(kinescope)Destroy(kinescope);
        foreach(var t in telecast)if(t)Destroy(t);
    }
}
}
