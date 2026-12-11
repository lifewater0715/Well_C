using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
namespace WellC.Unity.Visuals
{
    // Ashen palette / cool moon and amber beacon direction referenced from Cinderwatch 29-biome / 40-fx.
    public static class VisualEnvironment
    {
        public static Material CreateMaterial()
        {
            var mat=new Material(Shader.Find("WellC/Vertex Surface")) { name = "WellC Vertex Surface" };
            var pixels=CinderDetailTextures.Generate();
            mat.SetTexture("_DetailAlbedo",CinderDetailTextures.Create(pixels,"WellC Cinder Albedo",FilterMode.Point));
            mat.SetTexture("_DetailHeight",CinderDetailTextures.Create(pixels,"WellC Cinder Height",FilterMode.Bilinear));
            return mat;
        }
        public static void Setup(Transform parent, Camera camera, Material surface)
        {
            var go = new GameObject("Dusty battlefield dusk");
            go.transform.SetParent(parent, false);
            go.transform.rotation = Quaternion.Euler(48, -32, 0);
            var light = go.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(.88f, .78f, .61f);
            light.intensity = .82f;
            light.shadows = LightShadows.Soft;
            light.shadowStrength = .85f;
            light.shadowBias = .025f;
            light.shadowNormalBias = .12f;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.14f, .15f, .16f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(.095f, .088f, .072f);
            RenderSettings.fogStartDistance = 23;
            RenderSettings.fogEndDistance = 52;
            camera.backgroundColor = RenderSettings.fogColor;
            camera.allowHDR = true;
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = false;
            var pixel=camera.gameObject.AddComponent<CinderPixelCamera>();
            pixel.saturation=.5f;pixel.exposure=.92f;pixel.bloom=.6f;
            pixel.postShader=Shader.Find("Hidden/WellC/CinderPixelPost");
            Lamp(parent, surface, new Vector3(-1.2f, 0, -.8f), 1);
            Lamp(parent, surface, new Vector3(5.15f, 0, 5), 2);
            Lamp(parent, surface, new Vector3(-5.15f, 0, 10), 3);
            Mesh smokeMesh=BattlefieldMeshFactory.Smoke();
            for(int i=0;i<3;i++)
            {
                var smoke=new GameObject("Smouldering battlefield debris "+i);
                smoke.transform.SetParent(parent,false);
                float x=6.2f;if(i%2==0)x=-6.2f;
                smoke.transform.localPosition=new Vector3(x,0,1+i*4.5f);
                smoke.AddComponent<BattlefieldSmoke>().Configure(surface,smokeMesh,i);
            }
        }
        private static void Lamp(Transform parent, Material surface, Vector3 position, int index)
        {
            var go = new GameObject("Burning battlefield barrel " + index);
            go.transform.SetParent(parent, false); go.transform.localPosition = position;
            var b = new ProceduralMeshBuilder((uint)(400 + index));b.DefaultLayer=5;
            b.Cylinder(.27f, .7f, Vector3.up * .44f, CinderPalette.Hex(0x5d4938));
            foreach(float y in new[]{.16f,.45f,.78f})
                b.Cylinder(.285f,.035f,Vector3.up*y,CinderPalette.Hex(0x353932));
            b.Cylinder(.23f, .025f, Vector3.up * .80f, CinderPalette.Hex(0x262724));
            go.AddComponent<MeshFilter>().sharedMesh = b.Build("Brazier " + index);
            go.AddComponent<MeshRenderer>().sharedMaterial = surface;
            var flame = new GameObject("Ember flame"); flame.transform.SetParent(go.transform, false);
            var f = new ProceduralMeshBuilder((uint)(500 + index));
            f.DefaultSurface=new SurfaceData(SurfaceKind.Plain,.92f,0,2f/3f);
            f.Cylinder(.15f, .35f, Vector3.up * 1.06f, new Color(1, .34f, .045f), .15f);
            f.Cylinder(.08f, .2f, Vector3.up * 1.01f, new Color(1, .78f, .23f), .25f);
            flame.AddComponent<MeshFilter>().sharedMesh = f.Build("Flame " + index);
            var emissive = new Material(surface) { name = "WellC Ember emission " + index };
            emissive.SetFloat("_Emission", 0);
            flame.AddComponent<MeshRenderer>().sharedMaterial = emissive;
            var lightObject = new GameObject("Warm local light");
            lightObject.transform.SetParent(go.transform, false);
            lightObject.transform.localPosition = Vector3.up * 1.25f;
            var lamp = lightObject.AddComponent<Light>(); lamp.type = LightType.Point;
            lamp.color = new Color(1, .36f, .09f); lamp.range = 5.7f; lamp.intensity = 8;
            flame.AddComponent<BrazierFlicker>().Configure(lamp, index);
        }
    }
}

