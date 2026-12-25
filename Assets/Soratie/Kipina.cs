using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;
using static Soratie.Art;

namespace Soratie {
public partial class Game{
    Transform equipment,serviceDriver,instrument;
    Transform[] calibrators=new Transform[3],meterNeedles=new Transform[2];
    Texture2D meterArt;
    Material meterFinish;
    float setBlend,turnTimer,stepCooldown,spindle,headSpin,zoomKipina;
    int adjustment,underCursor=-1,pressedTarget=-1;
    Vector3 initialEye;
    Quaternion initialView;
    Vector3[] tuningLoc={V(.44f,.724f,1.446f),V(.278f,.724f,1.461f),V(-.386f,.808f,1.031f)};
    readonly string[] knobs={"Качество смеси","Холостой ход","Зажигание"};
    bool TunerAtHand{
        get{
            if(driving||hand!=null||bodyTool>=0||!hoodOpen||bonnet<.8f||!brake||Abs(speed)>.07f)return false;
            if(!battery.Fixed||!filter.Fixed||!distributor.Fixed||!carb.Fixed)return false;
            Vector3 at=car.InverseTransformPoint(person.position);
            return Abs(at.x)<1.57f&&at.z>1.04f&&at.z<3.33f;
        }
    }
    void FitCalibration(){
        equipment=Root("Mittaus",car,default);
        var plate=V(.642f,.932f,1.202f);
        art.Model("MittariPeti",equipment,plate);
        instrument=art.Model("KipinaMeter",equipment,plate);
        instrument.localRotation=Q(0,180)*Q(22);
        art.Model("Pihdit",equipment,default);
        meterArt=new Texture2D(2048,1024,TextureFormat.RGB24,true,false){name="Kipinä",filterMode=FilterMode.Trilinear,wrapMode=TextureWrapMode.Clamp,anisoLevel=8};
        meterArt.SetPixelData(Resources.Load<TextAsset>("Kilpi").bytes,0);meterArt.Apply(true,true);
        Shader.SetGlobalTexture("_Kilpi",meterArt);
        meterFinish=new Material(labels){name="Enamel markings"};
        meterFinish.SetFloat("_Paper",3);meterFinish.SetFloat("_Lamp",.232f);
        var face=Print(instrument,0,V(0,.124f,-.0223f),.382f,.219f);
        face.GetComponent<MeshRenderer>().sharedMaterial=meterFinish;
        for(int i=0;i<2;i++)meterNeedles[i]=art.Model("Neula",instrument,V(i==0?-.093f:.093f,.147f,-.025f));
        art.Model("SeosVarsi",carb.model,default);
        art.Model("EnnakkoVarsi",distributor.model,default);
        for(int i=0;i<3;i++){
            var p=i==2?distributor:carb;
            calibrators[i]=art.Model("Saatopaa",p.model,tuningLoc[i]-p.socket);
        }
        serviceDriver=art.Model("Meisseli",equipment,default);
        Shine(equipment,false);
    }
    void FreeKipina(){
        if(meterArt)Destroy(meterArt);
        if(meterFinish)Destroy(meterFinish);
    }
    void AttachKit(){
        if(!TunerAtHand)return;
        if(spanner)ToggleTool();
        if(InGear){Say("Сначала в салоне поставь нейтраль.");return;}
        initialEye=cam.transform.position;initialView=cam.transform.rotation;
        serviceMode=true;setBlend=0;stepCooldown=turnTimer=spindle=headSpin=zoomKipina=0;
        adjustment=0;underCursor=pressedTarget=-1;
        Shine(equipment,true);Shine(serviceDriver,false);
        prompt=hint="";noticeTime=0;action=ActionType.None;focus=default;
        SyncModal();Cue("clunk",.436f);
    }
    void EndCalibration(){
        if(!serviceMode)return;
        serviceMode=false;blip=false;
        Shine(equipment,false);
        if(!running&&starting){starting=false;crank=0;rpm=0;}
        cam.transform.SetPositionAndRotation(initialEye,initialView);
        fov=68;cam.fieldOfView=fov;
        SyncModal();Cue("set",.332f);
    }
    void SetAdjuster(int i){
        if(adjustment==i)return;
        adjustment=i;
        spindle=turnTimer=0;
        Cue("take",.13f);
    }
    Vector3 CalibSpot(int index){
        if(index<3)return calibrators[index].position;
        return instrument.TransformPoint(V(index==3?.118f:.158f,.045f,-.042f));
    }
    int AimGauge(){
        Vector2 mousePoint=mouse.position.ReadValue();
        float scale=Min(Screen.width/1366f,Screen.height/768f);
        Vector2 lowerPanel=new Vector2((mousePoint.x-Screen.width*.5f)/scale+445,mousePoint.y/scale);
        if(lowerPanel.y>=48&&lowerPanel.y<=109&&lowerPanel.x>=0&&lowerPanel.x<528)return (int)(lowerPanel.x/176);
        int closest=-1;
        float best=Screen.height*.079f;
        for(int j=0;j<5;j++){
            var spot=cam.WorldToScreenPoint(CalibSpot(j));
            if(spot.z<=0)continue;
            float gap=Vector2.Distance(spot,mousePoint);
            if(j>2&&gap>Screen.height*Lerp(.034f,.059f,zoomKipina))continue;
            if(gap<best){best=gap;closest=j;}
        }
        return closest;
    }
    void CalibrationInput(){
        if(Down(Key.Z)||!TunerAtHand){EndCalibration();return;}
        float fine=Held(Key.LeftAlt)?1:0;
        zoomKipina=MoveTowards(zoomKipina,fine,dt*3.71f);
        setBlend=MoveTowards(setBlend,1,dt*2.23f);
        float blend=SmoothStep(0,1,setBlend);
        Vector3 destination=V(.099f,1.77f,2.25f);
        Vector3 target=Vector3.Lerp(V(.058f,.87f,1.263f),V(.641f,1.056f,1.182f),zoomKipina);
        Vector3 view=Vector3.Lerp(destination,V(.637f,1.344f,1.814f),zoomKipina);
        Quaternion end=Quaternion.LookRotation(target-view);
        cam.transform.SetPositionAndRotation(Vector3.Lerp(initialEye,car.TransformPoint(view),blend),
            Quaternion.Slerp(initialView,car.rotation*end,blend));
        fov=Lerp(68,48.94f-zoomKipina*17f,blend);cam.fieldOfView=fov;
        underCursor=AimGauge();
        if(Down(Key.Digit1))SetAdjuster(0);
        if(Down(Key.Digit2))SetAdjuster(1);
        if(Down(Key.Digit3))SetAdjuster(2);
        if(Down(Key.UpArrow))SetAdjuster((adjustment+2)%3);
        if(Down(Key.DownArrow))SetAdjuster((adjustment+1)%3);
        if(Down(Key.Backspace)||underCursor==3&&Primary){mainJet=19;advance=5;stopJet=14;Cue("clunk",.27f);Say("Положения винтов восстановлены");}
        if(Primary)pressedTarget=underCursor;
        if(!HoldPrimary)pressedTarget=-1;
        bool button=pressedTarget==4&&HoldPrimary;
        blip=Held(Key.Space)||button&&running;
        TurnKey(Held(Key.I)||button&&!running,Down(Key.I)||underCursor==4&&Secondary&&running);
        if(pressedTarget>=3||underCursor>=3)return;
        float scroll=mouse.scroll.ReadValue().y;
        if(underCursor>=0&&(Secondary||Primary||scroll!=0))SetAdjuster(underCursor);
        int nudge=Primary||Down(Key.RightArrow)||Down(Key.D)||scroll>0?1:
              Secondary||Down(Key.LeftArrow)||Down(Key.A)||scroll<0?-1:0;
        stepCooldown-=dt;
        if(nudge!=0)stepCooldown=.42f;
        else if(stepCooldown<=0){
            if(Held(Key.RightArrow)||Held(Key.D)||HoldPrimary)nudge=1;
            if(Held(Key.LeftArrow)||Held(Key.A)||mouse.rightButton.isPressed)nudge=-1;
            if(nudge!=0)stepCooldown=.127f;
        }
        if(nudge!=0){
            int old=Setting(adjustment);
            if(adjustment==0)mainJet=Clamp(mainJet+nudge,5,30);
            if(adjustment==1)stopJet=Clamp(stopJet+nudge,5,32);
            if(adjustment==2)advance=Clamp(advance+nudge,-3,17);
            if(old!=Setting(adjustment)){
                Cue("jetclick",.246f);turnTimer=.783f;headSpin=-nudge*(adjustment==2?19:45);
            }else Cue("click",.172f);
        }
    }
    int Setting(int i)=>i==0?mainJet:i==1?stopJet:advance;
    void CalibrationFrame(){
        for(int i=0;i<3;i++){
            float angle=Setting(i)*(i==2?19:45);
            if(i==adjustment)angle+=headSpin;
            calibrators[i].localRotation=Q(0,angle);
        }
        if(spindle>=.96f||!serviceMode)headSpin=MoveTowards(headSpin,0,dt*274);
        if(!serviceMode)return;
        meterNeedles[0].localRotation=Q(0,0,121-242*Clamp01(sparkRate/6000));
        meterNeedles[1].localRotation=Q(0,0,121-242*Clamp01(manifold/80));
        turnTimer-=dt;
        spindle=MoveTowards(spindle,turnTimer>0?1:0,dt*7.6f);
        Shine(serviceDriver,spindle>.035f);
        if(spindle>.035f){
            var t=calibrators[adjustment];
            serviceDriver.SetPositionAndRotation(t.position+car.up*(.009f+.123f*(1-spindle)),t.rotation);
        }
    }
    void JetHands(){
        leftGlove.Hide();
        if(spindle>.035f&&zoomKipina<.41f){
            var aim=car.rotation*Q(14,163+headSpin*.81f,86);
            var handAt=serviceDriver.TransformPoint(V(0,.194f,0));
            rightGlove.Grip(handAt,aim,1.02f,cam.transform.TransformPoint(V(.41f,-.546f,.123f)),dt,true);
        }else rightGlove.Hide();
    }
}
}
