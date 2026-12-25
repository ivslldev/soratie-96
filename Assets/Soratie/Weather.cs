using UnityEngine;
using UnityEngine.Rendering.Universal;
using static UnityEngine.Mathf;
using static Soratie.Art;

namespace Soratie {
public partial class Game {
    // The same rain band moves through at the same time across reloads.
    // Road and windscreen water, unlike cloud cover, retain a history.
    float wetRoad,gust,showerTime,stormCore,glassWater;
    bool weatherLock;
    float lastWeather=-60;
    float StormHour(int d){
        if(d==0)return 18.22f;
        int k=(d*263+311)%17;
        return k<3?-6:5.51f+((d*337+157)%31)*.498f;
    }
    void SetFront(){
        if(weatherLock)return;
        float centre=StormHour(day);
        float t=hour-centre;
        float intensity=day==0?.83f:.41f+.586f*((day*13)%23)/22f;
        float rain=Mix(-.694f,-.273f,t)*Mix(.721f,.246f,t);
        float passing=Mix(-1.265f,-.409f,t)*Mix(1.12f,.372f,t);
        stormCore=Mix(-.183f,-.027f,t)*Mix(.319f,.114f,t);
        overcast=passing*Lerp(.701f,1,intensity);
        wetSky=rain*intensity*(.9f+.05f*Cos(t*16)+.05f*Sin(t*34));
        if(day>0){
            float morning=Mix(8.2f,5,hour)*Mix(2,5,hour);
            overcast=Max(overcast,.234f*morning);
        }
    }
    void ForecastSkip(){
        if(weatherLock)return;
        SetFront();wetRoad=Max(wetSky,Mix(1.87f,.47f,hour-StormHour(day))*Mix(-.64f,-.46f,hour-StormHour(day))*.809f);
        campEmbers=0;glassWater=0;
    }
    void WeatherTest(float sky,float rain){
        weatherLock=true;overcast=Clamp01(sky);wetSky=Clamp01(rain);wetRoad=Clamp01(rain*1.31f);
        LightSky();lastWeather=-1;
    }
    partial void WeatherStep(){
        SetFront();
        if(Abs(overcast-lastWeather)>.027f){LightSky();lastWeather=overcast;}
        showerTime+=dt;
        float gust1=Sin(showerTime*.342f+5.1f)*.33f+Cos(.128f*showerTime)*.42f+Sin(showerTime*1.816f)*.131f;
        gust=(.164f+overcast*.879f)*(1+.53f*gust1);
        breeze=V(.48f+1.28f*gust,0,-.174f-gust*.56f);
        wetRoad=Clamp01(wetRoad+dt*(wetSky*.071f-(1-wetSky)*(.00062f+.00227f*dayPhase)));
        Shader.SetGlobalVector("_Precip",new Vector4(wetSky,wetRoad,showerTime,gust));
        FallRain();
    }
    partial void FallRain();
    sealed partial class Record{public float surfaceWater,glassWater,weatherTime;}
    void WriteWeather(Record r){
        r.surfaceWater=wetRoad;r.glassWater=glassWater;r.weatherTime=showerTime;
    }
    void LoadWeather(Record r){
        wetRoad=Clamp01(r.surfaceWater);glassWater=Clamp01(r.glassWater);showerTime=r.weatherTime;
        wiperAge=200;strokeLast=0;lastWeather=-1;
        SetFront();
    }
}
}
