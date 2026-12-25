using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static Soratie.Art;
namespace Soratie{
public partial class Game {
    Part drawnInHand,shownFitting;
    readonly List<Renderer> carriedRenderers=new(32);
    readonly List<Renderer> gatherDisplay=new(24);
    MaterialPropertyBlock nearObject;
    static readonly int depthBiasID=Shader.PropertyToID("_HeldDepth");
    MeshFilter fittingMesh;
    MeshRenderer fittingOutline;
    Material fittingPaint;
    bool fittingVisible;
    void PrepareFitting(){
        nearObject=new MaterialPropertyBlock();
        fittingPaint=new Material(Resources.Load<Shader>("Guide"));
        var t=Root("Положение детали",car,default);
        t.gameObject.layer=Interact;
        fittingMesh=t.gameObject.AddComponent<MeshFilter>();
        fittingOutline=t.gameObject.AddComponent<MeshRenderer>();
        fittingOutline.sharedMaterial=fittingPaint;
        fittingOutline.shadowCastingMode=ShadowCastingMode.Off;
        fittingOutline.receiveShadows=false;
        fittingOutline.enabled=false;
    }
    void DepthInHand(){
        Part hold=shiftingPart==null&&hand!=null&&hand!=lemonade&&jugTilt<.005f?hand:null;
        if(hold==drawnInHand)return;
        foreach(Renderer r in carriedRenderers){
            if(!r)continue;
            r.GetPropertyBlock(nearObject);
            nearObject.SetFloat(depthBiasID,0);r.SetPropertyBlock(nearObject);
        }
        carriedRenderers.Clear();drawnInHand=hold;
        if(hold==null)return;
        void Collect(Transform root){
            root.GetComponentsInChildren<Renderer>(true,gatherDisplay);
            foreach(var r in gatherDisplay){
                if(!r.sharedMaterial||!r.sharedMaterial.HasProperty(depthBiasID))continue;
                carriedRenderers.Add(r);
                r.GetPropertyBlock(nearObject);nearObject.SetFloat(depthBiasID,.188f);r.SetPropertyBlock(nearObject);
            }
        }
        Collect(hold.model);Collect(leftGlove.root);Collect(rightGlove.root);
    }
    void FittingFrame(){
        DepthInHand();
        Part p=hand;
        bool show=following&&HUD&&!rangefinder&&!driving&&p!=null&&!p.fluid&&p!=lemonade&&
            p.Missing==null&&(p.Rim||bonnet>.58f)&&airTask==0&&action!=ActionType.Pack&&
            Vector3.SqrMagnitude(cam.transform.position-car.TransformPoint(p.socket))<26.25f;
        if(fittingVisible!=show){fittingOutline.enabled=show;fittingVisible=show;}
        if(!show)return;
        if(shownFitting!=p){
            shownFitting=p;
            fittingMesh.sharedMesh=p.model.GetComponent<MeshFilter>().sharedMesh;
            fittingMesh.transform.localPosition=p.socket;
            fittingMesh.transform.localRotation=p.Rim&&p.corner%2!=0?Q(0,180):Quaternion.identity;
            fittingMesh.transform.localScale=p.model.localScale;
        }
        bool ready=action==ActionType.Mount;
        Color c=ready?ColorOf("84ffa7"):ColorOf("ffb03e");
        c.a=ready?.78f:.69f;
        fittingPaint.SetColor("_GuideTone",c);
    }
    void HeldDestination(float cx,float cy){
        if(focus==default||airTask!=0)return;
        var pt=cam.WorldToScreenPoint(focus);
        bool ready=action!=ActionType.None;
        Vector2 offset=new(pt.x/uiScale-cx,cy-pt.y/uiScale);
        bool away=pt.z<0;
        bool edge=away||Abs(offset.x)>cx-46||Abs(offset.y)>cy-76;
        Color c=ready?mint:amber;
        if(edge){
            if(away){
                var local=cam.transform.InverseTransformPoint(focus);
                offset=new Vector2(local.x<-.001f?-cx:cx,-local.y*cy/Max(.04f,local.magnitude));
            }
            float mag=Min((cx-48)/Max(.01f,Abs(offset.x)),(cy-85)/Max(.01f,Abs(offset.y)));
            var at=new Vector2(cx,cy)+offset*mag;
            var dir=offset.normalized;
            var across=new Vector2(dir.y,-dir.x);
            for(int n=0;n<2;n++){
                var a=at-dir*n*8;
                Line2D(a-dir*9+across*9,a,2.52f,c);
                Line2D(a-dir*9-across*9,a,2.52f,c);
            }
            if(following)Type(away?"Повернись":"Сюда",Clamp(at.x,76,screenW-76)-74,at.y-24,148,14,c,true,TextAnchor.MiddleCenter,true);
            return;
        }
        float x=cx+offset.x,y=cy+offset.y;
        float r=ready?9:11;
        for(int i=0;i<4;i++)Line2D(new Vector2(x+r*Cos(i*PI*.5f),y+r*Sin(i*PI*.5f)),new Vector2(x+r*Cos((i+1)*PI*.5f),y+r*Sin((i+1)*PI*.5f)),2,c);
        float gap=Vector3.Distance(focus,cam.transform.position);
        if(!ready){
            string s=gap>2.66f?"БЛИЖЕ   "+gap.ToString("0.0")+" м":"СЮДА";
            Type(s,Clamp(x,93,screenW-93)-90,y-24,180,13,c,true,TextAnchor.MiddleCenter,true);
        }
    }
}
}
