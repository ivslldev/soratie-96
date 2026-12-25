using UnityEngine;
using static Soratie.Art;
using static UnityEngine.Mathf;

namespace Soratie {
public partial class Game
{
    void BookDiagram(float x,float y){
        Type("Под капотом",x,y+99,400,22,redPen,true);
        Type("Вид от переднего бампера",x,y+127,421,16,leadInk);
        float top=y+152;
        var baseColor=ColorOf("e1d5b7");
        RectFill(x,top,444,354,leadInk);
        RectFill(x+2,top+2,440,350,baseColor);
        for(int i=0;i<20;i++)RectFill(x+4+i*23,top+4,1,345,new Color(.26f,.38f,.52f,.085f));
        for(int j=0;j<16;j++)RectFill(x+4,top+3+22*j,436,1,new Color(.26f,.38f,.52f,.085f));
        void Cell(float u,float v,float w,float h,string name,int index,bool ok){
            Rect r=new Rect(x+u,top+v,w,h);
            bool hover=r.Contains(Event.current.mousePosition);
            var c=ok?greenPen:leadInk;
            RectFill(r.x,r.y,w,h,c);
            RectFill(r.x+2,r.y+2,w-4,h-4,ok?ColorOf("b6c6a1"):hover?ColorOf("e4c983"):ColorOf("f4e9ce"));
            Type(name,r.x,r.y+h*.5f,w,14,ok?greenPen:leadInk,true,TextAnchor.MiddleCenter);
            if(GUI.Button(r,GUIContent.none,GUIStyle.none)){selection=index;if(!ok)Follow(index);bookpage=0;}
        }
        Type("П Е Р Е Г О Р О Д К А    С А Л О Н А",x+15,top+16,414,12,leadInk,true,TextAnchor.MiddleCenter);
        Cell(28,41,117,40,"Стартер",6,starterMotor.Fixed);
        Cell(40,92,112,49,"Карбюратор",7,carb.Fixed);
        Cell(29,151,127,37,"Фильтр",13,filter.Fixed);
        Cell(55,205,116,42,"Генератор",8,alternator.Fixed);
        Cell(316,43,103,42,"Трамблёр",10,distributor.Fixed);
        Cell(327,105,92,81,"АКБ",2,battery.Fixed);
        Cell(314,206,105,42,"Патрубок",11,hose.Fixed);
        RectFill(x+173,top+42,88,158,leadInk);
        RectFill(x+176,top+45,82,152,ColorOf("c86c4e"));
        for(int i=0;i<5;i++)RectFill(x+189+i*14,top+53,3,84,ColorOf("ead6aa"));
        Cell(186,153,63,36,"Масло",5,oilLevel>2.1f);
        for(int i=0;i<4;i++)Cell(268,48+39*i,35,32,(4-i).ToString(),3,plugs[3-i].Fixed);
        Cell(185,222,107,55,"Ремень",9,belt.Fixed);
        Cell(51,292,228,41,"Радиатор",4,rad.Fixed);
        Cell(288,292,111,41,"Антифриз",12,coolantLevel>=3.2f);
        Type("1 – 4    свечи, считай от радиатора",x,y+547,448,16,leadInk,true);
        Type("Зелёным отмечены готовые узлы.",x,y+575,448,16,greenPen);
        Type("Нажми на узел, чтобы найти его в гараже.",x,y+603,448,16,leadInk);
    }
    void PageText(float x,float y,string[] lines){
        for(int i=0;i<lines.Length;i++){
            var s=lines[i];
            if(s.Length==0)continue;
            bool header=s[0]=='*';
            Type(header?s.Substring(1):s,x,y+99+i*28,451,header?18:16,header?redPen:leadInk,header);
        }
    }
    void DriveNotes(float x,float y){
        PageText(x,y,new[]{
            "*Перед выездом",
            "Затяни болты, опусти домкрат. B   капот",
            "F   сесть со стороны водителя или выйти",
            "Удерживай I до запуска. Ещё раз I — заглушить.",
            "Можешь повернуть ключ мышью, зажав ЛКМ.",
            "*За рулём",
            "W   газ    •    S   тормоз, затем задний ход",
            "A и D   поворот    •    Пробел   ручной тормоз",
            "L   фары     •     Y   дворники    •    Z   аварийка",
            "Запятая и точка   поворотники    •    H   гудок",
            "G   дверь    •    C   прямо    •    Alt   приглядеться",
            "O   стекло    •    Ctrl   выглянуть    •    J   козырёк",
            "*Ручная коробка   /   T на стоянке",
            "Зажми Shift, выбери 1–4 или R. Отпусти, жми W.",
            "Перед остановкой выжми Shift или включи N.",
            "*Дорога",
            "M   карта. Отметь место левой кнопкой.",
            "У магазина заглуши мотор рядом с колонкой.",
            "F9   эвакуация    •    Esc   пауза    •    F2   без текста",
            "U   радио и кассета    •    − / +   громкость"
        });
    }
    void HouseNotes(float x,float y){
        PageText(x,y,new[]{
            "*Дома",
            "WASD   идти   •   Shift   бег   •   K   скрыть руки",
            "Ctrl   присесть     •     Пробел   прыгнуть",
            "E или ЛКМ   взаимодействовать",
            "V   состояние и запасы    •    P   в кусты",
            "Q   съесть колбаску    •    X   выпить",
            "Позвони тёте Айле с кухни. Она живёт",
            "в красном доме к западу от развилки.",
            "",
            "*За покупками",
            "E   взять с полки     •     ПКМ   вернуть",
            "Расплатись с Сеппо у входа до 22 часов.",
            "Пустые бутылки принимает автомат у двери.",
            "O   открыть запасную канистру масла",
            "",
            "*Баня",
            "Возьми полено у двери, затопи печь.",
            "Набери воды. Дождись 47 °C и поддай пару.",
            "Пока жарко, садись на полок."
        });
    }
}
}
