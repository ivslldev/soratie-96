using UnityEngine;
using UnityEngine.Rendering.Universal;
using static UnityEngine.Mathf;
namespace Soratie {
public partial class Game {
    // User lookups in URP sample display-referred sRGB coordinates. Maintain
    // grey separation and restrained saturation near the paper highlights.
    Texture2D[] negatives=new Texture2D[3];
    ColorLookup printGrade;
    int negative;
    float printWeight=.76f;
    float pupil;
    static float FilmRoll(float x,float t){
        float curve=x*(1-x)*(x-.39f);
        float toe=t*(1-x)*(1-x)*(1-x)*(1-x);
        return x+.21f*curve+toe-.024f*x*x*x;
    }
    static Color PrintDye(float r,float g,float b,int n){
        float y=r*.232f+g*.682f+b*.086f;
        float c=Max(r,Max(g,b))-Min(r,Min(g,b));
        float l=1-SmoothStep(0,1,Clamp01(y*1.64f));
        float warm=SmoothStep(0,1,InverseLerp(.43f,.96f,y));
        float green=Max(0,g-Max(r,b));
        float gold=Max(0,Min(r,g)-b);
        float sky=Max(0,b-r);
        float red=Max(0,r-g);
        float sat=.986f-.101f*Clamp01(c*1.42f);
        if(n==2){
            float v=FilmRoll(y+.092f*(r-b),.028f);
            return new Color(v*1.021f,v*1.007f,v*.967f+.019f,1);
        }
        if(n==1){
            float heat=.026f+.051f*warm;
            return new Color(Clamp01(FilmRoll(y+(r-y)*.82f,.054f)+heat),
                Clamp01(FilmRoll(y+(g-y)*.86f,.048f)+.016f*warm-.007f+sky*.056f),
                Clamp01(FilmRoll(y+(b-y)*.771f,.072f)-heat*.84f+.035f*l),1);
        }
        float nr=FilmRoll(y+(r-y)*sat,.019f);
        float ng=FilmRoll(y+(g-y)*sat,.033f);
        float nb=FilmRoll(y+(b-y)*sat,.047f);
        nr+=.019f*warm+.057f*green+.035f*gold-.042f*sky-.004f*l;
        ng+=.008f*l+.081f*sky-.064f*green-.025f*gold+.037f*red;
        nb+=.006f*l-.046f*warm-.032f*gold+.049f*green;
        return new Color(Clamp01(nr),Clamp01(ng),Clamp01(nb),1);
    }
    void ChooseFilm(int stock,float weight){
        negative=Clamp(stock,0,2);
        if(!negatives[negative]){
            const int side=32;
            var lut=new Texture2D(side*side,side,TextureFormat.RGBAHalf,false,true){
                name="Suvifilmi "+negative,filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
            var rgb=new Color[side*side*side];
            for(int g=0;g<side;g++)for(int b=0;b<side;b++)for(int r=0;r<side;r++)
                rgb[(g*side+b)*side+r]=PrintDye(r/31f,g/31f,b/31f,negative);
            lut.SetPixels(rgb);lut.Apply(false,true);
            negatives[negative]=lut;
        }
        if(printGrade==null)printGrade=grade.Add<ColorLookup>();
        printGrade.texture.Override(negatives[negative]);
        printGrade.contribution.Override(Clamp01(weight));
    }
    void ReleaseFilm(){
        foreach(var image in negatives)if(image)Destroy(image);
    }
}
}
