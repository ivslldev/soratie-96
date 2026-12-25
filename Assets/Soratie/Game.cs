using System;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static Soratie.Art;
using static UnityEngine.Mathf;

namespace Soratie {
public partial class Game : MonoBehaviour
{
    Art art;
    Camera cam;
    Light sun;
    Transform world;
    VolumeProfile grade;
    float hour=16.4f;
    Keyboard kb=>Keyboard.current;
    Mouse mouse=>Mouse.current;
    bool Primary=>mouse!=null&&mouse.leftButton.wasPressedThisFrame;
    bool HoldPrimary=>mouse!=null&&mouse.leftButton.isPressed;
    bool Secondary=>mouse!=null&&mouse.rightButton.wasPressedThisFrame;
    static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
    static Quaternion Q(float x,float y=0,float z=0)=>Quaternion.Euler(x,y,z);
    bool Down(Key k)=>(kb!=null && kb[k].wasPressedThisFrame)||taps.Contains(k);
    bool Held(Key k)=>(kb!=null && kb[k].isPressed)||taps.Contains(k)||windowKeys.Contains(k);
    float dt=>Min(Time.deltaTime,.06f);
    bool paused;
    float boot;
    void Awake(){
        boot=Time.realtimeSinceStartup;
        Application.targetFrameRate=90;
        QualitySettings.vSyncCount=0;
        Time.fixedDeltaTime=.01666667f;
        world=Root("Suviniemi",transform,default);
        art=new Art();
        InitView();
        LoadLettering();
        CreateLand();
        CreateBuildings();
        CreateCar();
        Launch();
        MakeJack();
        GarageSigns();
        CreateActor();
        PrepareCloudlets();
        FitGloves();
        CreateMirrors();
        InstallDashboard();
        MakeCabinet();
        FitBoot();
        BuildTornio();
        MakeFilling();MakeTracks();
        MakeShower();
        FitLightSwitch();BodyWorkshop();
        MakeServices();
        ServiceLine();
        CreateSound();ReadSyllables();MilkHerd();DoorDetails();EventFurniture();CreateIntake();FitCalibration();Retki();TractorWorks();BuildVerges();LakeFamilies();SetupChrome();FinishWheels();MakeTyres();FitCamera();MakePollen();PackStore();FitSnacks();FitKitchen();FitTV();PrepareFitting();
        BeginSession();
        Physics.SyncTransforms();
        Debug.Log("Soratie ready at "+(Time.realtimeSinceStartup-boot).ToString("F2")+"s");
    }
    void InitView(){
        var t=Root("Eyes",transform,V(-2.62f,1.62f,2.8f));
        t.localRotation=Q(18,133);
        cam=t.gameObject.AddComponent<Camera>();
        cam.tag="MainCamera";
        cam.nearClipPlane=.037f;cam.farClipPlane=1850;
        cam.fieldOfView=68;
        cam.allowHDR=true;cam.allowMSAA=true;
        cam.clearFlags=CameraClearFlags.Skybox;
        t.gameObject.AddComponent<AudioListener>();
        var additional=cam.GetUniversalAdditionalCameraData();
        additional.renderPostProcessing=true;
        RenderSettings.skybox=new Material(Resources.Load<Shader>("Skylight"));
        RenderSettings.ambientMode=AmbientMode.Trilight;
        RenderSettings.ambientSkyColor=ColorOf("c0d3e4");
        RenderSettings.ambientEquatorColor=ColorOf("ada595");
        RenderSettings.ambientGroundColor=ColorOf("78664f");
        sun=Root("Low summer sun",world,default).gameObject.AddComponent<Light>();
        sun.type=LightType.Directional;
        sun.shadows=LightShadows.Soft;sun.shadowBias=.026f;sun.shadowNormalBias=.28f;
        sun.shadowStrength=.96f;
        RenderSettings.sun=sun;
        PrepareSky();StartShafts();
        LightSky();
        var volume=Root("Optics",transform,default).gameObject.AddComponent<Volume>();
        volume.isGlobal=true;volume.priority=20;
        grade=volume.profile;
        grade.Add<Tonemapping>().mode.Override(TonemappingMode.ACES);
        var bloom=grade.Add<Bloom>();
        bloom.threshold.Override(1.03f);bloom.intensity.Override(.18f);bloom.scatter.Override(.62f);
        var adj=grade.Add<ColorAdjustments>();
        adj.postExposure.Override(.15f);adj.contrast.Override(5);adj.saturation.Override(3);
        var vin=grade.Add<Vignette>();
        vin.intensity.Override(.16f);vin.smoothness.Override(.57f);
        var film=grade.Add<FilmGrain>();
        film.intensity.Override(.12f);film.response.Override(.78f);
        ChooseFilm(0,printWeight);
    }
    void Update(){
        ReadTaps();ResetCarryPose();
        InputFrame();
        if(!paused&&!mapOpen&&!listOpen&&!atAlbum){
            RestoreContact();StartingPumpFrame();
            TickActor();
            TickWorld();
            SkyStep();
            MoveWaves();VeikkoFrame();
            TickCar();StampTracks();FinishPanels();RaceFrame();
            BoatStep();LakeFlight();CoachFrame();SummerGrazing();HolidayTraffic();
            DashboardFrame();CabinStep();SurveyFrame();
            Windshield();
            LidFrame();
            ShedLightFrame();AirborneFrame();
            AirStep();
            PourFrame();
            PoseTyreKit();VilkeFrame();ShoppingFrame();KitchenFrame();TVFrame();SnackFrame();ReachFrame();SettleGrip();HandFrame();FittingFrame();
            SoundFrame();
        }
        DiagramStep();
        DrawWater();
        MirrorFrame();
        UpdateForest();TendFields();RefreshCoat();
        EndFrame();
    }
    void OnGUI(){WindowInput();DrawHUD();}
    void OnDestroy(){if(fittingPaint)Destroy(fittingPaint);ReleaseTV();ReleaseStore();ReleaseSeeds();ReleasePrints();ReleaseFilm();if(cableMesh)Destroy(cableMesh);if(vergeMap)Destroy(vergeMap);FreeKipina();DropChrome();RemoveTransit();ReleasePanelwork();FreeTracks();if(cord)Destroy(cord);DropDiagram();ReleaseKokko();ReleaseLake();ReleaseSky();ReleaseAir();ReleaseFlames();ReleaseShower();ReleaseShed();ReleaseMirrors();DisposeGame();}
    partial void DisposeGame();
    partial void DrawHUD();
    partial void BeginSession();
    partial void InputFrame();
    partial void EndFrame();
    partial void TickWorld();
    partial void CreateLand();
    partial void CreateBuildings();
    partial void CreateCar();
    partial void CreateActor();
    partial void TickActor();
    partial void TickCar();
    partial void CreateSound();
    partial void SoundFrame();
}
}
