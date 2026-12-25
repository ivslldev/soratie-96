using UnityEngine;
using static UnityEngine.Mathf;

namespace Soratie {
public partial class Game {
    // A short circular history anchors each crest to the water where the hull
    // passed. The wake continues spreading when the operator turns or stops.
    struct Track {
        public Vector2 at,right;
        public float age,energy;
    }
    const int wakeRes=288;
    const float texels=5;
    readonly Track[] wash=new Track[102];
    readonly Color32[] slipstream=new Color32[wakeRes*wakeRes];
    int washHead;
    Texture2D wakeMap;
    float waterDelay,trackDelay;
    bool trailing;
    void StartWake(){
        wakeMap=new Texture2D(wakeRes,wakeRes,TextureFormat.RGBA32,false,true){
            name="Saukko / trailing water",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
        lakeSkin.SetTexture("_WakeMap",wakeMap);
        wakeMap.SetPixelData(slipstream,0);wakeMap.Apply(false,false);
    }
    void WashPatch(Vector2 centre,float size,float opacity,bool sides){
        float radius=size*texels;
        int l=Max(0,FloorToInt(centre.x-radius)),r=Min(wakeRes-1,CeilToInt(centre.x+radius));
        int bottom=Max(0,FloorToInt(centre.y-radius)),top=Min(wakeRes-1,CeilToInt(centre.y+radius));
        float inv=1/(radius*radius);
        for(int y=bottom;y<=top;y++){
            float dy=y-centre.y;int row=y*wakeRes;
            for(int x=l;x<=r;x++){
                float dx=x-centre.x;
                float weight=1-(dx*dx+dy*dy)*inv;
                if(weight<=0)continue;
                ref Color32 pixel=ref slipstream[row+x];
                byte value=(byte)Clamp(RoundToInt(opacity*weight*weight*255),0,255);
                if(sides){if(value>pixel.r)pixel.r=value;}
                else if(value>pixel.g)pixel.g=value;
            }
        }
    }
    void SpreadFoam(){
        if(reducedMotion){
            if(trailing)ResetWake();
            return;
        }
        if(Abs(boatSpeed)>.79f&&(trackDelay-=dt)<=0){
            float speed=Abs(boatSpeed);
            trackDelay=Min(.126f,.46f/speed);
            wash[washHead]=new Track{at=new Vector2(keel.x,keel.z),right=new Vector2(skiff.right.x,skiff.right.z),energy=Clamp01(speed/8)};
            washHead=(washHead+1)%wash.Length;trailing=true;
        }
        if(!trailing)return;
        for(int i=0;i<wash.Length;i++)wash[i].age+=dt;
        if((waterDelay-=dt)>0)return;
        waterDelay=1f/42;
        float ox=(Floor(keel.x*texels)-wakeRes*.5f)/texels,oz=(Floor(keel.z*texels)-wakeRes*.5f)/texels;
        Vector2 origin=new Vector2(ox,oz);
        System.Array.Clear(slipstream,0,slipstream.Length);
        trailing=false;
        foreach(var t in wash){
            if(t.energy<.01f||t.age>=5)continue;
            Vector2 stern=new Vector2(t.right.y,-t.right.x)*-2.17f;
            float age=t.age;
            float intensity=t.energy*(1-Mix(.02f,4.62f,age));
            float spread=.59f+age*(1.16f+1.06f*t.energy);
            float radius=.551f+age*.49f;
            var v=t.at-origin;
            var arm=t.right*spread;
            WashPatch((v-arm)*texels,radius,intensity,true);
            WashPatch((v+arm)*texels,radius,intensity,true);
            WashPatch((v+stern)*texels,.698f+age*.74f,intensity/(1+age*.42f),false);
            trailing=true;
        }
        wakeMap.SetPixelData(slipstream,0);wakeMap.Apply(false,false);
        lakeSkin.SetVector("_WakeRegion",new Vector4(ox,oz,texels/wakeRes,trailing?1:0));
    }
}
}
