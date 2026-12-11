using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using WellC.Unity.Visuals;

namespace WellC.Tests
{
    public sealed class CinderVisualTests
    {
        [Test]
        public void OccupancyRemovesSharedFaceEvenAcrossDifferentSurfaces()
        {
            var voxels = new VoxelMeshBuilder(Vector3.one);
            voxels.Set(0, 0, 0, Color.white, 3);
            Mesh one = voxels.Build("one");
            voxels.Set(1, 0, 0, Color.red, 5);
            Mesh pair = voxels.Build("pair");
            try
            {
                Assert.AreEqual(12, one.triangles.Length / 3);
                Assert.AreEqual(20, pair.triangles.Length / 3);
                Assert.AreEqual(new Vector3(2, 1, 1), pair.bounds.size);
                Vector3[] vertices = pair.vertices;
                Vector3[] normals = pair.normals;
                for (int i = 0; i < vertices.Length; i += 3)
                {
                    bool sharedPlane = Mathf.Abs(vertices[i].x - 1) < .00001f &&
                        Mathf.Abs(vertices[i + 1].x - 1) < .00001f && Mathf.Abs(vertices[i + 2].x - 1) < .00001f;
                    Assert.IsFalse(sharedPlane && Mathf.Abs(normals[i].x) > .9f);
                }
            }
            finally { Object.DestroyImmediate(one); Object.DestroyImmediate(pair); }
        }

        [Test]
        public void NarrowSteppedPartKeepsTopFloorBoundsAndDeterministicBuffers()
        {
            var a = new ProceduralMeshBuilder(17);
            var b = new ProceduralMeshBuilder(17);
            Vector3 size = new Vector3(.2f, .5f, .2f), center = new Vector3(0, .25f, 0);
            VoxelMeshBuilder.SteppedBox(a, size, center, Color.cyan);
            VoxelMeshBuilder.SteppedBox(b, size, center, Color.cyan);
            Mesh first = a.Build("narrow"), second = b.Build("narrow repeat");
            try
            {
                Assert.Less(Vector3.Distance(size, first.bounds.size), .00001f);
                Assert.AreEqual(0, first.bounds.min.y, .00001f);
                Assert.AreEqual(.5f, first.bounds.max.y, .00001f);
                float topArea = 0;
                Vector3[] p = first.vertices;
                for (int i = 0; i < p.Length; i += 3)
                    if (Mathf.Abs(p[i].y - .5f) < .00001f && Mathf.Abs(p[i + 1].y - .5f) < .00001f && Mathf.Abs(p[i + 2].y - .5f) < .00001f)
                        topArea += Vector3.Cross(p[i + 1] - p[i], p[i + 2] - p[i]).magnitude * .5f;
                Assert.AreEqual(.04f, topArea, .00001f);
                CollectionAssert.AreEqual(first.vertices, second.vertices);
                CollectionAssert.AreEqual(first.colors, second.colors);
                CollectionAssert.AreEqual(first.uv, second.uv);
            }
            finally { Object.DestroyImmediate(first); Object.DestroyImmediate(second); }
        }

        [Test]
        public void DetailSeedsReproduceBytesAndMaterialLayersHaveDistinctHeightPatterns()
        {
            Color32[][] first = CinderDetailTextures.Generate(0), repeat = CinderDetailTextures.Generate(0), other = CinderDetailTextures.Generate(23);
            int[] active = { 0, 1, 2, 3, 4, 5, 8 };
            foreach (int layer in active)
            {
                Assert.AreEqual(4096, first[layer].Length);
                CollectionAssert.AreEqual(first[layer], repeat[layer]);
                CollectionAssert.AreNotEqual(first[layer], other[layer]);
                byte lo = 255, hi = 0;
                foreach (Color32 pixel in first[layer]) { lo = System.Math.Min(lo, pixel.a); hi = System.Math.Max(hi, pixel.a); }
                Assert.Greater(hi - lo, 5, "height variation layer " + layer);
                foreach (int previous in active)
                {
                    if (previous >= layer) break;
                    var alpha = new byte[4096]; var previousAlpha = new byte[4096];
                    for (int i = 0; i < alpha.Length; i++) { alpha[i] = first[layer][i].a; previousAlpha[i] = first[previous][i].a; }
                    CollectionAssert.AreNotEqual(alpha, previousAlpha);
                }
            }
        }

        [Test]
        public void DetailArraysShareLinearBytesButKeepIndependentSamplingContracts()
        {
            Color32[][] pixels = CinderDetailTextures.Generate();
            Texture2DArray albedo = CinderDetailTextures.Create(pixels, "test albedo", FilterMode.Point);
            Texture2DArray height = CinderDetailTextures.Create(pixels, "test height", FilterMode.Bilinear);
            try
            {
                Assert.AreEqual(9, albedo.depth); Assert.AreEqual(64, albedo.width); Assert.AreEqual(7, albedo.mipmapCount);
                Assert.IsFalse(albedo.isDataSRGB); Assert.IsFalse(height.isDataSRGB);
                Assert.AreEqual(FilterMode.Point, albedo.filterMode); Assert.AreEqual(FilterMode.Bilinear, height.filterMode);
                Assert.AreEqual(TextureWrapMode.Repeat, albedo.wrapMode);
                for (int layer = 0; layer < 9; layer++)
                {
                    CollectionAssert.AreEqual(pixels[layer], albedo.GetPixels32(layer));
                    CollectionAssert.AreEqual(albedo.GetPixels32(layer), height.GetPixels32(layer));
                }
            }
            finally { Object.DestroyImmediate(albedo); Object.DestroyImmediate(height); }
        }

        [Test]
        public void ExplicitSurfaceRoughnessSwayAndEmissionReachEveryMeshVertex()
        {
            var builder = new ProceduralMeshBuilder();
            builder.DefaultSurface = new SurfaceData(SurfaceKind.Metal, .27f, .15f, 3);
            builder.Box(Vector3.one, Vector3.zero, Color.white);
            Mesh mesh = builder.Build("surface contract");
            try
            {
                var uv = new List<Vector4>(); mesh.GetUVs(1, uv);
                Assert.AreEqual(mesh.vertexCount, uv.Count);
                foreach (Vector4 value in uv) Assert.AreEqual(new Vector4(5, .27f, .15f, 3), value);
                Assert.AreEqual(.58f, SurfaceData.For(5).Roughness);
                Assert.AreEqual(.88f, SurfaceData.For(3).Roughness);
                Assert.AreEqual(.85f, SurfaceData.For(4).Roughness);
            }
            finally { Object.DestroyImmediate(mesh); }
        }
    }
}
