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
            RoundDirector.instance = new RoundDirector();
            LevelGenerator.Instance = new LevelGenerator();
            GameDirector.instance = new GameDirector();
            RunManager.instance = new RunManager();
            ValuableDirector.instance = new ValuableDirector();
            MenuManager.instance = new MenuManager();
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

        [Test]
        public void TwoCartsShareTheGoalAndTheAdaptiveGateDoesNotRetryBlindly()
        {
            var cart = Cart(6000);
            var mini = Cart(5500, true);
            Move(-22, cart, mini);
            Auto(0);
            Auto(30);
            Move(-25, cart, mini);
            Auto(31);
            Move(-28, cart, mini);
            for (int i=0;i<=4;i++) Auto(32+i*.5);
            Assert.That(_west.Clicks, Is.Zero);
            Assert.That(Auto(34.5), Is.EqualTo(ActivationDecision.Request));
            Assert.That(_west.Clicks, Is.EqualTo(1));
            Assert.That(Auto(37), Is.EqualTo(ActivationDecision.Unconfirmed));
            Auto(40);
            Assert.That(_west.Clicks, Is.EqualTo(1));
            Assert.That(_home.Clicks+_east.Clicks, Is.Zero);
        }

        [Test]
        public void ReleasedHandLoadOpensImmediately()
        {
            var item = Item(11000, -27);
            Move(-27);
            item.physGrabObject.playerGrabbing.Add(new PhysGrabber { playerAvatar = Local });
            Auto(0);
            Auto(30);
            item.physGrabObject.playerGrabbing.Clear();
            Assert.That(Auto(31), Is.EqualTo(ActivationDecision.Request));
            Assert.That(_west.Clicks, Is.EqualTo(1));
        }

        [Test]
        public void ParkedVehicleDoesNotBlockAnotherCrewOrAutoClickAfterDeparture()
        {
            var vehicle = Cart(15000);
            Move(-25, vehicle);
            Auto(0);
            Auto(30);
            Move(-28, vehicle);
            Auto(31);
            vehicle.playerGrabbing.Clear();
            Move(20);
            for (int i=0;i<12;i++) Auto(32+i);
            Assert.That(_west.Clicks+_home.Clicks+_east.Clicks, Is.Zero);
        }

        [Test]
        public void ClassicNeverQueriesExperimentalObjectsOrInstallsAdaptiveNavigation()
        {
            var vehicle = Cart(12000);
            Move(-25, vehicle);
            _runtime.Tick(0, false, false, true);
            _runtime.Tick(5, false, false, true);
            Assert.That(NavMesh.Calls, Is.Zero);
            Auto(6);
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
            Auto(30);
            Move(28, vehicle);
            for (int i=0;i<12;i++) Auto(31+i);
            Assert.That(_east.Clicks, Is.Zero);
            Assert.That(_runtime.Tick(44, true, true, true, PlanningMode.Adaptive), Is.EqualTo(ActivationDecision.Request));
            Assert.That(_runtime.Tick(44.1, true, true, true), Is.EqualTo(ActivationDecision.Pending));
            Assert.That(_east.Clicks, Is.EqualTo(1));
        }

        [Test]
        public void MissingObservationPausesAutoButKeepsManualFallbackAndClassic()
        {
            ValuableDirector.instance = null!;
            Move(-25);
            Auto(0);
            Assert.That(Auto(31), Is.EqualTo(ActivationDecision.Unavailable));
            Assert.That(_west.Clicks+_home.Clicks+_east.Clicks, Is.Zero);
            Assert.That(_runtime.Tick(32,true,true,true,PlanningMode.Adaptive), Is.EqualTo(ActivationDecision.Request));
            Assert.That(_west.Clicks, Is.EqualTo(1));
            _west.currentState = ExtractionPoint.State.Complete;
            _runtime.Tick(34,false,true,true);
            Assert.That(_runtime.Tick(35,false,true,true), Is.EqualTo(ActivationDecision.Request));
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
            var session = new PlanningSession(warnings.Add, source);
            var map = new ExtractionMap(new Vector3(0));
            map.Refresh(Round,Game,new Vector3(-21),true);
            session.Sample(map, Round, Game, 0, false);
            session.Sample(map, Round, Game, 1, true);
            var snap = new PlanningSnapshot(map.Points,map);
            Assert.That(session.Plan(snap,new PlanningContext(2,false)).Action, Is.EqualTo(PlanningAction.Unavailable));
            Assert.That(session.Plan(snap,new PlanningContext(2,true)).Target, Is.EqualTo(2));
            Assert.That(source.Reads, Is.EqualTo(1));
            Assert.That(warnings, Has.Count.EqualTo(1));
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

        [Test]
        public void ShortageRequiresGlobalConfirmationAndNeverUsesHiddenLootForScoring()
        {
            var item = Item(12000, -15);
            item.discovered = false;
            Auto(0); Auto(30); Auto(38);
            Assert.That(_west.Clicks+_east.Clicks, Is.Zero);
            item.dollarValueCurrent = 4000;
            Auto(40); Auto(45);
            Assert.That(_west.Clicks+_east.Clicks, Is.Zero);
            Assert.That(Auto(46),Is.EqualTo(ActivationDecision.Request));
            Assert.That(_west.Clicks+_east.Clicks,Is.EqualTo(1));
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
            Auto(0);
            Auto(30);
            item.physGrabObject.playerGrabbing.Clear();
            Auto(31);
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
            Auto(0);
            _runtime.Tick(30, true, true, true, PlanningMode.Adaptive);
            Assert.That(_east.Clicks, Is.Zero);
            item.physGrabObject.playerGrabbing.Clear();
            Assert.That(Auto(31), Is.EqualTo(ActivationDecision.Request));
            Assert.That(_east.Clicks, Is.EqualTo(1));
        }
    }
}
