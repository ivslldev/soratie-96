using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;
using static Soratie.Art;
namespace Soratie {
public partial class Game {
    readonly float[] bar={2.1f,2.1f,2f,2f};
    readonly float[] flat=new float[4];
    readonly Transform[] nails=new Transform[4],rubberPlugs=new Transform[4];
    readonly Vector3[] earlierContacts=new Vector3[4];
    readonly float[] previousSag={-1,-1,-1,-1};
    readonly Renderer[,] casings=new Renderer[4,2];
    readonly Vector3[] planks={V(201.33f,148.46f,-13),V(43.77f,82.2f,84),V(-125.67f,165.16f,18),V(385.78f,227.73f,15),V(384,75,52)};
    readonly Transform[] scrap=new Transform[5];
    readonly Spot[] cleanup=new Spot[5];
    MaterialPropertyBlock lowerTyre;
    int pierced,plugged,discarded,stringsLeft=2;
    float maxFlat,tyrePull;
    bool priorContact;
    AudioSource leakAudio,flapAudio;
    float TargetBar(int i)=>i<2?2.1f:2;
    bool Leaks(int i)=>(pierced&(1<<i))!=0;
    static readonly Vector3 NailPos=V(-.027f,.296f,0);
    static readonly Vector3 ValvePos=V(-.111f,.162f,0);
    void MakeTyres(){
        lowerTyre=new MaterialPropertyBlock();
        for(int i=0;i<4;i++){
            Transform parent=hubParts[i].model;
            Transform side=art.Model("Rengas",parent,default);
            SetLayer(side,Loose);
            casings[i,0]=parent.GetComponent<Renderer>();casings[i,1]=side.GetComponent<Renderer>();
            nails[i]=art.Model("Naula",parent,NailPos);
            rubberPlugs[i]=art.Model("Tiiviste",parent,NailPos);
            nails[i].gameObject.SetActive(false);rubberPlugs[i].gameObject.SetActive(false);
        }
        for(int i=0;i<planks.Length;i++){
            var p=planks[i];
            var t=art.Model("Puu",world,E(p.x,p.y,.006f),p.z);
            Vector3 pro=E(p.x,p.y+.277f,0)-E(p.x,p.y-.277f,0);
            Vector3 across=E(p.x+.277f,p.y,0)-E(p.x-.277f,p.y,0);
            t.rotation=Quaternion.FromToRotation(Vector3.up,Vector3.Cross(pro,across).normalized)*t.rotation;
            scrap[i]=t;
            cleanup[i]=Target("naula","Убрать доску с гвоздями",t,V(0,.03f,0),.299f,2.629f,"Доску можно пустить на растопку");
        }
        var kiosk=art.Model("RengasApu",world,E(218.21f,158.694f,.005f),92);
        Box(kiosk,V(0,.802f,0),V(.594f,1.632f,.428f));
        patchSeller=Target("paikka","Жгуты для шин   /   15 mk",kiosk,V(.03f,1.159f,-.252f),.459f,2.627f,"REKA    •    3 шт.");
        leakAudio=Voice(car,"suhaus",0,1);
        flapAudio=Voice(car,"lappeellaan",0,.88f);
        MakePump();
    }
    Spot patchSeller;
    void ClearBoard(int i){
        discarded|=1<<i;
        scrap[i].gameObject.SetActive(false);
    }
    bool UseTireStation(){
        if(activeSpot==patchSeller){
            if(cash<15){Say("Нужно 15 марок.");return true;}
            cash-=15;stringsLeft+=3;
            Cue("click");Say("Ремкомплект.   Жгутов   "+stringsLeft);return true;
        }
        for(int i=0;i<cleanup.Length;i++)if(cleanup[i]==activeSpot){
            ClearBoard(i);woodStock++;Cue("loose");Say("Убрал гвозди с дороги. Доска пойдёт на растопку.");return true;
        }
        return false;
    }
    void CrossNails(int i,Vector3 a,Vector3 b){
        if(Leaks(i))return;
        for(int j=0;j<scrap.Length;j++){
            Transform t=scrap[j];
            if((discarded&(1<<j))!=0||(b-t.position).sqrMagnitude>8)continue;
            Vector3 u=t.InverseTransformPoint(a),v=t.InverseTransformPoint(b);
            if(Abs(v.y)>.34f||Min(u.z,v.z)>.089f||Max(u.z,v.z)<-.089f)continue;
            float k=Abs(v.z-u.z)<.0001f?.5f:Clamp01(-u.z/(v.z-u.z));
            if(Abs(Lerp(u.x,v.x,k))>.228f)continue;
            pierced|=1<<i;plugged&=~(1<<i);ClearBoard(j);
            Cue("naulaan",.69f);Say("Гвоздь!   "+wheelNames[i]+" колесо травит. Съезжай на обочину.",5.8f);
            break;
        }
    }
    void TyreStep(){
        maxFlat=0;float hiss=0;
        for(int i=0;i<4;i++){
            Vector3 at=car.TransformPoint(hubs[i]-Vector3.up*.302f);
            if(priorContact&&ReadyWheels&&!JackActive&&(at-earlierContacts[i]).sqrMagnitude<3.2f&&Abs(speed)>.66f)
                CrossNails(i,earlierContacts[i],at);
            earlierContacts[i]=at;
            bool punctured=Leaks(i);
            if(punctured){
                bar[i]=MoveTowards(bar[i],.025f,dt*(.104f+Min(Abs(speed),17)*.0037f));
                if(bar[i]>.049f){
                    hiss=Max(hiss,Min(.29f,bar[i]*.186f));
                    leakAudio.transform.position=hubParts[i].model.TransformPoint(NailPos);
                }
            }
            if(nails[i].gameObject.activeSelf!=punctured)nails[i].gameObject.SetActive(punctured);
            bool filled=(plugged&(1<<i))!=0;
            if(rubberPlugs[i].gameObject.activeSelf!=filled)rubberPlugs[i].gameObject.SetActive(filled);
            float soft=1-Mix(.11f,TargetBar(i)*.89f,bar[i]);
            flat[i]=wheels[i]&&!(JackActive&&i==liftCorner)?soft:0;
            maxFlat=Max(maxFlat,flat[i]);
            if(Abs(flat[i]-previousSag[i])>.001f){
                previousSag[i]=flat[i];lowerTyre.SetFloat("_TyreSag",flat[i]);
                for(int side=0;side<2;side++)casings[i,side].SetPropertyBlock(flat[i]>.00001f?lowerTyre:null);
            }
        }
        tyrePull=(flat[1]-flat[0])*.111f+(flat[3]-flat[2])*.046f;
        leakAudio.volume=MoveTowards(leakAudio.volume,hiss,dt);
        flapAudio.volume=MoveTowards(flapAudio.volume,maxFlat*Mix(.53f,5,Abs(speed))*.467f,dt*1.4f);
        flapAudio.pitch=Clamp(.18f+Abs(speed)*.102f,.46f,2.71f);
        priorContact=true;
    }
    sealed partial class Record {
        public float[] pressures;
        public int holes,patches,scrapWood,rekaKit;
    }
    void WriteTyres(Record r){
        r.pressures=bar;r.holes=pierced;r.patches=plugged;r.scrapWood=discarded;r.rekaKit=stringsLeft;
    }
    void ReadTyres(Record r){
        priorContact=false;maxFlat=tyrePull=0;
        pierced=r.holes;plugged=r.patches;discarded=r.scrapWood;
        bool hasAir=r.pressures!=null&&r.pressures.Length==4;
        stringsLeft=hasAir?Clamp(r.rekaKit,0,200):2;
        for(int i=0;i<4;i++)bar[i]=hasAir?Clamp(r.pressures[i],.025f,TargetBar(i)):TargetBar(i);
        for(int i=0;i<scrap.Length;i++)scrap[i].gameObject.SetActive((discarded&(1<<i))==0);
        EndPump();
    }
}
}
