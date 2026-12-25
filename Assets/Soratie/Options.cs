using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using static UnityEngine.Mathf;
using static Soratie.Art;

namespace Soratie {
public partial class Game {
    const string prefID="Sora96.";
    bool optionScreen,invertView;
    int optionRow;
    // Positions on the scales. The frame limit maps to the printed detents.
    readonly int[] dials={20,6,13,8,0,0,1,1,2};
    static readonly int[] neutralDials={20,6,13,8,0,0,1,1,2};
    static readonly int[] detents={20,16,28,16,1,1,1,1,5};
    static readonly int[] hertz={60,75,90,120,144,165};
    static readonly string[] preferenceMarks={"Громкость","Чувствительность мыши","Угол обзора","Экспозиция","Инверсия по вертикали","Спокойная камера","Руки в кадре","Зерно плёнки","Ограничение кадров"};
    static readonly string[] preferenceLabels={"volume","gain","lens","light","invert","comfort","hands","film","fps"};
    float fieldAngle=68,exposureEV;
    partial void LoadOptions(){
        for(int i=0;i<dials.Length;i++)dials[i]=Clamp(PlayerPrefs.GetInt(prefID+preferenceLabels[i],neutralDials[i]),0,detents[i]);
        ApplyOptions();
    }
    void ApplyOptions(){
        AudioListener.volume=dials[0]*.05f;
        lookSpeed=.103f*(.4f+dials[1]*.1f);
        fieldAngle=55+dials[2];
        float previousEV=exposureEV;
        exposureEV=(dials[3]-8)*.125f;
        if(grade&&grade.TryGet(out ColorAdjustments a))a.postExposure.Override(a.postExposure.value+exposureEV-previousEV);
        if(grade&&grade.TryGet(out FilmGrain grain))grain.active=dials[7]!=0;
        invertView=dials[4]!=0;
        bool prior=reducedMotion;
        reducedMotion=dials[5]!=0;
        if(prior!=reducedMotion)ClearAir();
        handsVisible=dials[6]!=0;
        Application.targetFrameRate=hertz[dials[8]];
    }
    void StoreOptions(){
        dials[5]=reducedMotion?1:0;dials[6]=handsVisible?1:0;
        for(int i=0;i<dials.Length;i++)PlayerPrefs.SetInt(prefID+preferenceLabels[i],dials[i]);
        PlayerPrefs.Save();
    }
    void ToggleOptions(bool open){
        if(!open)StoreOptions();
        optionScreen=open;
        confirmingNew=false;
        optionRow=0;
    }
    void TurnDial(int row,int direction){
        if(row>=dials.Length)return;
        optionRow=row;
        int max=detents[row];
        dials[row]=max==1?1-dials[row]:Clamp(dials[row]+direction,0,max);
        ApplyOptions();
    }
    void FactoryDials(){
        neutralDials.CopyTo(dials,0);
        ApplyOptions();
    }
    void OptionInput(){
        if(!paused||!optionScreen)return;
        if(Down(Key.UpArrow)||Down(Key.W))optionRow=(optionRow+dials.Length-1)%dials.Length;
        if(Down(Key.DownArrow)||Down(Key.S))optionRow=(optionRow+1)%dials.Length;
        if(Down(Key.LeftArrow)||Down(Key.A))TurnDial(optionRow,-1);
        if(Down(Key.RightArrow)||Down(Key.D))TurnDial(optionRow,1);
        if(Down(Key.Enter))ToggleOptions(false);
    }
    string DialReading(int r){
        switch(r){
            case 0:return dials[0]*5+" %";
            case 1:return (40+10*dials[1])+" %";
            case 2:return fieldAngle+"°";
            case 3:return exposureEV.ToString("+0.00;-0.00;0.00")+" EV";
            case 8:return hertz[dials[8]]+" к/с";
            default:return dials[r]==0?"Выкл.":"Вкл.";
        }
    }
    void OptionPanel(){
        float x=screenW*.5f-372,y=screenH*.5f-327;
        Color body=ColorOf("252622"), cream=ColorOf("ede4c8"),trim=ColorOf("807964"),black=ColorOf("151512");
        RectFill(x-3,y-3,750,660,trim);
        RectFill(x,y,744,654,body);
        RectFill(x+21,y+77,702,2,trim);
        Type("SORATIE   /   Настройки",x+28,y+42,521,31,cream,true);
        Type("SUVINIEMI   96",x+485,y+44,226,19,amber,true,TextAnchor.MiddleRight,false,true);
        for(int r=0;r<preferenceMarks.Length;r++){
            float v=y+112+r*50;
            var area=new Rect(x+22,v-22,700,44);
            bool hot=area.Contains(Event.current.mousePosition);
            if(hot||optionRow==r){
                RectFill(area.x,area.y,area.width,area.height,ColorOf("38382e"));
                RectFill(area.x,area.y,4,area.height,amber);
            }
            Type(preferenceMarks[r],x+38,v,301,19,cream,true);
            float z=x+345;
            for(int d=0;d<=detents[r];d++){
                float slot=163f/(1+detents[r]);
                bool tick=d==dials[r];
                RectFill(z+d*slot,v-(tick?8:5),slot-2,tick?16:10,d<=dials[r]?amber:trim);
            }
            bool Square(float at,string text){
                var rect=new Rect(x+at,v-18,36,36);
                bool glow=rect.Contains(Event.current.mousePosition);
                RectFill(rect.x,rect.y,rect.width,rect.height,glow?amber:black);
                Type(text,rect.x,v-1,36,22,glow?black:cream,true,TextAnchor.MiddleCenter);
                return GUI.Button(rect,GUIContent.none,GUIStyle.none);
            }
            Type(DialReading(r),x+570,v,96,17,amber,true,TextAnchor.MiddleCenter,false,true);
            if(Square(532,"−"))TurnDial(r,-1);
            if(Square(669,"+"))TurnDial(r,1);
            var bar=new Rect(z,v-19,163,38);
            if(GUI.Button(bar,GUIContent.none,GUIStyle.none)){
                optionRow=r;dials[r]=Clamp(FloorToInt((Event.current.mousePosition.x-z)*(detents[r]+1)/163),0,detents[r]);ApplyOptions();
            }
        }
        RectFill(x+22,y+548,700,2,trim);
        Type("WASD  изменить   Esc  назад",x+34,y+596,304,16,cream,true,TextAnchor.MiddleLeft,false,true);
        bool Action(float left,float width,string label,bool on){
            var b=new Rect(x+left,y+573,width,46);
            bool lit=on!=b.Contains(Event.current.mousePosition);
            RectFill(b.x,b.y,width,46,lit?amber:black);
            Type(label,b.x,y+596,width,17,lit?ink:paper,true,TextAnchor.MiddleCenter);
            return GUI.Button(b,GUIContent.none,GUIStyle.none);
        }
        if(Action(345,178,"По умолчанию",false))FactoryDials();
        if(Action(534,172,"Готово   /   Enter",true))ToggleOptions(false);
    }
}
}
