using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;
using static Soratie.Art;

namespace Soratie {
public partial class Game {
    sealed class Receiver {
        public Transform speaker,pointer;
        public int selected,playing;
        public AudioSource sound;
        public AudioLowPassFilter filter;
        public float switched;
    }
    readonly Receiver portable=new(),deck=new();
    readonly AudioClip[] music=new AudioClip[4];
    Transform tapeLip,playerLamp;
    float tapePosition,tapeLoad;
    int audioLevel=6;
    const float tapeY=.66f;
    void MakeCabinet(){
        portable.speaker=art.Model("Kipina",world,V(-3.692f,1.438f,-2.665f),87);
        art.Model("RadioShelf",world,V(-3.731f,1.438f,-2.665f),90);
        portable.pointer=art.Model("KipinaPointer",portable.speaker,V(-.13f,.191f,.117f));
        Box(portable.speaker,V(0,.136f,.005f),V(.49f,.28f,.181f));
        Target("homeRadio","Переключить радио",portable.speaker,V(0,.152f,.129f),.252f,2.27f,"KIPINÄ 204");
        deck.speaker=Root("ASA-FM",car,V(.12f,.721f,.326f));
        deck.pointer=art.Model("FMpointer",car,V(.151f,.736f,.386f));
        playerLamp=art.Model("FMlamp",car,V(.227f,.757f,.394f));
        art.Model("FMSlot",car,V(.12f,tapeY,.409f));
        tapeLip=art.Model("Nauha",car,V(.12f,tapeY,.404f));
        Shine(tapeLip,false);Shine(playerLamp,false);
        Shine(portable.pointer,false);Shine(deck.pointer,false);
    }
    void StartReceivers(){
        music[1]=Resources.Load<AudioClip>("Music/Vesilintu");
        music[2]=Resources.Load<AudioClip>("Music/Sorasilta");
        music[3]=Resources.Load<AudioClip>("Music/Linja17");
        foreach(var set in new[]{portable,deck}){
            var a=set.sound=Voice(set.speaker,null,0,1);
            a.loop=true;a.minDistance=2.03f;a.maxDistance=54;
            a.priority=43;a.dopplerLevel=.06f;a.spread=93;
            set.filter=a.gameObject.AddComponent<AudioLowPassFilter>();
            set.filter.cutoffFrequency=5941;
        }
    }
    string Station(int value)=>value switch {
        1=>"91,2   Järviradio   /   Vesilintu",
        2=>"104,8   Radio Tie   /   Sorasilta",
        3=>"Кассета   •   Kesä ’93   /   Linja 17",
        _=>"Радио выключено"
    };
    string ReceiverTitle=>!Connected?"Радио   /   нет питания":Station(deck.selected);
    string RadioTip=>!Power?"Радио   /   нет питания":"ЛКМ или U   Сменить станцию     ПКМ   Выкл.";
    void TurnDial(Receiver device,bool stop=false){
        bool mobile=device==deck;
        if(mobile&&!Connected){Cue("click");Say("Магнитоле нужен заряженный аккумулятор.");return;}
        int was=device.selected;
        int value=stop?0:(was+1)%(mobile&&haveTape?4:3);
        device.selected=value;
        device.switched=.21f;
        if(value==3||was==3){
            Cue("slot",.5f);device.switched=.54f;
        }else{
            Cue("click",.394f);
            if(value!=0)Cue("seek",.095f);
        }
        Say(Station(value),2.86f);
    }
    partial void RadioInput(){
        if(Down(Key.U)||Clicked(Control.Radio))TurnDial(deck);
        else if(dashAim==Control.Radio&&Secondary)TurnDial(deck,true);
        var inc=Down(Key.Equals)||Down(Key.NumpadPlus)?1:Down(Key.Minus)||Down(Key.NumpadMinus)?-1:0;
        if(mouse!=null&&dashAim==Control.Radio){
            float wheel=mouse.scroll.ReadValue().y;
            if(wheel!=0)inc=wheel<0?-1:1;
        }
        if(inc!=0){
            audioLevel=Clamp(audioLevel+inc,0,10);
            Say("Громкость радио    "+audioLevel+" / 10",1.7f);
        }
    }
    void RadioBody(Receiver set,bool carSet){
        if(carSet&&!Connected)set.selected=0;
        var r=set.sound;
        int station=set.selected;
        float vol=carSet?.321f:.297f;
        r.spatialBlend=carSet&&driving?.528f:1;
        if(set.playing==3&&r.isPlaying)tapePosition=r.time;
        if(set.playing!=station||set.switched>0){
            r.volume=MoveTowards(r.volume,0,dt*3.62f);
            set.switched=Max(0,set.switched-dt);
            if(r.volume<=.001f){
                if(set.playing!=0)r.Stop();
                set.playing=0;
                if(station!=0&&set.switched<=0){
                    set.playing=station;r.clip=music[station];
                    if(!r.clip){set.selected=set.playing=0;return;}
                    // Broadcasts run by village time, even when both receivers are off.
                    float time=station==3?tapePosition:(day*24+hour)*300;
                    r.time=Repeat(time,r.clip.length);
                    r.Play();
                }
            }
        }else if(station!=0){
            float distance=Vector3.Distance(set.speaker.position,cam.transform.position);
            float damp=carSet&&!driving&&!doorOpen?.55f:.97f;
            float raw=vol*damp*audioLevel/7f;
            var m=station==3?1.12f:1;
            r.volume=MoveTowards(r.volume,raw*Clamp01((45-distance)*.062f)*m,dt*.57f);
            set.filter.cutoffFrequency=Lerp(carSet&&driving?8729f:carSet&&!doorOpen?1481:6201,926,InverseLerp(2,22,distance));
        }
        bool on=station>0;
        Shine(set.pointer,on&&station!=3);
        var point=set.pointer.localPosition;
        float x=carSet?(station==1?.071f:.176f):(station==1?-.086f:-.173f);
        point.x=MoveTowards(point.x,x,dt*.363f);set.pointer.localPosition=point;
        if(carSet){
            Shine(playerLamp,on);
            tapeLoad=MoveTowards(tapeLoad,station==3?1:0,dt*2.71f);
            Shine(tapeLip,tapeLoad>0);
            tapeLip.localPosition=V(.12f,tapeY,.351f+tapeLoad*.081f);
        }
    }
    void Broadcasts(){RadioBody(portable,false);RadioBody(deck,true);}
    sealed partial class Record {
        public int workshopTuned,dashTuned,volumePlusOne;
        public float spool;
    }
    void SaveRadio(Record r){
        r.spool=tapePosition;r.workshopTuned=portable.selected;r.dashTuned=deck.selected;r.volumePlusOne=audioLevel+1;
    }
    void LoadRadio(Record r){
        foreach(var set in new[]{portable,deck}){
            set.sound.Stop();set.sound.volume=0;set.playing=0;set.switched=0;
        }
        audioLevel=r.volumePlusOne<=0?6:Clamp(r.volumePlusOne-1,0,10);
        tapePosition=Max(0,r.spool);
        portable.selected=Clamp(r.workshopTuned,0,2);deck.selected=Clamp(r.dashTuned,0,haveTape?3:2);
        tapeLoad=deck.selected==3?1:0;
    }
}
}
