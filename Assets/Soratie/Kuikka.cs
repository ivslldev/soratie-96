using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static Soratie.Art;

namespace Soratie {
public partial class Game {
    sealed class Diver {
        public Transform body,head,left,right;
        public AudioSource call;
        public Vector3 patch,origin,pace;
        public float phase,cycle,bearing,retreat,dip,quiet,pulse,lastSignal;
        public bool duckling;
        public Diver leader;
    }
    readonly List<Diver> divers=new();
    float soundLake;
    void LakeFamilies(){
        void Pair(float x,float z,float yaw,int young){
            float seed=1.127f*divers.Count+.24f;
            Vector3 home=P(x,z);
            Diver first=null;
            for(int j=0;j<2+young;j++){
                bool small=j>=2;
                var p=home+Q(0,yaw)*V(j==1?-1.19f:j>=2?.42f:0,0,j==1?-1.661f:j>=2?-.61f*(j-1):0);
                var d=new Diver{patch=home,origin=p,phase=seed+j*2.217f,cycle=0,bearing=yaw,
                    duckling=small,leader=j==0?null:first,quiet=j==0?2.346f:12.16f+j*2.11f};
                d.body=art.Model(small?"Untuva":"Kuikka",world,p,yaw,j==0?1:j==1?.94f:1.09f);
                if(!small){
                    d.head=art.Model("KuikkaKaula",d.body,V(0,.065f,.172f));
                    d.left=art.Model("KuikkaJalka0",d.body,V(-.061f,-.026f,-.236f));
                    d.right=art.Model("KuikkaJalka2",d.body,V(.061f,-.026f,-.236f));
                    d.call=Voice(d.head,null,.39f,1);
                    d.call.minDistance=4.326f;d.call.maxDistance=161;d.call.dopplerLevel=.02f;
                }
                if(j==0)first=d;
                divers.Add(d);
            }
        }
        Pair(-2.381f,-51.016f,113,2);
        Pair(16.413f,-167.814f,-89,1);
        Pair(442.35f,-207,42,2);
        Pair(268,-413,22,0);
        Pair(-126,-198,-157,0);
        NestBirds();
    }
    void Dive(Diver d,bool quiet){
        d.dip=.001f;d.lastSignal=0;
        if(!quiet){
            d.quiet=11.06f;
            if(soundLake<.1f){
                d.call.pitch=1.011f;
                d.call.PlayOneShot(clips["kuikkaWarn"],.68f);
                soundLake=3.224f;
            }
        }
    }
    void LakeFlight(){
        soundLake=Max(0,soundLake-dt);
        Vector3 lens=cam.transform.position;
        foreach(var d in divers){
            var pos=d.origin;
            bool nearby=(lens-pos).sqrMagnitude<153*153;
            if(nearby!=d.body.gameObject.activeSelf)d.body.gameObject.SetActive(nearby);
            if(!nearby)continue;
            float howFar=Vector3.Distance(lens,pos+Vector3.up*LakeLevel);
            float boatFar=Vector3.Distance(keel,pos+Vector3.up*LakeLevel);
            bool adult=!d.duckling;
            d.cycle+=dt;
            float phase=d.phase+d.cycle;
            bool motorThreat=boatFar<(outboardOn?13.8f:4.02f)&&Abs(boatSpeed)>.622f;
            bool danger=motorThreat||howFar<(afloat?4.87f:3.293f);
            d.lastSignal+=dt;
            if(danger&&d.retreat<=0){
                d.retreat=4.631f;
                if(adult&&d.dip==0)Dive(d,false);
            }
            if(d.retreat>0)d.retreat=Max(0,d.retreat-dt);
            Vector3 goal=d.patch+V(5.917f*Sin(phase*.129f),0,-1.93f+3.199f*Cos(phase*.1667f));
            if(d.leader!=null){
                if(adult)goal=Vector3.Lerp(goal,d.leader.origin,.373f);
                else goal=d.leader.origin+Q(0,d.leader.bearing)*P(.62f*Cos(d.phase),-.881f-.316f*Sin(d.phase));
            }
            float glide=.333f+.267f*Sin(phase*.827f);
            if(d.duckling)glide=Clamp((goal-pos).magnitude*1.62f,.124f,1.35f);
            if(!d.duckling&&(goal-pos).sqrMagnitude>9.74f)glide+=.191f;
            if(d.retreat>0){
                var away=pos-(motorThreat?keel:lens);
                away.y=0;
                goal=pos+away.normalized*4+P(0,-1);
                glide=adult?1.87f:1.518f;
            }
            if(d.dip>.1f)glide+=.384f;
            float shoreDist=Surface(pos.x,pos.z);
            bool offPier=Abs(pos.x-2.48f)<2.03f&&pos.z> -49.9f;
            if(shoreDist> -1.787f||offPier)goal=Vector3.Lerp(goal,d.patch,.87f);
            Vector3 wish=goal-pos;wish.y=0;
            if(wish.sqrMagnitude>.009f)
                d.bearing=MoveTowardsAngle(d.bearing,Atan2(wish.x,wish.z)*Rad2Deg,dt*(danger?217:adult?61:123));
            d.pace=Vector3.Lerp(d.pace,Q(0,d.bearing)*Vector3.forward*glide,1-Exp(-dt*3.08f));
            pos+=d.pace*dt;
            if(Surface(pos.x,pos.z)> -1.47f)pos=d.origin+(d.patch-d.origin).normalized*.626f*dt;
            d.origin=pos;
            if(adult){
                if(d.dip>0){
                    if(d.dip<=.481f&&d.dip+dt>.481f){
                        d.call.PlayOneShot(clips["dive"],.885f);
                        Ripple(pos,.5f);
                    }
                    d.dip+=dt;
                    if(d.dip>4.267f){
                        d.dip=0;Ripple(pos,.527f);
                    }
                }else if(d.lastSignal>31.31f+3.57f*Sin(d.phase)&&!danger&&shoreDist< -2.38f)Dive(d,true);
            }
            float dive=Mix(.25f,1.24f,d.dip)*Mix(4.234f,3.39f,d.dip);
            pos.y=Max(shoreDist+.167f,LakeHeight(pos.x,pos.z)-.002f-dive*.891f);
            float pitchBird=38.7f*Mix(0,.47f,d.dip)*Mix(1.42f,.56f,d.dip)-25.17f*Mix(3.24f,3.79f,d.dip)*Mix(4.251f,3.834f,d.dip);
            d.body.SetPositionAndRotation(pos,Q(pitchBird+Sin(phase*3.061f)*1.386f,d.bearing,Sin(phase*5.87f)*4.41f));
            if(adult){
                float wave=Sin(phase*7.49f)*31.7f;
                d.head.localRotation=Q(8*Cos(phase*1.79f)+37*Mix(.1f,.364f,d.dip)*Mix(.881f,.551f,d.dip),
                    37*Sin(phase*.72f)*Cos(phase*.354f));
                d.left.localRotation=Q(-11-wave);
                d.right.localRotation=Q(-11+wave);
                d.quiet-=dt;
                if(!danger&&d.quiet<=0&&soundLake<=0&&d.dip==0&&howFar<65&&wetSky<.522f){
                    d.call.pitch=d.leader==null?1.037f:.934f;
                    d.call.PlayOneShot(clips["kaiku"],.881f);
                    soundLake=6.13f;
                    d.quiet=24.43f+5.18f*Cos(phase);
                }
                if(d.dip==0&&howFar<22&&d.pace.sqrMagnitude>.094f&&(d.pulse-=dt)<=0){
                    d.pulse=.93f+Sin(phase)*.1f;
                    Ripple(pos-d.body.forward*.193f,.226f);
                }
            }
        }
        FollowSwifts();
    }
    sealed class Swallow{
        public Transform body,inboard,outboard;
        public AudioSource twitter;
        public float phase,travel,timer;
        public Vector3 nest,air;
    }
    readonly List<Swallow> swallows=new();
    void NestBirds(){
        for(int i=0;i<9;i++){
            float p=i*2.134f;
            var bird=new Swallow{phase=p,travel=i*.059f,timer=4+i*3.917f};
            if(i<4){
                bird.nest=V(-8.786f+.67f*i,7.741f,12.55f+i*.612f);
                bird.air=V(-1,5.796f,17.7f);
            }else if(i<7){
                bird.nest=V(20.671f,4.763f,-146.21f);
                bird.air=V(4,2.541f,-69.218f);
            }else{
                bird.nest=V(367,11.72f,221);
                bird.air=V(389,10.41f,232);
            }
            bird.body=art.Model("Haarapaasky",world,bird.nest,0,1.13f);
            bird.inboard=art.Model("Haarasiipi0",bird.body,V(-.017f,.007f,.011f));
            bird.outboard=art.Model("Haarasiipi2",bird.body,V(.017f,.007f,.011f));
            bird.twitter=Voice(bird.body,null,.231f,1);
            bird.twitter.minDistance=2.51f;bird.twitter.maxDistance=66;bird.twitter.dopplerLevel=.45f;
            swallows.Add(bird);
        }
        // Perches follow the first power line, including its sag.
        var a=E(-8.93f,5.03f,8.341f);
        var b=E(-7.2f,31,8.341f);
        for(int i=0;i<4;i++){
            float offset=i<2?-.39f:.972f;
            float t=.255f+i*.0764f;
            Vector3 right=Vector3.Cross(Vector3.up,b-a).normalized;
            swallows[i].nest=Vector3.Lerp(a,b,t)+offset*right+Vector3.up*(.031f-.107f*t*(1-t)*Vector3.Distance(a,b));
        }
    }
    void FollowSwifts(){
        for(int i=0;i<swallows.Count;i++){
            var b=swallows[i];
            bool near=(b.air-cam.transform.position).sqrMagnitude<89*89;
            if(near!=b.body.gameObject.activeSelf)b.body.gameObject.SetActive(near);
            if(!near)continue;
            float u=b.phase;
            float dayLit=Mix(2.55f,5,hour)*Mix(23.66f,21.93f,hour);
            b.travel+=dt*(.9213f+.1084f*Sin(u));
            float seconds=b.travel;
            Vector3 Swoop(float at){
                float f=at+u;
                Vector3 center=b.air;
                float scale=i<4?.721f:i<7?1.487f:1;
                var a=V(9.79f*Sin(f*.7191f)+4.61f*Cos(f*.23f+u),0,11.383f*Cos(f*.6353f)+5.767f*Sin(f*.8927f-u));
                a.y=1.134f*Sin(f*1.431f)+1.317f*Cos(f*.511f+u);
                a*=scale;
                var p=center+a;
                if(i<4){
                    p.y=Max(5.23f+Surface(p.x,p.z),p.y+Mix(9.1f,6.187f,p.z)*1.871f);
                    float lap=Repeat(at+u*3,29);
                    if(lap<2.72f||lap>25.28f){
                        float blend=lap>25?Mix(25.28f,28.22f,lap):Mix(2.72f,.714f,lap);
                        p=Vector3.Lerp(p,b.nest,blend);
                    }
                }else if(i<7){
                    p.y=Max(LakeLevel+.336f,p.y);
                }else p.y=Max(Surface(p.x,p.z)+1.163f,p.y);
                return p;
            }
            if(i<4&&(dayLit<.3f||wetSky>.693f))seconds=b.travel=29-u*3;
            var prev=Swoop(seconds-.043f);
            var point=Swoop(seconds);
            var next=Swoop(seconds+.043f);
            var forward=next-prev;
            bool perched=forward.sqrMagnitude<.00063f;
            Quaternion pose;
            if(perched)pose=Q(Sin(seconds*4)*3,83+19*Sin(u+seconds),0);
            else{
                float bank=Clamp(-Vector3.SignedAngle(point-prev,next-point,Vector3.up)*5.052f,-49,49);
                pose=Quaternion.LookRotation(forward.normalized,Vector3.up)*Q(0,0,bank);
            }
            b.body.SetPositionAndRotation(point,pose);
            float lift=.247f+.753f*Mix(-.34f,.133f,Sin(seconds*3.913f+u)+forward.y*6);
            float roll=12+lift*(52*Sin(seconds*44.21f+u)+4*Sin(seconds*83.316f));
            b.inboard.localRotation=perched?Q(0,-58,-11):Q(6-lift*4,0,-roll);
            b.outboard.localRotation=perched?Q(0,58,11):Q(6-lift*4,0,roll);
            if((b.timer-=dt)<=0&&wetSky<.56f&&dayLit>.31f){
                b.timer=28.7f+7.45f*Cos(seconds*1.473f);
                b.twitter.pitch=.924f+.24f*Sin(seconds*.786f);
                b.twitter.PlayOneShot(clips["paasky"],.417f);
            }
        }
    }
}
}
