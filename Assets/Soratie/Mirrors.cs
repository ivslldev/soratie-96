using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using static UnityEngine.Mathf;
using static Soratie.Art;
namespace Soratie {
public partial class Game
{
    sealed class RearView {
        public Camera camera;
        public RenderTexture target;
        public MeshRenderer face;
        public Material material;
        public int direction;
    }
    const int MirrorLayer=14;
    readonly List<RearView> mirrors=new();
    int mirrorMode=2;
    bool mirrorReady;
    Mesh mirrorPanel;
    void CreateMirrors(){
        mirrorPanel=new Mesh{name="Silvering"};
        mirrorPanel.vertices=new[]{V(-.5f,-.5f,0),V(-.5f,.5f,0),V(.5f,.5f,0),V(.5f,-.5f,0)};
        mirrorPanel.uv=new[]{new Vector2(0,0),new Vector2(0,1),new Vector2(1,1),new Vector2(1,0)};
        mirrorPanel.triangles=new[]{0,1,2,0,2,3};mirrorPanel.RecalculateBounds();
        void Make(int side,Transform parent,Vector3 pane,float leafYaw,float w,float h,Vector3 eye,float yaw,float pitch,float vertical,int tw,int th){
            var face=Root("Mirror",parent,pane,leafYaw);
            face.gameObject.layer=MirrorLayer;face.localScale=V(w,h,1);
            var material=new Material(Resources.Load<Shader>("RearGlass"));
            var renderer=Draw(face,mirrorPanel,material,false);
            renderer.enabled=false;
            var target=new RenderTexture(tw,th,24,RenderTextureFormat.ARGBHalf){
                name="Rear view "+side,filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp,antiAliasing=1
            };
            target.Create();
            material.SetTexture("_Picture",target);material.SetFloat("_Aspect",w/h);
            var t=Root("Rear view",parent,eye);
            t.localRotation=Q(pitch,yaw);
            var c=t.gameObject.AddComponent<Camera>();
            c.enabled=false;c.nearClipPlane=.042f;c.farClipPlane=318;
            c.depth=-5-side;c.allowMSAA=false;c.allowHDR=true;
            c.clearFlags=CameraClearFlags.Skybox;
            c.cullingMask=~((1<<MirrorLayer)|(1<<Interact)|(1<<Person));
            c.targetTexture=target;c.aspect=w/h;c.fieldOfView=vertical;
            var more=c.GetUniversalAdditionalCameraData();
            more.renderPostProcessing=false;more.renderShadows=false;
            more.requiresColorTexture=false;more.requiresDepthTexture=false;
            mirrors.Add(new RearView{camera=c,target=target,face=renderer,material=material,direction=side});
        }
        Make(0,car,V(0,1.196f,.3474f),0,.1965f,.056f,V(0,1.138f,-.506f),180,3.4f,22,476,136);
        foreach(var s in new[]{-1,1}){
            var parent=s<0?door:car.Find("RightDoor");
            var face=V(s*.181f,.667f,-.314f)+Q(0,s*18)*V(0,0,-.0063f);
            Make(s,parent,face,s*18,.15f,.092f,face+V(s*.015f,.012f,-.045f),180-s*15f,6.2f,31,228,140);
        }
    }
    void MirrorFrame(){
        bool live=driving&&mirrorMode>0&&!paused&&!listOpen&&!mapOpen;
        foreach(var m in mirrors){
            bool on=live&&(m.direction==0||mirrorMode>=2);
            bool draw=on;
            if(draw&&mirrorReady){
                var viewport=cam.WorldToViewportPoint(m.face.transform.position);
                draw=viewport.z>.02f&&viewport.x>-.19f&&viewport.x<1.19f&&viewport.y>-.17f&&viewport.y<1.17f;
                if(m.direction==0)draw&=(Time.frameCount&1)==0;
                else draw&=Time.frameCount%4==(m.direction<0?1:3);
            }
            if(m.camera.enabled!=draw)m.camera.enabled=draw;
            bool faceOn=driving&&mirrorMode>0&&(m.direction==0||mirrorMode>=2);
            if(m.face.enabled!=faceOn)m.face.enabled=faceOn;
        }
        mirrorReady=live;
    }
    void ReleaseMirrors(){
        foreach(var m in mirrors){
            if(m.camera)m.camera.targetTexture=null;
            m.target.Release();Destroy(m.target);Destroy(m.material);
        }
        if(mirrorPanel)Destroy(mirrorPanel);
    }
}
}
