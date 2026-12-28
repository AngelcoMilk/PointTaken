using System;
using System.Collections.Generic;
using NUnit.Framework;
using REPO_Active.Config;
using REPO_Active.Domain;
using REPO_Active.Domain.Adaptive;
using REPO_Active.Game;
using REPO_Active.Runtime;
using UnityEngine;
using UnityEngine.AI;

namespace REPO_Active.Tests.Runtime
{
    [TestFixture, NonParallelizable]
    internal sealed class AdaptiveRuntimeTests
    {
        private ExtractionRuntime _runtime = null!;
        private ExtractionPoint _home = null!, _west = null!, _east = null!;
        private static RoundDirector Round => RoundDirector.instance;
        private static PlayerAvatar Local => PlayerAvatar.instance;
        private static GameDirector Game => GameDirector.instance;

        [SetUp]
        public void Setup()
        {
            NavMesh.Reset();
            _runtime = new ExtractionRuntime(Assert.Fail);
            RoundDirector.instance = new RoundDirector { extractionPointsCompleted = 1 };
            LevelGenerator.Instance = new LevelGenerator();
            GameDirector.instance = new GameDirector();
            RunManager.instance = new RunManager();
            ValuableDirector.instance = new ValuableDirector();
            MenuManager.instance = new MenuManager();
            InputManager.instance = new InputManager();
            PlayerAvatar.instance = new PlayerAvatar();
            Game.PlayerList.Add(Local);
            SemiFunc.InLevel = SemiFunc.Host = true;
            SemiFunc.InChat = false;
            Time.timeScale = 1;
            _home = Add(1, 1);
            _west = Add(2, -30);
            _east = Add(3, 30);
        }

        private static ExtractionPoint Add(int id, float x)
        {
            var point = new ExtractionPoint();
            point.transform.position = new Vector3(x);
            Round.extractionPointList.Add(new GameObject(id, point));
            return point;
        }

        private static ValuableObject Item(float amount, float position)
        {
            var item = new ValuableObject { dollarValueCurrent = amount };
            item.transform.position = new Vector3(position);
            ValuableDirector.instance.valuableList.Add(item);
            return item;
        }

        private static PhysGrabObject Cart(float amount, bool small = false)
        {
            var vehicle = new PhysGrabObject { physGrabCart = new PhysGrabCart { isSmallCart = small } };
            vehicle.playerGrabbing.Add(new PhysGrabber { playerAvatar = Local });
            vehicle.physGrabCart.itemsInCart.Add(Item(amount, -25).physGrabObject);
            Round.physGrabObjects.Add(vehicle);
            return vehicle;
        }

        private static void Move(float x, params PhysGrabObject[] vehicles)
        {
            Local.transform.position = new Vector3(x);
            foreach (var body in vehicles)
            {
                body.transform.position = Local.transform.position;
                foreach (var load in body.physGrabCart.itemsInCart) load.transform.position = Local.transform.position;
            }
        }

        private ActivationDecision Auto(double now) => _runtime.Tick(now, false, true, true, PlanningMode.Adaptive);
        private void Observe(double now) => _runtime.Tick(now, false, false, true, PlanningMode.Adaptive);

        [TestCase(PlanningMode.Classic, false)]
        [TestCase(PlanningMode.Classic, true)]
        [TestCase(PlanningMode.Adaptive, false)]
        [TestCase(PlanningMode.Adaptive, true)]
        public void StaleMainMenuPagesNeverBlockTheSecondStation(PlanningMode mode, bool manual)
        {
            Round.extractionPointsCompleted = 0;
            var pages = MenuManager.instance.allPages;
            pages.Add(new MenuPage { Destroyed = true });
            pages.Add(null!);
            pages.Add(new MenuPage { currentPageState = MenuPage.PageState.Closed });
            pages.Add(new MenuPage { currentPageState = MenuPage.PageState.Inactive });
            pages.Add(new MenuPage { isActiveAndEnabled = false });
            Move(28);
            ActivationDecision Tick(double now, bool press = false) => _runtime.Tick(now, press, !manual, true, mode);
            Assert.That(Tick(0, manual), Is.EqualTo(ActivationDecision.WaitingForFirstExtraction));
            Round.extractionPointActive = true;
            _home.currentState = ExtractionPoint.State.Active;
            Assert.That(Tick(1), Is.EqualTo(ActivationDecision.Busy));
            Round.extractionPointActive = false;
            Round.extractionPointsCompleted = 1;
            _home.currentState = ExtractionPoint.State.Complete;
            Tick(2);
            Tick(2.25);
            Assert.That(_home.Clicks + _east.Clicks + _west.Clicks, Is.Zero);
            Assert.That(Tick(2.5, manual), Is.EqualTo(ActivationDecision.Request));
            Assert.That(_east.Clicks, Is.EqualTo(1));
            Assert.That(_west.Clicks + _home.Clicks, Is.Zero);
            Assert.That(pages.Count, Is.EqualTo(5), "The game owns the menu list.");
        }

