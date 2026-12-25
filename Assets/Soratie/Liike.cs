using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static Soratie.Art;
namespace Soratie{
public partial class Game {
    // The live part and its fasteners remain authoritative for saves and raycasts.
    // This small render pool follows the hands only while a part is travelling.
    sealed class SkinPiece {
        public Transform root;
        public MeshFilter mesh;
        public MeshRenderer face;
    }
    readonly List<SkinPiece> travellingPieces=new();
    readonly List<MeshRenderer> sourcePieces=new(22);
    Part shiftingPart;
    Transform partGrip;
    Vector3 tookFrom;
    Quaternion fromRotation;
    bool loweringPart;
    float handlingClock,handlingDuration;
    MaterialPropertyBlock travelInk;
    void EndReach(){
        if(shiftingPart==null)return;
        foreach(var src in sourcePieces)if(src)src.forceRenderingOff=false;
        foreach(var piece in travellingPieces)piece.face.enabled=false;
        shiftingPart=null;
        partGrip.gameObject.SetActive(false);
    }
    void StartReach(Part p,bool fitting){
        Vector3 start=p.model.position;
        Quaternion startRot=p.model.rotation;
        if(shiftingPart==p){
            start=partGrip.position;
            startRot=partGrip.rotation;
        }
        EndReach();
        if(!handsVisible||p==lemonade||changingSave)return;
        if(partGrip==null){
            partGrip=Root("Grip",world,default);
            travelInk=new MaterialPropertyBlock();
        }
        partGrip.gameObject.SetActive(true);
        partGrip.SetPositionAndRotation(start,startRot);
        p.model.GetComponentsInChildren<MeshRenderer>(false,sourcePieces);
        int count=0;
        foreach(var src in sourcePieces){
            if(!src.enabled||!src.sharedMaterial||src.forceRenderingOff||!src.TryGetComponent<MeshFilter>(out var mf)||!mf.sharedMesh)continue;
            src.forceRenderingOff=true;
            if(count>=travellingPieces.Count){
                var t=Root("Piece",partGrip,default);t.gameObject.layer=Interact;
                var skin=new SkinPiece{root=t,mesh=t.gameObject.AddComponent<MeshFilter>(),face=t.gameObject.AddComponent<MeshRenderer>()};
                skin.face.shadowCastingMode=ShadowCastingMode.Off;
                travellingPieces.Add(skin);
            }
            var current=travellingPieces[count++];
            current.mesh.sharedMesh=mf.sharedMesh;
            current.face.sharedMaterial=src.sharedMaterial;
            src.GetPropertyBlock(travelInk);travelInk.SetFloat(depthBiasID,0);current.face.SetPropertyBlock(travelInk);
            current.root.localPosition=p.model.InverseTransformPoint(src.transform.position);
            current.root.localRotation=Quaternion.Inverse(p.model.rotation)*src.transform.rotation;
            current.root.localScale=src.transform.lossyScale;
            current.face.enabled=true;
        }
        shiftingPart=p;loweringPart=fitting;
        handlingClock=0;
        tookFrom=start;fromRotation=startRot;
        handlingDuration=(p.plug?.242f:p==rad||p.Rim?.402f:p.span||p==battery?.373f:.318f)*(reducedMotion?.56f:1);
    }
    // Render offsets are removed before interaction code sees the model.
    // In particular a turn, a pour or a save can never accumulate the sway.
    Transform carriedVisual;
    Vector3 carriedHome;
    Quaternion carriedRest;
    float walkWeight,previousBob,holdYaw,holdPitch;
    Vector2 wristDrag,wristVelocity;
    void ResetCarryPose(){
        if(carriedVisual&&carriedVisual.parent==cam.transform){
            carriedVisual.localPosition=carriedHome;
            carriedVisual.localRotation=carriedRest;
        }
        carriedVisual=null;
    }
    void SettleGrip(){
        float step=Max(.001f,dt);
        var turn=new Vector2(DeltaAngle(holdYaw,yaw),DeltaAngle(holdPitch,pitch));
        holdYaw=yaw;holdPitch=pitch;
        float stride=Abs(bob-previousBob)/step;
        previousBob=bob;
        bool busy=driving||onTractor||boating||rangefinder||airTask!=0||onBus||tipping!=null||
            shiftingPart!=null||raisedFood||!handsVisible||reducedMotion;
        if(busy||(hand==null&&!spanner)){
            walkWeight=0;wristDrag=wristVelocity=Vector2.zero;
            return;
        }
        bool tool=hand==null;
        if(tool&&turnClock>0)return;
        float small=tool?.73f:hand.plug?.39f:hand.span||hand.Rim||hand==battery||hand==rad?1.06f:.82f;
        if(turn.sqrMagnitude>35*35)turn=Vector2.zero;
        var goal=Vector2.ClampMagnitude(turn/(step*243f),1f);
        wristDrag=Vector2.SmoothDamp(wristDrag,goal,ref wristVelocity,.073f*small,12,step);
        walkWeight=Lerp(walkWeight,Clamp01(stride/10.5f),1-Exp(-12*step));
        var t=tool?ratchet:hand.model;
        if(!t||t.parent!=cam.transform)return;
        carriedVisual=t;carriedHome=t.localPosition;carriedRest=t.localRotation;
        float foot=Sin(bob-.43f)*walkWeight;
        float lift=Sin(2*bob-.651f)*walkWeight;
        float breathing=Sin(Time.time*1.55f)*.00177f*(1-walkWeight);
        var offset=V(foot*.011f-wristDrag.x*.029f,breathing-lift*.0089f+wristDrag.y*.024f,foot*.0058f);
        var roll=Q(lift*.81f-wristDrag.y*2.05f,-wristDrag.x*1.9f,-foot*.94f+wristDrag.x*2.48f);
        var centre=tool?Vector3.zero:hand.center;
        t.localRotation=Quaternion.Slerp(Quaternion.identity,roll,small)*carriedRest;
        t.localPosition=carriedHome+offset*small+carriedRest*centre-t.localRotation*centre;
    }
    bool changingSave;
    void ReachFrame(){
        if(shiftingPart==null)return;
        var p=shiftingPart;
        handlingClock+=dt;
        if((loweringPart?hand!=null||spanner||!p.installed:hand!=p||jugTilt>.003f)||
            handlingClock>=handlingDuration||onBus||driving||onTractor||boating||!handsVisible||serviceMode||rangefinder||airTask!=0||
            (p.model.position-tookFrom).sqrMagnitude>17.3f){
            EndReach();return;
        }
        float t=Clamp01(handlingClock/handlingDuration);
        float move=SmoothStep(0,1,t);
        Vector3 a=tookFrom+fromRotation*p.center,b=p.model.TransformPoint(p.center);
        var rot=Quaternion.Slerp(fromRotation,p.model.rotation,move);
        // Lift a plug vertically and bring a wheel along its hub axis.
        float rise=p.plug?.087f:p.Rim?.126f:p==rad||p.span?.223f:.156f;
        Vector3 travel=Vector3.up*rise+cam.transform.right*(p.Rim?.033f:.046f);
        if(loweringPart&&p.Rim)travel+=car.right*(p.corner%2==0?-.186f:.186f);
        if(loweringPart&&!p.Rim)travel+=Vector3.up*.049f;
        var point=Vector3.Lerp(a,b,move)+travel*(4*move*(1-move)*(reducedMotion?.37f:1));
        partGrip.SetPositionAndRotation(point-rot*p.center,rot);
    }
    void ReachHands(){
        CarryGrip(leftGlove,shiftingPart,partGrip);
        CarryGrip(rightGlove,shiftingPart,partGrip);
    }
}
}
