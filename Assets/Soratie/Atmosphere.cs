using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using static Soratie.Art;

namespace Soratie {
public partial class Game {
    Texture3D cloudVolume;
    Vector3 solar;
    float overcast,wetSky,orbHeight,dayPhase,lowSun;
    float cloudTime;
    void PrepareSky(){
        var asset=Resources.Load<TextAsset>("Pilvet");
        if(asset && asset.bytes.Length==96*96*96*4){
            cloudVolume=new Texture3D(96,96,96,TextureFormat.RGBA32,true){
                filterMode=FilterMode.Trilinear,wrapMode=TextureWrapMode.Repeat,name="Cumulus 3D"
            };
            cloudVolume.SetPixelData(asset.bytes,0);
            cloudVolume.Apply(true,true);
            Shader.SetGlobalTexture("_Cumulus",cloudVolume);
        }
        Shader.SetGlobalFloat("_VolumeClouds",cloudVolume?1:0);
        cloudTime=12;
    }
    static Color Radiance(float r,float g,float b)=>new Color(r,g,b,1);
    void LightSky(){
        // A midsummer arc. North of the lake the sun just dips under the
        // horizon. Even at the darkest point the sky retains blue twilight.
        float phase=(hour-13.23f)*PI/12;
        orbHeight=.344f+.453f*Cos(phase);
        float azimuth=phase-.24f;
        float radial=Sqrt(1-orbHeight*orbHeight);
        solar=V(Sin(azimuth)*radial,orbHeight,Cos(azimuth)*radial);
        bool twilight=orbHeight<-.065f;
        float direct=Mix(-.024f,.085f,orbHeight);
        dayPhase=Mix(-.115f,.26f,orbHeight);
        lowSun=(1-Mix(.038f,.64f,orbHeight));
        float rim=Mix(-.105f,.021f,orbHeight)*(1-Mix(.056f,.401f,orbHeight));
        var sunRGB=Color.Lerp(ColorOf("fff1d6"),ColorOf("ffa25a"),lowSun);
        sunRGB=Color.Lerp(sunRGB,ColorOf("ff7136"),1-Mix(-.019f,.075f,orbHeight));
        float flux=(1-.882f*overcast)*(1-.626f*wetSky);
        // Direction, disk and reflected highlight all take this vector.
        sun.transform.rotation=Quaternion.LookRotation(-solar);
        sun.color=sunRGB;
        sun.intensity=lightBase=(2.12f+.86f*(1-lowSun))*direct*flux;
        var fill=Color.Lerp(Radiance(.037f,.062f,.113f),Radiance(.395f,.495f,.656f),dayPhase);
        fill=Color.Lerp(fill,Radiance(.362f,.279f,.283f),.38f*rim);
        fill=Color.Lerp(fill,Radiance(.315f,.374f,.433f)*(.17f+.83f*dayPhase),overcast);
        var bounce=Color.Lerp(Radiance(.012f,.015f,.023f),Radiance(.153f,.12f,.081f),dayPhase);
        var sky=Color.Lerp(Radiance(.008f,.015f,.049f),Radiance(.073f,.253f,.609f),dayPhase);
        var horizon=Color.Lerp(Radiance(.078f,.123f,.224f),Radiance(.785f,.87f,.94f),dayPhase);
        horizon=Color.Lerp(horizon,Radiance(.965f,.467f,.242f),rim*.64f);
        horizon=Color.Lerp(horizon,(.17f+.83f*dayPhase)*Radiance(.57f,.627f,.665f),overcast);
        sky=Color.Lerp(sky,(.07f+.93f*dayPhase)*Radiance(.24f,.31f,.369f),overcast);
        var sunLight=sunRGB.linear*(direct*flux);
        Shader.SetGlobalVector("_SummerSky",fill);
        Shader.SetGlobalVector("_SummerEarth",bounce);
        Shader.SetGlobalVector("_SummerSun",sunLight);
        Shader.SetGlobalVector("_SunAxis",solar);
        Shader.SetGlobalVector("_Zenith",sky);
        Shader.SetGlobalVector("_DistantHaze",horizon);
        Shader.SetGlobalVector("_SolarCycle",new Vector4(dayPhase,lowSun,rim,wetSky));
        Shader.SetGlobalFloat("_HazeDensity",.00234f+.00091f*lowSun+.0035f*overcast+.0049f*wetSky);
        Shader.SetGlobalFloat("_Clouds",overcast);
        Shader.SetGlobalFloat("_Night",twilight?Mix(-.065f,-.112f,orbHeight):0);
        RenderSettings.ambientSkyColor=fill.gamma;
        RenderSettings.ambientEquatorColor=Color.Lerp(fill,bounce,.42f).gamma;
        RenderSettings.ambientGroundColor=bounce.gamma;
        RenderSettings.reflectionIntensity=Lerp(.155f,1.06f,dayPhase)*(1-.56f*overcast);
        if(grade&&grade.TryGet(out UnityEngine.Rendering.Universal.ColorAdjustments adj))
            adj.postExposure.Override(.136f+exposureEV+.181f*rim+.46f*(1-dayPhase)+.11f*overcast);
    }
    void SkyStep(){
        if(!reducedMotion)cloudTime+=dt;
        Shader.SetGlobalFloat("_CloudClock",cloudTime);
        WeatherStep();
        ShaftStep();
    }
    partial void WeatherStep();
    partial void ShaftStep();
    void ReleaseSky(){
        if(cloudVolume)Destroy(cloudVolume);
        if(RenderSettings.skybox)Destroy(RenderSettings.skybox);
        ReleaseShafts();
    }
    partial void ReleaseShafts();
}
}