        [TestCase(PlanningMode.Classic)]
        [TestCase(PlanningMode.Adaptive)]
        public void FirstStationBelongsToTheGameEvenAfterLongWaitOrRepeatedHotkeys(PlanningMode mode)
        {
            Round.extractionPointsCompleted = 0;
            Move(-29, Cart(18000));
            _runtime.Tick(0, false, true, true, mode);
            _home.isLocked = true;
            _runtime.Tick(2, true, true, true, mode);
            _home.isLocked = false;
            _home.stateSetTo = ExtractionPoint.State.Active;
            _runtime.Tick(5, false, true, true, mode);
            _home.stateSetTo = ExtractionPoint.State.None;
            Assert.That(_runtime.Tick(31, false, true, true, mode),
                Is.EqualTo(ActivationDecision.WaitingForFirstExtraction));
            _runtime.Tick(60, true, true, true, mode);
            Assert.That(_runtime.Tick(61, true, false, true, mode),
                Is.EqualTo(ActivationDecision.WaitingForFirstExtraction));
            Assert.That(NavMesh.Calls, Is.Zero);
            Assert.That(_home.Clicks + _east.Clicks + _west.Clicks, Is.Zero);

            Round.extractionPointActive = true;
            _home.currentState = ExtractionPoint.State.Active;
            _runtime.Tick(62, true, false, true, mode);
            _home.currentState = ExtractionPoint.State.Complete;
            Round.extractionPointActive = false;
            _runtime.Tick(64, false, false, true, mode);
            _runtime.Tick(65, false, false, true, mode);
            Assert.That(_home.Clicks + _east.Clicks + _west.Clicks, Is.Zero, "No queued hotkey");
            Assert.That(_runtime.Tick(66, true, false, true, mode), Is.EqualTo(ActivationDecision.Request));
            Assert.That(_west.Clicks, Is.EqualTo(1));
        }

        [TestCase(PlanningMode.Classic)]
        [TestCase(PlanningMode.Adaptive)]
        public void EarlyFirstDeliveryOpensTheNextStationAfterUnlockAndSavesTheClosestForLast(PlanningMode mode)
        {
            Round.extractionPointsCompleted = 0;
            var entrance = Add(4, .5f);
            Item(25000, 10);
            Move(-30);
            ActivationDecision Tick(double now) => _runtime.Tick(now, false, true, true, mode);
            Assert.That(Tick(0), Is.EqualTo(ActivationDecision.WaitingForFirstExtraction));
            Round.extractionPointActive = true;
            entrance.currentState = ExtractionPoint.State.Active;
            Assert.That(Tick(2), Is.EqualTo(ActivationDecision.Busy));
            entrance.currentState = ExtractionPoint.State.Success;
            Tick(9);
            entrance.currentState = ExtractionPoint.State.Surplus;
            Tick(10);
            entrance.currentState = ExtractionPoint.State.Complete;
            Tick(11);
            Round.extractionPointActive = false;
            Round.extractionPointsCompleted++;
            Tick(12);
            Tick(12.25);
            Assert.That(entrance.Clicks + _home.Clicks + _east.Clicks + _west.Clicks, Is.Zero);
            Assert.That(Tick(12.5), Is.EqualTo(ActivationDecision.Request));
            Assert.That(_west.Clicks, Is.EqualTo(1));
            Assert.That(Tick(13), Is.EqualTo(ActivationDecision.Pending));
            _west.currentState = ExtractionPoint.State.Complete;
            Tick(14);
            Assert.That(Tick(14.5), Is.EqualTo(ActivationDecision.Request));
            Assert.That(_east.Clicks, Is.EqualTo(1));
            Assert.That(_home.Clicks, Is.Zero);
            _east.currentState = ExtractionPoint.State.Complete;
            Tick(16);
            Assert.That(Tick(16.5), Is.EqualTo(ActivationDecision.Request));
            Assert.That(_home.Clicks, Is.EqualTo(1));
            Assert.That(entrance.Clicks, Is.Zero);
        }

