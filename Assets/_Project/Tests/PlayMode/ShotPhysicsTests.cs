using System.Collections.Generic;
using ARLaserTag.Combat;
using ARLaserTag.Core;
using ARLaserTag.Weapons;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace ARLaserTag.Tests.PlayMode
{
    /// <summary>Đường đạn và vụ nổ trong một không gian trống, không cần AR.</summary>
    [TestFixture]
    public class ShotPhysicsTests
    {
        private const int k_Mask = Physics.DefaultRaycastLayers;

        // Đặt thật xa để không đụng vật nào của scene khác, và xoay để lộ lỗi lẫn lộn hai hệ tọa độ.
        private static readonly ArenaFrame s_Arena = new ArenaFrame(new Vector3(500f, 20f, -300f), 65f);

        private readonly List<GameObject> _objects = new List<GameObject>();
        private WeaponDefinition _plasma;
        private WeaponDefinition _cannon;

        private sealed class DamageProbe : MonoBehaviour, IDamageable
        {
            public float Taken;

            public DamageResult TakeDamage(float amount)
            {
                Taken += amount;
                return new DamageResult(amount, false);
            }
        }

        [SetUp]
        public void SetUp()
        {
            _plasma = Load("PlasmaGun");
            _cannon = Load("EnergyCannon");
        }

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject go in _objects) Object.DestroyImmediate(go);
            _objects.Clear();
        }

        private static WeaponDefinition Load(string file) => AssetDatabase.LoadAssetAtPath<WeaponDefinition>(
            $"Assets/_Project/ScriptableObjects/Weapons/{file}.asset");

        // Tấm dày 2 cm quay mặt về gốc sân.
        private DamageProbe AddPlate(Vector3 arenaPosition)
        {
            var go = new GameObject("Plate");
            _objects.Add(go);
            go.transform.SetPositionAndRotation(
                s_Arena.ArenaToWorld(arenaPosition), Quaternion.Euler(0f, s_Arena.YawDegrees, 0f));
            go.AddComponent<BoxCollider>().size = new Vector3(0.6f, 0.6f, 0.02f);
            var probe = go.AddComponent<DamageProbe>();
            Physics.SyncTransforms();
            return probe;
        }

        private static bool Cast(Vector3 arenaOrigin, Vector3 arenaDirection, float distance, out ShotHit hit) =>
            ShotPhysics.TryFindHit(s_Arena.ArenaToWorld(arenaOrigin),
                s_Arena.ArenaToWorldDirection(arenaDirection.normalized), distance, 0f, k_Mask, s_Arena, out hit);

        [Test]
        public void Ray_HitsNearestTarget_WithinRangeOnly()
        {
            AddPlate(new Vector3(0f, 1.5f, 6f));
            DamageProbe near = AddPlate(new Vector3(0f, 1.5f, 4f));
            Assert.IsTrue(Cast(new Vector3(0f, 1.5f, 0f), Vector3.forward, 15f, out ShotHit hit));
            Assert.AreSame(near, hit.Target);
            Assert.IsFalse(Cast(new Vector3(0f, 1.5f, 0f), Vector3.forward, 3.9f, out _));
            Assert.IsFalse(Cast(new Vector3(0f, 1.5f, 0f), Vector3.back, 15f, out _));
        }

        [Test]
        public void Ray_StopsAtFloor()
        {
            DamageProbe below = AddPlate(new Vector3(0f, -1f, 4f));
            Assert.IsTrue(Cast(new Vector3(0f, 1f, 0f), new Vector3(0f, -1f, 2f), 15f, out ShotHit hit));
            Assert.IsNull(hit.Target);
            Assert.Less(Vector3.Distance(s_Arena.ArenaToWorld(new Vector3(0f, 0f, 2f)), hit.Point), 1e-3f);
            Assert.AreEqual(0f, below.Taken);
        }

        [Test]
        public void Ray_HitsTargetInFrontOfFloor()
        {
            DamageProbe plate = AddPlate(new Vector3(0f, 0.5f, 1f));
            Assert.IsTrue(Cast(new Vector3(0f, 1f, 0f), new Vector3(0f, -1f, 2f), 15f, out ShotHit hit));
            Assert.AreSame(plate, hit.Target);
        }

        private static (WeaponDefinition weapon, ShotHit hit)? Fly(
            WeaponDefinition weapon, Vector3 arenaDirection, float deltaTime, float seconds)
        {
            (WeaponDefinition, ShotHit)? explosion = null;
            var system = new ProjectileSystem();
            system.Exploded += (w, h) => explosion = (w, h);
            Vector3 origin = s_Arena.ArenaToWorld(new Vector3(0f, 1.5f, 0f));
            system.Launch(weapon, origin, s_Arena.ArenaToWorldDirection(arenaDirection.normalized), origin, s_Arena);
            for (float t = 0f; t < seconds && system.Active.Count > 0; t += deltaTime)
                system.Step(deltaTime, k_Mask, s_Arena);
            Assert.AreEqual(0, system.Active.Count, "Đạn phải biến mất khi trúng hoặc hết tầm");
            return explosion;
        }

        // 5 FPS: mỗi khung hình đạn plasma bay 2,4 m, vẫn không được xuyên qua tấm dày 2 cm.
        [Test]
        public void Projectile_DoesNotTunnel([Values(5, 30, 60, 120)] int fps)
        {
            DamageProbe plate = AddPlate(new Vector3(0f, 1.5f, 4f));
            var explosion = Fly(_plasma, Vector3.forward, 1f / fps, 5f);
            Assert.IsTrue(explosion.HasValue);
            Assert.AreSame(plate, explosion.Value.hit.Target);
        }

        [Test]
        public void Projectile_ExplodesOnFloor_FadesAtMaxRange()
        {
            var floor = Fly(_cannon, new Vector3(0f, -1f, 1f), 1f / 60f, 5f);
            Assert.IsTrue(floor.HasValue);
            Assert.IsNull(floor.Value.hit.Target);
            Assert.AreEqual(s_Arena.Origin.y, floor.Value.hit.Point.y, 1e-3f);

            Assert.IsFalse(Fly(_cannon, Vector3.forward, 1f / 60f, 5f).HasValue, "Hết tầm thì tan, không nổ");
        }

        [Test]
        public void Projectile_FollowsArena_WhenArCorrectsWorld()
        {
            var system = new ProjectileSystem();
            Vector3 origin = s_Arena.ArenaToWorld(new Vector3(0f, 1.5f, 0f));
            system.Launch(_cannon, origin, s_Arena.ArenaToWorldDirection(Vector3.forward), origin, s_Arena);
            system.Step(0.1f, k_Mask, s_Arena);
            system.Step(0.1f, k_Mask, new ArenaFrame(s_Arena.Origin + Vector3.right, s_Arena.YawDegrees + 10f));
            Assert.Less(Vector3.Distance(new Vector3(0f, 1.5f, 1.6f), system.Active[0].Position), 1e-3f);
        }

        [Test]
        public void Blast_DirectTargetGetsFullDamage_NeighbourLess_FarNone()
        {
            DamageProbe direct = AddPlate(new Vector3(0f, 1.5f, 4f));
            DamageProbe neighbour = AddPlate(new Vector3(1.05f, 1.5f, 4f)); // mép gần nhất cách tâm nổ 0,75 m
            DamageProbe far = AddPlate(new Vector3(-2f, 1.5f, 4f));
            var hit = new ShotHit(s_Arena.ArenaToWorld(new Vector3(0f, 1.5f, 4f)), direct);
            HitSummary summary = ShotPhysics.ApplyBlast(hit, _cannon, k_Mask);

            Assert.AreEqual(90f, direct.Taken, 1e-3f, "Trúng trực tiếp chỉ tính một lần");
            Assert.AreEqual(58.5f, neighbour.Taken, 0.5f);
            Assert.AreEqual(0f, far.Taken);
            Assert.AreEqual(2, summary.Hits);
        }
    }
}
