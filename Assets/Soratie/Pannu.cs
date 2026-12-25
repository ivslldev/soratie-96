using UnityEngine;
using static UnityEngine.Mathf;
using static Soratie.Art;
namespace Soratie {
public partial class Game {
    // The pan owns the food between take-out and serving, even across saved games.
    Transform pan,coil,alarmEye;
    readonly Transform[] inPan=new Transform[7];
    readonly Transform[,] portions=new Transform[7,2];
    readonly Transform[] sandwiches=new Transform[2];
    AudioSource frying,panAlarm;
    int fryStep,panShown=-1;
    float fryClock,turnFood,nextButter;
    bool cookingFish;
    float ReadyTime=>cookingFish?4.68f:3.32f;
    float BurnTime=>ReadyTime+7.41f;
    bool HotPlate=>fryStep==1||fryStep==2;
    void FitKitchen(){
        pan=art.Model("Paistinpannu",house,V(-4.792f,.9615f,.124f),23);
        coil=art.Model("Keittolevy",house,pan.localPosition,23);
        var detector=art.Model("Varoitin",house,V(-3.241f,2.592f,1.944f));
        alarmEye=art.Model("Merkkivalo",detector,default);
        frying=Voice(pan,"paisto",0,.971f);frying.minDistance=1.42f;frying.maxDistance=13.7f;
        panAlarm=Voice(detector,"palovaroitin",0,.9f);panAlarm.minDistance=4.3f;panAlarm.maxDistance=40;
        string[] models={"","EvMakkara0","EvMakkara2","Hiili","Filee0","Filee1","Filee2"};
        for(int i=1;i<7;i++){
            var t=inPan[i]=Root("Kaksi",pan,default);
            for(int c=0;c<2;c++)portions[i,c]=art.Model(models[i],t,default);
            t.gameObject.SetActive(false);
        }
        for(int i=0;i<2;i++){
            var t=sandwiches[i]=art.Model("RuisPala",house,default);
            t.localRotation=Q(90,-14+i*31);
            t.localPosition=V(-2.239f,.879f+i*.054f,2.225f)-t.localRotation*V(0,.071f,0);
        }
        RefreshPan();
    }
    bool Tossing=>turnFood>0&&SnackHands&&!serving&&!driving&&(cam.transform.position-pan.position).sqrMagnitude<2.187f;
    void TossGlove(){
        float a=1-turnFood;
        float t=Mix(0,.202f,a)*Mix(1,.759f,a);
        var elbow=cam.transform.TransformPoint(V(-.307f,-.447f,-.085f));
        var p=pan.TransformPoint(V(.319f,.094f,.005f));
        var start=cam.transform.TransformPoint(V(-.311f,-.495f,.287f));
        var end=pan.rotation*Q(-13,-82,-3);
        var handRot=Quaternion.Slerp(cam.transform.rotation*Q(18,-11,25),end,t);
        leftGlove.Grip(Vector3.Lerp(start,p,t)+Vector3.up*.083f*Sin(PI*t),handRot,.34f+.512f*t,elbow,dt,true);
        rightGlove.Hide();
    }
    void RefreshPan(){
        float a=1-turnFood;
        float airborne=Clamp01((a-.302f)/.395f);
        float lift=Mix(.18f,.313f,a)*Mix(.706f,.371f,a);
        float snap=Mix(.204f,.286f,a)*Mix(.498f,.297f,a);
        pan.localPosition=coil.localPosition+Q(0,23)*V(.039f*lift,.081f*lift,0);
        pan.localRotation=Q(0,23,-11*snap+3*lift);
        int show=fryStep+(fryStep>0&&cookingFish?3:0);
        if(fryStep==1&&fryClock>ReadyTime)show++;
        if(show!=panShown){
            if(panShown>0)inPan[panShown].gameObject.SetActive(false);
            if(show>0)inPan[show].gameObject.SetActive(true);
            panShown=show;
        }
        if(coil.gameObject.activeSelf!=HotPlate)coil.gameObject.SetActive(HotPlate);
        bool flash=fryStep==3&&fryClock<4.16f&&Repeat(fryClock,.4f)<.17f;
        if(alarmEye.gameObject.activeSelf!=flash)alarmEye.gameObject.SetActive(flash);
        for(int i=0;i<2;i++){
            if(sandwiches[i].gameObject.activeSelf!=(toast>i))sandwiches[i].gameObject.SetActive(toast>i);
            if(show<=0)continue;
            var t=portions[show,i];
            float arc=4*airborne*(1-airborne);
            float spin=(i==0?-1:1)*(fryStep>=2?180*airborne:0);
            float bob=HotPlate?.0017f*Sin(showerTime*47+2*i):0;
            t.localRotation=Q(90,0,0)*Q(0,spin,0);
            var offset=cookingFish?V(.011f,.109f,0):V(-.031f,.114f,0);
            t.localPosition=V((i==0?-1:1)*(.046f+.011f*arc),.038f+bob+arc*(.123f+i*.042f),0)-t.localRotation*offset;
        }
    }
    void PanPrompt(){
        if(activeSpot.key=="bread"&&toast==0){prompt="Пустая тарелка";hint="Ещё хлеб будет утром.";return;}
        if(activeSpot.key!="cooker")return;
        if(fryStep==0){
            hint=fishBasket>0?"Улов    "+fishBasket:sausages>0?"Колбаски    "+sausages:"Поймай окуня или купи колбаски.";
            return;
        }
        if(fryStep==3){prompt="[E]   Очистить сковороду";hint="Угольки   /   нагрев отключён";return;}
        string step=fryStep==1?"Первая сторона":"Вторая сторона";
        bool done=fryClock>=ReadyTime;
        prompt=done?fryStep==1?"[E]   Перевернуть":"[E]   Снять и съесть":step+"    /    ещё "+CeilToInt(ReadyTime-fryClock)+" с";
        hint=done?"До дыма   "+CeilToInt(BurnTime-fryClock)+" с":(cookingFish?"Окунь":"Колбаски")+"   •   дождись корочки";
    }
    void BurnPan(bool sleep){
        fryStep=3;turnFood=0;fryClock=sleep?8:0;
        stress=Min(100,stress+8);dirt=Min(100,dirt+4);
        if(!sleep){
            panAlarm.time=0;
            if((cam.transform.position-pan.position).sqrMagnitude<640)Say("Дым на кухне! Вместо ужина теперь брикеты.",4);
        }
    }
    void Cook(){
        if(fryStep==3){Cue("loose",.42f);fryStep=0;fryClock=0;Say("Вытряхнул угли. Попробуем ещё раз.");return;}
        if(fryStep==0){
            cookingFish=fishBasket>0;
            if(cookingFish)fishBasket--;
            else if(sausages>0)sausages--;
            else{Say("Нужны колбаски из магазина или свежий окунь.");return;}
            fryStep=1;fryClock=turnFood=0;
            Cue("pannulle",.34f);Say("Дождись корочки. Потом нажми E, чтобы перевернуть.",3.2f);return;
        }
        if(fryClock<ReadyTime){Say("Пока рано. Ещё "+CeilToInt(ReadyTime-fryClock)+" с.",1.1f);return;}
        Cue("pannulle",.28f);
        if(fryStep==1){fryStep=2;turnFood=1;fryClock=0;Say("Ещё одна сторона. Далеко не уходи.");return;}
        fryStep=0;fryClock=turnFood=0;
        if(cookingFish)Eat(57,"Окунь в сливочном масле. Улов вкуснее покупного.");
        else Eat(68,"Колбаски с хрустящей корочкой. Сковородка тоже.",Snack.Grilled);
    }
    void KitchenFrame(){
        if(fryStep>0){
            fryClock=Min(30,fryClock+dt);
            turnFood=Max(0,turnFood-dt*1.044f);
            if(HotPlate&&fryClock>=BurnTime)BurnPan(false);
        }
        frying.volume=MoveTowards(frying.volume,HotPlate?.19f:0,dt*.48f);
        panAlarm.volume=fryStep==3&&fryClock<3.42f?.115f:0;
        RefreshPan();
        if((HotPlate||fryStep==3&&fryClock<7.21f)&&(nextButter-=dt)<0){
            bool soot=fryStep==3;nextButter=soot?.045f:RangeFx(.083f,.17f);
            var p=pan.TransformPoint(V(RangeFx(-.061f,.061f),.069f,RangeFx(-.069f,.069f)));
            Emit(p,V(RangeFx(-.03f,.06f),RangeFx(.157f,.29f),RangeFx(-.055f,.063f)),.046f,.116f,soot?2.21f:1.06f,soot?new Color(.23f,.193f,.15f,.538f):new Color(.925f,.89f,.733f,.17f),.08f);
        }
    }
    sealed partial class Record{public int panStep;public float panSeconds;public bool fillet;}
    void WritePan(Record r){r.panStep=fryStep;r.panSeconds=fryClock;r.fillet=cookingFish;}
    void LoadPan(Record r){
        fryStep=Clamp(r.panStep,0,3);fryClock=Clamp(r.panSeconds,0,30);turnFood=0;cookingFish=r.fillet;
        panAlarm.volume=frying.volume=0;RefreshPan();
    }
}
}