        [TestCase(PlanningMode.Classic)]
        [TestCase(PlanningMode.Adaptive)]
        public void JoiningAfterATeammateFinishedTheFirstStationWorksAndNextLevelStartsFresh(PlanningMode mode)
        {
            Round.extractionPointsCompleted = 0;
            _west.currentState = ExtractionPoint.State.Complete;
            Assert.That(_runtime.Tick(0, false, true, true, mode), Is.EqualTo(ActivationDecision.Request));
            Assert.That(_east.Clicks, Is.EqualTo(1));
            Assert.That(_home.Clicks, Is.Zero);
            RoundDirector.instance = new RoundDirector();
            LevelGenerator.Instance = new LevelGenerator();
            var fresh = Add(1, 1);
            _runtime.Tick(33, true, true, true, mode);
            _runtime.Tick(80, false, true, true, mode);
            Assert.That(fresh.Clicks, Is.Zero);
        }

        [Test]
        public void APlanBetweenSamplesUsesTheLatestPositionWithoutWaiting()
        {
            Move(-28);
            Observe(0);
            Move(28);
            Assert.That(Auto(.25), Is.EqualTo(ActivationDecision.Request));
            Assert.That(_east.Clicks, Is.EqualTo(1));
        }

        [TestCase(PlanningMode.Classic)]
        [TestCase(PlanningMode.Adaptive)]
        public void AnIsolatedStationIsRetriedWithoutSpendingTheReturnStop(PlanningMode mode)
        {
            bool disconnected = true;
            NavMesh.Path = (a, b) => disconnected && (a.X == -30 || b.X == -30)
                ? Array.Empty<Vector3>() : new[] { a, b };
            ActivationDecision Tick(double now) => _runtime.Tick(now, false, true, true, mode);
            Assert.That(Tick(0), Is.EqualTo(ActivationDecision.Request));
            Assert.That(_east.Clicks, Is.EqualTo(1));
            _east.currentState = ExtractionPoint.State.Complete;
            Tick(1);
            Assert.That(Tick(1.5), Is.EqualTo(ActivationDecision.NoPath));
            Assert.That(_west.Clicks + _home.Clicks, Is.Zero);
            disconnected = false;
            Assert.That(Tick(4.6), Is.EqualTo(ActivationDecision.Request));
            Assert.That(_west.Clicks, Is.EqualTo(1));
            Assert.That(_home.Clicks, Is.Zero);
            _west.currentState = ExtractionPoint.State.Complete;
            Tick(6);
            Assert.That(Tick(6.5), Is.EqualTo(ActivationDecision.Request));
            Assert.That(_home.Clicks, Is.EqualTo(1));
        }

        [Test]
        public void MissingQuotaAndLargeMapsBothFallBackToClassicWithoutPausingAuto()
        {
            for (int id = 4; id <= 8; id++) Add(id, id * 10);
            Move(-29);
            Assert.That(Auto(0), Is.EqualTo(ActivationDecision.Request));
            Assert.That(_west.Clicks, Is.EqualTo(1));
            _west.currentState = ExtractionPoint.State.Complete;
            Round.extractionPointsFetched = false;
            Move(29);
            Auto(1);
            Assert.That(Auto(1.5), Is.EqualTo(ActivationDecision.Request));
            Assert.That(_east.Clicks, Is.EqualTo(1));
            Assert.That(_home.Clicks, Is.Zero);
        }

        [Test]
        public void TwoCartsEnRouteDoNotDelayActivationOrCauseDuplicateRequests()
        {
            var cart = Cart(6000);
            var mini = Cart(5500, true);
            Move(-22, cart, mini);
            Assert.That(Auto(0), Is.EqualTo(ActivationDecision.Request));
            Move(-25, cart, mini);
            Assert.That(Auto(1), Is.EqualTo(ActivationDecision.Pending));
            Move(-28, cart, mini);
            Assert.That(Auto(2), Is.EqualTo(ActivationDecision.Unconfirmed));
            Auto(40);
            Assert.That(_west.Clicks, Is.EqualTo(1));
            Assert.That(_home.Clicks+_east.Clicks, Is.Zero);
        }

