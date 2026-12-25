using UnityEngine;
using UnityEngine.Rendering.Universal;
using static UnityEngine.Mathf;
using static Soratie.Art;
namespace Soratie {
public partial class Game {
    float wiperAge=200,glassTime,strokeLast,runoff;
    UniversalAdditionalCameraData carView;
    bool windshieldRefraction;
    void Windshield(){
        float rainHere=carUnder?0:wetSky;
        float air=Abs(speed);
        glassTime+=dt*Lerp(.33f,1.086f,rainHere);
        runoff+=dt*Lerp(.029f,.089f,rainHere)/(1+air*.034f);
        glassWater=Clamp01(glassWater+dt*(rainHere*(.31f+air*.0101f)-(1-rainHere)*(.0092f+air*.00078f+.004f*dayPhase)));
        if(Abs(strokeLast-wipeCycle)>.00001f)wiperAge=0;
        else wiperAge+=dt;
        strokeLast=wipeCycle;
        bool active=glassWater>.001f&&driving||coachWater>.001f&&onBus;
        if(active!=windshieldRefraction){
            if(!carView)carView=cam.GetUniversalAdditionalCameraData();
            carView.requiresColorTexture=windshieldRefraction=active;
        }
        Shader.SetGlobalVector("_GlassLoad",new Vector4(glassWater,wipeCycle,wiperAge,dayPhase));
        Shader.SetGlobalVector("_GlassFlow",new Vector4(glassTime,runoff,rainHere,active?1:0));
    }
}
}
