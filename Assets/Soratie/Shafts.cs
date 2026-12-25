using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.Rendering.RenderGraphModule;
using static UnityEngine.Mathf;

namespace Soratie {
public partial class Game {
    sealed class LightShafts: ScriptableRenderPass {
        class ScatterData {
            public Material shader;
            public TextureHandle source;
        }
        public Material shader;
        public bool small;
        public LightShafts(){
            renderPassEvent=RenderPassEvent.BeforeRenderingTransparents;
            ConfigureInput(ScriptableRenderPassInput.Depth);
        }
        public override void RecordRenderGraph(RenderGraph graph,ContextContainer frame){
            var resources=frame.Get<UniversalResourceData>();
            var info=frame.Get<UniversalCameraData>();
            if(!resources.mainShadowsTexture.IsValid()||!resources.cameraDepthTexture.IsValid())return;
            var descriptor=info.cameraTargetDescriptor;
            int factor=small?3:2;
            descriptor.width=Max(8,descriptor.width/factor);
            descriptor.height=Max(8,descriptor.height/factor);
            descriptor.msaaSamples=1;descriptor.bindMS=false;
            descriptor.depthBufferBits=0;descriptor.depthStencilFormat=GraphicsFormat.None;
            descriptor.graphicsFormat=GraphicsFormat.R16G16_SFloat;
            var scatter=UniversalRenderer.CreateRenderGraphTexture(graph,descriptor,"Directional in-scattering",false,FilterMode.Point);
            shader.SetVector("_ScatterPixel",new Vector4(1f/descriptor.width,1f/descriptor.height,descriptor.width,descriptor.height));
            using(var b=graph.AddRasterRenderPass<ScatterData>("Forest light",out var data)){
                data.shader=shader;
                b.UseTexture(resources.cameraDepthTexture);
                b.UseTexture(resources.mainShadowsTexture);
                b.SetRenderAttachment(scatter,0,AccessFlags.Write);
                b.SetRenderFunc(static (ScatterData d,RasterGraphContext context)=>{
                    Blitter.BlitTexture(context.cmd,new Vector4(1,1,0,0),d.shader,0);
                });
            }
            using(var b=graph.AddRasterRenderPass<ScatterData>("Forest light composite",out var data)){
                data.shader=shader;data.source=scatter;
                b.UseTexture(scatter);
                b.UseTexture(resources.cameraDepthTexture);
                b.SetRenderAttachment(resources.activeColorTexture,0,AccessFlags.ReadWrite);
                b.SetRenderFunc(static (ScatterData d,RasterGraphContext context)=>{
                    Blitter.BlitTexture(context.cmd,d.source,new Vector4(1,1,0,0),d.shader,1);
                });
            }
        }
    }
    LightShafts lightingPass;
    bool shaftsOn=true;
    void StartShafts(){
        var sh=Resources.Load<Shader>("LightShafts");
        if(!sh||!sh.isSupported)return;
        lightingPass=new LightShafts(){shader=new Material(sh)};
        RenderPipelineManager.beginCameraRendering+=AttachShafts;
    }
    void AttachShafts(ScriptableRenderContext context,Camera view){
        if(view!=cam||!shaftsOn||orbHeight<.012f||overcast>.87f||!enabled||lightingPass==null)return;
        cam.GetUniversalAdditionalCameraData().scriptableRenderer.EnqueuePass(lightingPass);
    }
    partial void ShaftStep(){
        if(lightingPass==null)return;
        lightingPass.shader.SetFloat("_ShaftAmount",(.84f+1.24f*lowSun)*(1-.76f*overcast));
    }
    partial void ReleaseShafts(){
        RenderPipelineManager.beginCameraRendering-=AttachShafts;
        if(lightingPass!=null){Destroy(lightingPass.shader);lightingPass=null;}
    }
}
}
