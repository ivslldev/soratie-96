using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using static Soratie.Art;

namespace Soratie {
public partial class Game{
    // Copy the completed probe, including all prefiltered mip levels. That allows glass
    // and coachwork to sample the previous exposure while the next one is being made.
    sealed class ViewCube{
        public ReflectionProbe camera;
        public RenderTexture copy;
        public Vector3 captured;
        public float stamp=-1,sunHour=-10,wet=-5;
        public int ticket=-1;
        public void Start(Vector3 focus,float hour,float overcast){
            if(ticket!=-1)return;
            camera.transform.position=focus;
            sunHour=hour;wet=overcast;
            ticket=camera.RenderProbe();
            stamp=Time.time;
        }
        public void Read(){
            if(ticket<0||!camera.IsFinishedRendering(ticket))return;
            ticket=-1;
            var rt=camera.realtimeTexture;
            if(rt==null||!rt.IsCreated())return;
            if(!copy){
                var description=rt.descriptor;
                description.depthStencilFormat=UnityEngine.Experimental.Rendering.GraphicsFormat.None;
                description.msaaSamples=1;
                description.autoGenerateMips=false;
                copy=new RenderTexture(description){name=camera.name+" finished",filterMode=FilterMode.Trilinear,wrapMode=TextureWrapMode.Clamp};
                copy.Create();
                Debug.Log("Silver "+camera.name+" "+copy.width+" "+copy.graphicsFormat+" (mip count "+copy.mipmapCount+")");
            }
            Graphics.CopyTexture(rt,copy);
            captured=camera.transform.position;
        }
        public void Release(){
            if(copy){copy.Release();Object.Destroy(copy);copy=null;}
        }
    }
    ViewCube insideCoat,roadCoat;
    bool enamelReflections=true;
    bool priorSilver;
    float currentSheen;
    bool firstChrome;
    bool insideUsed;
    void SetupChrome(){
        priorSilver=QualitySettings.realtimeReflectionProbes;
        QualitySettings.realtimeReflectionProbes=true;
        garageProbe.hdr=true;
        garageProbe.refreshMode=ReflectionProbeRefreshMode.ViaScripting;
        garageProbe.timeSlicingMode=ReflectionProbeTimeSlicingMode.IndividualFaces;
        garageProbe.intensity=.42f;
        garageProbe.resolution=512;
        garageProbe.nearClipPlane=.144f;
        garageProbe.size=V(8.14f,3.86f,8.19f);
        garageProbe.center=V(.008f,.54f,-.28f);
        garageProbe.shadowDistance=21;
        var amber=Root("Lane reflections",world,V(0,-52,33)).gameObject.AddComponent<ReflectionProbe>();
        amber.mode=ReflectionProbeMode.Realtime;
        amber.refreshMode=ReflectionProbeRefreshMode.ViaScripting;
        amber.timeSlicingMode=ReflectionProbeTimeSlicingMode.IndividualFaces;
        amber.cullingMask=1|(1<<Soil)|(1<<WaterLayer);
        amber.farClipPlane=196;
        amber.nearClipPlane=.43f;
        amber.resolution=128;
        amber.shadowDistance=18.3f;
        amber.hdr=true;
        amber.size=V(4.63f,3.9f,5.282f);
        amber.boxProjection=false;amber.intensity=.547f;
        insideCoat=new ViewCube{camera=garageProbe};
        roadCoat=new ViewCube{camera=amber};
        Shader.SetGlobalVector("_MirrorPos",Vector4.zero);
        foreach(var m in car.GetComponentsInChildren<MeshRenderer>(true)){
            if(m.gameObject.layer==0&&!m.TryGetComponent<Collider>(out _))m.gameObject.layer=Chassis;
        }
    }
    void RefreshCoat(){
        var c=cam.transform.position;
        var focus=car.position+Vector3.up*1.136f;
        bool onGround=Abs(focus.x)<3.694f&&Abs(focus.z)<3.941f;
        insideCoat.Read();roadCoat.Read();
        if(listOpen||mapOpen||paused)return;
        if(!enamelReflections){
            Shader.SetGlobalVector("_MirrorPos",Vector4.zero);
            garageProbe.intensity=roadCoat.camera.intensity=0;
            return;
        }
        garageProbe.intensity=.42f;roadCoat.camera.intensity=.547f;
        if(c.sqrMagnitude<1434&&(insideCoat.stamp<0||
           Abs(hour-insideCoat.sunHour)>.151f||Abs(overcast-insideCoat.wet)>.126f||Time.time-insideCoat.stamp>19.3f)){
            insideCoat.Start(V(.01f,1.381f,.283f),hour,overcast);
        }
        float dist=(c-focus).sqrMagnitude;
        if(!onGround&&dist<55*55){
            var probe=roadCoat;
            float change=(probe.captured-focus).sqrMagnitude;
            float delay=Time.time-probe.stamp;
            bool rolling=Abs(speed)>.2f;
            bool refresh=change>(rolling?31:1.42f)||Abs(hour-probe.sunHour)>.106f||Abs(probe.wet-overcast)>.102f||delay>8;
            if(probe.stamp<0||refresh&&delay>(rolling?.839f:.344f))
                probe.Start(focus,hour,overcast);
        }
        var active=onGround?insideCoat:roadCoat;
        if(!active.copy){
            Shader.SetGlobalVector("_MirrorPos",Vector4.zero);currentSheen=0;return;
        }
        if(!firstChrome||onGround!=insideUsed){
            insideUsed=onGround;firstChrome=true;currentSheen=0;
        }
        currentSheen=MoveTowards(currentSheen,1,dt*5.61f);
        Shader.SetGlobalTexture("_MirrorEnv",active.copy);
        var center=active.captured;
        Shader.SetGlobalVector("_MirrorPos",new Vector4(center.x,center.y,center.z,currentSheen));
        Shader.SetGlobalVector("_MirrorChoice",new Vector4(onGround?1:0,driving?1:0,dayPhase,glow));
    }
    void DropChrome(){
        Shader.SetGlobalVector("_MirrorPos",Vector4.zero);
        Shader.SetGlobalTexture("_MirrorEnv",null);
        insideCoat?.Release();roadCoat?.Release();
        QualitySettings.realtimeReflectionProbes=priorSilver;
    }
}
}
