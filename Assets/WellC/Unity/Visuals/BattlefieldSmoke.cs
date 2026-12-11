using UnityEngine;

namespace WellC.Unity.Visuals
{
    public sealed class BattlefieldSmoke : MonoBehaviour
    {
        [SerializeField] private Transform[] puffs = new Transform[5];
        [SerializeField] private float phaseOffset;

        public void Configure(Material material, Mesh mesh, int seed)
        {
            phaseOffset = seed * .73f;
            for (int i = 0; i < puffs.Length; i++)
            {
                var puff = new GameObject("Drifting ash " + i);
                puff.transform.SetParent(transform, false);
                puff.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = puff.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                puffs[i] = puff.transform;
            }
            Update();
        }

        private void Update()
        {
            for (int i = 0; i < puffs.Length; i++)
            {
                if (puffs[i] == null) continue;
                float t = Mathf.Repeat(Time.time * .14f + i / (float)puffs.Length + phaseOffset, 1);
                float size = Mathf.Sin(t * Mathf.PI) * .44f;
                puffs[i].localPosition = new Vector3(t * .9f, .45f + t * 2.6f, Mathf.Sin(t * 4 + phaseOffset) * .15f);
                puffs[i].localScale = new Vector3(size, size * .85f, size);
                puffs[i].localRotation = Quaternion.Euler(t * 30, i * 37 + t * 50, 12);
            }
        }
    }
}
