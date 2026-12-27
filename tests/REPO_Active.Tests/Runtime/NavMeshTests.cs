using System.Linq;
using NUnit.Framework;
using REPO_Active.Game;
using UnityEngine;
using UnityEngine.AI;

namespace REPO_Active.Tests.Runtime
{
    [TestFixture, NonParallelizable]
    internal sealed class NavMeshTests
    {
        private readonly Vector3 _a = new Vector3(0);
        private readonly Vector3 _b = new Vector3(4);
        private NavMeshDistances _paths = null!;

        [SetUp]
        public void SetUp()
        {
            NavMesh.Reset();
            _paths = new NavMeshDistances();
        }

        [Test]
        public void DistancesFollowCornersAndAreCachedPerDirection()
        {
            NavMesh.RequiredRadius = 8;
            NavMesh.Path = (from, to) => from.Equals(_a)
                ? new[] { from, new Vector3(0, 3), to }
                : new[] { from, to };
            Assert.That(_paths.Measure(_a, _b), Is.EqualTo(8));
            Assert.That(_paths.Measure(_a, _b), Is.EqualTo(8));
            Assert.That(_paths.Measure(_b, _a), Is.EqualTo(4));
            Assert.That(NavMesh.Calls, Is.EqualTo(2));
            _paths.Clear();
            Assert.That(_paths.Measure(_a, _b), Is.EqualTo(8));
            Assert.That(NavMesh.Calls, Is.EqualTo(3));
        }

        [Test]
        public void LongPathsAreNotTruncatedToTheScratchBuffer()
        {
            NavMesh.Path = (_, _) => Enumerable.Range(0, 100).Select(i => new Vector3(i)).ToArray();
            Assert.That(_paths.Measure(_a, new Vector3(99)), Is.EqualTo(99));
        }

        [Test]
        public void FailedSamplesPartialPathsAndInvalidCornersAreRetryable()
        {
            NavMesh.RequiredRadius = 12;
            Assert.That(_paths.Measure(_a, _b), Is.EqualTo(float.PositiveInfinity));
            Assert.That(NavMesh.Calls, Is.Zero);
            NavMesh.RequiredRadius = 0;
            NavMesh.Status = NavMeshPathStatus.PathPartial;
            Assert.That(_paths.Measure(_a, _b), Is.EqualTo(float.PositiveInfinity));
            NavMesh.Status = NavMeshPathStatus.PathInvalid;
            Assert.That(_paths.Measure(_a, _b), Is.EqualTo(float.PositiveInfinity));
            NavMesh.Status = NavMeshPathStatus.PathComplete;
            NavMesh.Path = (_, _) => System.Array.Empty<Vector3>();
            Assert.That(_paths.Measure(_a, _b), Is.EqualTo(float.PositiveInfinity));
            NavMesh.Path = (a, b) => new[] { a, new Vector3(float.NaN), b };
            Assert.That(_paths.Measure(_a, _b), Is.EqualTo(float.PositiveInfinity));
            NavMesh.Path = (a, b) => new[] { a, b };
            Assert.That(_paths.Measure(_a, _b), Is.EqualTo(4));
        }
    }
}
