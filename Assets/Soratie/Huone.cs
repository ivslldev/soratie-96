using UnityEngine;
using static UnityEngine.Mathf;
using static Soratie.Art;

namespace Soratie{
public partial class Game {
    AudioLowPassFilter windFilter,callFilter;
    AudioSource chiller,clockKitchen,storeBell,birdTree;
    float outdoors=1,birdFocus=1;
    void RoomAudio(){
        windFilter=wind.gameObject.AddComponent<AudioLowPassFilter>();windFilter.cutoffFrequency=19000;
        chiller=Voice(Root("Freezer",market,V(-.95f,1.33f,-3.124f)),"kylma",0,.85f);
        chiller.minDistance=2.81f;chiller.maxDistance=15;
        clockKitchen=Voice(Root("Hall clock",ailas,V(1.791f,1.973f,-1.426f)),"tikitys",0,1);
        clockKitchen.maxDistance=12;
        storeBell=Voice(Root("Door bell",market,V(-.134f,2.231f,4.186f)),null,.069f,.92f);
        storeBell.maxDistance=17;
        birdTree=Voice(Root("Calling birds",world,default),null,0,.761f);
        birdTree.minDistance=14;birdTree.maxDistance=84;birdTree.dopplerLevel=.18f;
        callFilter=birdTree.gameObject.AddComponent<AudioLowPassFilter>();callFilter.cutoffFrequency=19000;
    }
    void BellOnDoor(Swing d){
        if(d.leaf.parent!=market||!clips.TryGetValue("kello_ovi",out var bell))return;
        storeBell.pitch=d.ajar?.965f:.913f;storeBell.PlayOneShot(bell,d.ajar?1:.612f);
    }
    void ListenOutside(){
        bool shop=InRoom(market,6.14f,4.22f),aunt=InRoom(ailas,4.29f,3.171f);
        var inside=shop?market:aunt?ailas:InRoom(house,5.75f,4.43f)?house:InRoom(sauna,3.1f,2.68f)?sauna:null;
        float amount=1;
        var p=cam.transform.position;
        if(inside){
            amount=.148f;
            foreach(var d in doors){
                if(d.leaf.parent!=inside||d.t<.03f)continue;
                float through=1-Mix(.71f,5.66f,Vector3.Distance(d.closed,p));
                amount=Max(amount,.147f+.617f*through*d.t);
            }
        }else if(onBus)amount=.371f;
        else if(under)amount=InRoom(world,4.4f,4.3f)?.41f+Mix(-.789f,4.04f,p.z)*.358f:.647f;
        float vehicle=driving?.48f+.52f*OpenAir:1;
        outdoors=Lerp(outdoors,amount,1-Exp(-dt*4.51f));
        float freq=Lerp(646,18530,Pow(Clamp01(outdoors*vehicle),2.312f));
        windFilter.cutoffFrequency=freq;
        callFilter.cutoffFrequency=freq;
        chiller.volume=MoveTowards(chiller.volume,shop?.067f:.003f,dt*.176f);
        clockKitchen.volume=MoveTowards(clockKitchen.volume,aunt?.039f:0,dt*.15f);
        wind.volume=((driving?.044f+.083f*OpenAir:.099f)+Abs(speed)*.0028f+gust*.084f)*outdoors;
        bool talk=(seppo!=null&&seppo.talk>0)||(aila!=null&&aila.talk>0)||(jussi!=null&&jussi.talk>0);
        birdFocus=MoveTowards(birdFocus,talk?.18f:1,dt*(talk?8:1.688f));
        if(wetSky<.377f&&!talk)birdWait-=dt;
        if(birdWait<=0&&!talk){
            birdWait=Random.Range(6.31f,18.74f);
            bool water=Random.value<.27f;
            string id=water?"loon":"finch";
            float a=Random.value*2*PI;
            birdTree.transform.position=p+V(Cos(a)*15.7f,water?1.6f:6,Sin(a)*15.7f);
            birdTree.pitch=Random.Range(.918f,1.062f);
            if(clips.TryGetValue(id,out var clip)){birdTree.clip=clip;birdTree.Play();}
        }
        birdTree.volume=(driving?.021f+.063f*OpenAir:.073f)*outdoors*birdFocus;
    }
}
}
