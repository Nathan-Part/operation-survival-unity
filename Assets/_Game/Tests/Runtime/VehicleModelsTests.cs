using NUnit.Framework;
using UnityEngine;

namespace Game.Runtime.Tests
{
    public class VehicleModelsTests
    {
        const float Dt = 0.02f;

        static void Drive(CarModel car, float seconds, float throttle, float steer = 0f, bool handbrake = false)
        {
            for (float t = 0f; t < seconds; t += Dt) car.Step(Dt, throttle, steer, handbrake);
        }

        static void Fly(HelicopterModel h, float seconds, float forward = 0f, float turn = 0f, float lift = 0f, bool landed = false, bool refuels = true, bool piloted = true)
        {
            for (float t = 0f; t < seconds; t += Dt) h.Step(Dt, forward, turn, lift, landed, refuels, piloted);
        }

        [Test]
        public void Car_ReachesTopSpeed_ThenStopsWhenGasIsReleased()
        {
            var car = new CarModel(3f);
            Drive(car, 5f, 1f);
            Assert.AreEqual(CarModel.MaxSpeed, car.Speed, 0.01f);
            Drive(car, 10f, 0f);
            Assert.AreEqual(0f, car.Speed);
        }

        [Test]
        public void Car_BrakesBeforeReversing()
        {
            var car = new CarModel(3f);
            Drive(car, 5f, 1f);
            Drive(car, 0.5f, -1f);
            Assert.Greater(car.Speed, 0f, "encore en avant : il freine");
            Drive(car, 4f, -1f);
            Assert.AreEqual(-CarModel.MaxReverse, car.Speed, 0.01f);
        }

        [Test]
        public void Car_TurnsRight_AndTheOtherWayInReverse_ButNotWhenStopped()
        {
            var car = new CarModel(3f);
            Drive(car, 1f, 0f, 1f);
            Assert.AreEqual(0f, car.YawRate, 1e-4f);
            Drive(car, 1f, 1f, 1f);
            Assert.Greater(car.YawRate, 0f);
            Drive(car, 5f, -1f, 1f);
            Assert.Less(car.YawRate, 0f);
        }

        [Test]
        public void Car_SteersLessAtSpeed()
        {
            var car = new CarModel(3f);
            Drive(car, 1f, 0f, 1f);
            Assert.AreEqual(CarModel.MaxSteer, car.Steer, 0.1f);
            Drive(car, 5f, 1f, 1f);
            Assert.AreEqual(CarModel.SteerAtMaxSpeed, car.Steer, 0.1f);
        }

        [Test]
        public void Car_HitObstacle_KeepsOnlyTheRealSpeed()
        {
            var car = new CarModel(3f);
            Drive(car, 5f, 1f);
            car.HitObstacle(1f);
            Assert.AreEqual(1f, car.Speed, 1e-4f);
            car.HitObstacle(5f);
            Assert.AreEqual(1f, car.Speed, 1e-4f, "un choc n'accélère jamais");
        }

        [Test]
        public void Helicopter_WaitsForTheRotor_ThenClimbs()
        {
            var h = new HelicopterModel();
            Fly(h, 1f, lift: 1f, landed: true);
            Assert.AreEqual(0f, h.Climb, "rotor trop lent");
            Fly(h, 2f, lift: 1f, landed: true);
            Assert.Greater(h.Climb, 1f);
        }

        [Test]
        public void Helicopter_StabilisesWhenControlsAreReleased()
        {
            var h = new HelicopterModel();
            Fly(h, 4f, 1f, 1f, 1f);
            Assert.Greater(h.Forward, 10f);
            Fly(h, 4f);
            Assert.AreEqual(0f, h.Forward, 0.05f);
            Assert.AreEqual(0f, h.Turn, 0.05f);
            Assert.AreEqual(0f, h.Climb, 0.05f);
        }

        [Test]
        public void Helicopter_OutOfFuel_ComesDown_AndNeedsAQuarterTank()
        {
            var h = new HelicopterModel();
            Fly(h, HelicopterModel.FlightSeconds + 2f, lift: 1f);
            Assert.IsTrue(h.OutOfFuel);
            Assert.Less(h.Climb, -1f, "il redescend même en tirant vers le haut");
            Fly(h, HelicopterModel.RefuelSeconds * 0.2f, landed: true);
            Assert.IsFalse(h.CanLiftOff);
            Fly(h, HelicopterModel.RefuelSeconds * 0.1f, landed: true);
            Assert.IsTrue(h.CanLiftOff);
        }

        [Test]
        public void Helicopter_OnAnUnreachableRoof_BurnsFuelInsteadOfRefuelling()
        {
            var h = new HelicopterModel();
            Fly(h, 10f, landed: true, refuels: false);
            Assert.Less(h.Fuel, 0.8f);
        }

        [Test]
        public void Helicopter_WithoutPilot_Descends()
        {
            var h = new HelicopterModel();
            Fly(h, 4f, 1f, 0f, 1f);
            Fly(h, 3f, 1f, 1f, 1f, piloted: false);
            Assert.Less(h.Climb, -1f);
            Assert.AreEqual(0f, h.Forward, 0.05f);
        }

