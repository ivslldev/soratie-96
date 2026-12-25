using UnityEngine;
using static UnityEngine.Mathf;
using static Soratie.Art;
namespace Soratie {
public partial class Game {
    sealed class Inlet {
        public Part jug;
        public Transform cap,lid;
        public Vector3 seat,mouth;
        public Quaternion rest,thread;
        public Material liquid;
        public float size;
        public Inlet(Part p,Transform top,Transform screw,Material fluid,float width){
            jug=p;cap=top;lid=screw;liquid=fluid;size=width;
            seat=cap.localPosition;rest=cap.localRotation;
            mouth=screw.localPosition;thread=screw.localRotation;
        }
        public void Open(float progress){
            float turn=Mix(.01f,.49f,progress),aside=Mix(.24f,.681f,progress);
            cap.localPosition=seat+rest*V(-.117f*aside,.041f*turn-.024f*aside,.031f*aside);
            cap.localRotation=rest*Q(15*aside,155*turn,7*aside);
            lid.localPosition=mouth+thread*V(0,.031f*turn,0);
            lid.localRotation=thread*Q(0,205*turn);
            Shine(lid,progress<.37f);
        }
    }
    Inlet[] inlets;
    Transform petrolCone;
    Mesh cord;
    MeshRenderer pourRenderer;
    const int Streams=16,Sides=10;
    readonly Vector3[] wets=new Vector3[Streams*Sides],wetNormal=new Vector3[Streams*Sides];
    Inlet tipping;
    Vector3 upright;
    Quaternion startTilt;
    float jugTilt,flowPhase,jetWidth;
    bool tipButton;
    void MakeFilling(){
        var fuelCap=art.Model("VentCap",car,V(-.818f,.788f,-1.531f));
        fuelCap.localRotation=Q(0,0,90);
        var petrolTop=art.Model("PetrolLid",petrol.model,V(-.132f,.44f,0));
        petrolTop.localRotation=Q(0,0,17.7f);
        inlets=new[]{
            new Inlet(petrol,fuelCap,petrolTop,art.Mat("ebbc62",0,1,.25f,.89f),.014f),
            new Inlet(oil,art.Model("TuliCap",camLid.model,V(-.085f,.111f,.207f)),
                art.Model("OilLid",oil.model,V(-.051f,.272f,0)),art.Mat("b66516",0,1,.278f,.92f),.01f),
            new Inlet(coolant,art.Model("SanaCap",rad.model,V(-.294f,.448f,0)),
                art.Model("CoolantLid",coolant.model,V(-.084f,.321f,0)),art.Mat("248c9d",0,1,.19f,.77f),.0118f)
        };
        petrolCone=art.Model("Benssi",car,V(-.818f,.788f,-1.531f));
        Shine(petrolCone,false);
        var flow=Root("Kaataminen",world,default);
        cord=new Mesh{name="Oil, petrol and glycol"};
        cord.MarkDynamic();
        var ix=new int[(Streams-1)*Sides*6];
        var tint=new Color32[wets.Length];
        for(int i=0;i<Streams;i++)for(int j=0;j<Sides;j++){
            int a=i*Sides+j,b=i*Sides+(j+1)%Sides;
            tint[a]=new Color32(255,255,255,255);
            if(i==Streams-1)continue;
            int k=a*6;
            ix[k]=a;ix[k+1]=b;ix[k+2]=a+Sides;
            ix[k+3]=a+Sides;ix[k+4]=b;ix[k+5]=b+Sides;
        }
        cord.vertices=wets;cord.colors32=tint;cord.triangles=ix;
        pourRenderer=Draw(flow,cord,inlets[0].liquid,false);
        pourRenderer.enabled=false;
    }
    bool TiltForPour(Part p){
        if(tipping==null||tipping.jug!=p){
            StopTipping();
            foreach(var it in inlets)if(it.jug==p)tipping=it;
            if(tipping==null)return false;
            startTilt=p.model.localRotation;upright=p.model.localPosition;
            pourRenderer.sharedMaterial=tipping.liquid;
            flowPhase=jetWidth=0;
            Cue("click",.36f);
        }
        tipButton=true;
        return jugTilt>=.825f;
    }
    void StopTipping(){
        if(tipping!=null){
            tipping.Open(0);
            if(hand==tipping.jug){
                var t=hand.model;
                t.localPosition=upright;t.localRotation=startTilt;
            }
        }
        Shine(petrolCone,false);
        tipButton=false;tipping=null;jugTilt=0;jetWidth=0;
        pourRenderer.enabled=false;
    }
    float reachMix;
    Vector3 fillFocus;
    void ReachOverBlock(){
        if(reducedMotion||hand==null||!hand.fluid||driving||boating){reachMix=0;return;}
        bool reach=tipButton&&tipping!=null&&tipping.jug!=petrol;
        if(reach)fillFocus=car.TransformPoint(tipping.jug.socket);
        reachMix=MoveTowards(reachMix,reach?1:0,dt*(reach?2.44f:2.764f));
        if(reachMix<=0)return;
        var eye=cam.transform;
        var delta=eye.position-fillFocus;
        float flat=Vector3.ProjectOnPlane(delta,Vector3.up).magnitude;
        var elbow=delta;
        float pull=Min(1,.599f/Max(.1f,flat));
        elbow.x*=pull;elbow.z*=pull;
        elbow.y=Clamp(delta.y,.49f,.648f);
        float w=SmoothStep(0,1,reachMix);
        var closer=fillFocus+elbow;
        var look=Quaternion.LookRotation(fillFocus+V(0,.141f,0)+eye.right*.074f-closer);
        eye.SetPositionAndRotation(Vector3.Lerp(eye.position,closer,w),Quaternion.Slerp(eye.rotation,look,w));
    }
    void PourFrame(){
        ReachOverBlock();
        if(tipping==null)return;
        if(hand!=tipping.jug||driving||boating){StopTipping();return;}
        bool pressed=tipButton;tipButton=false;
        var c=tipping;
        bool gas=hand==petrol;
        flowPhase+=dt;
        jugTilt=MoveTowards(jugTilt,pressed?1:0,dt*(pressed?4.44f:3.87f));
        if(jugTilt<=0){StopTipping();return;}
        float t=Mix(0,1,jugTilt);
        c.Open(jugTilt);
        if(gas){
            Shine(petrolCone,jugTilt>.22f);
            petrolCone.localScale=Vector3.one*Mix(.219f,.681f,jugTilt);
        }
        var can=hand.model;
        var aim=car.TransformPoint(gas?V(-.998f,.89f,-1.531f):c.jug.socket-V(0,.014f,0));
        var eye=cam.transform;
        var axes=Q(0,yaw);
        var next=axes*Q(-5,-11,(gas?102:118)+2.6f*Sin(flowPhase*10.66f));
        float height=gas?.253f:.199f;
        var lip=aim+axes*V(.088f,height+.01f*Cos(flowPhase*6.2f),gas?-.088f:-.064f);
        // Rotate around the open spout instead of the centre of the mesh.
        Vector3 grip=c.mouth+c.thread*V(0,.004f,0);
        var rot=Quaternion.Slerp(eye.rotation*startTilt,next,t);
        Vector3 transit=Vector3.Lerp(eye.TransformPoint(upright+startTilt*grip),lip,t);
        can.SetPositionAndRotation(transit-rot*grip+Vector3.up*(Sin(t*PI)*.087f),rot);
        jetWidth=MoveTowards(jetWidth,pressed&&jugTilt>=.818f?1:0,dt*17.7f);
        pourRenderer.enabled=jetWidth>.001f;
        if(pourRenderer.enabled)DrawPour(can.TransformPoint(grip),aim,c.size*jetWidth);
    }
    void DrawPour(Vector3 lip,Vector3 mouth,float radius){
        // Accelerating fall. A small pressure wave travels from the vent to the inlet.
        Vector3 step=mouth-lip;
        for(int i=0;i<Streams;i++){
            float u=i/(Streams-1f);
            float pulse=u*3.45f-flowPhase*15.9f;
            var pt=lip+step*u+Vector3.up*(u*(1-u)*.129f);
            var tangent=(step+Vector3.up*((1-2*u)*.129f)).normalized;
            var a=Vector3.Cross(tangent,Vector3.right).normalized;
            var b=Vector3.Cross(tangent,a);
            float r=radius*(1-u*.311f)*(.941f+.114f*Sin(pulse)+.052f*Sin(pulse*2.42f));
            for(int j=0;j<Sides;j++){
                float phase=j*2*PI/Sides;
                var n=a*Cos(phase)+b*Sin(phase);
                wets[i*Sides+j]=pt+n*r;
                wetNormal[i*Sides+j]=(n+tangent*(.156f*Cos(pulse+phase))).normalized;
            }
        }
        cord.vertices=wets;cord.normals=wetNormal;
        cord.bounds=new Bounds((lip+mouth)*.5f,Vector3.one*1.65f);
    }
}
}
