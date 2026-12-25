using UnityEngine;
using static UnityEngine.Mathf;
using static Soratie.Art;

namespace Soratie {
public partial class Game
{
    Texture2D chart;
    Vector3 penciled;
    bool haveMark;
    sealed partial class Record {public Vector3 penciled; public bool haveMark;}
    void SaveChart(Record r){r.penciled=penciled;r.haveMark=haveMark;}
    void LoadChart(Record r){penciled=r.penciled;haveMark=r.haveMark;}
    void CompassMark(){
        if(leadingCow){CowArrow();return;}
        if(!haveMark)return;
        Vector3 delta=penciled-cam.transform.position;delta.y=0;
        float distance=delta.magnitude;
        float turn=DeltaAngle(cam.transform.eulerAngles.y,Atan2(delta.x,delta.z)*Rad2Deg);
        float x=Min(screenW-377,screenW*.5f+Clamp(turn/72,-1,1)*screenW*.258f);
        if(distance<7){
            Type("НА МЕСТЕ",x-69,35,138,14,mint,true,TextAnchor.MiddleCenter,true);
            return;
        }
        string suffix=turn>50?"  >":"",prefix=turn< -50?"<  ":"";
        Type(prefix+RoundToInt(distance)+" м"+suffix,x-70,33,140,15,paper,true,TextAnchor.MiddleCenter,true);
        Line2D(new Vector2(x-5,46),new Vector2(x,50),2,amber);
        Line2D(new Vector2(x,50),new Vector2(x+5,46),2,amber);
    }
    void Map(){
        if(!chart){
            chart=new Texture2D(4,4,TextureFormat.RGB24,true){name="Matkailukartta"};
            chart.LoadImage(Resources.Load<TextAsset>("Survey").bytes,true);
            chart.wrapMode=TextureWrapMode.Clamp;chart.filterMode=FilterMode.Trilinear;
        }
        float left=(screenW-1108)*.5f,top=(screenH-712)*.5f;
        float x=left+21,y=top+55,side=left+806;
        var navy=ColorOf("243746");var green=ColorOf("304934");
        var red=ColorOf("a53d25");var linen=ColorOf("eadfbe");var light=ColorOf("f6eacf");
        RectFill(0,0,screenW,screenH,Dark(.55f));RectFill(left+8,top+11,1108,712,Dark(.4f));
        RectFill(left,top,1108,712,linen);
        RectFill(left+789,top,2,712,new Color(.22f,.17f,.08f,.25f));
        RectFill(left+791,top,5,712,new Color(.42f,.33f,.21f,.11f));
        RectFill(left+796,top,2,712,new Color(.98f,.95f,.8f,.4f));
        Type("SUVINIEMI",x,top+29,234,25,navy,true);
        Type("MATKAILUKARTTA      /      1 9 9 6",x+175,top+30,389,14,red,true,TextAnchor.MiddleLeft,false,true);
        Type("Карта окрестностей",x+412,top+29,344,15,navy,true,TextAnchor.MiddleRight);
        RectFill(x-2,y-2,760,634,navy);
        var rect=new Rect(x,y,756,630);
        GUI.DrawTexture(rect,chart);
        Vector2 Project(Vector3 p)=>new Vector2(Clamp(x+336+.6f*p.x,x+11,x+745),Clamp(y+270-.6f*p.z,y+11,y+619));
        Vector2 Unproject(Vector2 p)=>new Vector2((p.x-x-336)/.6f,(y+270-p.y)/.6f);
        var ev=Event.current;
        if(ev.type==EventType.MouseDown&&rect.Contains(ev.mousePosition)){
            var pt=Unproject(ev.mousePosition);
            penciled=P(pt.x,pt.y);haveMark=ev.button==0;
            ev.Use();
        }
        void Marker(Vector3 p,string label,float dx,float dy,int width,Color c){
            var point=Project(p);
            var anchor=point+new Vector2(dx,dy);
            float start=anchor.x-(dx<0?width:0);
            Line2D(point,anchor,1.7f,c);
            RectFill(point.x-4,point.y-4,8,8,light);
            RectFill(point.x-3,point.y-3,6,6,c);
            RectFill(start,anchor.y-11,width,22,c);
            Type(label,start,anchor.y,width,14,light,true,TextAnchor.MiddleCenter);
        }
        Marker(P(393,226),"Ферма",24,-33,72,green);
        Marker(ribbon,"Ралли",23,58,66,red);
        Marker(house.position,"Гараж и дом",-32,-28,115,navy);
        Marker(sauna.position,"Баня",-64,16,58,navy);
        Marker(jetty.position,"Причал",-34,37,75,navy);
        Marker(market.position,"Магазин KUIKKA",12,-40,135,red);
        Marker(station.position,"Бензин 95",22,20,95,red);
        Marker(ailas.position,"Дом Айлы",-33,-29,101,green);
        Marker(danceHall.position,"Танцзал",-25,28,85,green);
        Marker(V(19,0,-206),"Келлосаари",25,29,103,green);
        if(skiff&&!boating){
            Vector2 pin=Project(skiff.position);
            RectFill(pin.x-5,pin.y-3,10,6,navy);
            Line2D(pin+new Vector2(-6,-6),pin+new Vector2(6,-6),2,navy);
        }
        MoreMapPins(x,y);
        foreach(var halt in stops){
            var h=Project(halt.step);
            RectFill(h.x-6,h.y-6,12,12,navy);
            RectFill(h.x-5,h.y-5,10,10,ColorOf("f4c143"));
            Type("A",h.x-6,h.y,12,10,navy,true,TextAnchor.MiddleCenter);
        }
        if(coach!=null&&!onBus){
            var head=Project(coach.position);
            RectFill(head.x-10,head.y-8,20,16,navy);
            Type("17",head.x-10,head.y,20,12,light,true,TextAnchor.MiddleCenter);
        }
        var at=Project(cam.transform.position);var parked=Project(car.position);
        var te=Project(tractor.position);
        if(!onTractor&&Vector2.Distance(at,te)>17&&Vector2.Distance(parked,te)>18){
            RectFill(te.x-9,te.y-9,18,18,ColorOf("14584d"));
            Type("Т",te.x-9,te.y,18,14,light,true,TextAnchor.MiddleCenter);
        }
        if(!driving&&Vector2.Distance(at,parked)>12){
            RectFill(parked.x-9,parked.y-9,18,18,navy);
            Type("P",parked.x-9,parked.y,18,14,light,true,TextAnchor.MiddleCenter);
        }
        if(haveMark){
            var q=Project(penciled);
            float gap=Vector2.Distance(at,q);
            for(float i=14;i<gap-7;i+=10){
                var p=Vector2.Lerp(at,q,i/gap);RectFill(p.x-1,p.y-1,3,3,red);
            }
            Line2D(q+new Vector2(-7,-7),q+new Vector2(7,7),3,red);
            Line2D(q+new Vector2(7,-7),q+new Vector2(-7,7),3,red);
        }
        float ang=cam.transform.eulerAngles.y*Deg2Rad;
        Vector2 fwd=new Vector2(Sin(ang),-Cos(ang)),cross=new Vector2(Cos(ang),Sin(ang));
        foreach(int padding in new[]{1,0}){
            Color c=padding>0?light:ColorOf("ab201a");
            var a=at+fwd*10;var l=at-fwd*5-cross*6;var r=at-fwd*5+cross*6;
            Line2D(l,a,padding*3+3,c);Line2D(r,a,padding*3+3,c);Line2D(l,at,padding*3+3,c);Line2D(r,at,padding*3+3,c);
        }
        void Note(string str,int pos,int size=15,bool bold=false)=>Type(str,side+12,top+pos,272,size,navy,bold);
        void Rule(int pos)=>RectFill(side+12,top+pos,257,1,new Color(.22f,.16f,.09f,.41f));
        Type("На полях",side+12,top+39,260,25,red,true);
        Rule(64);
        Note(Weekday()+"   "+ClockTime()+"      /     "+cash+" mk",89,17,true);
        Note("Машина     "+(driving?"за рулём":RoundToInt(Vector3.Distance(cam.transform.position,car.position))+" м"),122);
        Note("В баке        "+fuel.ToString("0.0")+" л",147);
        Note("Пробег        "+km.ToString("0.00")+" км",172);
        Rule(202);
        Type("У тёти Айлы",side+12,top+229,260,19,green,true);
        if(errand==0){
            Note("На кухне стоит телефон.",265,16);
            Note("Давно я ей не звонил…",289,16);
        }else if(errand==1){
            Note("Купить и отвезти на запад",263,16);
            Note((milk>0?"[ + ]    ":"[    ]    ")+"Молоко",296,16,true);
            Note((sausages>0?"[ + ]    ":"[    ]    ")+"Колбаски",322,16,true);
            Note("Касса работает с 8 до 22.",358);
        }else{
            Note("Продукты на столе.",265,16);
            Note("Айла заплатила 82 марки.",289,16);
        }
        MapTasks(side+12,top+386);
        Rule(479);
        Type("Карандаш",side+12,top+507,259,19,red,true);
        Note("ЛКМ    поставить метку",542,15,true);
        Note("ПКМ    стереть метку",567,15,true);
        Note(haveMark?"По прямой    "+RoundToInt(Vector3.Distance(P(cam.transform.position.x,cam.transform.position.z),penciled))+" м":"Стрелка показывает взгляд.",606);
        Rule(645);
        Note("M     свернуть карту",675,16,true);
    }
    partial void MapTasks(float x,float y);
    partial void MoreMapPins(float x,float y);
}
}
