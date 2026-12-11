using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;
namespace WellC.Unity.Visuals
{
    // Explicit marker filtering keeps SceneView and unrelated cameras untouched.
    public sealed class CinderPixelRendererFeature : ScriptableRendererFeature
    {
        PixelPass worldPass,presentPass;
        public override void Create()
        {
            worldPass=new PixelPass(false);presentPass=new PixelPass(true);
        }
        public override void AddRenderPasses(ScriptableRenderer renderer,ref RenderingData data)
        {
            if(data.cameraData.cameraType!=CameraType.Game)return;
            var camera=data.cameraData.camera;
            var world=camera.GetComponent<CinderPixelCamera>();
            if(world!=null&&world.isActiveAndEnabled){renderer.EnqueuePass(worldPass);return;}
            var present=camera.GetComponent<CinderPresentationCamera>();
            if(present!=null&&present.owner!=null)renderer.EnqueuePass(presentPass);
        }
        sealed class PixelPass : ScriptableRenderPass
        {
            readonly bool present;
            sealed class DrawData
            {
                public TextureHandle source,depth,bloomA,bloomB;
                public Material material;
                public int pass;
                public Vector4 size,settings,focus,direction;
                public float saturation;
            }
            public PixelPass(bool isPresent)
            {
                present=isPresent;renderPassEvent=RenderPassEvent.BeforeRenderingPostProcessing;
                requiresIntermediateTexture=true;
                if(!present)ConfigureInput(ScriptableRenderPassInput.Depth);
            }
            static TextureHandle Texture(RenderGraph graph,TextureHandle source,int divisor,string name)
            {
                var desc=graph.GetTextureDesc(source);desc.name=name;desc.width=Mathf.Max(2,desc.width/divisor);desc.height=Mathf.Max(2,desc.height/divisor);desc.clearBuffer=false;desc.depthBufferBits=DepthBits.None;
                return graph.CreateTexture(desc);
            }
            static void Draw(RenderGraph graph,string name,TextureHandle source,TextureHandle target,CinderPixelCamera owner,int pass,Vector4 direction,TextureHandle depth=default,TextureHandle bloomA=default,TextureHandle bloomB=default)
            {
                using(var builder=graph.AddRasterRenderPass<DrawData>(name,out var data))
                {
                    var desc=graph.GetTextureDesc(source);
                    data.source=source;data.depth=depth;data.bloomA=bloomA;data.bloomB=bloomB;
                    data.material=owner.Post;data.pass=pass;data.size=new Vector4(desc.width,desc.height,1f/desc.width,1f/desc.height);
                    data.settings=new Vector4(owner.exposure,owner.bloom,owner.grain,Time.unscaledTime);
                    data.focus=owner.Focus;data.direction=direction;
                    data.saturation=owner.saturation;
                    builder.UseTexture(source,AccessFlags.Read);
                    if(depth.IsValid())builder.UseTexture(depth,AccessFlags.Read);
                    if(bloomA.IsValid())builder.UseTexture(bloomA,AccessFlags.Read);
                    if(bloomB.IsValid())builder.UseTexture(bloomB,AccessFlags.Read);
                    builder.SetRenderAttachment(target,0,AccessFlags.Write);builder.AllowPassCulling(false);
                    builder.SetRenderFunc((DrawData d,RasterGraphContext context)=>
                    {
                        var block=new MaterialPropertyBlock();
                        block.SetTexture("_BlitTexture",d.source);block.SetVector("_BlitScaleBias",new Vector4(1,1,0,0));
                        if(d.depth.IsValid())block.SetTexture("_Depth",d.depth);
                        if(d.bloomA.IsValid())block.SetTexture("_BloomA",d.bloomA);
                        if(d.bloomB.IsValid())block.SetTexture("_BloomB",d.bloomB);
                        block.SetVector("_Size",d.size);block.SetVector("_Settings",d.settings);block.SetVector("_Focus",d.focus);block.SetVector("_Direction",d.direction);
                        block.SetFloat("_Saturation",d.saturation);
                        context.cmd.DrawProcedural(Matrix4x4.identity,d.material,d.pass,MeshTopology.Triangles,3,1,block);
                    });
                }
            }
            public override void RecordRenderGraph(RenderGraph graph,ContextContainer frameData)
            {
                var camera=frameData.Get<UniversalCameraData>().camera;
                var resources=frameData.Get<UniversalResourceData>();
                CinderPixelCamera owner=camera.GetComponent<CinderPixelCamera>();
                if(present)owner=camera.GetComponent<CinderPresentationCamera>().owner;
                if(owner==null||owner.FinalHandle==null||owner.Post==null)return;
                var final=graph.ImportTexture(owner.FinalHandle);
                if(present){Draw(graph,"Cinder point presentation",final,resources.activeColorTexture,owner,4,Vector4.zero);return;}
                var source=resources.activeColorTexture;
                if(owner.softFocus>0)
                {
                    var focus=Texture(graph,source,1,"Cinder mild depth focus");
                    Draw(graph,"Cinder depth focus",source,focus,owner,0,Vector4.zero,resources.cameraDepthTexture);source=focus;
                }
                var a=Texture(graph,source,2,"Cinder half bright");Draw(graph,"Cinder bright",source,a,owner,1,Vector4.zero);
                var ax=Texture(graph,a,1,"Cinder half blur X");Draw(graph,"Cinder half horizontal",a,ax,owner,2,new Vector4(1,0,0,0));
                var ay=Texture(graph,a,1,"Cinder half blur Y");Draw(graph,"Cinder half vertical",ax,ay,owner,2,new Vector4(0,1,0,0));
                var bx=Texture(graph,ay,2,"Cinder quarter blur X");Draw(graph,"Cinder quarter horizontal",ay,bx,owner,2,new Vector4(2,0,0,0));
                var by=Texture(graph,bx,1,"Cinder quarter blur Y");Draw(graph,"Cinder quarter vertical",bx,by,owner,2,new Vector4(0,2,0,0));
                Draw(graph,"Cinder filmic display Bayer28",source,final,owner,3,Vector4.zero,default,ay,by);
            }
        }
    }
}
