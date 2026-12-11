using NUnit.Framework;
using UnityEngine;
using WellC.Core;
using WellC.Unity;
using WellC.Unity.Visuals;

namespace WellC.Tests
{
    public sealed class CrossingAdapterTests
    {
        [Test]
        public void RiverEntryPreservesVisibleHeightAndCarryDoesNotRestartHop()
        {
            var root = new GameObject("Crossing adapter test");
            WorkerAnimation animation = WorkerRigFactory.Create(root.transform, null);
            GridPlayer player = root.AddComponent<GridPlayer>();
            var lanes = new LaneSimulation();
            player.Configure(new LevelDefinition(), lanes);
            try
            {
                for (int i = 0; i < 5; i++) Assert.IsTrue(player.Move(Vector2Int.up));
                animation.AdvancePose(.3f, 0);
                Transform visual = root.transform.GetChild(0);
                Vector3 before = visual.position;
                Assert.IsTrue(player.Move(Vector2Int.up));
                animation.AdvancePose(0, 0);
                Assert.That(Vector3.Distance(before, visual.position), Is.LessThan(.0001f));
                animation.AdvancePose(.3f, 0);
                Assert.That(root.transform.position.y, Is.EqualTo(1.04f).Within(.0001f));
                Assert.That(visual.Find("Leg 0").GetComponent<MeshFilter>().sharedMesh.bounds.min.y + visual.Find("Leg 0").position.y, Is.EqualTo(.48f).Within(.0001f));
                player.Advance(.5);
                animation.AdvancePose(0, 0);
                Assert.That(player.LogicalX, Is.EqualTo(.4).Within(.0001));
                Assert.That(visual.localPosition.magnitude, Is.LessThan(.0001f));
                Assert.IsTrue(player.Move(Vector2Int.up));
                Assert.IsTrue(player.Move(Vector2Int.up));
                Assert.That(root.transform.position.y, Is.EqualTo(.65f).Within(.0001f));
                player.ResetPosition();
                Assert.AreEqual(Vector2Int.zero, player.Cell);
                Assert.AreEqual(Vector3.zero, visual.localPosition);
            }
            finally
            {
                foreach (MeshFilter filter in root.GetComponentsInChildren<MeshFilter>()) Object.DestroyImmediate(filter.sharedMesh);
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void InactiveTrainViewReactivatesAcrossPassingRestAndReset()
        {
            var root = new GameObject("Train adapter test");
            var lanes = new LaneSimulation();
            var player = new BoardPlayer();
            var view = root.AddComponent<LaneObjectView>();
            int trainIndex = 0;
            while (lanes.Objects[trainIndex].Kind != MovingKind.Train) trainIndex++;
            view.Configure(trainIndex);
            try
            {
                view.Sync(lanes);
                Assert.IsFalse(root.activeSelf);
                player.Advance(lanes, 1.1);
                view.Sync(lanes);
                Assert.IsTrue(root.activeSelf);
                Assert.That(root.transform.localPosition.x, Is.EqualTo((float)lanes.Objects[trainIndex].X));
                player.Advance(lanes, 1.4);
                view.Sync(lanes);
                Assert.IsFalse(root.activeSelf);
                lanes.Reset();
                view.Sync(lanes);
                Assert.IsFalse(root.activeSelf);
                player.Advance(lanes, 1.1);
                view.Sync(lanes);
                Assert.IsTrue(root.activeSelf);
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void TrafficGeometryMatchesCoreCollisionLengths()
        {
            var lanes = new LaneSimulation();
            for (int i = 0; i < lanes.Objects.Count; i++)
            {
                LaneObject body = lanes.Objects[i];
                Mesh mesh = CrossingMeshFactory.Moving(body, i);
                try
                {
                    double endInset = .04;
                    // Four train cars have visible coupler gaps and a .06 end inset.
                    if (body.Kind == MovingKind.Train) endInset = .13;
                    Assert.That(mesh.bounds.size.x, Is.EqualTo(body.Length).Within(endInset));
                    if (body.Kind == MovingKind.Log) Assert.That(mesh.bounds.max.y, Is.EqualTo(.4825f).Within(.001f));
                }
                finally { Object.DestroyImmediate(mesh); }
            }
        }
    }
}
