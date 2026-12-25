using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using static Soratie.Art;
using static UnityEngine.Mathf;
namespace Soratie {
public partial class Game {
    Transform outfit,leftLeg,rightLeg,leftBoot,rightBoot,clutchPad,brakePad,gasPad;
    float throttleFoot,stoppingFoot,clutchFoot,pedalTransfer;
    void FitDriver(){
        var pedals=Root("Polkimet",car,V(driver.x,0,0));
        clutchPad=art.Model("Poljin",pedals,V(-.134f,.641f,.569f));
        brakePad=art.Model("Poljin",pedals,V(.008f,.641f,.569f));
        gasPad=art.Model("Kaasu",pedals,V(.143f,.641f,.569f));
        outfit=Root("Ajoasu",car,V(driver.x,0,0));
        art.Model("Vyotaro",outfit,Vector3.zero);
        leftLeg=art.Model("LahjeL",outfit,V(-.084f,.646f,-.119f));
        rightLeg=art.Model("LahjeR",outfit,V(.084f,.646f,-.119f));
        leftBoot=art.Model("Turvakenka",outfit,V(-.139f,.402f,.39f));
        rightBoot=art.Model("Turvakenka",outfit,V(.139f,.402f,.39f));
        foreach(var mesh in outfit.GetComponentsInChildren<MeshRenderer>())
            mesh.shadowCastingMode=ShadowCastingMode.Off;
        SetLayer(outfit,Interact);
        outfit.gameObject.SetActive(false);
    }
    void DriverPose(){
        bool visible=handsVisible&&driving;
        if(outfit.gameObject.activeSelf!=visible)outfit.gameObject.SetActive(visible);
        bool heldGas=driving&&Held(Key.W),heldStop=driving&&Held(Key.S);
        bool reverseGas=!stickShift&&heldStop&&reverseTime>.28f&&speed<=.21f;
        bool footBrake=heldStop&&!reverseGas||!stickShift&&heldGas&&speed<-.1f;
        float wantClutch=stickShift?disengage:driving?Clamp01(shiftTime*3):0;
        clutchFoot=MoveTowards(clutchFoot,wantClutch,dt*7.73f);
        stoppingFoot=MoveTowards(stoppingFoot,footBrake?1:0,dt*9.7f);
        throttleFoot=MoveTowards(throttleFoot,(heldGas||reverseGas)&&!footBrake?1:0,dt*8.1f);
        clutchPad.localRotation=Q(-12*clutchFoot);
        brakePad.localRotation=Q(-8*stoppingFoot);
        gasPad.localRotation=Q(-9*throttleFoot);
        if(!visible)return;
        // Leave the heel on the mat while the right toe changes pedal.
        pedalTransfer=MoveTowards(pedalTransfer,footBrake?1:0,dt*6.75f);
        float side=SmoothStep(0,1,pedalTransfer);
        float press=Max(throttleFoot,stoppingFoot);
        float heave=reducedMotion?0:Clamp(bump*.018f+Abs(surge)*.026f,0,.73f);
        leftBoot.localRotation=Q(-17+clutchFoot*12,2);
        rightBoot.localRotation=Q(-18+press*11-Sin(side*PI)*8,3-side*25);
        rightBoot.localPosition=V(.138f-.076f*side,.403f+.015f*Sin(side*PI),.39f);
        leftLeg.localRotation=Q(2.15f*clutchFoot+heave,-.61f*clutchFoot);
        rightLeg.localRotation=Q(1.42f*press-.57f*Sin(PI*side)+heave,-6.9f*side,-side*2);
    }
}
}
