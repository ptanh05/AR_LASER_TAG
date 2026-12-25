using System.Collections.Generic;
using ARLaserTag.Combat;
using ARLaserTag.Gameplay;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace ARLaserTag.Tests.EditMode
{
    /// <summary>Luật của boss, dùng đúng thông số đang phát hành.</summary>
    [TestFixture]
    public class BossTests
    {
        private const float k_Step = 1f / 60f;

        private BossSettings _settings;
        private BossBrain _boss;

        [SetUp]
        public void SetUp()
        {
            _settings = AssetDatabase.LoadAssetAtPath<BossSettings>(
                "Assets/_Project/ScriptableObjects/Targets/BossSettings.asset");
            Assert.IsNotNull(_settings);
            _boss = new BossBrain(_settings);
        }

        // Trả về số phát boss đã bắn.
        private int Run(float seconds)
        {
            int shots = 0;
            for (float t = 0f; t < seconds - k_Step * 0.5f; t += k_Step)
                if (_boss.Tick(k_Step)) shots++;
            return shots;
        }

        private void RunUntil(BossPhase phase)
        {
            for (int i = 0; i < 3600 && _boss.Phase != phase; i++) _boss.Tick(k_Step);
            Assert.AreEqual(phase, _boss.Phase);
        }

        [Test]
        public void Entering_CannotShootOrBeHurt()
        {
            Assert.AreEqual(0f, _boss.EnterProgress);
            Assert.AreEqual(0, Run(_settings.EnterSeconds - 0.1f));
            Assert.AreEqual(BossPhase.Entering, _boss.Phase);
            Assert.IsTrue(_boss.TakeDamage(1000f).Blocked);
            Assert.AreEqual(1f, _boss.HealthRatio);
            Assert.AreEqual(0f, _boss.FightSeconds);
        }

        [Test]
        public void Phases_AlternateWithDesignedLengths()
        {
            RunUntil(BossPhase.Exposed);
            Assert.AreEqual(1f, _boss.EnterProgress);
            Run(_settings.ExposedSeconds - 0.1f);
            Assert.AreEqual(BossPhase.Exposed, _boss.Phase);
            Run(0.2f);
            Assert.AreEqual(BossPhase.Shielded, _boss.Phase);
            Run(_settings.ShieldedSeconds - 0.2f);
            Assert.AreEqual(BossPhase.Shielded, _boss.Phase);
            Run(0.2f);
            Assert.AreEqual(BossPhase.Exposed, _boss.Phase);
        }

        [Test]
        public void Shield_BlocksAllDamage()
        {
            RunUntil(BossPhase.Shielded);
            DamageResult hit = _boss.TakeDamage(1000f);
            Assert.IsTrue(hit.Blocked);
            Assert.IsFalse(hit.HasEffect);
            Assert.IsFalse(hit.Killed);
            Assert.AreEqual(1f, _boss.HealthRatio);
        }

        [Test]
        public void Exposed_TakesDamage_DiesOnce_ThenDoesNothing()
        {
            RunUntil(BossPhase.Exposed);
            DamageResult half = _boss.TakeDamage(_settings.MaxHealth * 0.5f);
            Assert.IsTrue(half.HasEffect);
            Assert.AreEqual(0.5f, _boss.HealthRatio, 1e-4f);
            Assert.IsTrue(_boss.TakeDamage(_settings.MaxHealth).Killed);
            Assert.AreEqual(BossPhase.Defeated, _boss.Phase);
            Assert.IsFalse(_boss.TakeDamage(10f).Killed);
            Assert.AreEqual(0, Run(20f));
            Assert.AreEqual(BossPhase.Defeated, _boss.Phase);
        }

        [Test]
        public void LowHealth_MakesBossShootFaster()
        {
            RunUntil(BossPhase.Exposed);
            const float seconds = 20f;
            int calm = Run(seconds);
            Assert.AreEqual(seconds / _settings.FireSeconds, calm, 1f);

            RunUntil(BossPhase.Shielded);
            RunUntil(BossPhase.Exposed);
            _boss.TakeDamage(_settings.MaxHealth * 0.6f);
            Assert.IsTrue(_boss.IsEnraged);
            int enraged = Run(seconds);
            Assert.AreEqual(seconds / _settings.EnragedFireSeconds, enraged, 1f);
            Assert.Greater(enraged, calm);
        }

        [Test]
        public void SlowFrame_DoesNotSkipShield()
        {
            RunUntil(BossPhase.Exposed);
            _boss.Tick(_settings.ExposedSeconds + 0.5f);
            Assert.AreEqual(BossPhase.Shielded, _boss.Phase);
        }

        [Test]
        public void Boss_StaysInsideArena_AndCanBeSeenAtEverySize()
        {
            var arena = AssetDatabase.LoadAssetAtPath<ArenaLayoutSettings>(
                "Assets/_Project/ScriptableObjects/ArenaLayoutSettings.asset");
            var sizes = new List<ArenaSize>
            {
                new ArenaSize(arena.MinWidthMeters, arena.MinLengthMeters),
                new ArenaSize(arena.MaxWidthMeters, arena.MaxLengthMeters)
            };
            foreach (ArenaSize size in sizes)
                for (float t = 0f; t < _settings.Motion.PeriodSeconds; t += 0.05f)
                {
                    Vector3 p = ArenaLayout.Place(size, _settings.Motion.At(_settings.Spot, t), arena.TargetMarginMeters).Position;
                    Assert.GreaterOrEqual(ArenaLayout.DistanceInside(size, p), arena.TargetMarginMeters - 1e-4f);
                    Assert.That(p.y, Is.InRange(1.2f, 1.8f));
                }
        }

        [Test]
        public void ShieldPrefab_WrapsTheBodyClosely()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Targets/Boss.prefab");
            Transform root = prefab.transform;
            Transform shield = root.Find("Shield");
            float shieldRadius = Farthest(shield);
            float bodyRadius = Farthest(root.Find("Visual"));
            Assert.That(shieldRadius, Is.InRange(bodyRadius * 0.95f, bodyRadius * 1.4f));
            Assert.AreEqual(shieldRadius, shield.GetComponent<SphereCollider>().radius * shield.localScale.x, 0.02f);

            float Farthest(Transform part)
            {
                float farthest = 0f;
                foreach (MeshFilter filter in part.GetComponentsInChildren<MeshFilter>(true))
                    foreach (Vector3 v in filter.sharedMesh.vertices)
                        farthest = Mathf.Max(farthest, root.InverseTransformPoint(filter.transform.TransformPoint(v)).magnitude);
                return farthest;
            }
        }

        // Người bắn trúng ba phần tư số phát bằng súng yếu nhất phải kịp hạ boss trong ván ngắn nhất.
        [Test]
        public void ShortestMatch_LeavesEnoughTimeToWin()
        {
            const float pistolDamagePerSecond = 12 * 18f / (12 / 4f + 1.2f);
            float exposed = 0f;
            for (float t = 0f; t < 25f; t += k_Step)
            {
                _boss.Tick(k_Step);
                if (_boss.Phase == BossPhase.Exposed) exposed += k_Step;
            }
            Assert.Greater(exposed * pistolDamagePerSecond * 0.75f, _settings.MaxHealth);
        }
    }
}
