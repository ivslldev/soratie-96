using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using static UnityEngine.Mathf;
using static Soratie.Art;
namespace Soratie {
public partial class Game {
    Transform vilke,focusRing,fireButton;
    DepthOfField iris;
    bool rangefinder,viewing,afLock,lightstruck,atAlbum;
    float lensLift,focusRange=7,shutterTime,printElapsed;
    string freshPrint;
    int objective=1,bladeIndex=1,loadedFilm,portfolio;
    bool prizePaid;
    static readonly int[] barrels={28,35,50,85,105,135};
    static readonly float[] fStops={2.2f,4,8,16};
    static readonly string[] printName={"SUVI 100","HEHKU 64","RAE 400"};
    static readonly string[] subjectID={"Suviniemi","Rusko","Kuikka","Vappu","Linja","Kello","Kokko"};
    static readonly string[] captions={"Сувиниеми","Rusko 1200 S","Гагара","Ваппу","Автобус №17","Колокольня","Костёр Юханнуса"};
    Spot negativesBox,envelope;
    string PhotoFolder=>Path.Combine(Application.persistentDataPath,"Valokuvat");
    int PlateCount{
        get{int n=0;for(int i=1;i<7;i++)if((portfolio&(1<<i))!=0)n++;return n;}
    }
    void FitCamera(){
        vilke=art.Model("Vilke",cam.transform,default);
        focusRing=art.Model("VilkeLasi",vilke,V(0,-.005f,.025f));
        fireButton=art.Model("Laukaisin",vilke,V(.063f,.055f,.014f));
        SetLayer(vilke,Interact);
        foreach(var r in vilke.GetComponentsInChildren<Renderer>())r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        vilke.gameObject.SetActive(false);
        iris=grade.Add<DepthOfField>();
        iris.mode.Override(DepthOfFieldMode.Bokeh);iris.bladeCount.Override(7);
        iris.bladeCurvature.Override(.43f);iris.active=false;
        // An envelope over the garage bench and a drop point on the village shop wall.
        var file=art.Model("Kuvatasku",world,V(-3.869f,1.628f,-.459f),-90,1.331f);
        negativesBox=Target("vedokset","Посмотреть фотографии",file,V(0,.114f,-.074f),.252f,2.16f,"F4   фотоаппарат    /    F6   альбом");
        var entry=art.Model("Kuvatasku",market,V(-1.683f,1.225f,4.216f),180,1.71f);
        envelope=Target("kilpailu","Фотоконкурс",entry,V(0,.127f,-.057f),.33f,2.308f);
    }
    void DropVilke(){
        rangefinder=viewing=afLock=false;
        lensLift=0;
        if(vilke)vilke.gameObject.SetActive(false);
        if(iris!=null)iris.active=false;
        if(negative!=0||Abs(printGrade.contribution.value-printWeight)>.0001f)ChooseFilm(0,printWeight);
    }
    void LiftVilke(){
        if(rangefinder){DropVilke();return;}
        if(hand!=null||boating||driving||glasses||dancing||serviceMode||bodyTool>=0||ropeHeld||onTractor||Fishing||onBus||afloat||ladderTrip>0||ladderT>.001f){
            Say("Освободи руки и встань на сушу.");return;
        }
        if(spanner)ToggleTool();
        rangefinder=true;viewing=false;afLock=false;
        focus=default;prompt=hint="";noticeTime=0;action=ActionType.None;
        Cue("take",.384f);
    }
    void CameraInput(){
        if(afloat){DropVilke();return;}
        if(Secondary){viewing=!viewing;Cue("click",.24f);afLock=false;}
        if(Down(Key.R))afLock=!afLock;
        if(Down(Key.T)){bladeIndex=(1+bladeIndex)%fStops.Length;Cue("click",.26f);}
        if(Down(Key.Z)){
            loadedFilm=(loadedFilm+1)%3;Cue("ratchet",.36f);
            if(viewing)ChooseFilm(loadedFilm,loadedFilm==0?printWeight:1);
        }
        float wheelRoll=mouse.scroll.ReadValue().y;
        int inc=(wheelRoll>0||Down(Key.Equals)||Down(Key.UpArrow))?1:
            (wheelRoll<0||Down(Key.Minus)||Down(Key.DownArrow))?-1:0;
        if(inc!=0){objective=Clamp(objective+inc,0,barrels.Length-1);Cue("click",.27f);}
        if((Primary||Down(Key.E))&&!lightstruck&&shutterTime<=0){
            if(!viewing)viewing=true;
            else if(lensLift>.97f)StartCoroutine(PrintFrame());
        }
        if(negative!=(viewing?loadedFilm:0))ChooseFilm(viewing?loadedFilm:0,viewing&&loadedFilm!=0?1:printWeight);
        lensLift=MoveTowards(lensLift,viewing?1:0,dt*3.71f);
        float t=Mix(0,1,lensLift);
        float sensorHeight=24*Max(1,1.5f/cam.aspect);
        float verticalAngle=2*Atan(sensorHeight/(2*barrels[objective]))*Rad2Deg;
        cam.fieldOfView=Lerp(fieldAngle,verticalAngle,t);
        fov=cam.fieldOfView;
        if(!afLock){
            float near=Physics.Raycast(cam.transform.position,cam.transform.forward,out var aim,125,WalkMask|(1<<Chassis)|(1<<Loose))?aim.distance:120;
            var from=cam.transform.position;
            float Centre(Vector3 at,float r){
                var dir=at-from;float d=Vector3.Dot(dir,cam.transform.forward);
                return d>.3f&&Vector3.Cross(dir,cam.transform.forward).magnitude<r?d:120;
            }
            // Ignore the larger invisible walking capsule when the finder
            // covers a face. Focus on the plane of the eyes instead.
            foreach(var n in villagePeople){
                if(!n.head||!n.root.gameObject.activeInHierarchy)continue;
                float portrait=Centre(n.head.TransformPoint(V(0,.116f,.099f)),.196f);
                if(portrait<19&&portrait<near+.391f)near=portrait;
            }
            foreach(var bird in divers)near=Min(near,Centre(bird.body.position,.55f));
            foreach(var cow in herd)near=Min(near,Centre(cow.root.position+Vector3.up,.79f));
            near=Min(near,Centre(coach.position+Vector3.up*1.57f,1.77f));
            if(cam.transform.forward.y<-.001f&&from.y>LakeLevel){
                float d=(LakeLevel-from.y)/cam.transform.forward.y;
                near=Min(near,d);
            }
            near=Clamp(near,.434f,120);
            // Smooth optical power, not metres, for a natural focus pull.
            focusRange=1/Lerp(1/Max(.43f,focusRange),1/near,1-Exp(-dt*21));
        }
        iris.active=lensLift>.9f;
        if(iris.active){
            iris.focalLength.Override(barrels[objective]);
            iris.focusDistance.Override(focusRange);
            iris.aperture.Override(fStops[bladeIndex]);
        }
        float q=Min(1,lensLift*1.34f);
        vilke.localPosition=Vector3.Lerp(V(.092f,-.138f,.284f),V(0,-.045f,.041f),q);
        vilke.localRotation=Quaternion.Slerp(Q(21,-17,-7),Quaternion.identity,q);
        focusRing.localRotation=Q(0,0,objective*29+125/Max(focusRange,1));
        fireButton.localPosition=V(.063f,.055f-(shutterTime>.466f?.003f:0),.014f);
        if(vilke.gameObject.activeSelf!=(q<1))vilke.gameObject.SetActive(q<1);
    }
    void FilmHands(){
        if(lensLift>=.7f||!handsVisible){leftGlove.Hide();rightGlove.Hide();return;}
        var eye=cam.transform;
        leftGlove.Grip(vilke.TransformPoint(V(-.048f,-.018f,.055f)),vilke.rotation*Q(-26,-4,104),.618f,eye.TransformPoint(V(-.204f,-.385f,-.091f)),dt,true);
        rightGlove.Grip(vilke.TransformPoint(V(.078f,.002f,.004f)),vilke.rotation*Q(-35,-9,-109),.71f,eye.TransformPoint(V(.327f,-.339f,-.118f)),dt,true,true);
    }
    int InFrame(){
        Vector3 pos=cam.transform.position;
        int id=0;float best=2;
        void Subject(int k,Vector3 centre,float radius,float nearest,float range){
            Vector3 pt=cam.WorldToViewportPoint(centre);
            if(pt.z<nearest||pt.z>range||pt.x<.121f||pt.x>.879f||pt.y<.11f||pt.y>.89f)return;
            float tan=Tan(cam.fieldOfView*Deg2Rad*.5f);
            if(radius/(tan*pt.z)<.052f)return;
            Vector3 line=centre-pos;
            if(Physics.Raycast(pos,line.normalized,Max(0,line.magnitude-radius-.03f),WalkMask|(1<<Chassis)))return;
            float score=Abs(pt.x-.5f)+Abs(pt.y-.5f);
            if(score>=best)return;
            best=score;id=k;
        }
        Subject(1,car.TransformPoint(V(0,.687f,0)),2.283f,1.36f,34);
        foreach(var d in divers)if(!d.duckling&&d.body.position.y>LakeLevel-.19f)Subject(2,d.body.position+Vector3.up*.151f,.48f,1.1f,39);
        Subject(3,vappu.root.position+Vector3.up*1.05f,1.51f,1.1f,38);
        Subject(4,coach.position+Vector3.up*1.524f,3.815f,3.116f,55);
        Subject(5,tower.position+Vector3.up*6.74f,4.36f,5.5f,184);
        if(BonfireNow&&fireLife>.26f)Subject(6,kokko.position+Vector3.up*5.45f,4.91f,5.7f,122);
        return id;
    }
    IEnumerator PrintFrame(){
        lightstruck=true;shutterTime=.723f;
        int subject=InFrame();
        var name="S96_"+DateTime.UtcNow.ToString("yyyyMMdd_HHmmssfff")+"_"+subjectID[subject]+"_"+barrels[objective]+"mm_"+RoundToInt(hour*60)+".jpg";
        Cue("shutter",.691f);
        yield return new WaitForEndOfFrame();
        Texture2D full=null,cropped=null;
        try{
            full=ScreenCapture.CaptureScreenshotAsTexture();
            int side=Min(full.width/3,full.height/2);
            int w=side*3,h=side*2;
            if(full.format==TextureFormat.RGBA32||full.format==TextureFormat.RGB24){
                // Preserve the device buffer's byte order and avoid a full-size Color[] on UHD.
                cropped=new Texture2D(w,h,full.format,false);
                int stride=full.format==TextureFormat.RGBA32?4:3;
                var from=full.GetRawTextureData<byte>();
                var to=cropped.GetRawTextureData<byte>();
                int x=(full.width-w)/2,y=(full.height-h)/2;
                for(int row=0;row<h;row++)
                    Unity.Collections.NativeArray<byte>.Copy(from,((y+row)*full.width+x)*stride,to,row*w*stride,w*stride);
            }else{
                cropped=new Texture2D(w,h,TextureFormat.RGB24,false);
                cropped.SetPixels(full.GetPixels((full.width-w)/2,(full.height-h)/2,w,h));
            }
            var bytes=cropped.EncodeToJPG(96);
            Directory.CreateDirectory(PhotoFolder);
            string target=Path.Combine(PhotoFolder,name);
            using(var f=new FileStream(target,FileMode.CreateNew))f.Write(bytes,0,bytes.Length);
            if(subject>0)portfolio|=1<<subject;
            freshPrint=captions[subject]+"     /     "+w+" × "+h;
            printElapsed=2.37f;
        }catch(Exception e){
            Debug.LogWarning(e.Message);freshPrint="Не получилось сохранить снимок";printElapsed=4;
        }finally{
            if(full)Destroy(full);if(cropped)Destroy(cropped);lightstruck=false;
        }
    }
    void VilkeFrame(){
        printElapsed-=dt;shutterTime-=dt;
        if(rangefinder)CameraInput();
    }
    string[] albumPaths=Array.Empty<string>();
    Texture2D albumPage;
    int currentPage;
    string printCaption;
    void ViewAlbum(){
        if(atAlbum){CloseAlbum();return;}
        if(lightstruck)return;
        atAlbum=true;SyncModal();
        try{
            albumPaths=Directory.Exists(PhotoFolder)?Directory.GetFiles(PhotoFolder,"S96_*.jpg"):Array.Empty<string>();
            Array.Sort(albumPaths,StringComparer.Ordinal);
        }catch(Exception e){Debug.LogWarning(e.Message);albumPaths=Array.Empty<string>();}
        ShowPage(albumPaths.Length-1);
    }
    void ShowPage(int page){
        if(albumPage)Destroy(albumPage);
        albumPage=null;
        printCaption="Снимков пока нет. Нажми F4, чтобы достать камеру.";
        if(albumPaths.Length==0)return;
        currentPage=(page+albumPaths.Length)%albumPaths.Length;
        try{
            var file=albumPaths[currentPage];
            string[] tag=Path.GetFileNameWithoutExtension(file).Split('_');
            int subject=Array.IndexOf(subjectID,tag[3]);
            int mins=int.Parse(tag[5])%1440;
            if(new FileInfo(file).Length>48*1024*1024||subject<0)throw new InvalidDataException();
            albumPage=new Texture2D(2,2,TextureFormat.RGB24,false);
            if(!albumPage.LoadImage(File.ReadAllBytes(file),true))throw new InvalidDataException();
            printCaption=captions[subject]+"    /    "+tag[4]+"    /    "+(mins/60).ToString("00")+":"+(mins%60).ToString("00");
        }catch(Exception){
            if(albumPage)Destroy(albumPage);albumPage=null;
            printCaption="Фотография повреждена";
        }
    }
    void CloseAlbum(){
        atAlbum=false;
        if(albumPage)Destroy(albumPage);albumPage=null;
        SyncModal();
    }
    void AlbumKeys(){
        if(Down(Key.Escape)||Down(Key.F6)||Down(Key.Tab)||Secondary){CloseAlbum();return;}
        if(Down(Key.LeftArrow)||Down(Key.A)){ShowPage(currentPage-1);Cue("loose",.18f);}
        if(Down(Key.RightArrow)||Down(Key.D)){ShowPage(currentPage+1);Cue("loose",.18f);}
    }
    void ShowAlbum(){
        RectFill(0,0,screenW,screenH,Dark(.945f));
        float h=Min(screenH-171,(screenW-289)/1.5f),w=1.5f*h,x=(screenW-w)*.5f,y=(screenH-h)*.5f-17;
        RectFill(x-15,y-16,w+30,h+67,paper);
        if(albumPage)GUI.DrawTexture(new Rect(x,y,w,h),albumPage,ScaleMode.ScaleToFit);
        else RectFill(x,y,w,h,ColorOf("3b342b"));
        Type("SUVIFILMI    /    ЛЕТО 1996",x,y-45,533,19,paper,true,TextAnchor.MiddleLeft,false,true);
        Type("На конкурс     "+PlateCount+" / 6",x+w-341,y-45,341,18,amber,true,TextAnchor.MiddleRight);
        Type(printCaption,x+7,y+h+24,w-155,18,ink,true);
        Type((albumPaths.Length>0?currentPage+1:0)+" / "+albumPaths.Length,x+w-141,y+h+24,136,17,ink,true,TextAnchor.MiddleRight,false,true);
        bool Tag(float at,float width,string label){
            Rect hit=new Rect(at,y+h+62,width,38);
            bool active=hit.Contains(Event.current.mousePosition);
            RectFill(hit.x,hit.y,hit.width,hit.height,active?amber:Dark(.81f));
            Type(label,hit.x,hit.y+19,width,16,active?ink:paper,true,TextAnchor.MiddleCenter);
            return GUI.Button(hit,GUIContent.none,GUIStyle.none);
        }
        if(Tag(x,211,"A    Предыдущий"))ShowPage(currentPage-1);
        if(Tag(x+223,211,"D    Следующий"))ShowPage(currentPage+1);
        if(Tag(x+w-196,196,"Esc    Закрыть"))CloseAlbum();
    }
    void FinderOverlay(){
        if(!HUD)return;
        float h=Min(screenH,screenW/1.5f),w=h*1.5f;
        float cx=screenW*.5f,cy=screenH*.5f;
        if(viewing&&lensLift>.88f){
            float x=cx-w*.5f,y=cy-h*.5f;
            if(x>.1f){RectFill(0,0,x,screenH,Dark(.914f));RectFill(x+w,0,x,screenH,Dark(.914f));}
            if(y>.1f){RectFill(0,0,screenW,y,Dark(.914f));RectFill(0,y+h,screenW,y,Dark(.914f));}
            var green=afLock?amber:mint;
            foreach(int i in new[]{-1,1})foreach(int j in new[]{-1,1}){
                Vector2 pt=new Vector2(cx+43*i,cy+26*j);
                Line2D(pt,pt-Vector2.right*11*i,1.4f,green);
                Line2D(pt,pt-Vector2.up*11*j,1.4f,green);
                pt=new Vector2(cx+w*.445f*i,cy+h*.429f*j);
                Line2D(pt,pt-Vector2.right*25*i,1.6f,paper);
                Line2D(pt,pt-Vector2.up*25*j,1.6f,paper);
            }
            Type(printName[loadedFilm],x+55,y+30,325,19,paper,true,TextAnchor.MiddleLeft,true,true);
            string frame=barrels[objective]+" мм     f/"+fStops[bladeIndex].ToString("0.#")+"     "+(afLock?"LOCK":"AF")+"  "+(focusRange>=100?"∞":focusRange.ToString("0.0")+" м");
            Type(frame,x+w-510,y+30,451,18,green,true,TextAnchor.MiddleRight,true,true);
            Center("ЛКМ  снимок     ПКМ  опустить     Колесо  зум     R  фокус     T  диафрагма     Z  плёнка     F6  альбом",y+h-33,16,paper,true);
            if(shutterTime>.613f)RectFill(x,y,w,h,Dark(.979f));
        }else{
            Type("VILKE   /   35",31,35,291,19,paper,true,TextAnchor.MiddleLeft,true,true);
            Type("ПКМ    Видоискатель     F4    Убрать      F6    Альбом",31,screenH-35,680,16,paper,true,TextAnchor.MiddleLeft,true);
        }
        if(printElapsed>0)Center(freshPrint,screenH-85,18,mint,true);
    }
    void ContestPrompt(){
        if(activeSpot!=envelope)return;
        prompt=prizePaid?"Фотоконкурс   /   приз получен":"[E]    Фотоконкурс    /    "+Min(PlateCount,4)+" из 4";
        hint="Фотографии лета     •     Tab 6     •     F4   камера";
    }
    bool CheckPrints(){
        if(activeSpot==negativesBox){ViewAlbum();return true;}
        if(activeSpot!=envelope)return false;
        if(prizePaid)Say("Сеппо попросил второй экземпляр. Теперь уже бесплатно.",5);
        else if(PlateCount>=4){cash+=110;prizePaid=true;Cue("set");Say("За четыре сюжета   +110 mk. Сеппо обещал прислать авторский экземпляр.",5.11f);}
        else Say("Сними четыре разных сюжета. Список в блокноте   /   Tab   6.",5.31f);
        return true;
    }
    sealed partial class Record {public int summerRoll;public bool gotPrize;}
    void SavePrints(Record s){s.summerRoll=portfolio;s.gotPrize=prizePaid;}
    void RestorePrints(Record s){
        DropVilke();portfolio=s.summerRoll&126;prizePaid=s.gotPrize;
    }
    void ReleasePrints(){if(albumPage)Destroy(albumPage);}
}
}
