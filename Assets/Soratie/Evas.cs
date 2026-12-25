using UnityEngine;
using static UnityEngine.Mathf;
using static Soratie.Art;
namespace Soratie {
public partial class Game {
    enum Snack { Pop,Milk,Coffee,Water,Cold,Grilled,Bread,Fork,Half,Roast }
    readonly Transform[] provisions=new Transform[10];
    Transform raisedFood;
    Snack meal;
    bool serving,sampled;
    float foodClock;
    void FitSnacks(){
        string[] names={"EvLimsa","AvattuMaito","KahviMuki","VesiMuki","EvMakkara0","EvMakkara2","RuisPala","Haarukka","EvMakkara1","EvMakkara3"};
        for(int i=0;i<names.Length;i++){
            var t=provisions[i]=art.Model(names[i],cam.transform,default);
            if(i<2)Draw(Root("Etiketti",t,default),packPrint[i==0?3:0],groceryInk,false);
            SetLayer(t,Interact);
            foreach(var mesh in t.GetComponentsInChildren<Renderer>())mesh.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            t.localScale=Vector3.one*(i==1?.774f:i==0?.897f:1);
            t.gameObject.SetActive(false);
        }
    }
    bool SnackHands=>handsVisible&&!rangefinder&&!glasses&&!shoppingHands&&!serviceMode&&hand==null&&!spanner&&bodyTool<0&&airTask==0&&!onTractor&&!ropeHeld&&!boating&&!afloat&&!Fishing&&!dancing&&ladderTrip<=0&&!Examining;
    void PutDownFood(){
        serving=false;
        if(raisedFood)raisedFood.gameObject.SetActive(false);
        raisedFood=null;
    }
    void Serve(Snack portion){
        PutDownFood();
        meal=portion;sampled=false;foodClock=0;serving=true;
        if(meal==Snack.Pop)Cue("korkki",.172f);
        if(meal==Snack.Water||meal==Snack.Coffee)Cue("kahvikuppi",.206f);
        if(SnackHands){
            raisedFood=provisions[(int)meal];
            raisedFood.gameObject.SetActive(true);
        }
    }
    void SnackFrame(){
        if(!serving)return;
        foodClock+=dt;
        bool sipping=meal<=Snack.Water;
        bool cup=meal==Snack.Water||meal==Snack.Coffee;
        bool sausage=meal==Snack.Grilled||meal==Snack.Cold;
        if(raisedFood&&!SnackHands){raisedFood.gameObject.SetActive(false);raisedFood=null;}
        if(!sampled&&foodClock>.806f){
            sampled=true;
            Cue(sipping?"kulaus":meal==Snack.Bread?"ruis":"purema",sipping?.161f:.182f);
            if(raisedFood&&sausage){
                raisedFood.gameObject.SetActive(false);
                raisedFood=provisions[meal==Snack.Cold?(int)Snack.Half:(int)Snack.Roast];
                raisedFood.gameObject.SetActive(true);
            }
        }
        float finish=sipping?2.14f:1.88f;
        if(foodClock>finish){
            PutDownFood();
            if(cup)Cue("kahvikuppi",.163f);
            return;
        }
        if(!raisedFood)return;
        float lift=Mix(0,.349f,foodClock)*(1-Mix(finish-.367f,finish,foodClock));
        float tilt=Mix(.421f,.869f,foodClock)*(1-Mix(finish-.941f,finish-.477f,foodClock));
        float sip=reducedMotion?0:tilt*Sin(17.6f*(foodClock-.795f));
        float fov=Clamp(Tan(cam.fieldOfView*.5f*Deg2Rad)/.675f,.74f,1.37f);
        Vector3 start=V(.298f,-.536f*fov,.29f);
        Vector3 shown=V(.146f,(cup?-.116f:-.141f)*fov,driving?.329f:.412f);
        Vector3 lip=cup?V(.036f,-.103f*fov,.141f):V(.046f,-.136f*fov,.185f);
        if(sausage||meal==Snack.Fork)lip=V(.014f,-.131f*fov,.178f);
        else if(meal==Snack.Bread)lip=V(.035f,-.124f*fov,.149f);
        Vector3 center=Vector3.Lerp(Vector3.Lerp(start,shown,lift),lip,tilt);
        center+=V(.012f*Sin(PI*tilt),sip*.0027f,0);
        float angle=(sipping?cup?-44:-86:-62)+sip*1.7f;
        float roll=sausage?5:meal==Snack.Fork?14:9;
        var rot=Quaternion.Slerp(Q(24,-1,-17),Q(sipping?0:-9,13,roll),lift);
        rot=Quaternion.Slerp(rot,Q(angle,cup?12:-5,13),tilt);
        Vector3 grasp=GraspPoint;
        raisedFood.localRotation=rot;
        raisedFood.localPosition=center-rot*Vector3.Scale(raisedFood.localScale,grasp);
    }
    Vector3 GraspPoint=>meal switch{
            Snack.Pop=>V(.022f,.067f,0),
            Snack.Milk=>V(.041f,.077f,-.006f),
            Snack.Coffee or Snack.Water=>V(.081f,.058f,0),
            Snack.Bread=>V(.027f,.019f,.01f),
            Snack.Fork=>V(.005f,.066f,0),
            _=>V(-.009f,.058f,.007f)
        };
    void SnackGrip(){
        if(driving){
            ControlPose();SteerGrip(leftGlove);
        }else leftGlove.Hide();
        bool cup=meal==Snack.Water||meal==Snack.Coffee;
        float curl=meal==Snack.Milk?.413f:cup?.79f:meal==Snack.Pop?.59f:meal==Snack.Fork?.905f:.79f;
        var elbow=cam.transform.TransformPoint(V(.33f,-.394f,-.175f));
        var wrist=raisedFood.rotation*Q(-13,-18,cup?-88:-97);
        var pt=GraspPoint;
        rightGlove.Grip(raisedFood.TransformPoint(pt),wrist,curl,elbow,dt,true);
    }
}
}
