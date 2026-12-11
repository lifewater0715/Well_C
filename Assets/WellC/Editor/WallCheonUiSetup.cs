using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using WellC.Unity;

namespace WellC.Editor
{
    public static class WallCheonUiSetup
    {
        private const string Pack = "Assets/WellC/월천_UI/WallCheon_UI/x1";

        public static void Apply(GameHud hud)
        {
            var sprites = new List<Sprite>();
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Pack }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 100;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.wrapMode = TextureWrapMode.Clamp;
                string name = System.IO.Path.GetFileNameWithoutExtension(path);
                if (name == "Toast_Blank") importer.spriteBorder = new Vector4(6, 3, 3, 3);
                if (name == "Frame_9Slice") importer.spriteBorder = new Vector4(6, 6, 6, 6);
                if (name == "FrameRivets_9Slice") importer.spriteBorder = new Vector4(8, 8, 8, 8);
                if (name == "Inner_9Slice" || name.StartsWith("Bar_Frame_")) importer.spriteBorder = new Vector4(4, 4, 4, 4);
                if (path.Contains("/Buttons/Blank/")) importer.spriteBorder = new Vector4(7, 7, 7, 7);
                if (name == "Slider_Track") importer.spriteBorder = new Vector4(3, 3, 3, 3);
                if (name == "ResultRow_Blank") importer.spriteBorder = new Vector4(18, 4, 4, 4);
                importer.SaveAndReimport();
                Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sprite != null) sprites.Add(sprite);
            }
            Font font = AssetDatabase.LoadAssetAtPath<Font>("Assets/WellC/Fonts/NotoSansKR/NotoSansKR[wght].ttf");
            hud.Configure(sprites.ToArray(), font);
            hud.BuildView();
            ConnectButtons(hud);
            EditorUtility.SetDirty(hud);
        }

        public static void ConnectButtons(GameHud hud)
        {
            hud.ConnectControls();
            foreach (var button in hud.GetComponentsInChildren<UnityEngine.UI.Button>(true))
            {
                int action = 0;
                if (button.name == "Play again") action = 6;
                if (button.name.StartsWith("Action ")) int.TryParse(button.name.Substring(7), out action);
                if (action < 1 || action > 6) continue;
                for (int i = button.onClick.GetPersistentEventCount() - 1; i >= 0; i--)
                    if (button.onClick.GetPersistentTarget(i) == hud && button.onClick.GetPersistentMethodName(i) == "HandleAction")
                        UnityEditor.Events.UnityEventTools.RemovePersistentListener(button.onClick, i);
                UnityEditor.Events.UnityEventTools.AddIntPersistentListener(button.onClick, hud.HandleAction, action);
                EditorUtility.SetDirty(button);
            }
        }
    }
}
