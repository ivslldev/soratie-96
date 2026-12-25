using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

namespace Soratie {
public partial class Game
{
    [Serializable] sealed class StoredPart {
        public string id;
        public bool installed,carrying;
        public int turns;
        public float litres;
        public Vector3 position;
        public Quaternion rotation;
    }
    [Serializable] sealed partial class Record {
        public int edition=1;
        public string when;
        public Vector3 person,car;
        public Quaternion carRotation;
        public bool seated,hood,door,firstFire,drove;
        public float yaw,pitch,heading,hour,km,heat,fuel,oil,damage;
        public int day,cash,sausages,milk,coffeePacks,sodas,woodStock,errand,toast,coffeeLeft,fridgeFood,tvChannel;
        public float hunger,thirst,fatigue,bladder,dirt,stress,saunaTemp,fireSeconds,steamSeconds;
        public bool bucket;
        public List<StoredPart> parts=new();
        public List<bool> doors=new();
    }
    string FileName=>Path.Combine(Application.persistentDataPath,"suviniemi.json");
    bool available;
    bool confirmingNew;
    float startShown;
    string saveLine;
    static bool restoreNext;
    partial void BeginSession(){
        startShown=Time.time;
        available=File.Exists(FileName);
        if(available){
            var info=new FileInfo(FileName);
            saveLine=info.LastWriteTime.ToString("dd.MM  HH:mm");
        }
        if(restoreNext){restoreNext=false;ReadGame();}
        else if(available)Say("Есть сохранение от "+saveLine+"   •   [F8]  продолжить",7);
        LoadOptions();
    }
    partial void LoadOptions();
    partial void Hotkeys(){
        if(Down(Key.F5))SaveGame();
        if(Down(Key.F8))ReadGame();
        MoreHotkeys();
    }
    partial void MoreHotkeys();
    partial void SaveByDiary()=>SaveGame();
    partial void BeforeWriting(Record data);
    partial void AfterReading(Record data);
    void SaveGame(){
        if(glasses){Say("Сначала отойди от бинокля.");return;}
        if(ladderTrip>0||ladderT>0){Say("Сначала закончи подъём.");return;}
        if(Abs(speed)>.28f||boating&&Abs(boatSpeed)>.28f||onTractor&&Abs(fieldV)>.28f){Say(boating?"Сначала останови лодку.":onTractor?"Сначала останови трактор.":"Сначала останови машину.");return;}
        try{
            Record data=new(){
                person=person.position,car=sprung?axleCentre:car.position,carRotation=sprung?groundPlane:car.rotation,seated=driving,
                hood=hoodOpen,door=doorOpen,firstFire=firstFire,drove=didDrive,yaw=yaw,pitch=pitch,
                heading=heading,hour=hour,km=km,heat=heat,fuel=fuel,oil=oilLevel,damage=damage,
                day=day,cash=cash,sausages=sausages,milk=milk,coffeePacks=coffeePacks,sodas=sodas,
                woodStock=woodStock,errand=errand,toast=toast,coffeeLeft=coffeeLeft,fridgeFood=fridgeFood,
                tvChannel=tvChannel,hunger=hunger,thirst=thirst,fatigue=fatigue,bladder=bladder,dirt=dirt,
                stress=stress,saunaTemp=saunaTemp,fireSeconds=fireSeconds,steamSeconds=steamSeconds,
                bucket=bucket,when=DateTime.Now.ToString("dd.MM  HH:mm")
            };
            foreach(var p in parts){
                data.parts.Add(new StoredPart{
                    id=p.id,installed=p.installed,carrying=p==hand,turns=p.turns,litres=p.litres,
                    position=p.model.position,rotation=p.model.rotation
                });
            }
            foreach(var d in doors)data.doors.Add(d.ajar);
            BeforeWriting(data);SavePanels(data);SaveTransit(data);SaveFarm(data);SaveTrial(data);WriteJets(data);RecordVisit(data);FieldNote(data);WriteTyres(data);SavePrints(data);RecordInspection(data);WritePan(data);
            Directory.CreateDirectory(Path.GetDirectoryName(FileName));
            string tmp=FileName+".tmp";
            File.WriteAllText(tmp,JsonUtility.ToJson(data,true));
            if(File.Exists(FileName))File.Replace(tmp,FileName,FileName+".bak");
            else File.Move(tmp,FileName);
            available=true;saveLine=data.when;
            Cue("click");Say("Игра сохранена   /   "+Weekday()+"  "+ClockTime(),3.2f);
        }catch(Exception ex){Debug.LogWarning(ex.Message);Say("Не удалось записать игру на диск.");}
    }
    Record TryRead(string path){
        try{
            if(!File.Exists(path))return null;
            var data=JsonUtility.FromJson<Record>(File.ReadAllText(path));
            if(data==null||data.edition!=1||data.parts==null||data.parts.Count<4||data.doors==null||
               data.day<0||!float.IsFinite(data.hour)||data.hour<0||data.hour>24||
               !float.IsFinite(data.car.sqrMagnitude)||!float.IsFinite(data.person.sqrMagnitude))return null;
            return data;
        }catch(Exception){return null;}
    }
    void ReadGame(){
        Record s=TryRead(FileName)??TryRead(FileName+".bak");
        EndReach();
        if(s==null){Say("Нет подходящего сохранения.  [F5]  записать игру.");return;}
        if(hand!=null)Drop();
        motor.enabled=false;
        ratchet.gameObject.SetActive(false);spanner=false;
        ResetTravel();ClearTracks();StopTipping();
        running=starting=false;speed=steer=spin=crank=vertical=reverseTime=bump=roll=surge=rpm=0;gear=0;brake=true;
        car.SetPositionAndRotation(s.car,s.carRotation);heading=s.heading;
        person.position=s.person;
        hoodOpen=s.hood;doorOpen=s.door;
        bonnet=hoodOpen?1:0;opening=doorOpen?1:0;
        driving=s.seated;yaw=s.yaw;pitch=s.pitch;
        motor.enabled=!driving;
        firstFire=s.firstFire;didDrive=s.drove;
        hour=s.hour;km=s.km;heat=s.heat;fuel=s.fuel;oilLevel=s.oil;damage=s.damage;
        day=s.day;cash=s.cash;sausages=s.sausages;milk=s.milk;coffeePacks=s.coffeePacks;sodas=s.sodas;
        woodStock=s.woodStock;errand=s.errand;toast=s.toast;coffeeLeft=s.coffeeLeft;fridgeFood=s.fridgeFood;
        PutDownFood();tvChannel=s.tvChannel;hunger=s.hunger;thirst=s.thirst;fatigue=s.fatigue;bladder=s.bladder;dirt=s.dirt;
        stress=s.stress;saunaTemp=s.saunaTemp;fireSeconds=s.fireSeconds;steamSeconds=s.steamSeconds;bucket=s.bucket;
        int i=0;
        foreach(var d in doors){
            d.ajar=i<s.doors.Count&&s.doors[i];d.t=d.ajar?1:0;
            d.leaf.localRotation=Q(0,d.baseYaw+d.angle*d.t);
            d.collision.enabled=true;i++;
        }
        System.Array.Clear(wheels,0,4);
        foreach(var p in parts){
            StoredPart item=s.parts.Find(q=>q.id==p.id);
            if(item==null){if(p.corner>0)FactoryWheel(p);continue;}
            p.rb.isKinematic=true;
            p.collider.enabled=!item.installed;
            p.turns=item.turns;p.litres=item.litres;p.installed=item.installed;
            p.model.SetParent(item.installed?car:world,false);
            if(item.installed){
                p.model.localPosition=p.socket;p.model.localRotation=Quaternion.identity;
                if(p.Rim)SeatWheel(p);
            }else{
                p.model.SetPositionAndRotation(item.position,item.rotation);
                if(item.carrying&&!driving){changingSave=true;Take(p);changingSave=false;}
            }
            p.rb.position=p.model.position;p.rb.rotation=p.model.rotation;
        }
        personalTime=0;mapOpen=listOpen=false;activeSpot=null;
        focus=default;hint=prompt="";action=ActionType.None;dashAim=Control.None;
        AfterReading(s);LoadPanels(s);ReadTransit(s);ReadFarm(s);ReadTrial(s);ReadJets(s);RestoreVisit(s);ReadField(s);ReadTyres(s);RestorePrints(s);RestoreInspection(s);LoadPan(s);LightSky();Physics.SyncTransforms();
        Cue("set",.41f);
        Say("Загружено   /   "+Weekday()+"  "+ClockTime()+(driving?"     [I]   двигатель выключен":""),3.5f);
    }
    void RestartGame(){
        if(!confirmingNew){confirmingNew=true;return;}
        restoreNext=false;Pause(false);
        UnityEngine.SceneManagement.SceneManager.LoadScene("Soratie");
    }
}
}
