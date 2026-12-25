using UnityEngine;
using static UnityEngine.Mathf;
using static Soratie.Art;
namespace Soratie {
public partial class Game{
    string TrimValue(int i)=>i==2?advance+"°":(Setting(i)*.125f).ToString("0.###")+" об.";
    string Diagnosis(){
        if(!running)return starting?"Стартер крутится":"Зажигание выключено";
        if(blip)return Rattle>.2f?"Звенит под нагрузкой":"Дроссель открыт";
        if(Idling<538)return "Глохнет. Подними обороты";
        if(Starved>.18f)return "Смесь бедная. Добавь топлива";
        if(Surplus>.19f)return "Переобогащение. Убавь топливо";
        if(advance<3)return "Слишком позднее зажигание";
        if(advance>=11)return "Слишком раннее зажигание";
        if(rpm<714||rpm>1050)return "Холостой ход вне нормы";
        if(manifold>55.7f)return "Устойчивая работа";
        return "Ищи наибольшее разрежение";
    }
    void KipinaHUD(){
        if(!serviceMode){
            if(TunerAtHand&&!listOpen&&!mapOpen&&!paused)
                Type("Z    Настроить двигатель",screenW-378,screenH-31,350,16,mint,true,TextAnchor.MiddleRight,true);
            return;
        }
        if(setBlend<.42f)return;
        if(zoomKipina<.32f)for(int i=0;i<3;i++){
            var pos=cam.WorldToScreenPoint(calibrators[i].position);
            float x=pos.x/uiScale,y=screenH-pos.y/uiScale;
            bool here=adjustment==i;
            var color=here?amber:i==underCursor?mint:paper;
            float fall=i==2?-56:47;
            float side=i==0?-22:i==1?18:34;
            Line2D(new Vector2(x,y),new Vector2(x+side,y+fall),1.37f,color);
            RectFill(x-3,y-3,6,6,color);
            RectFill(x+side-14,y+fall-14,28,28,Dark(.83f));
            Type((i+1).ToString(),x+side-14,y+fall,28,18,color,true,TextAnchor.MiddleCenter);
        }
        float mid=screenW*.5f,bottom=screenH-47;
        RectFill(mid-461,bottom-62,922,94,Dark(.83f));RectFill(mid-461,bottom-62,4,94,amber);
        for(int i=0;i<3;i++){
            float x=mid-439+i*176;
            var color=i==adjustment?amber:paper;
            Type((i+1)+"   "+knobs[i],x,bottom-42,162,16,color,true);
            Type(TrimValue(i),x+21,bottom-17,151,17,color,true);
        }
        Type(RoundToInt(sparkRate)+" об/мин      "+manifold.ToString("0.0")+" кПа      "+RoundToInt(heat)+" °C",mid+114,bottom-42,330,16,amber,true);
        Type(Diagnosis(),mid+114,bottom-17,331,16,manifold<50?paper:mint,true);
        Type("A / D  или колесо    винт        I    пуск        Пробел    газ        Alt    шкалы        Backspace    сброс        Z    закончить",mid-438,bottom+12,881,14,paper,true);
        Type("KIPINÄ    412",28,31,260,22,paper,true,TextAnchor.MiddleLeft,true);
        if(underCursor>=3)Center(underCursor==3?"Вернуть заводские положения винтов":running?"ЛКМ   поддать газу       ПКМ   заглушить":"Удерживать ЛКМ   /   пуск двигателя",41,17,amber,true);
        else if(underCursor>=0)Center(knobs[underCursor]+"     /     ЛКМ   добавить      ПКМ   убавить",41,16,amber,true);
    }
}
}
