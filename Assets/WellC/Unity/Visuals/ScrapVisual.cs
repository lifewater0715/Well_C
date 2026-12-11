using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.Rendering;

namespace WellC.Unity
{
    /// <summary>Keeps collection coordinates fixed while animating only the rendered scrap.</summary>
    [DisallowMultipleComponent]
    public sealed class ScrapVisual : MonoBehaviour
    {
        [SerializeField] private Transform visual;
        [SerializeField] private Mesh outlineMesh;
        [SerializeField] private Material ownedMaterial;
        private Tween spin;
        private Tween bounce;
        private bool ownsRuntimeResources;
        [SerializeField] private bool visible = true;

        public Transform VisualTransform { get { return visual; } }

        public void Configure(Material outlineMaterial)
        {
            if (visual != null) return;
            ownsRuntimeResources = Application.isPlaying;
            var sourceFilter = GetComponent<MeshFilter>();
            var sourceRenderer = GetComponent<MeshRenderer>();
            if (sourceFilter == null || sourceRenderer == null || sourceFilter.sharedMesh == null) return;

            var body = new GameObject("Scrap visual");
            visual = body.transform;
            visual.SetParent(transform, false);
            body.layer = gameObject.layer;
            body.AddComponent<MeshFilter>().sharedMesh = sourceFilter.sharedMesh;
            var renderer = body.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = sourceRenderer.sharedMaterials;
            renderer.shadowCastingMode = sourceRenderer.shadowCastingMode;
            renderer.receiveShadows = sourceRenderer.receiveShadows;
            sourceRenderer.enabled = false;

            if (outlineMaterial == null)
            {
                var shader = Shader.Find("WellC/ScrapOutline");
                if (shader != null)
                {
                    ownedMaterial = new Material(shader) { name = "WellC Scrap outline" };
                    outlineMaterial = ownedMaterial;
                }
            }
            if (outlineMaterial != null)
            {
                var outline = new GameObject("Outline");
                outline.layer = gameObject.layer;
                outline.transform.SetParent(visual, false);
                outlineMesh = BuildOutlineMesh(sourceFilter.sharedMesh);
                outlineMesh.name = sourceFilter.sharedMesh.name + " outline " + transform.GetSiblingIndex();
                outline.AddComponent<MeshFilter>().sharedMesh = outlineMesh;
                var outlineRenderer = outline.AddComponent<MeshRenderer>();
                outlineRenderer.sharedMaterial = outlineMaterial;
                outlineRenderer.shadowCastingMode = ShadowCastingMode.Off;
                outlineRenderer.receiveShadows = false;
            }
            SetVisible(visible);
        }

        public void SetVisible(bool value)
        {
            bool unchanged = visible == value;
            visible = value;
            if (visual == null) return;
            if (unchanged && visual.gameObject.activeSelf == value)
            {
                if (!value || spin != null || !Application.isPlaying) return;
            }
            StopMotion();
            visual.gameObject.SetActive(value);
            if (value && isActiveAndEnabled && Application.isPlaying) StartMotion();
        }

        private void OnEnable()
        {
            if (visual != null && visible && Application.isPlaying) StartMotion();
        }

        private void OnDisable() { StopMotion(); }

        private void StartMotion()
        {
            StopMotion();
            spin = visual.DOLocalRotate(new Vector3(0, 360, 0), 5.2f, RotateMode.FastBeyond360)
                .SetEase(Ease.Linear).SetLoops(-1, LoopType.Restart);
            bounce = visual.DOLocalMoveY(0.17f, 0.68f)
                .SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo);
            float phase = Mathf.Repeat(transform.position.x * 0.17f + transform.position.z * 0.23f, 1f);
            spin.Goto(phase * 5.2f, true);
            bounce.Goto(phase * 1.36f, true);
        }

        private void StopMotion()
        {
            if (spin != null) spin.Kill();
            if (bounce != null) bounce.Kill();
            spin = null;
            bounce = null;
            if (visual == null) return;
            visual.localPosition = Vector3.zero;
            visual.localRotation = Quaternion.identity;
        }

        private void OnDestroy()
        {
            StopMotion();
            if (Application.isPlaying && !ownsRuntimeResources) return;
            ReleaseGenerated(outlineMesh);
            ReleaseGenerated(ownedMaterial);
        }

        private static void ReleaseGenerated(Object value)
        {
            if (value == null) return;
            #if UNITY_EDITOR
            if (UnityEditor.EditorUtility.IsPersistent(value)) return;
            #endif
            if (Application.isPlaying) Destroy(value);
            else DestroyImmediate(value);
        }

        private static Mesh BuildOutlineMesh(Mesh source)
        {
            var mesh = Instantiate(source);
            mesh.name = source.name + " outline";
            var vertices = source.vertices;
            var normals = source.normals;
            if (normals.Length != vertices.Length)
            {
                mesh.RecalculateNormals();
                normals = mesh.normals;
            }
            var sharedNormals = new Dictionary<Vector3, Vector3>();
            for (int i = 0; i < vertices.Length; i++)
            {
                Vector3 sum;
                sharedNormals.TryGetValue(vertices[i], out sum);
                sharedNormals[vertices[i]] = sum + normals[i];
            }
            for (int i = 0; i < normals.Length; i++) normals[i] = sharedNormals[vertices[i]].normalized;
            mesh.normals = normals;
            var bounds = mesh.bounds;
            bounds.Expand(0.2f);
            mesh.bounds = bounds;
            return mesh;
        }
    }
}
