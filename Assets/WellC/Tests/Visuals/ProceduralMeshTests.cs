using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using WellC.Unity.Visuals;

namespace WellC.Tests
{
    public sealed class ProceduralMeshTests
    {
        [Test]
        public void ScrapSeedReproducesEveryBufferAndDifferentSeedChangesAppearance()
        {
            Mesh a = PropMeshFactory.Scrap(303);
            Mesh b = PropMeshFactory.Scrap(303);
            Mesh c = PropMeshFactory.Scrap(304);
            try
            {
                CollectionAssert.AreEqual(a.vertices, b.vertices);
                CollectionAssert.AreEqual(a.normals, b.normals);
                CollectionAssert.AreEqual(a.colors, b.colors);
                CollectionAssert.AreEqual(a.uv, b.uv);
                CollectionAssert.AreEqual(a.triangles, b.triangles);
                CollectionAssert.AreNotEqual(a.colors, c.colors);
                CollectionAssert.AreNotEqual(a.vertices, c.vertices);
            }
            finally { Object.DestroyImmediate(a); Object.DestroyImmediate(b); Object.DestroyImmediate(c); }
        }

        [Test]
        public void RenderedFactoriesHaveFiniteBoundsValidTrianglesFlatNormalsAndUvChannels()
        {
            var meshes = new List<Mesh> { PropMeshFactory.Worker(), PropMeshFactory.Truck(),
                PropMeshFactory.Scrap(303), PropMeshFactory.Crate(42, 1).Build("test crate"),
                PropMeshFactory.Barrel(42, 1).Build("test barrel"), TerrainMeshFactory.Row(3, true),
                TerrainMeshFactory.Row(2, false), BattlefieldMeshFactory.Cover(0),
                BattlefieldMeshFactory.Cover(1), BattlefieldMeshFactory.Cover(2),
                BattlefieldMeshFactory.Smoke(), CrossingMeshFactory.OuterChunk(0, 1) };
            try
            {
                foreach (Mesh mesh in meshes)
                {
                    Vector3[] vertices = mesh.vertices;
                    Vector3[] normals = mesh.normals;
                    int[] indices = mesh.triangles;
                    var surface = new List<Vector4>(); mesh.GetUVs(1, surface);
                    Assert.GreaterOrEqual(vertices.Length, 36, mesh.name);
                    Assert.AreEqual(0, indices.Length % 3);
                    Assert.AreEqual(vertices.Length, normals.Length);
                    Assert.AreEqual(vertices.Length, mesh.colors.Length);
                    Assert.AreEqual(vertices.Length, mesh.uv.Length);
                    Assert.AreEqual(vertices.Length, surface.Count);
                    Assert.IsTrue(float.IsFinite(mesh.bounds.size.sqrMagnitude));
                    for (int i = 0; i < vertices.Length; i++)
                    {
                        Assert.IsTrue(float.IsFinite(vertices[i].sqrMagnitude));
                        Assert.IsTrue(float.IsFinite(mesh.uv[i].sqrMagnitude));
                        // RecalculateBounds stores center/extents; their reconstruction can round at an edge.
                        Assert.Less(Vector3.Distance(mesh.bounds.ClosestPoint(vertices[i]), vertices[i]), .00001f, mesh.name);
                    }
                    for (int i = 0; i < indices.Length; i += 3)
                    {
                        int a = indices[i], b = indices[i + 1], c = indices[i + 2];
                        Assert.That(a, Is.InRange(0, vertices.Length - 1));
                        Assert.That(b, Is.InRange(0, vertices.Length - 1));
                        Assert.That(c, Is.InRange(0, vertices.Length - 1));
                        Vector3 cross = Vector3.Cross(vertices[b] - vertices[a], vertices[c] - vertices[a]);
                        Assert.Greater(cross.sqrMagnitude, 1e-12f);
                        Assert.Greater(Vector3.Dot(cross.normalized, normals[a]), .9999f);
                        Assert.AreEqual(normals[a], normals[b]); Assert.AreEqual(normals[a], normals[c]);
                    }
                }
            }
            finally { foreach (Mesh mesh in meshes) Object.DestroyImmediate(mesh); }
        }

        [Test]
        public void MergeTransformsGeometryPreservesUvsAndAppliesHeightAo()
        {
            var child = new ProceduralMeshBuilder();
            child.Tri(new Vector3(0, 0, 0), new Vector3(0, 1, 0), new Vector3(1, 1, 0), Color.white);
            var parent = new ProceduralMeshBuilder();
            Quaternion rotation = Quaternion.Euler(0, 90, 0);
            Vector3 offset = new Vector3(3, 4, 5);
            parent.Merge(child, offset, rotation, 2, new Color(.8f, .6f, .4f), 0, 1, .5f);
            Mesh source = child.Build("test source"), merged = parent.Build("test merged");
            try
            {
                for (int i = 0; i < 3; i++)
                {
                    Assert.Less(Vector3.Distance(rotation * (source.vertices[i] * 2) + offset, merged.vertices[i]), .00001f);
                    Assert.Less(Vector3.Distance(rotation * source.normals[i], merged.normals[i]), .00001f);
                }
                CollectionAssert.AreEqual(source.uv, merged.uv);
                Assert.AreEqual(.4f, merged.colors[0].r, .00001f);
                Assert.AreEqual(.8f, merged.colors[1].r, .00001f);
                Assert.AreEqual(.3f, merged.colors[0].g, .00001f);
                Assert.AreEqual(1, merged.colors[0].a);
            }
            finally { Object.DestroyImmediate(source); Object.DestroyImmediate(merged); }
        }
    }
}
