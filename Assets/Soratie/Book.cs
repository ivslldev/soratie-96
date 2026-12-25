using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using static Soratie.Art;
using static UnityEngine.Mathf;

namespace Soratie {
public partial class Game
{
    Texture2D stationery;
    sealed class TaskLine {
        public string name,hint,location;
        public Part part;
        public Func<bool> done;
        public Func<string> state;
        public Func<Vector3> locate;
    }
    readonly List<TaskLine> guide=new();
    int bookpage,selection=-1,guideStep=-1,standardLines;
    bool following;
    readonly Color leadInk=ColorOf("223850"),redPen=ColorOf("97291b"),greenPen=ColorOf("2d6142");
    int FittedPlugs(){
        int n=0;foreach(var p in plugs)if(p.Fixed)n++;return n;
    }
    Part NextPlug(){
        foreach(var p in plugs)if(p.installed&&!p.Fixed)return p;
        foreach(var p in plugs)if(!p.installed)return p;
        return plugs[0];
    }
    Vector3 LocatePart(Part p){
        if(hand==p)return car.TransformPoint(p.socket+(p.fluid?default:p.aim));
        if(p.installed&&p.Missing!=null)return LocatePart(p.Missing);
        return p.model.TransformPoint(p.aim);
    }
    string StateOf(Part p)=>p.installed?(p.snapFit?"на месте":p.turns+" / "+p.maxTurns):hand==p?"в руке":(p.home-p.model.position).sqrMagnitude>.15f?"на полу":p.shelf;
    void CreateGuide(){
        void Item(Part p,string name,string hint){
            guide.Add(new TaskLine{name=name,hint=hint,location=p.shelf,part=p,done=()=>p.Fixed,
                state=()=>StateOf(p),locate=()=>LocatePart(p)});
        }
        void Step(string name,string hint,Func<bool> done,Func<string> state,Func<Vector3> locate){
            guide.Add(new TaskLine{name=name,hint=hint,done=done,state=state,locate=locate});
        }
        Item(wheel,"Левое переднее колесо","Подними колесо с пола у ворот.|Поставь на ступицу. Затяни 4 гайки.");
        Step("Опустить домкрат","Встань у левого переднего крыла.|Нажми J, когда все 4 гайки затянуты.",
            ()=>!JackActive,()=>JackActive?"клавиша J":"внизу",()=>jackUse.Position);
        Item(battery,"Аккумулятор","Синяя крышка, чёрный корпус.|Закрепи обе клеммы под капотом.");
        Step("Четыре свечи","В красном лотке у края верстака.|Ставь по одной. Затяни каждую.",
            ()=>FittedPlugs()==4,()=>FittedPlugs()+" / 4",()=>LocatePart(NextPlug()));
        Item(rad,"Радиатор","Длинная чёрная решётка на верстаке.|Место перед двигателем. Два болта.");
        Step("Моторное масло","Жёлтая канистра стоит на верстаке.|Лей в жёлтую горловину на двигателе.",
            ()=>oilLevel>=3.48f||oilLevel>=2.1f&&(oil.litres<.016f||firstFire),()=>oilLevel.ToString("0.0")+" л",()=>LocatePart(oil));
        Item(starterMotor,"Стартер","Цилиндр с коротким красным проводом.|Справа, ближе к стеклу. Два болта.");
        Item(carb,"Карбюратор","Золотистый узел на краю стеллажа.|Встаёт на впуск. Четыре гайки.");
        Item(alternator,"Генератор","Серебристый корпус с прорезями.|Крепление сбоку. Два болта.");
        Item(belt,"Ремень генератора","Чёрная петля на средней полке.|Сначала закрепи генератор.");
        Item(distributor,"Трамблёр с проводами","Коричневая крышка с пятью проводами.|Устанавливается после четырёх свечей.");
        Item(hose,"Патрубок радиатора","Изогнутый шланг на полке у антифриза.|Затяни хомуты на обоих концах.");
        Step("Антифриз","Бирюзовая канистра на стеллаже.|Лей в латунную пробку радиатора.",
            ()=>coolantLevel>=4.48f||coolantLevel>=3.2f&&(coolant.litres<.016f||firstFire),()=>coolantLevel.ToString("0.0")+" л",()=>LocatePart(coolant));
        Item(filter,"Воздушный фильтр","Круглая синяя крышка на верстаке.|Сначала закрепи карбюратор.");
        Step("Бензин АИ-95","Красная канистра под задним окном.|Заливная горловина слева у багажника.",
            ()=>fuel>=4.94f||fuel>.05f&&(petrol.litres<.016f||firstFire),()=>fuel.ToString("0.0")+" л",()=>LocatePart(petrol));
        Step("Завести двигатель","Закрой капот. Сядь за руль слева — F.|Держи I, пока мотор не схватит.",
            ()=>firstFire,()=>firstFire?"сделано":"держи I",()=>car.TransformPoint(V(-.83f,.87f,-.23f)));
        Step("Первая поездка","Отпусти ручник пробелом. Жми W.|На развилке направо к магазину.",
            ()=>didDrive,()=>km.ToString("0.00")+" км",()=>E(0,18));
        standardLines=guide.Count;
        foreach(var p in motorKit)Item(p,p.title,p.fitting);
    }
    int Suggested(){
        if(overhaul)for(int i=standardLines;i<guide.Count;i++)if(!guide[i].done())return i;
        return RoadTask();
    }
    int RoadTask(){
        for(int i=0;i<standardLines;i++)if(!guide[i].done())return i;
        return -1;
    }
    void Follow(int i){
        if(i<0||i>=guide.Count){following=false;guideStep=-1;return;}
        guideStep=i;following=true;
    }
    void BookInput(){
        if(guide.Count==0)CreateGuide();
        if(listOpen){
            if(Down(Key.Tab)&&following&&guideStep>=standardLines)bookpage=4;
            if(Down(Key.Digit1))bookpage=0;
            if(Down(Key.Digit2))bookpage=1;
            if(Down(Key.Digit3))bookpage=2;
            if(Down(Key.Digit4))bookpage=3;
            if(Down(Key.Digit5))bookpage=4;
            if(Down(Key.Digit6))bookpage=5;
            if(Down(Key.RightArrow))bookpage=(bookpage+1)%6;
            if(Down(Key.LeftArrow))bookpage=(bookpage+5)%6;
            if(bookpage==5){IndexInput();return;}
            bool engine=bookpage==4;
            int start=engine?standardLines:0,n=engine?motorKit.Count:standardLines;
            if(selection<start||selection>=start+n)selection=-1;
            if(Down(Key.DownArrow))selection=start+(selection<0?0:(selection-start+1)%n);
            if(Down(Key.UpArrow))selection=start+(selection<0?n-1:(selection-start+n-1)%n);
            if(Down(Key.Enter)&&engine&&!overhaul)RequestRebuild();
            else if(Down(Key.Enter)||Down(Key.L)){
                if(following&&selection==guideStep)following=false;
                else Follow(selection>=0?selection:Suggested());
            }
        }else if(!paused&&!mapOpen&&Down(Key.L)&&!driving&&!onTractor&&!onBus&&!boating&&!ropeHeld){
            if(following){following=false;Say("Подсказки по сборке выключены.",1.9f);}
            else{
                Follow(Suggested());
                if(!following)Say("Всё готово к поездке.",2.4f);
            }
        }
        if(following&&guide[guideStep].done()){
            bool internalWork=guideStep>=standardLines;Follow(Suggested());selection=guideStep;
            if(internalWork&&selection<standardLines)bookpage=0;
        }
    }
    void GuideOverlay(){
        if(!following||guideStep<0||guideStep>=guide.Count||driving||onTractor||ropeHeld||onBus||boating||rangefinder||serviceMode)return;
        if(hand!=null){
            if(hand==lemonade||showNeeds>0||Held(Key.V)||airTask!=0)return;
            bool ready=action==ActionType.Mount||action==ActionType.Refuel;
            float hTop=Time.time-startShown<8.65f&&!didDrive?116:33;
            string step=hand.Missing!=null?"Сначала закрепи   "+hand.Missing.title:
                hand.fluid?ready?"Держи E, чтобы залить. ПКМ после заправки.":"Поднеси канистру к горловине.":
                ready?"Нажми E. "+(hand.snapFit?"Крепёж не нужен.":"Затем R и держи E."):"Совмести точку с ромбом на машине.";
            Type("L    "+hand.title,27,hTop,420,17,ready?mint:amber,true,TextAnchor.MiddleLeft,true);
            Type(step,27,hTop+24,455,15,paper,true,TextAnchor.MiddleLeft,true);
            return;
        }
        var current=guide[guideStep];
        var worldPos=current.locate();
        var to=worldPos-cam.transform.position;
        var pt=cam.WorldToScreenPoint(worldPos);
        float w=screenW,h=screenH;
        float ox=pt.x/uiScale-w*.5f,oy=h*.5f-pt.y/uiScale;
        if(pt.z<0){ox=-ox;oy=-oy;}
        bool off=pt.z<0||Abs(ox)>w*.5f-67||Abs(oy)>h*.5f-88;
        if(pt.z<0&&Abs(ox)<3&&Abs(oy)<3)ox=1;
        if(off){
            float mul=Min((w*.5f-67)/Max(Abs(ox),.1f),(h*.5f-88)/Max(Abs(oy),.1f));
            ox*=mul;oy*=mul;
        }
        Vector2 center=new Vector2(w*.5f+ox,h*.5f+oy);
        float r=10.5f+1.1f*Sin(Time.time*4);
        if(off){
            var v=new Vector2(ox,oy).normalized;
            var perp=new Vector2(v.y,-v.x);
            Line2D(center-v*r+perp*r,center+v*3,3,amber);
            Line2D(center-v*r-perp*r,center+v*3,3,amber);
        }else if(Abs(ox)>20||Abs(oy)>20){
            for(int i=0;i<4;i++){
                var a=Vector2.right*Cos(i*PI/2)+Vector2.up*Sin(i*PI/2);
                var b=new Vector2(a.y,-a.x);
                Line2D(center+a*r,center+b*r,2,amber);
            }
        }
        if(off||to.magnitude>2.1f||action==ActionType.None){
            float x=Clamp(center.x,166,w-166);
            float ty=center.y-26;
            if(noticeTime>0&&Abs(ty-(h-109))<26)ty-=34;
            if(Abs(ty-(h*.5f+54))<32&&Abs(x-w*.5f)<245)ty=h*.5f-55;
            Type(current.name+"   "+to.magnitude.ToString("0.0")+" м",x-169,ty,338,15,amber,true,TextAnchor.MiddleCenter,true);
        }
        if(showNeeds<=0&&!Held(Key.V)){
            float y=Time.time-startShown<8.65f&&!didDrive?116:33;
            Type((guideStep>=standardLines?"L    М":"L    ")+(guideStep+1-(guideStep>=standardLines?standardLines:0)).ToString("00")+"    "+current.name,27,y,420,17,amber,true,TextAnchor.MiddleLeft,true);
            var fitting=current.part??(guideStep==3?NextPlug():null);
            var txt=current.hint.Split('|');
            if(fitting!=null&&fitting.installed&&!fitting.Fixed&&fitting.maxTurns>0){
                txt[0]="Крепёж  "+fitting.turns+" / "+fitting.maxTurns+"    •    "+fitting.size+" мм";
                txt[1]=!spanner?"R   взять трещотку.  Держи E у детали.":exactSocket&&sizes[socketNumber]!=fitting.size?"T   включить автоподбор головки":"Наведи на деталь и держи E.";
            }
            Type(txt[0],27,y+24,407,15,paper,true,TextAnchor.MiddleLeft,true);
            Type(txt[1],27,y+44,407,15,paper,true,TextAnchor.MiddleLeft,true);
        }
    }
    void Checklist(){
        if(!stationery){
            stationery=new Texture2D(4,4,TextureFormat.RGBA32,true){name="Ruutuvihko"};
            stationery.LoadImage(Resources.Load<TextAsset>("Notebook").bytes,true);
            stationery.wrapMode=TextureWrapMode.Clamp;stationery.filterMode=FilterMode.Trilinear;
        }
        float x=(screenW-1128)*.5f,y=(screenH-714)*.5f;
        RectFill(0,0,screenW,screenH,Dark(.59f));RectFill(x+8,y+11,1124,706,Dark(.39f));
        GUI.DrawTexture(new Rect(x,y,1128,714),stationery);
        Type("RUSKO   1200 S",x+32,y+37,319,26,redPen,true);
        Type("21.06.1996",x+317,y+38,195,17,leadInk,true,TextAnchor.MiddleRight,false,true);
        bool engine=bookpage==4;
        int focusTask=selection>=0?selection:following?guideStep:Suggested();
        if(bookpage==5)TripIndex(x,y);
        else{
        int finished=0,total=0;
        foreach(var p in parts)if(p.internalPart==engine&&p.corner<=0){finished+=p.turns;total+=p.maxTurns;}
        Type(engine?"Капремонт   /   T12":"До первого выезда",x+82,y+99,293,19,leadInk,true);
        Type("Крепёж   "+finished+" / "+total,x+329,y+99,187,15,greenPen,true,TextAnchor.MiddleRight);
        if(engine&&focusTask<standardLines)focusTask=-1;
        if(!engine&&focusTask>=standardLines)focusTask=RoadTask();
        int start=engine?standardLines:0;
        for(int i=start;i<(engine?guide.Count:standardLines);i++){
            var task=guide[i];
            bool done=task.done();
            float row=y+127+28*(i-start);
            Rect bounds=new Rect(x+22,row-13,506,27);
            bool over=bounds.Contains(Event.current.mousePosition);
            if(i==focusTask||over)RectFill(x+77,row-11,446,23,new Color(1,.72f,.04f,over?.28f:.19f));
            if(GUI.Button(bounds,GUIContent.none,GUIStyle.none)){
                if(selection==i&&engine&&done)selection=-1;else selection=i;
                bookpage=engine?4:0;
                if(guideStep==i&&following)following=false;else if(!done)Follow(i);
            }
            Type((i-start+1).ToString("00"),x+22,row,36,15,i==guideStep&&following?redPen:leadInk,true,TextAnchor.MiddleCenter,false,true);
            RectFill(x+83,row-7,14,14,leadInk);RectFill(x+85,row-5,10,10,ColorOf("ebdfc2"));
            if(done){
                Line2D(new Vector2(x+82,row),new Vector2(x+90,row+6),2.6f,greenPen);
                Line2D(new Vector2(x+90,row+6),new Vector2(x+101,row-8),2.6f,greenPen);
            }
            if(i==guideStep&&following)RectFill(x+72,row-10,4,20,redPen);
            Type(task.name,x+112,row,284,16,leadInk,true);
            Type(task.state(),x+368,row,145,15,done?greenPen:redPen,true,TextAnchor.MiddleRight);
        }
        Type(engine?"Выбери деталь, чтобы увидеть её на схеме.":"Нажми на строку, чтобы найти деталь.",x+82,y+631,440,15,leadInk);
        Type("L    "+(following?"Убрать подсказку":"Показать следующий шаг"),x+82,y+659,420,16,redPen,true);
        }
        string[] tabs={"1  Сборка","2  Схема","3  Поездка","4  Дом","5  Мотор","6  Дела"};
        for(int i=0;i<tabs.Length;i++){
            float bx=x+588+87*i;
            Rect bounds=new Rect(bx,y+21,85,35);
            bool over=bounds.Contains(Event.current.mousePosition);
            if(i==bookpage||over)RectFill(bx,y+21,85,35,i==bookpage?leadInk:new Color(.59f,.29f,.12f,.14f));
            Type(tabs[i],bx,y+38,85,15,i==bookpage?paper:leadInk,true,TextAnchor.MiddleCenter);
            if(GUI.Button(bounds,GUIContent.none,GUIStyle.none))bookpage=i;
        }
        float u=x+646;
        void Note(int n,string label,bool bold=false)=>Type(label,u,y+99+n*28,441,16,bold?redPen:leadInk,bold);
        if(bookpage==0){
            var t=focusTask>=0?guide[focusTask]:null;
            string[] txt=t!=null?t.hint.Split('|'):new[]{"Двигатель собран. На заправку!","Магазин справа от развилки."};
            Type(t==null?"Машина на ходу":(focusTask+1).ToString("00")+"    "+t.name,u,y+99,448,20,redPen,true);
            Note(1,txt[0]);Note(2,txt[1]);
            Note(4,"В гараже",true);
            Note(5,"E   взять или поставить деталь на ромб");
            Note(6,"ПКМ   положить     •     R   достать трещотку");
            Note(7,"Держи ЛКМ или E на детали до щелчка.");
            Note(8,"ПКМ   ослабить крепёж, затем снять деталь");
            Note(9,"T   точный режим, колёсико меняет головку");
            Note(10,"J   поднять или опустить домкрат у колеса");
            Note(11,"N   налобный фонарь    •    Alt   наклониться");
            Note(12,"Жидкости",true);
            Note(13,"Поднеси канистру и держи E у горловины.");
            Note(14,"Масло   3,5 л     •     Антифриз   4,5 л");
            Note(15,"Бак   32 л. В красной канистре 15 литров.");
            Note(17,"F5   сохранить     •     F8   загрузить",true);
            Note(18,"F9   вызвать трактор и вернуть детали домой");
        }else if(bookpage==1)BookDiagram(u,y);
        else if(bookpage==2)DriveNotes(u,y);
        else if(bookpage==3)HouseNotes(u,y);
        else if(bookpage==4)EngineNotes(u,y,focusTask-standardLines);
        else WeekendNotes(u,y);
        Type("TAB     закрыть",u,y+659,438,16,redPen,true,TextAnchor.MiddleRight);
    }
}
}
