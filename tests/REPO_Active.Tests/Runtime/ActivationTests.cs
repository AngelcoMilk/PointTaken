using NUnit.Framework;
using REPO_Active.Domain;
using REPO_Active.Runtime;
using UnityEngine;
using UnityEngine.AI;
using State = ExtractionPoint.State;

namespace REPO_Active.Tests.Runtime
{
    [TestFixture, NonParallelizable]
    internal sealed class ActivationTests
    {
        private ExtractionRuntime _runtime = null!;
        private static RoundDirector Round => RoundDirector.instance;
        private static GameDirector Game => GameDirector.instance;
        private static PlayerAvatar Local => PlayerAvatar.instance;

        [SetUp]
        public void SetUp()
        {
            _runtime = new ExtractionRuntime();
            NavMesh.Reset();
            RunManager.instance = new RunManager();
            MenuManager.instance = new MenuManager();
            LevelGenerator.Instance = new LevelGenerator();
            RoundDirector.instance = new RoundDirector();
            GameDirector.instance = new GameDirector();
            PlayerAvatar.instance = new PlayerAvatar { spawnPosition = new Vector3(0) };
            Game.PlayerList.Add(Local);
            SemiFunc.InLevel = true;
            SemiFunc.Host = true;
            SemiFunc.InChat = false;
            Time.timeScale = 1;
        }

        private static ExtractionPoint Add(int id, float x)
        {
            var point = new ExtractionPoint();
            point.transform.position = new Vector3(x);
            Round.extractionPointList.Add(new GameObject(id, point));
            return point;
        }

        private ActivationDecision Press(double now, bool all = true) => _runtime.Tick(now, true, false, all);
        private ActivationDecision Auto(double now, bool all = true) => _runtime.Tick(now, false, true, all);