        [Test]
        public void HandLoadDoesNotHaveToBeReleasedBeforeActivation()
        {
            var item = Item(11000, -27);
            Move(-27);
            item.physGrabObject.playerGrabbing.Add(new PhysGrabber { playerAvatar = Local });
            Assert.That(Auto(0), Is.EqualTo(ActivationDecision.Request));
            item.physGrabObject.playerGrabbing.Clear();
            Assert.That(Auto(1), Is.EqualTo(ActivationDecision.Pending));
            Assert.That(_west.Clicks, Is.EqualTo(1));
        }

        [Test]
        public void LeavingAFullCartBehindDoesNotBlockAShorterRoute()
        {
            var vehicle = Cart(15000);
            Move(-25, vehicle);
            Observe(0);
            Move(-28, vehicle);
            Observe(1);
            vehicle.playerGrabbing.Clear();
            Move(20);
            Assert.That(Auto(2), Is.EqualTo(ActivationDecision.Request));
            Assert.That(_east.Clicks, Is.EqualTo(1));
            Assert.That(_west.Clicks+_home.Clicks, Is.Zero);
        }

        [Test]
        public void ClassicNeverQueriesExperimentalObjectsOrInstallsAdaptiveNavigation()
        {
            var vehicle = Cart(12000);
            Move(-25, vehicle);
            _runtime.Tick(0, false, false, true);
            _runtime.Tick(5, false, false, true);
            Assert.That(NavMesh.Calls, Is.Zero);
            Observe(6);
            Assert.That(NavMesh.Calls, Is.Positive);
            int previous = NavMesh.Calls;
            _runtime.Tick(9, false, false, true);
            Assert.That(NavMesh.Calls, Is.EqualTo(previous));
        }

