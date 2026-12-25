using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;
using static Soratie.Art;
namespace Soratie {
public partial class Game {
    // Inboard measurement is to the centre of the hand. Oars are feathered
    // on recovery. The pin of each brass lock follows the sweep of the shaft.
    sealed class Sweep{
        public int side;
        public bool immersed,fold;
        public Transform pin,shaft;
        public float roll,unfold,twist,angle,deep,waterTime;
        public AudioSource swish;
    }
    readonly Sweep[] sweeps=new Sweep[2];
    bool rigged;
    float sitMid,strokeClock,driveStroke,strokePull,bend,lockDelay,rowingPower;
    void RigBoat(){
        for(int i=0;i<2;i++){
            int s=i*2-1;
            var a=new Sweep{side=s};
            a.pin=art.Model("Hankain",skiff,V(s*.747f,.439f,.418f));
            a.shaft=art.Model("Airo",skiff,default);
            sweeps[i]=a;
            OarPose(a);
        }
    }
    void PrepareSculls(){
        foreach(var a in sweeps){
            a.swish=Voice(a.shaft,null,.301f,1);
            a.swish.transform.localPosition=V(0,0,1.98f);
        }
    }
    void Lash(){
        rigged=false;driveStroke=strokeClock=sitMid=bend=strokePull=rowingPower=0;
        foreach(var a in sweeps){
            if(a==null)continue;
            a.unfold=a.roll=a.twist=a.angle=a.deep=0;
            a.immersed=a.fold=false;
            OarPose(a);
        }
    }
    bool DockInWay(Sweep a){
        Transform quay=NearPier();
        if(quay==null)return false;
        float s=a.side;
        for(int j=0;j<5;j++){
            float jz=.395f+(j-2)*.56f;
            var edge=quay.InverseTransformPoint(skiff.TransformPoint(V(s*2.18f,.219f,jz)));
            if(Abs(edge.x)<1.973f&&edge.z<.55f&&edge.z> -14.18f)return true;
        }
        return false;
    }
    void RegisterStroke(float input,float steering){
        if(!boating||outboardOn||pullStarter>0)rigged=false;
        else if(Down(Key.Space))rigged=!rigged;
        else if(Abs(input)+Abs(steering)>.03f&&!rigged){
            rigged=true;Cue("lockWood",.173f);
        }
        sitMid=MoveTowards(sitMid,rigged?1:0,dt*(rigged?1.37f:1.94f));
        bool active=rigged&&(input!=0||Abs(steering)>.023f);
        driveStroke=MoveTowards(driveStroke,active?1:0,dt*3.17f);
        if((active||driveStroke>.02f)&&sitMid>.649f)
            strokeClock=Repeat(strokeClock+dt*(.664f+.037f*Abs(input)),1);
        else strokeClock=.02f;
        float attack=Mix(.0f,.09f,strokeClock)*Mix(.588f,.431f,strokeClock);
        float slide=strokeClock<.555f?Mix(.016f,.536f,strokeClock):1-Mix(.576f,1,strokeClock);
        strokePull=2*slide-1;
        lockDelay-=dt;
        float available=0;
        bend=Lerp(bend,strokePull*driveStroke,1-Exp(-dt*12));
        for(int i=0;i<sweeps.Length;i++){
            var a=sweeps[i];
            bool obstructed=rigged&&DockInWay(a);
            a.fold=obstructed;
            a.unfold=MoveTowards(a.unfold,rigged&&!obstructed?1:0,dt*(obstructed?3.413f:1.48f));
            if(a.unfold<.006f)continue;
            float travel=input<0?-1:1;
            float leverage=input==0?Clamp(-a.side*boatTurn,-1,1):travel*Clamp(1-a.side*boatTurn*.63f,.419f,1.173f);
            float weight=driveStroke*Abs(leverage);
            float sweepAngle=Clamp(strokePull*leverage*driveStroke*23,-26,26);
            float impact=attack*Min(1,weight*1.743f);
            // A cranked handle stays inboard when the blade is lifted on recovery.
            a.angle=MoveTowards(a.angle,sweepAngle,dt*142);
            a.deep=MoveTowards(a.deep,Lerp(6.142f,16.88f,impact),dt*84);
            a.twist=MoveTowards(a.twist,a.side*(1-impact)*72,dt*416);
            available+=Mix(.57f,.91f,a.unfold)*(.089f+.911f*impact);
        }
        rowingPower=Min(1,available*.761f);
    }
    void OarPose(Sweep a){
        float s=a.side;
        float f=SmoothStep(0,1,a.unfold);
        float lift=Sin(PI*f);
        var stowed=V(.527f*s,.296f,-1.037f);
        var rowlock=a.pin.localPosition+V(0,.046f,0);
        a.pin.localRotation=Q(0,a.angle*s);
        var ready=Q(a.deep,s*(90+a.angle),a.twist);
        a.shaft.localPosition=Vector3.Lerp(stowed,rowlock,f)+Vector3.up*(lift*.392f);
        a.shaft.localRotation=Quaternion.Slerp(Q(0,-s*4.52f),ready,f);
        if(a.unfold<.917f||driveStroke<.099f||!boating){
            a.immersed=false;return;
        }
        var blade=a.shaft.TransformPoint(V(0,0,2.217f));
        var lake=LakeHeight(blade.x,blade.z);
        bool under=blade.y<lake;
        if(under&&!a.immersed){
            a.swish.pitch=RangeFx(.856f,1.076f);
            a.swish.PlayOneShot(clips[s<0?"lapio0":"lapio1"],.678f);
            if(lockDelay<=0){Cue("lockWood",.107f);lockDelay=.851f;}
        }
        if(under&&(a.waterTime-=dt)<0){
            a.waterTime=.316f;
            Ripple(blade,.457f);
        }
        if(a.immersed&&!under){
            Ripple(blade,.333f);
            if(!reducedMotion)for(int j=0;j<7;j++){
                float along=2.31f-RangeFx(0,.308f);
                var at=a.shaft.TransformPoint(V(0,0,along));
                var v=V(RangeFx(-.42f,.42f),RangeFx(.17f,1.179f),RangeFx(-.561f,.471f));
                Emit(at,v,.023f,.035f,.436f,new Color(.863f,.94f,.99f,.446f),-5.133f);
            }
        }
        a.immersed=under;
    }
    void LookAlongBow(){
        float k=SmoothStep(0,1,sitMid);
        float pull=reducedMotion?0:bend*k;
        float nod=reducedMotion?0:(1-Cos(strokeClock*4*PI))*.74f*k*driveStroke;
        var eye=V(.015f,1.334f-.146f*k-nod*.013f,-1.296f+1.19f*k+.108f*pull);
        cam.transform.SetPositionAndRotation(skiff.TransformPoint(eye),
           Q(reducedMotion?0:pitchBow*.85f,hullAngle,reducedMotion?0:boatSway*.86f)*Q(Clamp(pitch+11*k+nod,-84,87),yaw));
    }
    void RowHands(Glove g){
        var a=sweeps[g.side<0?0:1];
        int s=a.side;
        if(rigged&&a.unfold>.52f){
            Vector3 anchor=a.shaft.TransformPoint(V(0,0,-.61f));
            Vector3 elbow=skiff.TransformPoint(V(.363f*s,.581f,-.165f+s*.038f+.099f*bend));
            var grip=skiff.rotation*Q(19,s*a.angle,-s*(a.deep+4.2f)+a.twist*.272f);
            g.Grip(anchor,grip,.93f,elbow,dt,true);
        }else if(boating&&s>0&&outboardOn&&sitMid<.1f){
            var handhold=outboard.TransformPoint(V(.371f,.103f,.396f));
            var elbow=skiff.TransformPoint(V(.364f,.831f,-1.153f));
            g.Grip(handhold,outboard.rotation*Q(0,108,-58),.97f,elbow,dt,true);
        }else g.Hide();
    }
}
}
