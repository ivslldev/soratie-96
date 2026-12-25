using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;
using static Soratie.Art;

namespace Soratie {
public partial class Game
{
    Font ui,mono;
    readonly Dictionary<int,GUIStyle> styles=new();
    float screenW,screenH,uiScale;
    Color paper=ColorOf("f9efda"), amber=ColorOf("ffb347"), mint=ColorOf("a9e8ae"),ink=ColorOf("211d19");
    static Color Dark(float alpha=.74f)=>new Color(.053f,.046f,.038f,alpha);
    void RectFill(float x,float y,float w,float h,Color c){
        GUI.color=c;GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);GUI.color=Color.white;
    }
    void Type(string s,float x,float y,float width,int size,Color color,bool bold=false,TextAnchor anchor=TextAnchor.MiddleLeft,bool shade=false,bool fixedPitch=false){
        if(string.IsNullOrEmpty(s))return;
        int key=size*100+(bold?10:0)+(fixedPitch?20:0)+(int)anchor;
        if(!styles.TryGetValue(key,out var st)){
            st=new GUIStyle(){font=fixedPitch?mono:ui,fontSize=size,fontStyle=bold?FontStyle.Bold:FontStyle.Normal,alignment=anchor,wordWrap=false,richText=true,clipping=TextClipping.Overflow};
            styles[key]=st;
        }
        Rect r=new Rect(x,y-size*.77f,width,size*1.54f);
        if(shade){
            st.normal.textColor=Dark(.63f);
            GUI.Label(new Rect(r.x-1,r.y,r.width,r.height),s,st);
            GUI.Label(new Rect(r.x+1,r.y,r.width,r.height),s,st);
            GUI.Label(new Rect(r.x,r.y+1.5f,r.width,r.height),s,st);
            st.normal.textColor=Dark(.42f);
            GUI.Label(new Rect(r.x,r.y-1,r.width,r.height),s,st);
        }
        st.normal.textColor=color;GUI.Label(r,s,st);
    }
    void Center(string text,float y,int size,Color color,bool bold=false)=>Type(text,0,y,screenW,size,color,bold,TextAnchor.MiddleCenter,true);
    void Line2D(Vector2 a,Vector2 b,float width,Color color){
        var old=GUI.matrix;
        // Compose in logical points so the pivot inherits the screen scale as well.
        GUI.matrix=old*Matrix4x4.TRS(a,Quaternion.AngleAxis(Atan2(b.y-a.y,b.x-a.x)*Rad2Deg,Vector3.forward),Vector3.one);
        RectFill(0,-width*.5f,Vector2.Distance(a,b),width,color);
        GUI.matrix=old;
    }
    string ClockTime()=>FloorToInt(hour).ToString("00")+":"+FloorToInt((hour*60+.0001f)%60).ToString("00");
    bool HUD=true;
    partial void DrawHUD(){
        if(!cam || !person||lightstruck)return;
        if(!ui){
            ui=Font.CreateDynamicFontFromOSFont(new[]{"Arial","Segoe UI","Verdana"},23);
            mono=Font.CreateDynamicFontFromOSFont(new[]{"Consolas","Courier New","Arial"},22);
        }
        uiScale=Min(Screen.width/1366f,Screen.height/768f);
        screenW=Screen.width/uiScale;screenH=Screen.height/uiScale;
        var initial=GUI.matrix;
        GUI.matrix=Matrix4x4.Scale(new Vector3(uiScale,uiScale,1));
        float cx=screenW*.5f,cy=screenH*.5f;
        if(atAlbum)ShowAlbum();
        else if(paused)PauseMenu();
        else if(listOpen)Checklist();
        else if(mapOpen)Map();
        else if(rangefinder)FinderOverlay();
        else if(HUD){
            if(onTractor)TractorHUD();
            else if(serviceMode){}
            else if(glasses)TelescopeHUD();
            else if(dancing)DanceHUD();
            else if(onBus)BusHUD();
            else if(boating)BoatHUD();
            else if(!driving){
                if(!Fishing&&airTask==0&&!AtTV){
                    RectFill(cx-2.5f,cy-2.5f,5,5,Dark(.56f));
                    RectFill(cx-1.5f,cy-1.5f,3,3,action==ActionType.None?Color.white:amber);
                }
                if(hand!=null)HeldDestination(cx,cy);
                if(prompt!=""){
                    bool lowerPrompt=hand!=null||action==ActionType.Tighten||Fishing||airTask!=0||action==ActionType.Other&&activeSpot?.key=="cooker";
                    float promptY=AtTV?screenH-64:lowerPrompt?screenH-185:cy+42;
                    if(lowerPrompt&&(hand!=null||action==ActionType.Tighten)){
                        float width=Clamp(Max(prompt.Length*12.3f,hint.Length*8.3f)+36,197,575);
                        RectFill(cx-width*.5f,promptY-19,width,hint.Length>0?59:37,Dark(.63f));
                    }
                    Center(prompt,promptY,19,action==ActionType.Mount||cast==CastState.Strike?mint:paper,true);
                    Center(hint,promptY+26,15,amber,true);
                }
                Type("TAB   Блокнот     L   Подсказка     M   Карта     V   Состояние",27,screenH-30,553,15,paper,true,TextAnchor.MiddleLeft,true);
                if(spanner)Type("R   Убрать трещотку",27,screenH-54,330,15,amber,true,TextAnchor.MiddleLeft,true);
            }else Instruments();
            if(noticeTime>0)Center(notice,screenH-(serviceMode?136:Fishing?78:109),18,ColorOf("ffd083"),true);
            if(!driving||Abs(speed)<.2f){
                Type(Weekday()+"   "+ClockTime()+"    /    "+cash+" mk",screenW-330,30,304,17,paper,true,TextAnchor.MiddleRight,true,true);
            }
            if(!driving&&person.position.sqrMagnitude<121&&Time.time-startShown<8.6f&&!didDrive){
                float f=1-Mix(6.5f,8.6f,Time.time-startShown);
                RectFill(26,29,4,55,new Color(1,.44f,.12f,f));
                Type("SUVINIEMI",43,44,500,26,new Color(1,.97f,.88f,f),true,TextAnchor.MiddleLeft,true);
                Type("21 ИЮНЯ 1996     /     ГАРАЖ",44,73,500,14,new Color(1,.90f,.70f,f),true,TextAnchor.MiddleLeft,true,true);
            }
            KipinaHUD();TourHUD();TyreReadout();
            if(!serviceMode){GuideOverlay();WrenchHUD();if(rally==RallyPhase.Idle&&!gridNear)CompassMark();RaceHUD();}
            ExtraHUD();ServiceHUD();AnglingHUD();SurveyHUD();
        }
        GUI.matrix=initial;
    }
    partial void ExtraHUD();
    void Instruments(){
        DrawControl();ShiftHUD();
        float x=screenW-264,y=screenH-89;
        RectFill(x,y,237,64,Dark(.67f));
        string drive=brake&&!stickShift?"P":gear==0?"N":gear<0?"R":gear.ToString();
        Type(drive,x+13,y+25,30,27,brake?amber:mint,true,TextAnchor.MiddleCenter);
        Type(RoundToInt(Abs(speed)*3.6f).ToString("000"),x+46,y+24,95,31,paper,true,TextAnchor.MiddleLeft,false,true);
        Type("км/ч",x+113,y+27,50,14,paper);
        Type(fuel.ToString("0.0")+" л",x+152,y+26,71,16,fuel<3?amber:paper,true,TextAnchor.MiddleRight);
        RectFill(x+16,y+48,205,4,Dark());
        RectFill(x+16,y+48,205*Clamp01(rpm/6300),4,rpm>5000?Color.red:amber);
        if(!running){
            Type("I   Удерживать для запуска",26,screenH-54,480,17,paper,true,TextAnchor.MiddleLeft,true);
            if(starting){
                RectFill(screenW*.5f-98,screenH*.5f+64,196,5,Dark());
                RectFill(screenW*.5f-98,screenH*.5f+64,196*Clamp01(crank/1.39f),5,amber);
            }
        }else if(hoodOpen)Type("B   Закрыть капот",26,screenH-54,480,17,amber,true,TextAnchor.MiddleLeft,true);
        else if(brake&&!Examining&&(!bayNear||!bayAligned||approved)&&rally!=RallyPhase.Staged)Type("Пробел   Снять с ручника",26,screenH-54,480,17,amber,true,TextAnchor.MiddleLeft,true);
        Type("F   Выйти      C   Вперёд      L   Фары      Y   Дворники      M   Карта",26,screenH-29,550,14,paper,true,TextAnchor.MiddleLeft,true);
    }
    void PauseMenu(){
        RectFill(0,0,screenW,screenH,Dark(.77f));
        if(optionScreen){OptionPanel();return;}
        float x=screenW*.5f-191,y=screenH*.5f-288;
        Type("SORATIE ’96",x,y+12,461,44,paper,true);
        Type("SUVINIEMI    /    "+ClockTime(),x+3,y+58,449,17,amber,true,TextAnchor.MiddleLeft,false,true);
        void Button(string text,int n,System.Action clicked){
            var rect=new Rect(x,y+96+n*54,382,46);
            bool over=rect.Contains(Event.current.mousePosition);
            RectFill(rect.x,rect.y,rect.width,rect.height,over?amber:Dark(.55f));
            Type(text,x+17,rect.y+23,358,18,over?ink:paper,true);
            if(GUI.Button(rect,GUIContent.none,GUIStyle.none))clicked();
        }
        Button("Продолжить",0,()=>Pause(false));
        Button("Блокнот и управление",1,()=>{listOpen=true;Pause(false);});
        Button("Карта",2,()=>{mapOpen=true;Pause(false);});
        Button("Сохранить   /   F5",3,()=>{Pause(false);SaveGame();});
        Button(available?"Загрузить   /   "+saveLine:"Нет сохранения",4,()=>{if(available){Pause(false);ReadGame();}});
        Button("Вернуться в гараж   /   F9",5,()=>{Pause(false);Rescue();});
        Button(confirmingNew?"Ещё раз для подтверждения":"Новая игра",6,RestartGame);
        Button("Настройки   /   O",7,()=>ToggleOptions(true));
        Button("Выйти",8,()=>Application.Quit());
    }
}
}
