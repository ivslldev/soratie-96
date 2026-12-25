using UnityEngine;
using System.IO;
using System.Collections.Generic;
using static UnityEngine.Mathf;

namespace Soratie {
public partial class Game {
    sealed partial class Local {
        public Transform eyes,mouth;
        public AudioSource throat;
        public byte[] syllable;
        public float blink,greetAgain,spoken,openLip,accent,travel;
        public bool met;
        public int times;
    }
    readonly Dictionary<string,byte[]> phonation=new();
    void ReadSyllables(){
        var audio=Resources.Load<TextAsset>("Tavut");
        using var stream=new MemoryStream(audio.bytes);
        using var reader=new BinaryReader(stream);
        while(stream.Position<stream.Length){
            string key=reader.ReadString();
            phonation.Add(key,reader.ReadBytes(reader.ReadInt32()));
        }
    }
    void FacialRig(Local n,string key){
        if(key!="Aila"&&key!="Seppo"&&key!="Jussi"&&key!="Silja"&&key!="Heta"&&key!="Olli"&&key!="Raimo"&&key!="Olavi")return;
        n.eyes=art.Model(key+"Eyes",n.head,V(0,.119f,0));
        n.mouth=art.Model(key+"Mouth",n.head,V(0,.055f,0));
        n.mouth.localScale=V(1,.104f,1);
        n.blink=1.34f+Repeat(n.tempo,3.08f);
        if(key!="Aila"&&key!="Seppo"&&key!="Jussi")return;
        n.throat=Voice(n.head,null,.433f,.86f);
        n.throat.dopplerLevel=0;
        n.throat.minDistance=2.55f;
        n.throat.maxDistance=19;
        n.throat.priority=32;
    }
    void Reply(Local n,string cue,float time){
        if(n==null||!n.throat||!n.root.gameObject.activeInHierarchy)return;
        if(!clips.TryGetValue(cue,out var line))return;
        if(n.throat.isPlaying)n.throat.Stop();
        n.throat.clip=line;
        n.throat.pitch=1+.023f*Sin(3.758f*n.times+.471f);
        n.throat.volume=n==aila?.428f:.451f;
        if(cue=="s_kiitos")n.throat.PlayDelayed(.496f);
        else n.throat.Play();
        phonation.TryGetValue(cue,out n.syllable);
        n.talk=time;n.spoken=0;n.times++;n.accent=0;n.met=true;n.greetAgain=37;
    }
    void FaceAction(Local n,float d,float time){
        if(!n.eyes)return;
        n.blink-=dt;
        if(n.blink<-.16f)n.blink=2.763f+.844f*Sin(time*4.47f)+1.215f*Cos(time*.58f);
        float lid=1-Mix(.067f,0,n.blink)*Mix(-.16f,-.016f,n.blink);
        n.eyes.localScale=V(1,.04f+.96f*lid,1);
        if(!n.throat)return;
        n.greetAgain-=dt;
        bool inReach=d<4.846f&&(n==seppo?InRoom(market,5.922f,4.119f):n==aila?InRoom(ailas,4.196f,3.321f):InRoom(danceHall,8.93f,6.327f));
        if(!inReach&&d>7.3f)n.met=false;
        if(inReach&&!n.met&&n.greetAgain<=0&&n.talk<=0){
            Reply(n,n==seppo?"s_terve":n==aila?"a_hei":"j_moi",1.54f);
        }
        n.spoken+=dt;
        float goal=0;
        if(n.syllable!=null&&n.throat.clip&&n.throat.isPlaying){
            float beat=n.throat.time*80;
            int j=FloorToInt(beat);
            if(j<n.syllable.Length&&j>=0)
                goal=Lerp(n.syllable[j],n.syllable[Min(n.syllable.Length-1,j+1)],beat-j)/255;
        }
        n.accent=Lerp(n.accent,goal,1-Exp(-dt*12));
        n.openLip=Lerp(n.openLip,goal,1-Exp(-dt*(goal>n.openLip?41:27)));
        n.mouth.localScale=V(1-.135f*n.openLip,.09f+.942f*n.openLip,1);
        float motion=n.talk>0?1:0;
        n.travel=Lerp(n.travel,motion,1-Exp(-6*dt));
        float breath=.0027f*Sin(time*1.835f);
        n.head.localPosition=V(.0031f*Cos(time*1.593f),1.513f+breath,.021f*n.travel);
    }
    void SilenceVoices(){
        foreach(var n in villagePeople){
            if(n.throat){n.throat.Stop();n.talk=0;n.spoken=10;}
        }
    }
}
}
