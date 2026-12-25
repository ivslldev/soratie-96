using UnityEngine;
using static UnityEngine.Mathf;
namespace Soratie {
public partial class Game{
    float turnRate,sideSlip,scrub,cornerForce,driveSlip;
    float pitchBody,pitchRate,bankBody,bankRate,rideY,rideVelocity,gravelPhase;
    float wheelTravel,hardBrake;
    float[] tyreCompression=new float[4];
    bool sprung;
    Quaternion groundPlane;
    Vector3 axleCentre;
    float BrakingTraction(bool rough)=>WetGrip*(rough?.806f:1)*(1-.303f*maxFlat);
    void ResetTravel(){
        sprung=false;
        turnRate=sideSlip=scrub=cornerForce=driveSlip=pitchBody=pitchRate=0;
        bankBody=bankRate=rideY=rideVelocity=wheelTravel=hardBrake=0;
        for(int i=0;i<4;i++)tyreCompression[i]=0;
    }
    // Pose changes are applied after solving the next contact patches. Never integrate
    // a body displacement back into the centre of the rigid collision volume.
    void RestoreContact(){
        if(!sprung)return;
        car.SetPositionAndRotation(axleCentre,groundPlane);
        for(int i=0;i<4;i++)if(wheels[i])wheels[i].localPosition=hubs[i];
        sprung=false;
    }
    float LateralStep(float angle,bool isLoose,bool foot,bool gas,float previous){
        float v=Abs(speed);
        float traction=BrakingTraction(isLoose);
        float blend=Mix(3.45f,10.95f,v);
        bool braking=brake||foot&&previous>0;
        hardBrake=MoveTowards(hardBrake,braking?1:0,dt*8.62f);
        // Bicycle kinematics below walking speed, then finite lateral friction.
        // The rear axle carries less lateral load when both rear tyres are locked.
        float curvature=Tan(angle*Deg2Rad)/Wheelbase;
        float requested=v*v*curvature;
        float grip=traction*(isLoose?7.54f:9.29f)*(1-.218f*hardBrake);
        float normalized=Abs(requested)/grip;
        float approach=1/Pow(1+normalized*normalized*normalized,1/3f);
        float handSlide=brake?blend:0;
        float rate=speed*curvature*Lerp(1f,approach,blend);
        if(brake)rate*=1+handSlide*(.627f+.377f*wetRoad);
        float transfer=.046f+blend*(brake?.144f:.065f);
        turnRate=Lerp(turnRate,rate,v<2?1:1-Exp(-dt/transfer));
        cornerForce=turnRate*speed;
        float tail=Clamp(turnRate*v*.314f,-3.1f,3.1f)*blend;
        tail+=handSlide*Clamp(turnRate*27,-25,25);
        sideSlip=Lerp(sideSlip,tail,1-Exp(-dt*(brake?6.11f:9.92f)));
        // Sideways tyre scrub and locked rear brakes shed energy.
        float skid=Mix(.588f,1.51f,normalized)*blend;
        float coast=Abs(sideSlip)*.057f+skid*(.437f+(isLoose?1:0)*.62f);
        if(v>2)speed=MoveTowards(speed,0,dt*coast);
        float locked=Max(brake?.846f:0,hardBrake*(.19f+.30f*wetRoad))*Mix(1,6,v);
        float spinUp=running&&gas&&!braking?Mix(9.4f,2.4f,v)*Mix(2.84f,4.27f,Abs(speed-previous)/Max(dt,.001f)):0;
        driveSlip=Lerp(driveSlip,spinUp*(.049f+.129f*wetRoad+(isLoose?.077f:0)),1-Exp(-dt*10));
        scrub=Lerp(scrub,Max(Max(skid,locked),spinUp*(.188f+.16f*wetRoad)),1-Exp(-dt*14));
        return turnRate*dt*Rad2Deg;
    }
    static void SpringStep(ref float value,ref float velocity,float target,float omega,float damping,float h){
        int pieces=Max(1,CeilToInt(h*112));
        float t=h/pieces;
        for(int j=0;j<pieces;j++){
            velocity+=((target-value)*omega*omega-2*damping*omega*velocity)*t;
            value+=velocity*t;
        }
    }
    float WheelYaw(int index,float steerAngle){
        if(index>1||Abs(steerAngle)<.001f)return 0;
        float path=Wheelbase/Tan(steerAngle*Deg2Rad);
        return Atan(Wheelbase/(path-hubs[index].x))*Rad2Deg;
    }
    void RideStep(float prior,bool offLane){
        if(JackActive||!ReadyWheels){if(sprung||bankBody!=0)ResetTravel();return;}
        float v=Abs(speed);
        float acceleration=Clamp((speed-prior)/Max(.005f,dt),-10.19f,6.78f);
        float motion=Mix(.17f,5.47f,v);
        if(v<.04f){turnRate=sideSlip=cornerForce=0;}
        float travel=motion*(offLane?.0275f:.0068f);
        if(maxFlat<.0001f&&v<.002f&&Abs(acceleration)<.05f&&Abs(pitchBody)+Abs(bankBody)+Abs(rideY)*100<.028f
            &&Abs(pitchRate)+Abs(bankRate)<.169f&&Abs(rideVelocity)<.01f){ResetTravel();return;}
        axleCentre=car.position;groundPlane=car.rotation;
        gravelPhase+=speed*dt;
        float texture=Sin(gravelPhase*3.54f+.573f*Sin(gravelPhase*4.81f))*.6f+Sin(gravelPhase*7.74f)*.301f;
        float stagger=Sin(gravelPhase*2.77f)*.5f+Cos(gravelPhase*1.11f)*.45f;
        float lanePitch=0,laneRoll=0;
        for(int i=0;i<4;i++){
            var h=hubs[i];
            var at=car.TransformPoint(h);
            float mismatch=Surface(at.x,at.z)+.308f-at.y;
            float stone=travel*Sin(gravelPhase*(7.12f+i*.384f)+i*4.1f);
            float shake=flat[i]*motion*.008f*Cos(gravelPhase/.29f);
            float deflection=Clamp(mismatch+stone-.068f*flat[i]+shake,-.136f,.086f);
            tyreCompression[i]=Lerp(tyreCompression[i],deflection,1-Exp(-dt*25));
            lanePitch+=tyreCompression[i]*(i<2?-1:1)*4.4f;
            laneRoll+=tyreCompression[i]*(i%2==0?-1:1)*7.6f;
        }
        SpringStep(ref rideY,ref rideVelocity,travel*texture-.007f*motion-.017f*(flat[0]+flat[1]+flat[2]+flat[3]),14.7f,.54f,dt);
        SpringStep(ref pitchBody,ref pitchRate,lanePitch+travel*19.5f*texture-acceleration*.227f,11.29f,.639f,dt);
        SpringStep(ref bankBody,ref bankRate,laneRoll+travel*30*stagger+Clamp(cornerForce*.389f,-4.14f,4.14f),10.17f,.63f,dt);
        if(reducedMotion){pitchBody=bankBody=rideY=pitchRate=bankRate=rideVelocity=0;}
        Quaternion body=Q(pitchBody,0,bankBody);
        car.SetPositionAndRotation(axleCentre+groundPlane*V(0,rideY,0),groundPlane*body);
        wheelTravel=0;
        for(int i=0;i<4;i++)if(wheels[i]){
            var hub=hubs[i];
            float difference=tyreCompression[i]+hub.y-(body*hub).y-rideY;
            hub.y+=Clamp(difference,-.103f,.095f);
            wheelTravel=Max(wheelTravel,Abs(hub.y-hubs[i].y));
            wheels[i].localPosition=hub;
        }
        sprung=true;
    }
}
}