        [Test]
        public void PlansAgainFromTheCurrentPlayerWhileKeepingTheClosestForLast()
        {
            var home = Add(1, 1);
            var near = Add(2, 2);
            var right = Add(3, 3);
            var left = Add(4, -4);
            Press(0);
            Assert.That(left.Clicks, Is.EqualTo(1));
            int calls = NavMesh.Calls;
            left.currentState = State.Active;
            Press(3);
            Assert.That(NavMesh.Calls, Is.EqualTo(calls));
            left.currentState = State.Complete;
            Local.transform.position = new Vector3(4);
            Press(4);
            Assert.That(right.Clicks, Is.EqualTo(1));
            Assert.That(NavMesh.Calls, Is.GreaterThan(calls));
            right.currentState = State.Complete;
            Press(5);
            Assert.That(near.Clicks, Is.EqualTo(1));
            near.currentState = State.Complete;
            Press(6);
            Assert.That(home.Clicks, Is.EqualTo(1));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ExternalCompletionsUsePlayerPositionRegardlessOfRegistryOrder(bool reorder)
        {
            var a = Add(1, 1);
            var b = Add(2, 2);
            var home = Add(3, 3);
            var left = Add(4, -10);
            var right = Add(5, 9);
            var external = Add(6, 30);
            Press(0);
            int rightBefore = right.Clicks;
            int leftBefore = left.Clicks;
            a.currentState = State.Complete;
            b.currentState = State.Complete;
            external.currentState = State.Active;
            Press(1);
            external.currentState = State.Complete;
            Local.transform.position = new Vector3(-11);
            if (reorder) Round.extractionPointList.Reverse();
            Press(2);
            Assert.That(left.Clicks, Is.EqualTo(leftBefore + 1));
            Assert.That(right.Clicks, Is.EqualTo(rightBefore));
            left.currentState = State.Complete;
            Press(3);
            Assert.That(right.Clicks, Is.EqualTo(rightBefore + 1));
            Assert.That(home.Clicks, Is.Zero);
            right.currentState = State.Complete;
            Press(4);
            Assert.That(home.Clicks, Is.EqualTo(1));
        }

        [Test]
        public void AnUnconfirmedAttemptReplansAfterPlayerMoves()
        {
            var home = Add(1, 1);
            var west = Add(2, -12);
            var east = Add(3, 12);
            Local.transform.position = new Vector3(-10);
            Auto(0);
            Auto(30);
            Assert.That(west.Clicks, Is.EqualTo(1));
            Local.transform.position = new Vector3(10);
            Auto(31);
            Assert.That(east.Clicks, Is.Zero);
            Auto(32.1);
            Assert.That(east.Clicks, Is.EqualTo(1));
            Assert.That(home.Clicks, Is.Zero);
        }

        [TestCase(State.None)]
        [TestCase(State.Active)]
        [TestCase(State.Warning)]
        [TestCase(State.Cancel)]
        [TestCase(State.Success)]
        [TestCase(State.Surplus)]
        [TestCase(State.TaxReturn)]
        [TestCase(State.Extracting)]
        [TestCase((State)200)]
        public void EveryInProgressOrUnknownStateBlocksEvenWhenUndiscovered(State state)
        {
            var next = Add(1, 2);
            var hidden = Add(2, 50);
            hidden.currentState = state;
            Press(1, false);
            Assert.That(next.Clicks, Is.Zero);
            Assert.That(NavMesh.Calls, Is.Zero);
            hidden.currentState = State.Complete;
            Press(2, false);
            Assert.That(next.Clicks, Is.EqualTo(1));
        }

        [Test]
        public void ActivationWaitsForDirectorAndPointLocksAndBothTransitionFields()
        {
            var point = Add(1, 1);
            Round.extractionPointActive = true;
            Press(1);
            Round.extractionPointActive = false;
            point.isLocked = true;
            Press(2);
            point.isLocked = false;
            point.stateSetTo = State.Active;
            Press(3);
            point.stateSetTo = State.None;
            point.settingState = true;
            Press(4);
            point.settingState = false;
            Round.allExtractionPointsCompleted = true;
            Press(5);
            Assert.That(point.Clicks, Is.Zero);
            Round.allExtractionPointsCompleted = false;
            Press(6);
            Assert.That(point.Clicks, Is.EqualTo(1));
        }

        [Test]
        public void ManualAndAutomaticShareOnePendingRequestAndOnlyRetryWhenAllowed()
        {
            var point = Add(1, 1);
            Auto(0);
            Auto(29.7);
            Assert.That(point.Clicks, Is.Zero);
            Assert.That(Auto(30), Is.EqualTo(ActivationDecision.Request));
            Assert.That(_runtime.Tick(30.05, true, true, true), Is.EqualTo(ActivationDecision.Pending));
            Auto(31.9);
            Assert.That(point.Clicks, Is.EqualTo(1));
            Auto(32.2);
            Assert.That(Auto(37), Is.EqualTo(ActivationDecision.Unconfirmed));
            Assert.That(Auto(100), Is.EqualTo(ActivationDecision.None));
            Assert.That(point.Clicks, Is.EqualTo(2));
            _runtime.Tick(101, true, true, true);
            Assert.That(point.Clicks, Is.EqualTo(3));
        }

        [Test]
        public void ManualReportsWhyNoRequestWasSent()
        {
            var point = Add(1, 60);
            Assert.That(Press(1, false), Is.EqualTo(ActivationDecision.WaitingForDiscovery));
            point.isLocked = true;
            Assert.That(Press(2), Is.EqualTo(ActivationDecision.Busy));
            point.isLocked = false;
            NavMesh.Status = NavMeshPathStatus.PathInvalid;
            Assert.That(Press(3), Is.EqualTo(ActivationDecision.NoPath));
            NavMesh.Status = NavMeshPathStatus.PathComplete;
            Assert.That(Press(3.1), Is.EqualTo(ActivationDecision.Request));
            Assert.That(Press(3.2), Is.EqualTo(ActivationDecision.Pending));
            Assert.That(point.Clicks, Is.EqualTo(1));
        }

        [Test]
        public void AutomaticContinuesOnlyAfterCompleteUnlockAndDelay()
        {
            var a = Add(1, 2);
            var b = Add(2, 1);
            Auto(0);
            Auto(31);
            Assert.That(a.Clicks, Is.EqualTo(1));
            a.currentState = State.Success;
            Auto(40);
            a.currentState = State.Complete;
            b.isLocked = true;
            Auto(41);
            b.isLocked = false;
            Auto(42);
            Auto(42.25);
            Assert.That(b.Clicks, Is.Zero);
            Auto(42.5);
            Assert.That(b.Clicks, Is.EqualTo(1));
        }

        [Test]
        public void AutomaticWakesOnMovementAndModeChangesWithoutAnotherGameEvent()
        {
            var point = Add(1, 40);
            Auto(0, false);
            Auto(31, false);
            Local.transform.position = new Vector3(19);
            Auto(32, false);
            Assert.That(point.Clicks, Is.Zero);
            Local.transform.position = new Vector3(20);
            Auto(32.25, false);
            Assert.That(point.Clicks, Is.EqualTo(1));
            _runtime.Tick(35, false, false, false);
            Assert.That(point.Clicks, Is.EqualTo(1));
            Auto(36, false);
            Assert.That(point.Clicks, Is.EqualTo(2));
        }

        [Test]
        public void NoRouteQueriesBeforeDiscoveryEvenAfterManyAutomaticTicks()
        {
            var point = Add(1, 80);
            for (int i = 0; i < 1000; i++)
            {
                Auto(i * 0.25, false);
            }
            Assert.That(NavMesh.Calls, Is.Zero);
            Assert.That(point.Clicks, Is.Zero);
            Local.transform.position = new Vector3(80);
            Auto(250, false);
            Assert.That(point.Clicks, Is.EqualTo(1));
        }

        [Test]
        public void AutoRetriesTemporaryNavMeshFailureWithoutClickingOrPollingEveryFrame()
        {
            var point = Add(1, 4);
            NavMesh.Status = NavMeshPathStatus.PathPartial;
            Auto(0);
            Auto(30);
            Auto(31);
            Auto(32);
            Assert.That(NavMesh.Calls, Is.EqualTo(1));
            Assert.That(point.Clicks, Is.Zero);
            NavMesh.Status = NavMeshPathStatus.PathComplete;
            Auto(33);
            Assert.That(point.Clicks, Is.EqualTo(1));
        }

        [Test]
        public void ReplacingAnInactiveOrRemovedPointNeverClicksAStaleReference()
        {
            var a = Add(1, 1);
            var b = Add(2, 2);
            var c = Add(3, 3);
            _runtime.Tick(0, false, false, true);
            a.currentState = State.Complete;
            c.isActiveAndEnabled = false;
            Round.extractionPointList[1].activeInHierarchy = false;
            Press(1);
            Assert.That(c.Clicks + b.Clicks, Is.Zero);
            Round.extractionPointList[1].activeInHierarchy = true;
            Press(2);
            Assert.That(b.Clicks, Is.EqualTo(1));
        }

        [Test]
        public void PressRefreshesAllHostPositionsEvenBeforeTheNextSample()
        {
            var remote = new PlayerAvatar { isDisabled = true };
            remote.transform.position = new Vector3(40);
            Game.PlayerList.Add(remote);
            var point = Add(1, 40);
            Press(0, false);
            remote.isDisabled = false;
            remote.transform.position = new Vector3(5);
            Press(0.01, false);
            Assert.That(point.Clicks, Is.Zero);
            remote.transform.position = new Vector3(40);
            Press(0.02, false);
            Assert.That(point.Clicks, Is.EqualTo(1));
        }

        [Test]
        public void ClientDiscoversOnlyLocallyAndCanStillRequestNativeActivation()
        {
            SemiFunc.Host = false;
            var other = new PlayerAvatar();
            other.transform.position = new Vector3(60);
            Game.PlayerList.Add(other);
            var point = Add(1, 60);
            Press(0, false);
            Assert.That(point.Clicks, Is.Zero);
            Local.transform.position = new Vector3(50);
            _runtime.Tick(1, false, false, false);
            Local.transform.position = new Vector3(0);
            Press(2, false);
            Assert.That(point.Clicks, Is.EqualTo(1));
        }

        [Test]
        public void ChangingFromRevealAllDoesNotCountEveryPointAsExplored()
        {
            var p = Add(1, 80);
            _runtime.Tick(0, false, false, true);
            Press(1, false);
            Assert.That(p.Clicks, Is.Zero);
            Press(2, true);
            Assert.That(p.Clicks, Is.EqualTo(1));
        }

        [Test]
        public void DiscoveryDuringExtractionInvalidatesTheOldSuffix()
        {
            var first = Add(1, 2);
            var tail = Add(2, 1);
            var remote = Add(3, 60);
            Press(0, false);
            Assert.That(first.Clicks, Is.EqualTo(1));
            first.currentState = State.Active;
            Local.transform.position = new Vector3(60);
            _runtime.Tick(1, false, false, false);
            Local.transform.position = new Vector3(0);
            first.currentState = State.Complete;
            Press(2, false);
            Assert.That(remote.Clicks, Is.EqualTo(1));
            Assert.That(tail.Clicks, Is.Zero);
            remote.currentState = State.Complete;
            Press(3, false);
            Assert.That(tail.Clicks, Is.EqualTo(1));
        }

        [Test]
        public void ChangingRoundsClearsDiscoveryPendingRequestsAndTheAutomaticClock()
        {
            var old = Add(1, 3);
            Press(10, false);
            Assert.That(old.Clicks, Is.EqualTo(1));
            RoundDirector.instance = new RoundDirector();
            LevelGenerator.Instance = new LevelGenerator();
            var current = Add(1, 50);
            Press(10.1, false);
            Assert.That(current.Clicks, Is.Zero);
            Auto(39, true);
            Assert.That(current.Clicks, Is.Zero);
            Auto(41, true);
            Assert.That(current.Clicks, Is.EqualTo(1));
        }

        [Test]
        public void ManualInputIsIgnoredDuringLoadingChatPauseAndNonGameplayScenes()
        {
            var point = Add(1, 1);
            LevelGenerator.Instance.Generated = false;
            Press(1);
            LevelGenerator.Instance.Generated = true;
            SemiFunc.InLevel = false;
            Press(2);
            SemiFunc.InLevel = true;
            Game.currentState = GameDirector.gameState.Start;
            Press(3);
            Game.currentState = GameDirector.gameState.Main;
            SemiFunc.InChat = true;
            Press(4);
            SemiFunc.InChat = false;
            MenuManager.instance.Paused = true;
            Press(5);
            MenuManager.instance.Paused = false;
            Time.timeScale = 0;
            Press(6);
            Assert.That(point.Clicks, Is.Zero);
            Time.timeScale = 1;
            Press(7);
            Assert.That(point.Clicks, Is.EqualTo(1));
        }

        [Test]
        public void SpawnIsIndependentOfCurrentPositionAndCanBeTheWorldOrigin()
        {
            Local.transform.position = new Vector3(60);
            var home = Add(1, 2);
            var nearby = Add(2, 61);
            Press(1);
            Assert.That(home.Clicks, Is.Zero);
            Assert.That(nearby.Clicks, Is.EqualTo(1));
        }

        [Test]
        public void MissingOrDisabledPlayerWaitsUntilALivePositionIsAvailable()
        {
            Local.spawned = false;
            var a = Add(1, 2);
            var b = Add(2, 44);
            Press(0);
            Assert.That(a.Clicks + b.Clicks, Is.Zero);
            LevelGenerator.Instance.LevelPathTruck = new LevelPoint();
            LevelGenerator.Instance.LevelPathTruck.transform.position = new Vector3(45);
            Press(1);
            Assert.That(a.Clicks + b.Clicks, Is.Zero);
            Local.spawned = true;
            Local.isDisabled = true;
            Press(2);
            Assert.That(a.Clicks + b.Clicks, Is.Zero);
            Local.isDisabled = false;
            Press(3);
            Assert.That(b.Clicks, Is.EqualTo(1));
        }

        [Test]
        public void DestroyedAndDuplicateRegistrationsDoNotLeakPriorDiscoveryToReusedIds()
        {
            var first = Add(1, 2);
            Round.extractionPointList.Add(Round.extractionPointList[0]);
            _runtime.Tick(0, false, false, false);
            first.Destroyed = true;
            Round.extractionPointList.Clear();
            var replacement = Add(1, 90);
            Press(1, false);
            Assert.That(replacement.Clicks, Is.Zero);
            Local.transform.position = new Vector3(90);
            Press(2, false);
            Assert.That(replacement.Clicks, Is.EqualTo(1));
        }

        [Test]
        public void MovingAndRemovingPointsRebuildsThePlan()
        {
            var first = Add(1, 1);
            var tail = Add(2, 2);
            var middle = Add(3, 20);
            _runtime.Tick(0, false, false, true);
            first.currentState = State.Complete;
            middle.transform.position = new Vector3(1.5f);
            Press(1);
            Assert.That(tail.Clicks, Is.EqualTo(1));
            Assert.That(middle.Clicks, Is.Zero);
            Round.extractionPointList.RemoveAt(1);
            Press(4);
            Assert.That(middle.Clicks, Is.EqualTo(1));
        }
    }
}
