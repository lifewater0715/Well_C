using NUnit.Framework;
using UnityEngine;
using WellC.Unity;
using WellC.Unity.Visuals;

namespace WellC.Tests
{
    public sealed class WorkerAnimationTests
    {
        private GameObject root;
        private GridPlayer player;
        private WorkerAnimation animation;
        private Transform visual;

        [SetUp]
        public void CreateRig()
        {
            root = new GameObject("Animation test logical root");
            player = root.AddComponent<GridPlayer>();
            animation = WorkerRigFactory.Create(root.transform, null);
            visual = root.transform.GetChild(0);
            player.ResetPosition();
        }

        [TearDown]
        public void DestroyRig()
        {
            foreach (MeshFilter filter in root.GetComponentsInChildren<MeshFilter>())
                Object.DestroyImmediate(filter.sharedMesh);
            Object.DestroyImmediate(root);
        }

        [Test]
        public void IdleAndHitAnimateOnlyVisualAndHitReturnsToRest()
        {
            Vector3 logicalPosition = root.transform.position;
            animation.AdvancePose(.01f, .4f);
            Assert.Greater(Mathf.Abs(visual.localPosition.y), .001f);
            Assert.Greater(Quaternion.Angle(visual.Find("Head").localRotation, Quaternion.identity), .1f);
            player.ShowHit();
            animation.AdvancePose(.08f, 0);
            Assert.Greater(Mathf.Abs(visual.localPosition.z), .01f);
            Assert.Less(visual.localScale.y, .99f);
            Assert.AreEqual(logicalPosition, root.transform.position);
            Assert.AreEqual(Vector3.one, root.transform.localScale);
            Assert.AreEqual(Vector2Int.zero, player.Cell);
            animation.AdvancePose(.5f, 0);
            Assert.Less(visual.localPosition.magnitude, .00001f);
            Assert.Less(Vector3.Distance(Vector3.one, visual.localScale), .00001f);
            Assert.Less(Quaternion.Angle(Quaternion.identity, visual.localRotation), .001f);
        }

        [Test]
        public void MovementCommitsGridImmediatelyWhileVisualHopsAndSettles()
        {
            Assert.IsTrue(player.Move(Vector2Int.up));
            Vector3 destination = new Vector3(0, .65f, 1);
            Assert.AreEqual(Vector2Int.up, player.Cell);
            Assert.AreEqual(destination, root.transform.position);
            animation.AdvancePose(.055f, 0);
            Assert.That(visual.localPosition.z, Is.InRange(-1f, -.01f));
            Assert.Greater(visual.localPosition.y, .05f);
            Assert.Greater(Quaternion.Angle(Quaternion.identity, visual.Find("Arm 0").localRotation), 10);
            Assert.Greater(Quaternion.Angle(Quaternion.identity, visual.Find("Leg 0").localRotation), 10);
            Assert.AreEqual(destination, root.transform.position);
            animation.AdvancePose(.3f, 0);
            Assert.Less(visual.localPosition.magnitude, .00001f);
            Assert.Less(Quaternion.Angle(Quaternion.identity, visual.Find("Leg 0").localRotation), .001f);
        }

        [Test]
        public void RepeatedMovesPreserveContinuityRejectedBoundsDoNotDriftAndResetClearsPose()
        {
            Assert.IsTrue(player.Move(Vector2Int.right));
            animation.AdvancePose(.04f, 0);
            Vector3 visiblePosition = visual.position;
            Assert.IsTrue(player.Move(Vector2Int.right));
            animation.AdvancePose(0, 0);
            Assert.AreEqual(visiblePosition.x, visual.position.x, .00001f);
            Assert.AreEqual(visiblePosition.z, visual.position.z, .00001f);
            for (int i = 0; i < 3; i++) Assert.IsTrue(player.Move(Vector2Int.right));
            animation.AdvancePose(.04f, 0);
            Vector3 offset = visual.localPosition;
            Assert.IsFalse(player.Move(Vector2Int.right));
            Assert.AreEqual(offset, visual.localPosition);
            Assert.AreEqual(new Vector2Int(5, 0), player.Cell);
            animation.AdvancePose(.3f, 0);
            Assert.Less(visual.localPosition.magnitude, .00001f);
            player.ShowHit();
            player.ShowProtection(true);
            animation.AdvancePose(.08f, .1f);
            player.ResetPosition();
            Assert.AreEqual(Vector2Int.zero, player.Cell);
            Assert.AreEqual(new Vector3(0, .65f, 0), root.transform.position);
            Assert.AreEqual(Vector3.zero, visual.localPosition);
            Assert.AreEqual(Vector3.one, visual.localScale);
            foreach (Transform part in visual)
                Assert.Less(Quaternion.Angle(Quaternion.identity, part.localRotation), .001f);
            animation.AdvancePose(.5f, 0);
            Assert.Less(visual.localPosition.magnitude, .00001f);
            Assert.Less(Vector3.Distance(Vector3.one, visual.localScale), .00001f);
        }
    }
}
