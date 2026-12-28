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
            InputManager.instance = new InputManager();
            LevelGenerator.Instance = new LevelGenerator();
            // Most scenarios exercise the remaining route after the game's first delivery.
            RoundDirector.instance = new RoundDirector { extractionPointsCompleted = 1 };
            GameDirector.instance = new GameDirector();
            PlayerAvatar.instance = new PlayerAvatar { spawnPosition = new Vector3(0) };
            Game.PlayerList.Add(Local);
            SemiFunc.InLevel = true;
            SemiFunc.Host = true;
            SemiFunc.InChat = false;
            Input.Down = KeyCode.None;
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
            Assert.That(west.Clicks, Is.EqualTo(1));
            Local.transform.position = new Vector3(10);
            Auto(1);
            Assert.That(east.Clicks, Is.Zero);
            Auto(2.1);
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
            Assert.That(Auto(0), Is.EqualTo(ActivationDecision.Request));
            Assert.That(_runtime.Tick(.05, true, true, true), Is.EqualTo(ActivationDecision.Pending));
            Assert.That(Auto(1.9), Is.EqualTo(ActivationDecision.Pending));
            Assert.That(point.Clicks, Is.EqualTo(1));
            Assert.That(Auto(2.2), Is.EqualTo(ActivationDecision.Request));
            Assert.That(Auto(7), Is.EqualTo(ActivationDecision.Unconfirmed));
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
            Assert.That(a.Clicks, Is.EqualTo(1));
            a.currentState = State.Success;
            Auto(1);
            a.currentState = State.Complete;
            b.isLocked = true;
            Auto(2);
            b.isLocked = false;
            Auto(3);
            Auto(3.25);
            Assert.That(b.Clicks, Is.Zero);
            Auto(3.5);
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
            Assert.That(Auto(0), Is.EqualTo(ActivationDecision.NoPath));
            Auto(1);
            Auto(2);
            Assert.That(NavMesh.Calls, Is.EqualTo(1));
            Assert.That(point.Clicks, Is.Zero);
            NavMesh.Status = NavMeshPathStatus.PathComplete;
            Auto(3);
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
        public void ClassicClientWaitsForHostReplicationInsteadOfRacingAfterUnlock()
        {
            SemiFunc.Host = false;
            var entrance = Add(1, 2);
            var next = Add(2, 80);
            entrance.currentState = State.Active;
            Round.extractionPointActive = true;
            Auto(0);
            entrance.currentState = State.Complete;
            Round.extractionPointActive = false;
            Auto(.25);
            Auto(.70);
            Auto(.95);
            Assert.That(next.Clicks, Is.Zero, "The host may already have activated this station.");
            Round.extractionPointActive = true;
            next.currentState = State.Active;
            Auto(1.21);
            Auto(3);
            Assert.That(next.Clicks, Is.Zero);
        }

        [Test]
        public void ClassicClientCanTakeOverAnIdleStationOrUseTheHotkeyImmediately()
        {
            SemiFunc.Host = false;
            var next = Add(1, 80);
            Auto(0);
            Assert.That(Auto(.7), Is.EqualTo(ActivationDecision.None));
            Assert.That(next.Clicks, Is.Zero);
            Assert.That(Auto(1.05), Is.EqualTo(ActivationDecision.Request));
            Assert.That(next.Clicks, Is.EqualTo(1));
            next.currentState = State.Active;
            Auto(1.3);
            var last = Add(2, 2);
            next.currentState = State.Complete;
            Auto(1.55);
            Assert.That(_runtime.Tick(1.6, true, true, true), Is.EqualTo(ActivationDecision.Request));
            Assert.That(last.Clicks, Is.EqualTo(1));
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
        public void TurningOffFullMapKeepsOnlyStationsActuallyVisitedByTheTeam()
        {
            var home = Add(1, 5);
            var explored = Add(2, 65);
            var unseen = Add(3, 120);
            var teammate = new PlayerAvatar();
            teammate.transform.position = new Vector3(62);
            Game.PlayerList.Add(teammate);
            _runtime.Tick(0, false, false, true);
            teammate.Destroyed = true;
            Local.transform.position = new Vector3(185);
            Assert.That(Press(1, false), Is.EqualTo(ActivationDecision.Request));
            Assert.That(explored.Clicks, Is.EqualTo(1));
            Assert.That(home.Clicks + unseen.Clicks, Is.Zero);
            explored.currentState = State.Complete;
            Assert.That(Press(2, false), Is.EqualTo(ActivationDecision.WaitingForDiscovery));
            unseen.currentState = State.Complete;
            Assert.That(Press(3, false), Is.EqualTo(ActivationDecision.Request));
            Assert.That(home.Clicks, Is.EqualTo(1));
        }

        [Test]
        public void LocalPlayerCanDiscoverEvenIfOnlyOtherAvatarsAreRegistered()
        {
            Game.PlayerList.Clear();
            var teammate = new PlayerAvatar();
            teammate.transform.position = new Vector3(90);
            Game.PlayerList.Add(teammate);
            var point = Add(1, 18);
            Assert.That(Press(0, false), Is.EqualTo(ActivationDecision.Request));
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
        public void ChangingRoundsResetsDiscoveryPendingRequestsAndFirstStationProtection()
        {
            var old = Add(1, 3);
            Press(10, false);
            Assert.That(old.Clicks, Is.EqualTo(1));
            RoundDirector.instance = new RoundDirector();
            LevelGenerator.Instance = new LevelGenerator();
            var current = Add(1, 50);
            Assert.That(Press(10.1, false), Is.EqualTo(ActivationDecision.WaitingForFirstExtraction));
            Assert.That(current.Clicks, Is.Zero);
            Round.extractionPointsCompleted = 1;
            Assert.That(Auto(10.4, false), Is.EqualTo(ActivationDecision.WaitingForDiscovery));
            Assert.That(current.Clicks, Is.Zero);
            Assert.That(Auto(10.7, true), Is.EqualTo(ActivationDecision.Request));
            Assert.That(current.Clicks, Is.EqualTo(1));
        }

        [Test]
        public void OpeningChatOrAMenuOnTheSameFrameConsumesTheHotkey()
        {
            var point = Add(1, 2);
            InputManager.instance.Pressed = InputKey.Chat;
            Press(1);
            InputManager.instance.Pressed = InputKey.Menu;
            Press(2);
            Assert.That(point.Clicks, Is.Zero);
            InputManager.instance.Pressed = null;
            Press(3);
            Assert.That(point.Clicks, Is.EqualTo(1));
        }

        [Test]
        public void RecordingAHotkeyDoesNotCountAsUsingIt()
        {
            var key = new ActivationHotkey(KeyCode.F3);
            Input.Down = KeyCode.F3;
            Assert.That(key.Pressed(KeyCode.F3, 0), Is.True);
            Input.Down = KeyCode.G;
            Assert.That(key.Pressed(KeyCode.G, 1), Is.False);
            Assert.That(key.Pressed(KeyCode.G, 1.25), Is.False);
            Input.Down = KeyCode.None;
            Assert.That(key.Pressed(KeyCode.G, 1.5), Is.False);
            Input.Down = KeyCode.F3;
            Assert.That(key.Pressed(KeyCode.G, 2), Is.False);
            Input.Down = KeyCode.G;
            Assert.That(key.Pressed(KeyCode.G, 3), Is.True);
            Assert.That(key.Pressed(KeyCode.None, 4), Is.False);
            Input.Down = KeyCode.None;
            Assert.That(key.Pressed(KeyCode.None, 5), Is.False);
        }

        [TestCase(MenuPage.PageState.Opening)]
        [TestCase(MenuPage.PageState.Activating)]
        [TestCase(MenuPage.PageState.Active)]
        [TestCase(MenuPage.PageState.Closing)]
        public void NoRequestWhileEditingSettingsInALiveMultiplayerRound(MenuPage.PageState state)
        {
            var point = Add(1, 3);
            var pages = MenuManager.instance.allPages;
            pages.Add(new MenuPage { Destroyed = true });
            var settings = new MenuPage { currentPageState = state };
            pages.Add(settings);
            pages.Add(new MenuPage());
            Assert.That(Auto(30), Is.EqualTo(ActivationDecision.MenuOpen));
            Assert.That(_runtime.Tick(31, true, true, true), Is.EqualTo(ActivationDecision.MenuOpen));
            pages.RemoveAt(2);
            Assert.That(Auto(32), Is.EqualTo(ActivationDecision.MenuOpen));
            Assert.That(point.Clicks, Is.Zero);
            settings.currentPageState = MenuPage.PageState.Closed;
            Assert.That(Auto(33), Is.EqualTo(ActivationDecision.Request));
            Assert.That(point.Clicks, Is.EqualTo(1));
        }

        [Test]
        public void HostRecordsTeammateDiscoveryWhileEditingAndStillWaitsForConfirmation()
        {
            var point = Add(1, 80);
            var teammate = new PlayerAvatar();
            Game.PlayerList.Add(teammate);
            Assert.That(Auto(30, false), Is.EqualTo(ActivationDecision.WaitingForDiscovery));
            MenuManager.instance.allPages.Add(new MenuPage());
            teammate.transform.position = new Vector3(80);
            Auto(31, false);
            teammate.transform.position = new Vector3(0);
            Auto(32, false);
            Assert.That(point.Clicks, Is.Zero);
            MenuManager.instance.allPages.Clear();
            Assert.That(Auto(33, false), Is.EqualTo(ActivationDecision.Request));
            MenuManager.instance.allPages.Add(new MenuPage());
            Auto(33.5, false);
            MenuManager.instance.allPages.Clear();
            Assert.That(Press(34, false), Is.EqualTo(ActivationDecision.Pending));
            Assert.That(point.Clicks, Is.EqualTo(1));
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
            MenuManager.instance.allPages.Add(new MenuPage());
            Press(5);
            MenuManager.instance.allPages.Clear();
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
