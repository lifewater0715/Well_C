using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using WellC.Unity;

namespace WellC.Editor
{
    public static class WellCSceneSetup
    {
        static void InstallCinderFeature()
        {
            foreach(string guid in AssetDatabase.FindAssets("t:UniversalRendererData"))
            {
                string path=AssetDatabase.GUIDToAssetPath(guid);
                if(!path.Contains("PC_Renderer")&&!path.Contains("Mobile_Renderer"))continue;
                var data=AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.Universal.UniversalRendererData>(path);
                bool found=false;
                foreach(var feature in data.rendererFeatures)if(feature is WellC.Unity.Visuals.CinderPixelRendererFeature)found=true;
                if(found)continue;
                var pixel=ScriptableObject.CreateInstance<WellC.Unity.Visuals.CinderPixelRendererFeature>();pixel.name="Cinder pixel world and presentation";
                AssetDatabase.AddObjectToAsset(pixel,data);data.rendererFeatures.Add(pixel);data.SetDirty();EditorUtility.SetDirty(data);
            }
        }
        [MenuItem("WellC/Create Game Scene")]
        public static void CreateGameScene()
        {
            if (EditorApplication.isPlaying) return;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject("WellC Game");
            var world = root.AddComponent<WorldBuilder>();
            InstallCinderFeature();
            world.Build();
            root.AddComponent<GameSession>();
            WallCheonUiSetup.Apply(root.GetComponent<GameHud>());
            const string directory = "Assets/WellC/Unity/Generated";
            if (!AssetDatabase.IsValidFolder(directory)) AssetDatabase.CreateFolder("Assets/WellC/Unity", "Generated");
            foreach (var mesh in Resources.FindObjectsOfTypeAll<Mesh>())
            {
                if (!mesh.name.StartsWith("WellC ") || AssetDatabase.Contains(mesh)) continue;
                string path = directory + "/" + mesh.name + ".asset";
                if (AssetDatabase.LoadAssetAtPath<Mesh>(path) != null) AssetDatabase.DeleteAsset(path);
                AssetDatabase.CreateAsset(mesh, path);
            }
            foreach(var texture in Resources.FindObjectsOfTypeAll<Texture2DArray>())
            {
                if(!texture.name.StartsWith("WellC Cinder")||AssetDatabase.Contains(texture))continue;
                string path=directory+"/"+texture.name+".asset";
                var existing=AssetDatabase.LoadAssetAtPath<Texture2DArray>(path);
                if(existing!=null)AssetDatabase.DeleteAsset(path);
                AssetDatabase.CreateAsset(texture,path);
            }
            foreach (var material in Resources.FindObjectsOfTypeAll<Material>())
            {
                if (!material.name.StartsWith("WellC ") || AssetDatabase.Contains(material)) continue;
                string path = directory + "/" + material.name + ".mat";
                if (AssetDatabase.LoadAssetAtPath<Material>(path) != null) AssetDatabase.DeleteAsset(path);
                AssetDatabase.CreateAsset(material, path);
            }
            foreach (var volume in root.GetComponentsInChildren<UnityEngine.Rendering.Volume>())
            {
                var profile = volume.sharedProfile;
                if (profile == null || AssetDatabase.Contains(profile)) continue;
                string profilePath = directory + "/" + profile.name + ".asset";
                if (AssetDatabase.LoadMainAssetAtPath(profilePath) != null) AssetDatabase.DeleteAsset(profilePath);
                AssetDatabase.CreateAsset(profile, profilePath);
                foreach (var component in profile.components) AssetDatabase.AddObjectToAsset(component, profile);
                EditorUtility.SetDirty(profile);
            }
            EditorSceneManager.SaveScene(scene, "Assets/Scenes/WellC.unity");
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene("Assets/Scenes/WellC.unity", true) };
            AssetDatabase.SaveAssets();
            Selection.activeGameObject = root;
            if (SceneView.lastActiveSceneView != null) SceneView.lastActiveSceneView.FrameSelected();
        }
    }
}
