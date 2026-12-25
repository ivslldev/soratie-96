using UnityEngine;
using static UnityEngine.Mathf;
using static Soratie.Art;

namespace Soratie {
public partial class Game {
    static readonly string[] colourNames={"Огненный","Сливочный","Яблочный","Озёрный","Вишнёвый","Графит"};
    static readonly string[] enamelCodes={"dc5c20","e5d5ae","669542","247f9e","901c25","272832"};
    static readonly string[] sectionNames={"Кузов","Левая дверь","Правая дверь","Капот","Багажник"};
    static readonly string[] corners={"Спереди слева","Спереди справа","Сзади слева","Сзади справа"};
    readonly int[] liveries=new int[5];
    readonly float[] mud=new float[5],washed=new float[5],hits=new float[4];
    readonly Color[] pigment=new Color[6];
    readonly Material[] paintMaterial=new Material[5];
    readonly Mesh[] crumpled=new Mesh[5],undamaged=new Mesh[5];
    readonly Vector3[] panelRoot=new Vector3[5];
    readonly MeshFilter[] bodySheet=new MeshFilter[5];
    readonly Vector3[,] lampCenters=new Vector3[2,8];
    readonly Collider[] grazes=new Collider[8];
    bool LampOK(int i)=>hits[i]<.577f;
    float AlignmentPull=>Clamp(hits[1]-hits[0],-1,1)*.0706f;
    void BodyWorkshop(){
        var panels=new Transform[]{car,door,car.Find("RightDoor"),hood,deckLid};
        for(int i=0;i<6;i++)pigment[i]=ColorOf(enamelCodes[i]).linear;
        for(int i=0;i<5;i++){
            var part=panels[i];
            panelRoot[i]=i==0?Vector3.zero:part.localPosition;
            bodySheet[i]=part.GetComponent<MeshFilter>();
            undamaged[i]=bodySheet[i].sharedMesh;
            paintMaterial[i]=new Material(art.solid){name="Maali "+i};
            part.GetComponent<MeshRenderer>().sharedMaterial=paintMaterial[i];
            mud[i]=.017f;
        }
        for(int i=0;i<2;i++)for(int j=0;j<8;j++)lampCenters[i,j]=optics[i,j].localPosition;
        MakeCart();
        RepairShell();FinishPanels();
    }
    float DamageAt(Vector3 p)=>hits[(p.z>=0?0:2)+(p.x<0?0:1)];
    Vector3 Dent(Vector3 v){
        float depth=DamageAt(v);
        if(depth<.001f||Abs(v.z)<.836f)return v;
        float corner=Mix(.9f,1.922f,Abs(v.z)+.193f*Abs(v.x))*Mix(.063f,.587f,Abs(v.x));
        float amount=depth*corner;
        float rib=Sin(v.z*27.61f+v.y*22+v.x*15.3f)+.43f*Sin(v.y*47.1f-v.x*32);
        float bonnetLift=Mix(.573f,.89f,v.y)*Mix(2.11f,1.539f,Abs(v.z));
        v.x-=Mathf.Sign(v.x)*amount*(.056f+rib*.013f);
        v.z-=Mathf.Sign(v.z)*amount*(.189f+.017f*rib);
        v.y+=amount*(.071f*bonnetLift+.019f*rib-.039f);
        return v;
    }
    void RepairShell(){
        Shader.SetGlobalVector("_ImpactScars",new Vector4(hits[0],hits[1],hits[2],hits[3]));
        bool crushed=hits[0]+hits[1]+hits[2]+hits[3]>.0001f;
        for(int i=0;i<5;i++){
            if(i==1||i==2)continue;
            if(!crushed){
                bodySheet[i].sharedMesh=undamaged[i];
                if(crumpled[i])Destroy(crumpled[i]);
                continue;
            }
            if(!crumpled[i])crumpled[i]=Instantiate(undamaged[i]);
            var mesh=crumpled[i];
            var v=undamaged[i].vertices;
            for(int k=0;k<v.Length;k++)v[k]=Dent(v[k]+panelRoot[i])-panelRoot[i];
            mesh.vertices=v;mesh.RecalculateNormals();mesh.RecalculateBounds();
            bodySheet[i].sharedMesh=mesh;
        }
        for(int j=0;j<2;j++){
            for(int k=0;k<8;k++)optics[j,k].localPosition=Dent(lampCenters[j,k]);
            beams[j].transform.localPosition=Dent(V((j*2-1)*.577f,.677f,2.07f));
        }
    }
    void Crumple(Vector3 pos,Quaternion rot,float velocity){
        if(Abs(velocity)<2.537f)return;
        Vector3 dir=velocity>0?Vector3.forward:Vector3.back;
        var look=pos+rot*(V(0,.638f,0)+dir*1.94f);
        int count=Physics.OverlapBoxNonAlloc(pos+rot*V(0,.694f,0),V(.81f,.401f,2.019f),grazes,rot,1,QueryTriggerInteraction.Ignore);
        Vector3 hit=look;
        float best=100;
        for(int j=0;j<count;j++){
            var point=grazes[j].ClosestPointOnBounds(look);
            if((look-point).sqrMagnitude<best){hit=point;best=(look-point).sqrMagnitude;}
        }
        Vector3 local=Quaternion.Inverse(rot)*(hit-pos);
        int end=velocity>0?0:2;
        int side=local.x<0?0:1;
        int k=end+side;
        bool ok=LampOK(k);
        float crush=Clamp01((Abs(velocity)-2.3f)*.088f);
        hits[k]=Clamp01(hits[k]+crush);
        hits[end+1-side]=Clamp01(hits[end+1-side]+crush*.74f*Mix(.63f,.06f,Abs(local.x)));
        RepairShell();
        if(ok&&!LampOK(k)){Cue("shatter",.56f);Say(corners[k]+"   ·   разбит фонарь. Молоток у бочек.",4);}
        else if(crush>.093f)Say("Вмятина   /   "+corners[k]+". Рихтовка у синих бочек.",3.1f);
    }
    void FinishPanels(){
        float rate=Abs(speed)*dt*.001f;
        float pickup=rate*(.247f+wetRoad*.513f+Max(0,scrub-.18f)*.424f)*(distanceFromRoad>4?1.74f:1);
        for(int i=0;i<5;i++){
            mud[i]=Clamp01(mud[i]+pickup*(i==3?.329f:i==4?.736f:1));
            washed[i]=MoveTowards(washed[i],0,dt*.018f);
            var colour=pigment[liveries[i]];
            if(bodyTool>=0&&bodyTool<6&&(selectedPanel==i||wholeBody)&&jobTime>0)
                colour=Color.Lerp(colour,pigment[bodyTool],jobTime);
            paintMaterial[i].SetVector("_Enamel",new Vector4(colour.r,colour.g,colour.b,1));
            paintMaterial[i].SetVector("_Splash",new Vector4(mud[i],washed[i],0,0));
        }
    }
    sealed partial class Record{
        public float[] stains,panelDamage;
        public int[] livery;
    }
    void SavePanels(Record r){
        r.stains=mud;r.panelDamage=hits;r.livery=liveries;
    }
    void LoadPanels(Record r){
        PutToolAway();
        for(int i=0;i<5;i++){
            liveries[i]=r.livery!=null&&i<r.livery.Length?Clamp(r.livery[i],0,5):0;
            mud[i]=r.stains!=null&&i<r.stains.Length?Clamp01(r.stains[i]):.017f;
            washed[i]=0;
            if(i<4)hits[i]=r.panelDamage!=null&&i<r.panelDamage.Length?Clamp01(r.panelDamage[i]):0;
        }
        RepairShell();FinishPanels();
    }
    void ReleasePanelwork(){
        for(int i=0;i<5;i++){
            if(paintMaterial[i])Destroy(paintMaterial[i]);
            if(crumpled[i])Destroy(crumpled[i]);
        }
    }
}
}
