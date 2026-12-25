using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;
using static Soratie.Art;

namespace Soratie {
public partial class Game
{
    float hunger=21,thirst=28,fatigue=12,bladder=15,dirt=23,stress=7;
    int day,sausages,milk,coffeePacks,sodas=1,woodStock,errand,toast=2,coffeeLeft=2,fridgeFood=1,tvChannel;
    float saunaTemp=19,fireSeconds,steamSeconds,sunClock,warningClock,warningDelay,showNeeds;
    bool bucket;
    float personalTime;
    readonly string[] weekdays={"ПТ","СБ","ВС","ПН","ВТ","СР","ЧТ"};
    string Weekday()=>weekdays[day%7];

    void Eat(float amount,string text,Snack kind=Snack.Fork){
        hunger=Max(0,hunger-amount);stress=Max(0,stress-6);Serve(kind);Say(text);showNeeds=3;
    }
    void Drink(float amount,string text,Snack kind=Snack.Pop){
        thirst=Max(0,thirst-amount);bladder=Min(100,bladder+.45f*amount);
        Serve(kind);Say(text);showNeeds=3;
    }
    void UseHome(string key){
        switch(key){
            case "tap":Drink(51,"Вода ледяная. Пломба вроде держится.",Snack.Water);break;
            case "bread":
                if(toast>0){--toast;Eat(34,"Чёрный хлеб с сыром. Осталось "+toast+".",Snack.Bread);}
                else Say("На тарелке остались крошки.");
                break;
            case "fridge":
                if(fridgeFood>0){fridgeFood--;Eat(47,"Вчерашняя запеканка. Ещё хорошая.");}
                else if(milk>0){milk--;Drink(41,"Пакет молока. Холодильник наконец-то пригодился.",Snack.Milk);}
                else Say("Внутри только лампочка. Езжай в магазин.");
                break;
            case "coffee":
                if(coffeeLeft<1&&coffeePacks>0){coffeePacks--;coffeeLeft=6;}
                if(coffeeLeft<1){Say("Кофе закончился. Нужна пачка из магазина.");break;}
                coffeeLeft--;fatigue=Max(0,fatigue-27);Drink(12,"Крепкий кофе. Осталось чашек  "+coffeeLeft,Snack.Coffee);bladder=Min(100,bladder+12);break;
            case "cooker":Cook();break;
            case "bed":
                if(running){Say("Сначала заглуши машину. Иначе проспишь весь бензин.");break;}
                if(HotPlate)BurnPan(true);
                Advance(6);fatigue=0;thirst=Min(94,thirst+24);hunger=Min(91,hunger+24);
                stress=Max(0,stress-25);fireSeconds=0;saunaTemp=20;
                Say("Шесть часов спустя   /   "+Weekday()+"  "+ClockTime(),4);showNeeds=4;break;
            case "phone":
                Cue("click");
                if(errand==0){
                    errand=1;Say("Айла   «Захвати молоко и колбаски. Я в домике у развилки, западнее вас».",7.3f);
                }else if(errand==1)Say("Айла   «Ты куда пропал? Молоко и колбаски. Карта на [M]».",5);
                else Say("Айла   «Уже поели. Сосед наелся и спит в лодке».",5);
                break;
            case "firewood":
                if(woodStock<4){++woodStock;Cue("take");Say("Берёзовые поленья   "+woodStock+" / 4");}
                else Say("Больше дров в руки не влезет.");break;
            case "water":bucket=true;Cue("pour");Say("Ковш полон. Поддай на раскалённые камни.");break;
            case "stove":
                if(fireSeconds<=0){
                    if(woodStock==0){Say("Нужны поленья. Они у входа в баню.");break;}
                    woodStock--;fireSeconds=322;Cue("catch",.41f);Say("Печь затрещала. Набери воды и прогрей камни.");break;
                }
                if(saunaTemp<47){Say("Дай камням прогреться хотя бы до 47 °C.");break;}
                if(!bucket){Say("Зачерпни воды из ведра справа.");break;}
                bucket=false;steamSeconds=18;saunaTemp=Min(110,saunaTemp+13);
                Cue("pour");Cue("shutdown",.31f);Say("Вот это пар! Теперь садись на полок.");break;
            case "steam":
                if(saunaTemp<47){Say("Пока прохладно. Растопи печь.");break;}
                if(steamSeconds<=0){Say("Слишком сухо. Плесни воды на камни.");break;}
                stress=0;dirt=0;thirst=Min(100,thirst+23);steamSeconds=0;
                Say("С лёгким паром. Ни грязи, ни дурных мыслей.");showNeeds=4;break;
            case "television":ChangeStation();break;
            case "diary":SaveByDiary();break;
        }
    }
    partial void SaveByDiary();
    partial void ExtraKeys(){
        if(Down(Key.V))showNeeds=5.2f;
        if((Down(Key.X)||Down(Key.Q))&&serving){Hotkeys();return;}
        if(Down(Key.X)){
            if(sodas>0){--sodas;++empties;Drink(39,"Лимонад   •   осталось "+sodas);}
            else if(milk>0){--milk;Drink(34,"Молоко   •   осталось "+milk,Snack.Milk);}
            else Say("Нечего пить. Дома есть вода.");
        }
        else if(Down(Key.Q)){
            if(sausages>0){sausages--;Eat(34,"Холодная колбаска. С горчицей было бы лучше.",Snack.Cold);}
            else Say("В карманах пусто. Купи колбаски.");
        }
        if(Down(Key.P)&&!driving&&!onTractor){
            if(bladder<8)Say("Пока не хочется.");
            else{
                bool inside=InRoom(house,5.49f,4.22f)||InRoom(sauna,3,2.4f)||InRoom(world,4.17f,4.15f);
                bladder=0;stress=Max(0,stress-8);showNeeds=3;
                if(inside)dirt=Min(100,dirt+19);
                Cue("pour",.45f);Say(inside?"В помещении?! Хорошо, что никто не видел.":"Кусты политы. На душе полегчало.");
            }
        }
        Hotkeys();
    }
    partial void Hotkeys();
    bool InRoom(Transform t,float x,float z){
        if(!t)return false;
        Vector3 v=t.InverseTransformPoint(cam.transform.position);
        return Abs(v.x)<x&&Abs(v.z)<z&&v.y>-.3f&&v.y<3;
    }
    void Advance(float hours){
        TimeAtRest(hours);
        hour+=hours;
        if(hour>=24){hour-=24;++day;toast=2;NewDay();}
        if(hours>1)ForecastSkip();
        sunClock-=dt;
        if(sunClock<=0||hours>.01f){LightSky();sunClock=.48f;}
    }
    partial void NewDay();
    partial void TickWorld(){
        MoveDoors();
        float real=dt;
        float hours=real/300f;
        Advance(hours);
        float activity=!driving&&motor.velocity.sqrMagnitude>19?1.7f:1;
        thirst=Min(100,thirst+hours*10.8f*activity);
        hunger=Min(100,hunger+hours*7.9f*activity);
        bladder=Min(100,bladder+hours*6.4f);
        fatigue=Min(100,fatigue+hours*5.28f*activity);
        dirt=Min(100,dirt+hours*(spanner?17:driving?1.41f:3.41f));
        stress=Min(100,Max(0,stress+hours*(thirst>85||fatigue>86||bladder>95?28:driving&&speed>21?9:-2)));
        showNeeds=Max(0,showNeeds-real);
        fireSeconds=Max(0,fireSeconds-real);
        steamSeconds=Max(0,steamSeconds-real);
        saunaTemp=MoveTowards(saunaTemp,fireSeconds>0?86:19,real*(fireSeconds>0?1.64f:.15f));
        warningDelay-=dt;
        if(warningDelay<=0&&noticeTime<=0){
            string text=thirst>87?"Очень хочется пить  •  [X]":hunger>88?"Пора перекусить  •  [Q]":bladder>88?"Пора в кусты  •  [P]":fatigue>91?"Всё плывёт. Пора поспать.":"";
            if(text.Length>0){Say(text);showNeeds=4;warningDelay=53;}
        }
        if(thirst>=100||hunger>=100||fatigue>=100){
            personalTime+=dt;
            if(personalTime>49){
                if(driving){speed=0;running=false;ExitSeat();}
                Rescue();personalTime=0;Advance(3);
                cash=Max(0,cash-40);hunger=53;thirst=41;fatigue=17;
                Say("Очнулся дома. Сосед привёз тебя на тракторе и взял 40 марок.",6);
            }
        }else personalTime=0;
        if(bladder>=100){bladder=0;dirt=100;stress=Min(100,stress+38);Say("Не дотерпел. Самое время для бани.");}
        IslandStep();WorldEvents();
    }
    partial void WorldEvents();
    partial void ExtraHUD(){
        if(showNeeds>0||Held(Key.V)){
            RectFill(22,103,237,244,Dark(.77f));
            int row=0;
            void Gauge(string label,float level){
                float y=125+row++*25;
                Type(label,35,y,115,14,paper,true);
                RectFill(136,y-3,106,7,new Color(.89f,.79f,.69f,.26f));
                RectFill(136,y-3,1.06f*level,7,level>79?ColorOf("ef5332"):level>54?amber:mint);
            }
            if(recordGrams>0)Type("Окуни   "+fishBasket+"     Рекорд   "+recordGrams+" г",35,367,350,15,paper,true,TextAnchor.MiddleLeft,true);
            Gauge("Голод",hunger);Gauge("Жажда",thirst);Gauge("Усталость",fatigue);
            Gauge("В туалет",bladder);Gauge("Грязь",dirt);Gauge("Стресс",stress);
            Type("Колбаски   "+sausages+"     Молоко   "+milk,35,285,212,14,paper,true);
            Type("Лимонад   "+sodas+"     Кофе   "+coffeePacks,35,308,212,14,paper,true);
            Type("Q  есть     X  пить     P  в кусты",35,331,213,13,amber);
        }
        OtherHUD();
    }
    partial void OtherHUD();
}
}
