using UnityEngine;
using static UnityEngine.Mathf;
using static Soratie.Art;
namespace Soratie{
public partial class Game {
    string TestAdvice(){
        if(offsetZ<-6f)return "Заезжай в бокс между линиями.";
        if(Abs(bayError)>=15.8f)return "Выровняй машину вдоль жёлтых линий.";
        if(Abs(offsetX)>=.724f)return "Сместись "+(offsetX>0?"влево":"вправо")+" на "+Abs(offsetX).ToString("0.0")+" м";
        if(offsetZ<-1.241f)return "Вперёд   "+Abs(offsetZ).ToString("0.0")+" м     /     медленно";
        if(offsetZ>1.241f)return "Назад   "+Abs(offsetZ).ToString("0.0")+" м     /     медленно";
        if(!brake||Abs(speed)>.11f)return "Стоп!   Пробел    затяни ручник";
        if(InGear)return "Shift + N    нейтральная передача";
        if(!running)return "I    запусти двигатель";
        if(hoodOpen||doorOpen||bootOpen)return "Закрой дверь, капот и багажник.";
        return "Enter    начать бесплатный осмотр";
    }
    void SurveyHUD(){
        if(!bayNear||stamped||!HUD||rangefinder||serviceMode)return;
        if(!Examining&&Abs(bayError)>79&&offsetZ<-4.4f)return;
        float left=27,y=76,w=454;
        Color tone=testState==Survey.Fault?amber:approved||bayAligned?mint:paper;
        string heading=approved?"KATSASTUS   /   ТЕХОСМОТР ПРОЙДЕН":testState==Survey.Fault?"ОТКАЗ   /   РЕМОНТ":"KATSASTUS   /   ТЕХОСМОТР";
        string job="",advice="";
        if(Examining){
            heading="KATSASTUS    /    ЭТАП  "+(TestPage+1)+" / 4";
            switch(testState){
                case Survey.Glow:
                    job=lights?"Проверка ближнего света":"L    Включи фары";
                    advice="Оставь включёнными на секунду.";break;
                case Survey.Alarm:
                    job=!seenBlink?"Z    Включи аварийку":!seenWipe?"Y    Включи дворники":!heardHorn?"H    Нажми на клаксон":"Олави записывает показания";
                    advice=(seenBlink?"+":"–")+" Аварийка      "+(seenWipe?"+":"–")+" Дворники      "+(heardHorn?"+":"–")+" Сигнал";break;
                case Survey.Stop:
                    job="S    Держи педаль тормоза";
                    advice="Ручник оставь затянутым до конца осмотра.";break;
                case Survey.Rev:
                    job="W    Набери больше 2700 об/мин";
                    advice=RoundToInt(rpm)+" об/мин     •     держи газ";break;
                case Survey.Idle:
                    job="Отпусти педали";
                    advice="Холостой ход   "+RoundToInt(rpm)+"     /     CO   "+ExhaustReading.ToString("0.00")+" %";break;
            }
        }else if(approved){
            job="Протокол в конторе справа от въезда";
            advice="Дверь со стороны магазина. Забери со стола.";
        }else if(testState==Survey.Fault){
            job=testFault;advice="Enter    повторить после ремонта";
        }else{
            job=TestAdvice();advice="Олави    •    приз от клуба   60 mk";
        }
        RectFill(left,y,w,99,Dark(.754f));RectFill(left,y,3,99,tone);
        Type(heading,left+15,y+19,w-23,15,tone,true,TextAnchor.MiddleLeft,false,true);
        Type(job,left+15,y+47,w-23,job.Length>40?15:19,paper,true);
        Type(advice,left+15,y+73,w-23,15,paper);
        if(Examining){
            Type("Enter   отмена",left+w-145,y+19,132,13,amber,true,TextAnchor.MiddleRight);
            RectFill(left+15,y+90,w-31,3,ink);RectFill(left+15,y+90,(w-31)*testRatio,3,tone);
        }
    }
    void StampPage(float x,float y){
        Type("SUVINIEMEN AUTOKERHO",x,y+96,438,21,greenPen,true);
        Type("RSK-396     /     RUSKO 1200 S",x,y+129,458,17,leadInk,true,TextAnchor.MiddleLeft,false,true);
        for(int i=0;i<4;i++){
            string[] steps={"L    Фары","Z, Y, H    Аварийка, дворники и сигнал","S    Торможение на стенде","W    Газ, затем холостой ход"};
            Type(steps[i],x+7,y+188+31*i,386,17,leadInk,true);
            bool done=i<Inspected;
            Type(done?"OK":"–",x+374,y+188+31*i,54,17,done?greenPen:redPen,true,TextAnchor.MiddleRight,false,true);
        }
        if(approved){
            Type("ОСМОТР ПРОЙДЕН",x+9,y+343,408,23,greenPen,true);
            Type("Попытка "+inspectionTry+"      Пробег "+inspectionTravel.ToString("0.00")+" км",x+9,y+382,421,18,leadInk,true);
            Type("CO   "+measuredCO.ToString("0.00")+" %     /     "+weekdays[testDay%7]+"    1996",x+9,y+413,421,18,leadInk,true);
            PageText(x,y+367,stamped?new[]{"*Протокол выдан","60 mk получены. Наклейка на лобовом стекле.","Олави сказал, что у него такая же.","Только не на ходу."}:new[]{"*Получить протокол и 60 mk","Зайди в контору со стороны KUIKKA.","На столе лист, рядом с компьютером.","Нажми E. Клуб вручит наклейку."});
        }else{
            Type(testFault.Length>0?"Заметка Олави":"Добровольно   /   24 часа",x+9,y+349,421,18,redPen,true);
            if(testFault.Length>0)Type(testFault,x+9,y+381,434,14,redPen,true);
            PageText(x,y+330,new[]{"*Перед поездкой","Проверь масло, антифриз, шины и фонари.","Бокс слева от магазина, въезд с дороги.","Заезжай медленно по центру. Следи за меткой.","Затяни ручник. Мотор оставь включённым.","Нажми Enter. Повторное нажатие прервёт осмотр.","Клуб выдаёт 60 mk за исправную машину.","В контору входи со стороны магазина."});
        }
    }
}
}
