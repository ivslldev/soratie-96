using UnityEngine;
using static UnityEngine.Mathf;
using static Soratie.Art;
namespace Soratie {
public partial class Game {
    Transform minuteHand,hourHand,secondHand;
    Material pressPaper;
    Texture2D pressInk;
    Mesh[] paperShapes=new Mesh[48];
    static Rect StampRect(int id){
        if(id==0)return new Rect(0,0,704,992);
        if(id==1)return new Rect(720,0,608,864);
        if(id<=5)return new Rect(1344,(id-2)*244,480,232);
        if(id<=17)return new Rect((id-6)%4*504,1016+(id-6)/4*118,488,104);
        if(id==28)return new Rect(1841,0,190,986);
        if(id==18)return new Rect(0,1392,564,564);
        return new Rect(592+(id-19)%3*472,1400+(id-19)/3*202,446,181);
    }
    Transform Imprint(int id,Transform parent,Vector3 center,float w,float h,float yaw=0,float turn=0){
        var sheet=paperShapes[id];
        if(!sheet){
            var tile=StampRect(id);
            bool disc=id==18;
            int n=disc?60:4;
            var pts=new Vector3[n+1];var uv=new Vector2[n+1];var tri=new int[3*n];
            Vector2 Map(Vector3 l){if(id==28)l=V(-l.y,l.x,0);return new Vector2((tile.center.x+l.x*(tile.width-4))/2048f,1-(tile.center.y-l.y*(tile.height-4))/2048f);}
            uv[n]=Map(default);
            for(int i=0;i<n;i++){
                float theta=(i+(disc?0:.5f))*PI*2/n;
                var l=V(Sin(theta),Cos(theta),0)*(disc?.5f:.70710678f);
                pts[i]=l;uv[i]=Map(l);
                tri[i*3]=i;tri[i*3+1]=(i+1)%n;tri[i*3+2]=n;
            }
            sheet=new Mesh{name="Paino "+id};
            sheet.vertices=pts;sheet.uv=uv;sheet.triangles=tri;sheet.RecalculateNormals();
            paperShapes[id]=sheet;
        }
        var t=Root("Paino "+id,parent,center,yaw);
        if(turn!=0)t.localRotation=t.localRotation*Q(0,0,turn);
        t.localScale=V(w,h,1);
        Draw(t,sheet,pressPaper,false);return t;
    }
    partial void FurnishShed(){
        pressInk=new Texture2D(2048,2048,TextureFormat.RGBA32,true,false){name="Suviniemen kirjapaino",
            wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear,anisoLevel=8};
        pressInk.SetPixelData(Resources.Load<TextAsset>("Press").bytes,0);
        pressInk.Apply(true,true);
        Shader.SetGlobalTexture("_Press",pressInk);
        pressPaper=new Material(labels){name="Offset ink"};
        pressPaper.SetFloat("_Paper",1);pressPaper.SetFloat("_Lamp",.24f);
        var bench=art.Model("Toolshed",world,default);
        var clockFace=V(3.189f,2.502f,-3.954f);
        minuteHand=art.Model("WallMinute",world,clockFace+Vector3.forward*.079f);
        hourHand=art.Model("WallHour",world,clockFace+Vector3.forward*.089f);
        secondHand=art.Model("WallSecond",world,clockFace+Vector3.forward*.097f);
        Imprint(18,bench,clockFace+Vector3.forward*.074f,.463f,.463f,180);
        Imprint(0,bench,V(-3.389f,2.052f,-3.961f),.674f,.944f,180);
        Imprint(1,bench,V(-3.831f,1.625f,1.97f),.339f,.444f,-90);
        Target("order","Открыть блокнот",bench,V(-3.819f,1.633f,1.967f),.286f,2.41f,"RSK-396  /  июнь ’96");
        for(int i=0;i<6;i++){
            Imprint(6+i,bench,V(3.207f,.69f,-1.023f+i*.588f),.308f,.07f,90);
            float z=new[]{2.416f,2.083f,1.482f,.813f,-.184f,-2.413f}[i];
            Imprint(12+i,bench,V(-3.016f,.835f,z),.297f,.072f,-90);
        }
        Imprint(2,coolant.model,V(0,.131f,.0791f),.179f,.121f,180);
        Imprint(2,coolant.model,V(0,.131f,-.0791f),.179f,.121f);
        Imprint(4,bench,V(-1.797f,.733f,-3.267f),.176f,.063f,180);
        Imprint(21,bench,V(-1.997f,.281f,-3.267f),.188f,.072f,180,6.11f);
        Imprint(22,bench,V(-1.612f,.422f,-3.267f),.161f,.069f,180,-4.72f);
        PopulateAtelier();
    }
    partial void PopulateAtelier();
    partial void FinishLighting(){
        minuteHand.localRotation=Q(0,0,360*Repeat(hour,1));
        hourHand.localRotation=Q(0,0,30*hour);
        secondHand.localRotation=Q(0,0,6*Floor(Repeat(hour*3600,60)));
        if(workshopLit!=pressLit){
            pressPaper.SetFloat("_Lamp",workshopLit?.24f:0);pressLit=workshopLit;
        }
    }
    bool pressLit=true;
    partial void MoreGarageControls(string key){
        if(key=="order"){
            bookpage=0;listOpen=true;mapOpen=false;SyncModal();Cue("take",.254f);
        }
        NewWorkshopAction(key);
    }
    partial void NewWorkshopAction(string key);
    void ReleaseShedGraphics(){
        if(pressInk)Destroy(pressInk);
        if(pressPaper)Destroy(pressPaper);
        foreach(var shape in paperShapes)if(shape)Destroy(shape);
    }
}
}
