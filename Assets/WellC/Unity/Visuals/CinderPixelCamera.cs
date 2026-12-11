// Cinderwatch 20-post resizeRenderer, adapted to explicitly owned URP world/presentation cameras.
// Source 6640b81286df8b1fd2e5a745b48211c4a9323f83 (c) 2026 kevintngo, MIT.
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.Experimental.Rendering;
namespace WellC.Unity.Visuals
{
    [DisallowMultipleComponent]
    public sealed class CinderPixelCamera : MonoBehaviour
    {
        [Range(1,5)] public float pixelScale=2;
        [Range(0,.08f)] public float grain=.014f;
        [Range(0,2)] public float softFocus=1.5f;
        [Range(0,2)] public float bloom=.85f;
        [Range(.2f,2)] public float exposure=1;
        [Range(0,1)] public float saturation=.5f;
        public Shader postShader;
        public Transform focusTarget;
        Camera world,presenter;
        RenderTexture worldTexture,finalTexture;
        RTHandle finalHandle;
        Material post;
        int outputWidth,outputHeight;
        float allocatedScale;
        public RTHandle FinalHandle {get{return finalHandle;}}
        public Material Post {get{return post;}}
        public Vector2Int InternalSize {get{return new Vector2Int(worldTexture.width,worldTexture.height);}}
        public Vector4 Focus
        {
            get
            {
                Vector3 p=transform.position+transform.forward*15;
                if(focusTarget!=null)p=focusTarget.position;
                Vector3 v=world.WorldToViewportPoint(p);
                return new Vector4(v.x,v.y,v.z,softFocus);
            }
        }
        void OnEnable()
        {
            world=GetComponent<Camera>();
            if(postShader==null)postShader=Shader.Find("Hidden/WellC/CinderPixelPost");
            if(postShader==null){Debug.LogError("CinderPixelPost shader missing",this);enabled=false;return;}
            post=CoreUtils.CreateEngineMaterial(postShader);
            var go=new GameObject("Cinder Presentation Camera");go.transform.SetParent(transform.parent,false);
            presenter=go.AddComponent<Camera>();presenter.cullingMask=0;presenter.depth=0;
            presenter.clearFlags=CameraClearFlags.SolidColor;presenter.backgroundColor=Color.black;
            presenter.allowHDR=false;presenter.allowMSAA=false;
            presenter.GetUniversalAdditionalCameraData().renderPostProcessing=false;
            go.AddComponent<CinderPresentationCamera>().owner=this;
            world.depth=-10;world.allowHDR=true;world.allowMSAA=false;world.allowDynamicResolution=false;
            var data=world.GetUniversalAdditionalCameraData();data.renderPostProcessing=false;data.requiresDepthTexture=true;
            Allocate();
        }
        void LateUpdate()
        {
            if(Screen.width!=outputWidth||Screen.height!=outputHeight||!Mathf.Approximately(allocatedScale,pixelScale))Allocate();
            if(world!=null)world.aspect=(float)outputWidth/outputHeight;
        }
        void Allocate()
        {
            allocatedScale=pixelScale;ReleaseTextures();outputWidth=Mathf.Max(1,Screen.width);outputHeight=Mathf.Max(1,Screen.height);
            float texel=Mathf.Max(pixelScale,Mathf.Sqrt((float)outputWidth*outputHeight/690000),Mathf.Min(outputWidth,outputHeight)/620f);
            int h=Mathf.Max(Mathf.Min(outputHeight,240),Mathf.RoundToInt(outputHeight/texel));
            int w=Mathf.Max(1,Mathf.RoundToInt((float)outputWidth*h/outputHeight));
            if(w>1500){h=Mathf.Max(1,Mathf.RoundToInt(h*1500f/w));w=1500;}
            worldTexture=Make(w,h,24,"Cinder low resolution HDR world");
            finalTexture=Make(w,h,0,"Cinder display numeric final");
            finalHandle=RTHandles.Alloc(finalTexture);world.targetTexture=worldTexture;
            world.aspect=(float)outputWidth/outputHeight;
        }
        static RenderTexture Make(int w,int h,int depth,string label)
        {
            var d=new RenderTextureDescriptor(w,h){graphicsFormat=GraphicsFormat.R16G16B16A16_SFloat,depthBufferBits=depth,msaaSamples=1,sRGB=false};
            var t=new RenderTexture(d){name=label,filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};t.Create();return t;
        }
        void ReleaseTextures()
        {
            if(world!=null)world.targetTexture=null;
            if(finalHandle!=null){finalHandle.Release();finalHandle=null;}
            DestroyTexture(worldTexture);DestroyTexture(finalTexture);worldTexture=null;finalTexture=null;
        }
        static void DestroyTexture(RenderTexture t){if(t==null)return;t.Release();CoreUtils.Destroy(t);}
        void OnDisable()
        {
            ReleaseTextures();if(presenter!=null)CoreUtils.Destroy(presenter.gameObject);presenter=null;
            CoreUtils.Destroy(post);post=null;
        }
    }
}