        [Test]
        public void NonHostCanRequestManuallyAndModeChangeKeepsThePendingRequest()
        {
            SemiFunc.Host = false;
            var vehicle = Cart(13000);
            Move(22, vehicle);
            Auto(0);
            Assert.That(Auto(30), Is.EqualTo(ActivationDecision.HostOnly));
            Move(28, vehicle);
            for (int i=0;i<12;i++) Auto(31+i);
            Assert.That(_east.Clicks, Is.Zero);
            Assert.That(_runtime.Tick(44, true, true, true, PlanningMode.Adaptive), Is.EqualTo(ActivationDecision.Request));
            Assert.That(_runtime.Tick(44.1, true, true, true), Is.EqualTo(ActivationDecision.Pending));
            Assert.That(_east.Clicks, Is.EqualTo(1));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void MissingObservationUsesClassicForAutomaticAndManualRequests(bool manual)
        {
            ValuableDirector.instance = null!;
            Move(-25);
            Assert.That(_runtime.Tick(0, manual, !manual, true, PlanningMode.Adaptive),
                Is.EqualTo(ActivationDecision.Request));
            Assert.That(_west.Clicks, Is.EqualTo(1));
            _west.currentState = ExtractionPoint.State.Complete;
            _runtime.Tick(1,false,true,true);
            Assert.That(_runtime.Tick(2,false,true,true), Is.EqualTo(ActivationDecision.Request));
            Assert.That(_east.Clicks, Is.EqualTo(1));
        }

        private sealed class MissingApi : IDeliverySource
        {
            public int Reads;
            public DeliveryFrame? Read(ExtractionMap map, RoundDirector round, GameDirector game, double now)
            {
                Reads++;
                throw new MissingFieldException("mock cart");
            }
        }

        [Test]
        public void OptionalBindingFailureIsLoggedOnceAndNeverDisablesClassic()
        {
            var warnings = new List<string>();
            var source = new MissingApi();
            var map = new ExtractionMap(new Vector3(0));
            var session = new PlanningSession(map, Round, Game, warnings.Add, source);
            map.Refresh(Round,Game,new Vector3(-21),true);
            session.Sample(0);
            session.Sample(1, force: true);
            var snap = new PlanningSnapshot(map.Points,map);
            Assert.That(session.Plan(snap,new PlanningContext(2,false)).Target, Is.EqualTo(2));
            Assert.That(session.Plan(snap,new PlanningContext(2,true)).Target, Is.EqualTo(2));
            Assert.That(source.Reads, Is.EqualTo(1));
            Assert.That(warnings, Has.Count.EqualTo(1));
        }

        [Test]
        public void StaleGrabbersDoNotHideCartCargoAndLivingHandsStillTakePrecedence()
        {
            var vehicle = Cart(8700, small:true);
            Move(-28, vehicle);
            var cargo = ValuableDirector.instance.valuableList[0];
            cargo.discovered = false;
            var hands = cargo.physGrabObject.playerGrabbing;
            hands.Add(null!);
            hands.Add(new PhysGrabber { Destroyed=true, playerAvatar=Local });
            hands.Add(new PhysGrabber { playerAvatar=new PlayerAvatar { isDisabled=true } });
            hands.Add(new PhysGrabber { playerAvatar=new PlayerAvatar { Destroyed=true } });
            var map = new ExtractionMap(Local.spawnPosition);
            map.Refresh(Round, Game, Local.transform.position, true);
            var collector = new DeliveryCollector();
            var frame = collector.Read(map, Round, Game, 1)!;
            Assert.That(frame.Loads, Has.Count.EqualTo(1));
            Assert.That(frame.Loads[0].Kind, Is.EqualTo(LoadKind.SmallCart));
            Assert.That(frame.Loads[0].Cart, Is.EqualTo(vehicle.GetInstanceID()));
            var teammate = new PlayerAvatar();
            Game.PlayerList.Add(teammate);
            hands.Add(new PhysGrabber { playerAvatar=teammate });
            var lifted = collector.Read(map, Round, Game, 1.2)!;
            Assert.That(lifted.Loads[0].Kind, Is.EqualTo(LoadKind.Carried));
            Assert.That(lifted.Loads[0].Handler, Is.EqualTo(teammate.GetInstanceID()));
        }

        [Test]
        public void CollectorFiltersSpentDeadAndHiddenObjectsButKeepsRealBagsAndHeads()
        {
            Item(5000, -20).committedToExtraction = true;
            Item(15000, 21).discovered = false;
            Item(12000, 15).physGrabObject.dead = true;
            var bag = Item(4000, -19);
            bag.IsBag = true;
            var dead = new PlayerAvatar { isDisabled=true,
                playerDeathHead = new PlayerDeathHead { triggered=true,physGrabObject=new PhysGrabObject() } };
            Game.PlayerList.Add(dead);
            var map = new ExtractionMap(new Vector3(0));
            map.Refresh(Round, Game, Local.transform.position, true);
            var frame = new DeliveryCollector().Read(map, Round, Game, 2)!;
            Assert.That(frame.Players, Has.Count.EqualTo(1));
            Assert.That(frame.Loads.ConvertAll(x=>x.Kind), Is.EquivalentTo(new[]{LoadKind.MoneyBag,LoadKind.Head}));
        }

        [TestCase(4000)]
        [TestCase(12000)]
        public void HiddenLootAndTotalSupplyDoNotControlActivation(int value)
        {
            var item = Item(value, -15);
            item.discovered = false;
            Move(25);
            Assert.That(Auto(0), Is.EqualTo(ActivationDecision.Request));
            Assert.That(_east.Clicks, Is.EqualTo(1));
        }

        [Test]
        public void MissingCartBindingDoesNotDisableHandDeliveries()
        {
            var messages = new List<string>();
            _runtime = new ExtractionRuntime(messages.Add);
            Round.physGrabObjects.Add(new PhysGrabObject { MissingCartApi = true });
            var item = Item(11000, -28);
            Move(-28);
            item.physGrabObject.playerGrabbing.Add(new PhysGrabber { playerAvatar = Local });
            Assert.That(Auto(0), Is.EqualTo(ActivationDecision.Request));
            item.physGrabObject.playerGrabbing.Clear();
            Auto(1);
            Assert.That(messages, Has.Count.EqualTo(1));
            Assert.That(_west.Clicks, Is.EqualTo(1));
        }

        [Test]
        public void DeadHostCanObserveSurvivingDeliveriesButCannotManuallyRedirectThem()
        {
            Local.isDisabled = true;
            var other = new PlayerAvatar();
            other.transform.position = new Vector3(28);
            Game.PlayerList.Add(other);
            var item = Item(12000, 28);
            item.physGrabObject.playerGrabbing.Add(new PhysGrabber { playerAvatar = other });
            Assert.That(_runtime.Tick(0, true, false, true, PlanningMode.Adaptive),
                Is.EqualTo(ActivationDecision.WaitingForPlayer));
            Assert.That(_east.Clicks, Is.Zero);
            Assert.That(Auto(1), Is.EqualTo(ActivationDecision.Request));
            Assert.That(_east.Clicks, Is.EqualTo(1));
        }
    }
}
