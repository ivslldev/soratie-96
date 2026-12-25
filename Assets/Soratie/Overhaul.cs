using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using static UnityEngine.Mathf;
using static Soratie.Art;

namespace Soratie {
public partial class Game {
    bool doubleCheck,spreadRequested=true;
    string blockedBy="";
    // Only available before taking the engine accessories off their shelves.
    // The ordinary new game has a complete long block with working internals.
    string BenchCheck(){
        if(overhaul)return "";
        if(firstFire||running||oilLevel>.01f||coolantLevel>.01f)return "Переборку выбирают до заправки двигателя.";
        if(driving||boating||Fishing||dancing||hand!=null||glasses)return "Освободи руки и подойди к гаражу.";
        if(car.position.sqrMagnitude>1||person.position.sqrMagnitude>85)return "Переборку можно начать в гараже.";
        var delta=person.position-engineBench.position;
        if(Abs(delta.x)<1.514f&&Abs(delta.z)<1.143f)return "Освободи место для стола справа от ворот.";
        foreach(var p in parts){
            if(!p.internalPart&&p.installed&&!p.Rim&&p!=battery)
                return "Сначала сними деталь «"+p.title+"».";
        }
        return "";
    }
    void RequestRebuild(){
        if(overhaul)return;
        blockedBy=BenchCheck();
        if(blockedBy.Length>0){doubleCheck=false;return;}
        if(!doubleCheck){doubleCheck=true;return;}
        overhaul=true;doubleCheck=false;shaftAngle=0;
        engineBench.gameObject.SetActive(true);
        foreach(var p in motorKit){
            p.installed=false;p.tightBits=p.turns=0;p.rb.isKinematic=true;
            p.model.SetParent(world,true);p.model.SetPositionAndRotation(p.home,p.homeRotation);
            p.rb.position=p.home;p.rb.rotation=p.homeRotation;p.collider.enabled=true;
            PoseNuts(p,true);
        }
        AnimateTornio();
        selection=standardLines;Follow(standardLines);
        spanner=false;ratchet.gameObject.SetActive(false);
        listOpen=false;SyncModal();Physics.SyncTransforms();
        Say("Торнио разобран. Детали на столе справа от ворот.",4.1f);
    }
    Camera partsCamera;
    RenderTexture drawing;
    Material printInk,chosenInk,paleInk;
    Transform illustration;
    Transform[] kitImages;
    Transform demoSump;
    float modelYaw=-42,modelTilt=24,modelZoom=1,explode=.81f,zoomGoal=1;
    float modelRest;
    bool dragging;
    Vector2 kinetic,dragged;
    Rect artRegion;
    int kitFocus=-1;
    const int PlateLayer=17;
    void MakePlate(){
        printInk=new Material(Resources.Load<Shader>("Draught")){name="Offset"};
        chosenInk=new Material(printInk);chosenInk.SetFloat("_Selected",1);
        paleInk=new Material(printInk);paleInk.SetFloat("_Selected",-1);
        drawing=new RenderTexture(912,736,24,RenderTextureFormat.ARGB32){
            name="T12 varaosakirja",antiAliasing=4,filterMode=FilterMode.Bilinear};
        drawing.Create();
        partsCamera=Root("Mechanic's plate",transform,default).gameObject.AddComponent<Camera>();
        partsCamera.cullingMask=1<<PlateLayer;partsCamera.depth=-18;
        partsCamera.clearFlags=CameraClearFlags.SolidColor;partsCamera.backgroundColor=Color.clear;
        partsCamera.orthographic=true;partsCamera.orthographicSize=.724f;
        partsCamera.nearClipPlane=.03f;partsCamera.farClipPlane=8;
        partsCamera.allowHDR=false;partsCamera.allowMSAA=true;partsCamera.useOcclusionCulling=false;
        partsCamera.targetTexture=drawing;partsCamera.aspect=912f/736;
        var options=partsCamera.GetUniversalAdditionalCameraData();
        options.renderShadows=false;options.renderPostProcessing=false;
        options.requiresDepthTexture=false;options.requiresColorTexture=false;
        // Kept beyond the far plane of every world view. No colliders or gameplay bodies.
        illustration=Root("Tornio cutaway",transform,V(0,-2560,0));
        Transform Sketch(string key,Transform parent,Vector3 offset){
            var tr=Root(key,parent,offset);
            tr.gameObject.layer=PlateLayer;
            Draw(tr,art.library[key],printInk,false);return tr;
        }
        demoSump=Sketch("Sump",illustration,V(0,-.241f,0));
        kitImages=new Transform[motorKit.Count];
        for(int i=0;i<motorKit.Count;i++){
            var p=motorKit[i];
            var tr=kitImages[i]=Sketch(p.model.GetComponent<MeshFilter>().sharedMesh.name,illustration,default);
            if(p==mainShaft){
                Sketch("Crank",tr,default);
                Sketch("CrankSheave",tr,V(0,0,.36f));
            }
            if(System.Array.IndexOf(pistons,p)>=0)Sketch("Conrod",tr,default);
            foreach(var b in p.nuts){
                var nut=Sketch("Nut",tr,b.seat);
                nut.localScale=Vector3.one*Clamp(p.size/12f,.72f,1.2f);
                nut.localRotation=Quaternion.FromToRotation(Vector3.up,b.axis);
            }
        }
        kitFocus=-9;
    }
    Vector3 AxialView(Part p){
        if(p==mainShaft)return V(0,-.371f,0);
        if(p==liners)return V(0,-.263f,0);
        if(p==seal)return V(0,.018f,0);
        if(p==head)return V(0,.082f,0);
        if(p==camshaft)return V(0,.201f,0);
        if(p==rockers)return V(0,.282f,0);
        if(p==chain)return V(0,.071f,.272f);
        if(p==camLid)return V(0,.483f,0);
        if(p==intake)return V(.372f,.094f,0);
        if(p==headers)return V(-.373f,.094f,0);
        if(p==oilSpin)return V(-.218f,-.237f,.099f);
        return V(0,-.054f,0);
    }
    int ViewSelection(){
        var slot=selection>=0?selection:following?guideStep:Suggested();
        return slot>=standardLines?slot-standardLines:-1;
    }
    void SetPlateSelection(int index){
        if(index==kitFocus)return;
        kitFocus=index;
        for(int i=0;i<kitImages.Length;i++)foreach(var renderer in kitImages[i].GetComponentsInChildren<MeshRenderer>())
            renderer.sharedMaterial=index==i?chosenInk:index<0?printInk:paleInk;
    }
    void TapPlate(Vector2 point){
        if(artRegion.width<1)return;
        var uv=Rect.PointToNormalized(artRegion,point);
        var ray=partsCamera.ViewportPointToRay(V(uv.x,1-uv.y,0));
        int found=-1;float near=99;
        for(int i=0;i<kitImages.Length;i++){
            var tr=kitImages[i];
            var bounds=new Bounds(tr.position+motorKit[i].center,motorKit[i].collider.size);
            if(bounds.IntersectRay(ray,out float v)&&v<near){found=i;near=v;}
        }
        if(found==kitFocus||found<0){selection=-1;return;}
        selection=found+standardLines;
        if(overhaul&&!motorKit[found].Fixed)Follow(selection);
    }
    void DiagramStep(){
        if(!listOpen||bookpage!=4){
            if(partsCamera)partsCamera.enabled=false;
            dragging=doubleCheck=false;blockedBy="";return;
        }
        if(!partsCamera)MakePlate();
        partsCamera.enabled=true;
        var frame=Min(.044f,Time.unscaledDeltaTime);
        if(Down(Key.Space))spreadRequested=!spreadRequested;
        var d=Vector2.zero;
        if(mouse!=null){
            var cursor=mouse.position.ReadValue();
            cursor.y=Screen.height-cursor.y;cursor/=Max(.1f,uiScale);
            if(artRegion.Contains(cursor)){
                if(mouse.leftButton.wasPressedThisFrame){dragging=true;kinetic=dragged=Vector2.zero;}
                float wheelZoom=mouse.scroll.ReadValue().y;
                if(wheelZoom!=0)zoomGoal*=wheelZoom>0?1.135f:.88f;
            }
            if(dragging){
                d=mouse.delta.ReadValue();
                dragged+=d;
                if(!mouse.leftButton.isPressed){
                    if(dragged.magnitude<6&&artRegion.Contains(cursor))TapPlate(cursor);
                    dragging=false;
                }
            }
        }
        if(Down(Key.Equals))zoomGoal*=1.155f;
        if(Down(Key.Minus))zoomGoal/=1.155f;
        bool move=Held(Key.A)||Held(Key.D)||Held(Key.W)||Held(Key.S);
        if(dragging||move){
            modelRest=0;
            var input=move?V((Held(Key.D)?1:0)-(Held(Key.A)?1:0),(Held(Key.W)?1:0)-(Held(Key.S)?1:0),0):default;
            kinetic=move?new Vector2(input.x*81,input.y*54):new Vector2(-d.x*.463f,d.y*.337f)/Max(.003f,frame);
            kinetic=Vector2.ClampMagnitude(kinetic,417);
        }else{
            modelRest+=frame;
            kinetic*=reducedMotion?0:Exp(-5.21f*frame);
            if(!reducedMotion&&modelRest>3.49f)modelYaw+=frame*4.15f;
        }
        modelYaw+=kinetic.x*frame;modelTilt=Clamp(modelTilt+kinetic.y*frame,-68,84);
        if(Down(Key.C)){modelYaw=-42;modelTilt=24;kinetic=default;modelRest=0;zoomGoal=1;}
        zoomGoal=Clamp(zoomGoal,.633f,2.85f);
        var w=reducedMotion?1:1-Exp(-frame*8.79f);
        modelZoom=Lerp(modelZoom,zoomGoal,w);
        explode=Lerp(explode,spreadRequested?1:0,w);
        SetPlateSelection(ViewSelection());
        demoSump.localPosition=V(0,-.241f-explode*.491f,0);
        for(int i=0;i<motorKit.Count;i++){
            var p=motorKit[i];
            kitImages[i].localPosition=p.socket-V(0,.647f,1.235f)+AxialView(p)*explode;
        }
        var pos=illustration.position;
        var aim=Q(modelTilt,modelYaw,0);
        partsCamera.transform.SetPositionAndRotation(pos-aim*Vector3.forward*3.18f,aim);
        partsCamera.orthographicSize=Lerp(.457f,.857f,explode)/modelZoom;
    }
    void DropDiagram(){
        if(drawing){partsCamera.targetTexture=null;drawing.Release();Destroy(drawing);}
        if(printInk)Destroy(printInk);
        if(chosenInk)Destroy(chosenInk);
        if(paleInk)Destroy(paleInk);
    }
    void EngineNotes(float u,float y,int focusIndex){
        if(focusIndex<0)focusIndex=-1;
        var p=focusIndex>=0&&focusIndex<motorKit.Count?motorKit[focusIndex]:null;
        float l=u-6;
        Type("TORNIO  /  1200   OHC",l,y+98,351,20,redPen,true);
        Type("74 × 69,7",l+303,y+98,145,15,leadInk,true,TextAnchor.MiddleRight,false,true);
        artRegion=new Rect(l,y+118,456,368);
        if(drawing)GUI.DrawTexture(artRegion,drawing,ScaleMode.StretchToFill,true);
        string[] summary=p!=null?p.fitting.Split('|'):new[]{"Выбери строку или деталь на рисунке.",overhaul?"Порядок установки указан слева.":"Капремонт для первой поездки необязателен."};
        string rowTitle=p!=null?p.title+(p.maxTurns>0?"     "+p.maxTurns+" × "+p.size+" мм":"     без болтов"):"Рядный мотор   /   четыре цилиндра";
        Type(rowTitle,l,y+497,451,17,redPen,true);
        Type(summary[0],l,y+523,451,15,leadInk);
        Type(summary[1],l,y+549,451,15,leadInk);
        Type("Мышь или WASD   вращать    •    Колёсико   масштаб",l,y+578,457,15,leadInk,true);
        Type("Пробел   "+(spreadRequested?"собрать схему":"разнести детали")+"       C   к исходному виду",l,y+606,449,15,leadInk);
        float x=l-560;
        if(!overhaul){
            var button=new Rect(x,y+570,438,40);
            bool hover=button.Contains(Event.current.mousePosition);
            RectFill(x,y+570,438,40,hover||doubleCheck?redPen:leadInk);
            Type(doubleCheck?"Enter    Подтвердить разборку":"Enter    Полная переборка  /  +15 деталей",x,y+590,438,16,paper,true,TextAnchor.MiddleCenter);
            if(GUI.Button(button,GUIContent.none,GUIStyle.none))RequestRebuild();
        }else{
            Type(BlockDone?"Двигатель готов. Продолжи сборку на странице 1.":"Детали на столе у ворот. Ставь сверху вниз по списку.",x,y+590,455,15,greenPen,true);
        }
        if(!string.IsNullOrEmpty(blockedBy))Type(blockedBy,l,y+633,449,15,redPen,true);
        else if(doubleCheck)Type("Собрать обратно придётся вручную.",l,y+633,449,15,redPen,true);
    }
}}
