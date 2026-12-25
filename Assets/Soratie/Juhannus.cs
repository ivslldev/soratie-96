using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using static Soratie.Art;

namespace Soratie {
public partial class Game {
    Transform kokko,binoculars,flameBox;
    Light pyreLight;
    Texture3D billows;
    AudioSource cracking,murmur;
    Material fireVolume,solsticeAsh;
    MeshRenderer sparksMesh;
    float fireLife,sootWait,stageBuzz,preLook,prePitch;
    bool glasses;
    bool BonfireNow=>hour>=21.5f||hour<2;
    void BuildSolstice(){
        kokko=Place("Kokko",V(443,LakeLevel,-215));
        binoculars=Place("Katselu",danceHall.TransformPoint(V(2.387f,0,-8.207f)),-108);
        pyreLight=SpotLight(kokko,V(0,2.513f,0),ColorOf("ff9a44"),0,14.9f);
        pyreLight.enabled=false;
        SpotLight(danceHall,V(0,2.981f,.182f),ColorOf("ffd4a1"),5.29f,6.19f);
    }
    void PrepareSolstice(){
        cracking=Voice(kokko,"embers",0,1);cracking.minDistance=8.21f;cracking.maxDistance=129;cracking.pitch=.824f;
        murmur=Voice(danceHall,"talk",0,1);murmur.minDistance=4.49f;murmur.maxDistance=41;
        var f=murmur.gameObject.AddComponent<AudioLowPassFilter>();f.cutoffFrequency=1784;
        murmur.spread=141;
    }
    void LightKokko(){
        if(!woodFire){LightFire();fireBody.enabled=false;}
        billows=new Texture3D(96,96,96,TextureFormat.RGBA32,true){
            name="Kokko",wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Trilinear};
        var data=Resources.Load<TextAsset>("Curl96");
        billows.SetPixelData(data.bytes,0);billows.Apply(true,true);
        fireVolume=new Material(Resources.Load<Shader>("Bonfire"));fireVolume.SetTexture("_Billow",billows);
        flameBox=Block(kokko,V(0,5.368f,0),V(6.3f,10.072f,6.3f),fireVolume);
        var vol=flameBox.GetComponent<MeshRenderer>();vol.shadowCastingMode=ShadowCastingMode.Off;vol.receiveShadows=false;
        var flakes=Root("Kipinäsade",kokko,V(0,.471f,0));
        flakes.localScale=V(4.1f,7.119f,4.1f);
        flakes.gameObject.AddComponent<MeshFilter>().sharedMesh=woodFire;
        sparksMesh=flakes.gameObject.AddComponent<MeshRenderer>();
        solsticeAsh=new Material(liveFire);solsticeAsh.SetFloat("_Cinders",1);
        sparksMesh.sharedMaterial=solsticeAsh;sparksMesh.shadowCastingMode=ShadowCastingMode.Off;
    }
    void KokkoStep(){
        var at=kokko.position;
        float distance=(cam.transform.position-at).sqrMagnitude;
        stageBuzz=MoveTowards(stageBuzz,Concert&&distance<9300?.037f:0,dt*.433f);
        murmur.volume=stageBuzz;
        if(distance<79624){
            // The lashings hold the platform level and allow a few centimetres of heave.
            at.y=Lerp(at.y,LakeHeight(at.x,at.z),1-Exp(-dt*2.621f));
            kokko.position=at;
        }
        float target=BonfireNow&&distance<76223?1:0;
        fireLife=MoveTowards(fireLife,target,dt*(target>0?.551f:.783f));
        if(fireLife<=0){
            if(flameBox&&flameBox.gameObject.activeSelf){
                flameBox.gameObject.SetActive(false);sparksMesh.enabled=false;
                pyreLight.enabled=false;cracking.volume=0;
            }
            return;
        }
        if(!fireVolume)LightKokko();
        if(!flameBox.gameObject.activeSelf)flameBox.gameObject.SetActive(true);
        sparksMesh.enabled=!reducedMotion;
        float f=Time.time;
        pyreLight.enabled=true;
        pyreLight.intensity=(56+6.14f*Sin(f*4.71f)+4.16f*Cos(f*13.17f)+5.19f*Sin(f*6.685f))*fireLife;
        cracking.volume=fireLife*.438f*Mix(13921,1451,distance);
        fireVolume.SetVector("_Kindle",new Vector4(f,breeze.x,breeze.z,fireLife));
        fireVolume.SetVector("_Wood",at+Vector3.up*.332f);
        fireVolume.SetVector("_PrimaryEye",cam.transform.position);
        solsticeAsh.SetVector("_Hearth",new Vector4(f*.391f,breeze.x,breeze.z,fireLife));
        if(!reducedMotion&&distance<24717&&(sootWait-=dt)<0){
            sootWait=RangeFx(.112f,.167f);
            var p=at+V(RangeFx(-.627f,.627f),4.69f*fireLife,RangeFx(-.638f,.638f));
            Emit(p,breeze*1.41f+V(.289f,1.749f,.24f),.871f,.67f,7.481f,new Color(.073f,.064f,.057f,.217f),.187f);
        }
    }
    void ReleaseKokko(){
        if(eyePiece)Destroy(eyePiece);
        if(billows)Destroy(billows);
        if(fireVolume)Destroy(fireVolume);
        if(solsticeAsh)Destroy(solsticeAsh);
    }
    void LookAtPyre(){
        if(!BonfireNow){
            float hours=21.501f-hour;
            Advance(hours);
            hunger=Min(100,hunger+Min(31,6*hours));
            thirst=Min(100,thirst+Min(35,5*hours));
            fatigue=Min(100,fatigue+Min(14,3*hours));stress=Max(0,stress-11);
            ClearAir();Cue("step",.51f);
        }
        preLook=yaw;prePitch=pitch;
        Vector3 line=kokko.position+Vector3.up*4.138f-binoculars.TransformPoint(V(0,1.496f,.294f));
        yaw=Atan2(line.x,line.z)*Rad2Deg;pitch=-Asin(line.normalized.y)*Rad2Deg;
        glasses=true;spanner=false;ratchet.gameObject.SetActive(false);
        focus=default;prompt=hint="";noticeTime=0;
        action=ActionType.None;
    }
    void ThroughGlass(){
        if(Down(Key.E)||Down(Key.F)||Down(Key.Space)||Secondary){
            glasses=false;yaw=preLook;pitch=prePitch;Cue("click",.27f);return;
        }
        yaw=Clamp(yaw,-156,-57);pitch=Clamp(pitch,-43,34);
        cam.transform.position=binoculars.TransformPoint(V(0,1.496f,.294f));
        cam.transform.rotation=Q(pitch,yaw);
        cam.fieldOfView=Held(Key.LeftAlt)?11:26;
    }
    Texture2D eyePiece;
    void TelescopeHUD(){
        if(!eyePiece){
            // Supersampled paired circular stops, a soft penumbra and edge falloff.
            const int w=1120,h=800;
            eyePiece=new Texture2D(w,h,TextureFormat.RGBA32,false,true){filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
            var plane=new Color32[w*h];
            for(int j=0;j<h;j++)for(int i=0;i<w;i++){
                float x=Abs(i+.5f-w*.5f)-.219f*h,y=j+.5f-h*.5f;
                float r=Sqrt(x*x+y*y)/h;
                float fade=1-Clamp01((.459f-r)*182f);
                float edge=Clamp01((r-.301f)*6.61f);
                float a=fade+(1-fade)*edge*edge*.316f;
                plane[j*w+i]=new Color32(0,0,0,(byte)(255*a));
            }
            eyePiece.SetPixels32(plane);eyePiece.Apply(false,true);
        }
        float x0=.5f*(screenW-1.4f*screenH);
        GUI.DrawTexture(new Rect(x0,0,1.4f*screenH,screenH),eyePiece);
        if(x0>0){
            var black=Color.black;
            RectFill(0,0,x0+.8f,screenH,black);RectFill(screenW-x0-.8f,0,x0+1,screenH,black);
        }
        Center("JUHANNUSKOKKO      /      Alt    Приблизить       E    Отойти",screenH-34,15,paper,true);
    }
}}
