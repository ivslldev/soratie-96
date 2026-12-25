using UnityEngine;
using static UnityEngine.Mathf;
using static Soratie.Art;
namespace Soratie {
public partial class Game {
    const float yardX=187.25f,yardZ=160.888f;
    static bool TestingGround(float x,float z,float extra=0)=>Abs(x-yardX)<8.68f+extra&&Abs(z-yardZ-.4f)<12.643f+extra;
    Transform depot,windBadge,pickupSheet;
    Local olavi;
    Spot stationDesk,chit,staff;
    readonly Transform[,,] testSignals=new Transform[2,3,2];
    readonly Transform[,] stageLight=new Transform[4,4];
    readonly Transform[,,] rolling=new Transform[2,2,2];
    readonly Transform[] checkDial=new Transform[2];
    AudioSource roadRoll;
    void MakeKatsastus(){
        depot=Place("Katsastus",E(yardX,yardZ));
        olavi=Neighbor("Olavi",depot,V(2.41f,.067f,2.533f),-135,1.01f);
        staff=Target("olavi","Поговорить с Олави",olavi.root,V(0,1.442f,0),.551f,2.926f);
        stationDesk=Target("konttori","Забрать протокол",depot,V(6.293f,1.064f,-2.037f),.371f,2.45f,"Клуб   /   RSK-396");
        chit=Target("ohje","Прочитать объявление",depot,V(-2.853f,1.287f,-6.228f),.486f,2.4f);
        for(int d=0;d<2;d++){
            int side=d==0?-1:1;
            for(int i=0;i<3;i++)for(int state=0;state<2;state++){
                var v=V(-2.858f,2.709f-.41f*i,side*6.342f);
                testSignals[d,i,state]=art.Model("Valo"+(state==0?0:i+1),depot,v,d==0?0:180);
            }
            checkDial[d]=art.Model("LeimaAste",depot,V(d==0?-2.497f:2.517f,1.764f,1.139f));
            for(int j=0;j<2;j++)for(int k=0;k<2;k++){
                float r=(d==0?-1.21f:1.228f)+(k==0?-.131f:.131f);
                rolling[d,j,k]=art.Model("LeimaRoll",depot,V((j==0?-.731f:.731f),-.061f,r));
            }
        }
        for(int i=0;i<4;i++)for(int j=0;j<4;j++)
            stageLight[i,j]=art.Model("Valo"+j,depot,V(-1.944f+1.08f*i,2.727f,5.562f),0,.72f);
    }
    void TestSignage(){
        var s=new Strip();
        s.Add(44,V(0,3.591f,-6.203f),6.219f,.68f,180);
        s.Add(48,V(0,3.585f,6.203f),2.648f,.623f,0);
        s.Add(46,V(5.788f,2.806f,-4.781f),3.17f,.377f,180);
        s.Add(46,V(8.376f,2.384f,-.236f),1.17f,.31f,90);
        s.Add(44,V(-7.099f,2.293f,-8.704f),2.74f,.601f,180);
        s.Add(57,V(-7.099f,1.797f,-8.731f),.833f,.185f,180);
        s.Add(47,V(-7.099f,1.312f,-8.693f),2.037f,.374f,180);
        s.Add(44,V(-7.099f,2.293f,-8.603f),2.74f,.606f);
        s.Add(55,V(-2.853f,1.287f,-6.212f),.643f,.701f,180);
        for(int i=0;i<4;i++)s.Add(49+i,V(-1.504f+1.08f*i,2.727f,5.589f),.611f,.194f,180);
        Draw(Root("Katsastus signs",depot,default),PrintBatch(s,"Konttori"),groceryInk,false);
        s=new Strip();s.Add(53,default,.104f,.092f,180);
        windBadge=Root("96 / Suviniemi",car,V(.539f,.984f,.6155f));
        windBadge.localRotation=Q(-46.4f);
        Draw(windBadge,PrintBatch(s,"RSK"),groceryInk,false);
        s=new Strip();s.Add(54,default,.348f,.264f,180);
        pickupSheet=Root("Club inspection",depot,V(6.293f,1.036f,-2.037f));
        pickupSheet.localRotation=Q(90,186);
        Draw(pickupSheet,PrintBatch(s,"Paperwork"),groceryInk,false);
        windBadge.gameObject.SetActive(false);pickupSheet.gameObject.SetActive(false);
        roadRoll=Voice(Root("Roller dynamometer",depot,V(0,.087f,.71f)),"dynamo",0,.723f);
        roadRoll.minDistance=2;roadRoll.maxDistance=24;
        ShowTestLights();
    }
    int testSignal=-1,stagesWord=-1;
    void ShowTestLights(){
        int lamp=testState==Survey.Award||testState==Survey.Wait?(approved?2:1):testState==Survey.Fault?0:1;
        if(lamp!=testSignal){
            testSignal=lamp;
            for(int d=0;d<2;d++)for(int i=0;i<3;i++)for(int state=0;state<2;state++)
                testSignals[d,i,state].gameObject.SetActive(state==(i==lamp?1:0));
        }
        int crossed=TestPage;
        int mask=(approved?16:0)+crossed+(testState==Survey.Fault?8:0)+(testState==Survey.Wait?32:0);
        if(mask==stagesWord)return;
        stagesWord=mask;
        for(int i=0;i<4;i++){
            int color=i<Inspected?3:crossed==i&&testState!=Survey.Wait?testState==Survey.Fault?1:2:0;
            for(int j=0;j<4;j++)stageLight[i,j].gameObject.SetActive(j==color);
        }
    }
}
}