        [Test]
        public void Gun_OverheatsAfterAboutFourSeconds_ThenCoolsAndResumes()
        {
            var arms = new HelicopterArms();
            float t = 0f;
            int shots = 0;
            while (!arms.Overheated && t < 20f) { arms.Tick(Dt); if (arms.TryFireGun()) shots++; t += Dt; }
            Assert.That(t, Is.InRange(3f, 5.5f));
            Assert.Greater(shots, 20);
            Assert.IsFalse(arms.TryFireGun());
            for (float w = 0f; w < 1f; w += Dt) arms.Tick(Dt);
            Assert.IsFalse(arms.TryFireGun(), "encore trop chaud");
            for (float w = 0f; w < 1.5f; w += Dt) arms.Tick(Dt);
            Assert.IsTrue(arms.TryFireGun());
        }

        [Test]
        public void Rockets_LeaveInPairs_RunOut_AndComeBackSlowly()
        {
            var arms = new HelicopterArms();
            Assert.AreEqual(2, arms.TryFireRockets());
            Assert.AreEqual(0, arms.TryFireRockets(), "salve trop rapprochée");
            arms.Tick(1f); Assert.AreEqual(2, arms.TryFireRockets());
            arms.Tick(1f); Assert.AreEqual(2, arms.TryFireRockets());
            arms.Tick(1f);
            Assert.AreEqual(0, arms.Rockets);
            Assert.AreEqual(0, arms.TryFireRockets(), "vide");
            for (int i = 0; i < 100; i++) arms.Tick(HelicopterArms.SecondsPerRocket / 50f);
            Assert.That(arms.Rockets, Is.InRange(2, 3));
            for (int i = 0; i < 1000; i++) arms.Tick(1f);
            Assert.AreEqual(HelicopterArms.MaxRockets, arms.Rockets);
        }

        [Test]
        public void Ram_OnlyHurtsWhenFast_AndOnlyInFront()
        {
            Assert.AreEqual(0, VehicleRules.RamDamage(4f));
            Assert.AreEqual(0, VehicleRules.RamDamage(-4f));
            Assert.AreEqual(100, VehicleRules.RamDamage(10f));
            Assert.IsTrue(VehicleRules.IsInTheWay(new Vector3(0.4f, 0f, 2f), Vector3.forward * 8f));
            Assert.IsFalse(VehicleRules.IsInTheWay(new Vector3(0.4f, 0f, -2f), Vector3.forward * 8f));
            Assert.IsTrue(VehicleRules.IsInTheWay(new Vector3(0f, 0f, -2f), Vector3.back * 6f), "en marche arrière");
        }

        [Test]
        public void PickExit_TakesTheFirstFreeSpot_OrNone()
        {
            var spots = new[] { Vector3.left, Vector3.right, Vector3.back };
            Assert.AreEqual(Vector3.right, VehicleRules.PickExit(spots, p => p != Vector3.left));
            Assert.IsNull(VehicleRules.PickExit(spots, _ => false));
        }

        [Test]
        public void KeepInside_StopsAtTheEdgesAndCeiling_ButLetsYouComeBack()
        {
            var area = new Bounds(Vector3.zero, new Vector3(20f, 20f, 20f));
            Assert.AreEqual(new Vector3(0f, 0f, 3f), VehicleRules.KeepInside(new Vector3(10f, 10f, 0f), new Vector3(5f, 5f, 3f), area));
            Assert.AreEqual(new Vector3(-5f, -5f, 0f), VehicleRules.KeepInside(new Vector3(10f, 10f, 0f), new Vector3(-5f, -5f, 0f), area));
        }

        [Test]
        public void Wreck_SmokesAtHalf_BurnsAtAQuarter_ThenIsReadyToExplode()
        {
            var w = new WreckModel(100f, 5f, 2f);
            w.TakeDamage(49f); Assert.IsFalse(w.Smoking);
            w.TakeDamage(1f); Assert.IsTrue(w.Smoking); Assert.IsFalse(w.Burning);
            w.TakeDamage(25f); Assert.IsTrue(w.Burning); Assert.AreEqual(5f, w.SecondsLeft, 0.01f);
            for (float t = 0f; t < 4.9f; t += Dt) w.Tick(Dt);
            Assert.IsFalse(w.ReadyToExplode);
            for (float t = 0f; t < 0.3f; t += Dt) w.Tick(Dt);
            Assert.IsTrue(w.ReadyToExplode);
        }

        [Test]
        public void Wreck_EvenBlastedAtOnce_LeavesTimeToEscape()
        {
            var w = new WreckModel(100f, 5f, 2f);
            w.TakeDamage(10000f);
            Assert.AreEqual(0f, w.Health);
            for (float t = 0f; t < 1.9f; t += Dt) w.Tick(Dt);
            Assert.IsFalse(w.ReadyToExplode);
            for (float t = 0f; t < 0.2f; t += Dt) w.Tick(Dt);
            Assert.IsTrue(w.ReadyToExplode);
        }

        [Test]
        public void Shock_IgnoresScrapes_ButHurtsAtSpeed()
        {
            Assert.AreEqual(0f, VehicleRules.ShockDamage(5f));
            Assert.Greater(VehicleRules.ShockDamage(CarModel.MaxSpeed), 100f);
        }

        [Test]
        public void WithoutVehicle_EnemiesSeeExactlyTheSameWorld()
        {
            Assert.IsNull(Vehicle.Occupied);
            Assert.AreEqual(17f, Vehicle.PerceivedDistance(17f, false));
            Assert.AreEqual(new Vector3(1f, 2f, 3f), Vehicle.ChasePoint(new Vector3(1f, 2f, 3f)));
            Assert.IsFalse(Vehicle.ShieldsPlayer(null));
        }
    }
}
