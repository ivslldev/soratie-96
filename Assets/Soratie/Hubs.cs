using UnityEngine;
using static UnityEngine.Mathf;
namespace Soratie {
public partial class Game {
    sealed partial class Part {
        public int corner=-1;
        public bool Rim=>corner>=0;
    }
    readonly Part[] hubParts=new Part[4];
    readonly string[] wheelNames={"Переднее левое","Переднее правое","Заднее левое","Заднее правое"};
    bool ReadyWheels=>wheel.Fixed&&hubParts[1].Fixed&&hubParts[2].Fixed&&hubParts[3].Fixed;
    int Trouble{
        get{for(int k=0;k<4;k++)if(!hubParts[k].Fixed)return k;return -1;}
    }
    void FactoryWheel(Part p){
        p.installed=true;p.turns=4;p.tightBits=15;
        p.rb.isKinematic=true;p.collider.enabled=false;
        p.model.SetParent(car,false);SeatWheel(p);
        p.rb.position=p.model.position;p.rb.rotation=p.model.rotation;
        PoseNuts(p,true);
    }
    void SeatWheel(Part p){
        wheels[p.corner]=p.model;
        p.model.localPosition=hubs[p.corner];
        p.model.localRotation=Q(0,p.corner%2==0?0:180);
    }
    void OtherWheels(){
        wheel.corner=0;
        hubParts[0]=wheel;
        for(int i=1;i<4;i++){
            // Extra sockets come after both engine kits in the save stream.
            Vector3 home=V(2.18f+.37f*(i-1),.31f,4.43f);
            var p=Add("Wheel"+i,wheelNames[i]+" колесо",i==1?"правая передняя ступица":i==2?"левая задняя ступица":"правая задняя ступица",home,hubs[i],Vector3.zero,wheel.collider.size,4,0,"Wheel");
            p.size=wheel.size;p.reach=wheel.reach;p.installRadius=wheel.installRadius;
            p.homeRotation=Q(0,0);p.shelf="гараж";p.rb.mass=11;p.corner=i;hubParts[i]=p;
            foreach(var nut in wheel.nuts)F(p,nut.seat,nut.axis);
            FactoryWheel(p);
            parts.Remove(p);
        }
    }
    void FinishWheels(){
        for(int i=1;i<=3;i++)parts.Add(hubParts[i]);
    }
    int CornerAtFoot(){
        Vector3 foot=car.InverseTransformPoint(person.position);
        float least=3.48f;
        int point=-1;
        for(int i=0;i<4;i++){
            Vector3 diff=car.TransformPoint(hubs[i])-cam.transform.position;
            float far=Vector3.Distance(hubs[i],foot);
            if(far>3.48f)continue;
            if(Vector3.Dot(cam.transform.forward,diff)>.1f&&Vector3.Cross(diff,cam.transform.forward).magnitude<.34f&&diff.magnitude<2.69f)far-=1.34f;
            if(far<=least){least=far;point=i;}
        }
        return point;
    }
}
}
