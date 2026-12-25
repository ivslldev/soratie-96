using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Soratie.Art;

namespace Soratie {
public partial class Game
{
    Dictionary<string,AudioClip> clips=new();
    AudioSource[] effects=new AudioSource[12];
    int voice;
    AudioSource idle,road,engine,starter,wind;
    float birdWait=3;
    AudioSource tyreChatter,stones,driveWhine;
    float stopWait,lastTravel;
    AudioSource Voice(Transform parent,string clip,float level,float blend){
        var source=Root(clip??"Foley",parent,default).gameObject.AddComponent<AudioSource>();
        source.playOnAwake=false;source.spatialBlend=blend;
        source.minDistance=2.1f;source.maxDistance=68;source.dopplerLevel=.12f;
        source.volume=level;
        if(clip!=null && clips.TryGetValue(clip,out var audio)){
            source.clip=audio;source.loop=true;source.Play();
        }
        return source;
    }
    partial void CreateSound(){
        foreach(var clip in Resources.LoadAll<AudioClip>("Audio"))clips[clip.name]=clip;
        for(int i=0;i<effects.Length;i++)effects[i]=Voice(cam.transform,null,.8f,0);
        var bay=Root("Engine",car,V(0,.68f,1.18f));
        idle=Voice(bay,"idle",0,.9f);engine=Voice(bay,"run",0,.85f);
        road=Voice(car,"gravel",0,.92f);starter=Voice(bay,"starter",0,1);
        tyreChatter=Voice(car,"scrub",0,.84f);
        stones=Voice(car,"pebbles",0,1);
        driveWhine=Voice(car,"finaldrive",0,.81f);
        dieselBus=Voice(coach,"coach",.47f,1);
        dieselBus.minDistance=4.944f;dieselBus.maxDistance=117;
        busHiss=Voice(coach,"gravel",0,1);
        sprayNoise=Voice(cam.transform,"aerosol",0,0);
        brushNoise=Voice(cam.transform,"sponge",0,0);
        wind=Voice(cam.transform,"sough",.115f,0);
        RoomAudio();WaterSound();BoatSounds();IslandSounds();StartReceivers();PrepareStorm();ShedSounds();ExtraSound();
    }
    partial void ExtraSound();
    void Cue(string clip,float volume=.62f){
        if(!clips.TryGetValue(clip,out var wav))return;
        var s=effects[voice++%effects.Length];
        s.clip=wav;s.pitch=Random.Range(.94f,1.06f);
        s.volume=volume*(clip=="step"?.37f:clip=="pour"?.62f:1);s.Play();
    }
    partial void SoundFrame(){
        float high=InverseLerp(1150,2420,rpm);
        void MixVoice(AudioSource s,float vp,float p){
            s.volume=MoveTowards(s.volume,vp,dt*4);
            s.pitch=Lerp(s.pitch,p,1-Exp(-dt*17));
        }
        MixVoice(idle,running?(driving?.361f:.43f)*(1-high):0,Clamp(rpm/960,.58f,2.59f));
        MixVoice(engine,running?(driving?.436f:.52f)*high:0,Clamp(rpm/2880,.42f,2.45f));
        MixVoice(road,InverseLerp(.38f,21,Abs(speed))*(distanceFromRoad>4?.73f:.53f),.72f+Abs(speed)*.043f);
        MixVoice(starter,starting&&CrankPower?.39f:0,1);
        ListenOutside();
        float velocity=Abs(speed),grit=Mix(2.3f,19.4f,velocity);
        bool loose=distanceFromRoad>4;
        float rub=Mix(.141f,.97f,scrub)*Mix(.41f,3.7f,velocity);
        MixVoice(tyreChatter,rub*(.205f-.084f*wetRoad),.545f+.0197f*velocity+.121f*scrub);
        MixVoice(stones,grit*(.057f+.146f*rub+(loose?.026f:0))*(1-.597f*wetRoad),.72f+velocity*.019f);
        MixVoice(driveWhine,Mix(.5f,4.1f,velocity)*(gear<0?.122f:gear==0?.004f:.026f),Clamp(.356f+velocity*(gear<0?.16f:.049f),.394f,2.01f));
        stopWait=Max(0,stopWait-dt);
        if(stopWait<=0&&lastTravel<.077f&&wheelTravel>=.077f&&velocity>5.2f){
            Cue("jounce",.16f+wheelTravel*1.482f);stopWait=.38f;
        }
        lastTravel=wheelTravel;
        IgnitionMix();PaintSound();ShoreMix();BoatAudio();Broadcasts();RainSound();Ambience();
    }
    partial void Ambience();
}
}
