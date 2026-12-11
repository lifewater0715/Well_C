using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace WellC.Unity.Visuals
{
    // Scene construction uses the FBX instance and a saved material so builds need no asset lookup.
    public static class RibeCharacterFactory
    {
        private const string ModelPath = "Assets/WellC/Ribe_fbx/Ribe.fbx";
        private const string TexturePath = "Assets/WellC/Ribe_fbx/Ribe_texture.png";
        private const string MaterialPath = "Assets/WellC/Ribe_fbx/Ribe_URP.mat";

        public static WorkerAnimation Create(Transform parent)
        {
#if UNITY_EDITOR
            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            if (asset == null) throw new System.InvalidOperationException("Ribe FBX is missing: " + ModelPath);

            Material material = CreateMaterial();
            GameObject visual = new GameObject("Ribe visual");
            visual.transform.SetParent(parent, false);
            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(asset, visual.transform);
            model.name = "Ribe imported model";

            Renderer[] renderers = model.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) throw new System.InvalidOperationException("Ribe FBX has no renderer.");
            Bounds bounds = BoundsInParent(renderers, visual.transform);
            float scale = 1.2f / Mathf.Max(bounds.size.y, .001f);
            model.transform.localScale *= scale;
            model.transform.localPosition = new Vector3(-bounds.center.x * scale,
                -.60f - bounds.min.y * scale, -bounds.center.z * scale);

            foreach (Renderer renderer in renderers)
            {
                Material[] materials = new Material[renderer.sharedMaterials.Length];
                for (int i = 0; i < materials.Length; i++) materials[i] = material;
                renderer.sharedMaterials = materials;
            }

            WorkerAnimation animation = parent.gameObject.AddComponent<WorkerAnimation>();
            animation.ConfigureImported(visual.transform);
            AddArmRig(animation);
            return animation;
#else
            throw new System.InvalidOperationException("Create the Ribe character in the editor and save it in the scene before building.");
#endif
        }

#if UNITY_EDITOR
        public static void AddArmRig(WorkerAnimation animation)
        {
            Transform visual = animation.transform.Find("Ribe visual");
            if (visual == null) throw new System.InvalidOperationException("Ribe visual is missing.");
            if (visual.Find("Ribe left shoulder") != null) return;
            MeshFilter source = visual.GetComponentInChildren<MeshFilter>();
            if (source == null) throw new System.InvalidOperationException("Ribe mesh is missing.");
            MeshRenderer originalRenderer = source.GetComponent<MeshRenderer>();
            var body = new GameObject("Ribe body bone").transform;
            body.SetParent(visual, false);
            var left = new GameObject("Ribe left shoulder").transform;
            left.SetParent(visual, false);
            left.localPosition = new Vector3(-.205f, .105f, 0);
            var right = new GameObject("Ribe right shoulder").transform;
            right.SetParent(visual, false);
            right.localPosition = new Vector3(.205f, .105f, 0);
            Transform[] bones = { body, left, right };
            const string meshPath = "Assets/WellC/Ribe_fbx/Ribe_ArmRig.asset";
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (mesh == null)
            {
                mesh = Object.Instantiate(source.sharedMesh);
                mesh.name = "Ribe arm rig";
                Vector3[] vertices = mesh.vertices;
                var weights = new BoneWeight[vertices.Length];
                for (int i = 0; i < vertices.Length; i++)
                {
                    Vector3 p = visual.InverseTransformPoint(source.transform.TransformPoint(vertices[i]));
                    float armWeight = 0;
                    if (p.y > -.025f && p.y < .185f)
                        armWeight = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.185f, .255f, Mathf.Abs(p.x)));
                    int armIndex = 1;
                    if (p.x > 0) armIndex = 2;
                    weights[i] = new BoneWeight { boneIndex0 = 0, weight0 = 1 - armWeight,
                        boneIndex1 = armIndex, weight1 = armWeight };
                }
                var bindPoses = new Matrix4x4[bones.Length];
                for (int i = 0; i < bones.Length; i++)
                    bindPoses[i] = bones[i].worldToLocalMatrix * source.transform.localToWorldMatrix;
                mesh.bindposes = bindPoses;
                mesh.boneWeights = weights;
                AssetDatabase.CreateAsset(mesh, meshPath);
            }
            var skinObject = new GameObject("Ribe arm skinned mesh");
            skinObject.transform.SetParent(source.transform, false);
            var skin = skinObject.AddComponent<SkinnedMeshRenderer>();
            skin.sharedMesh = mesh;
            skin.bones = bones;
            skin.rootBone = body;
            skin.sharedMaterials = originalRenderer.sharedMaterials;
            skin.shadowCastingMode = originalRenderer.shadowCastingMode;
            skin.receiveShadows = originalRenderer.receiveShadows;
            skin.quality = SkinQuality.Bone2;
            Bounds animatedBounds = mesh.bounds;
            animatedBounds.Expand(animatedBounds.size.magnitude);
            skin.localBounds = animatedBounds;
            originalRenderer.enabled = false;
            left.localRotation = Quaternion.Euler(0, 0, 75);
            right.localRotation = Quaternion.Euler(0, 0, -75);
            animation.ConfigureImportedArms(new[] { left, right });
            EditorUtility.SetDirty(animation);
            AssetDatabase.SaveAssetIfDirty(mesh);
        }

        private static Material CreateMaterial()
        {
            Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(TexturePath);
            if (texture == null) throw new System.InvalidOperationException("Ribe texture is missing: " + TexturePath);
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) throw new System.InvalidOperationException("URP Lit shader is missing.");
            Material material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, MaterialPath);
            }
            material.shader = shader;
            material.SetTexture("_BaseMap", texture);
            material.SetColor("_BaseColor", new Color(.76f, .79f, .82f, 1));
            material.SetFloat("_Metallic", .12f);
            material.SetFloat("_Smoothness", .18f);
            EditorUtility.SetDirty(material);
            AssetDatabase.SaveAssetIfDirty(material);
            return material;
        }

        private static Bounds BoundsInParent(Renderer[] renderers, Transform parent)
        {
            Bounds result = new Bounds();
            bool initialized = false;
            foreach (Renderer renderer in renderers)
            {
                Bounds bounds = renderer.bounds;
                for (int x = 0; x < 2; x++)
                for (int y = 0; y < 2; y++)
                for (int z = 0; z < 2; z++)
                {
                    Vector3 corner = bounds.min;
                    if (x == 1) corner.x = bounds.max.x;
                    if (y == 1) corner.y = bounds.max.y;
                    if (z == 1) corner.z = bounds.max.z;
                    Vector3 point = parent.InverseTransformPoint(corner);
                    if (!initialized)
                    {
                        result = new Bounds(point, Vector3.zero);
                        initialized = true;
                    }
                    result.Encapsulate(point);
                }
            }
            return result;
        }
#endif
    }
}
