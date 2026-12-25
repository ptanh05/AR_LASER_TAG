using System.Collections.Generic;
using ARLaserTag.Gameplay;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace ARLaserTag.Tests.EditMode
{
    /// <summary>Hình học sân, các bước đặt sân và cảnh báo biên, dùng đúng cấu hình đang phát hành.</summary>
    [TestFixture]
    public class ArenaGameplayTests
    {
        private const float k_Eps = 1e-4f;

        // Mục tiêu xa nhất phải nằm trong tầm nhìn và tầm theo dõi tốt của AR cầm tay.
        private const float k_MaxTargetDistanceMeters = 8f;

        private ArenaLayoutSettings _settings;
        private TargetLayout _layout;
        private ArenaSetupFlow _flow;
        private ArenaBoundary _boundary;
        private readonly ArenaSize _size = new ArenaSize(4f, 5f);

        [SetUp]
        public void SetUp()
        {
            _settings = AssetDatabase.LoadAssetAtPath<ArenaLayoutSettings>(
                "Assets/_Project/ScriptableObjects/ArenaLayoutSettings.asset");
            _layout = AssetDatabase.LoadAssetAtPath<TargetLayout>(
                "Assets/_Project/ScriptableObjects/PracticeTargetLayout.asset");
            Assert.IsNotNull(_settings);
            Assert.IsNotNull(_layout);
            _flow = new ArenaSetupFlow(_settings);
            _boundary = new ArenaBoundary(_settings);
        }

        // ── Bố cục ───────────────────────────────────────────────────────────

        private IEnumerable<ArenaSize> AllowedSizes()
        {
            for (float w = _settings.MinWidthMeters; w <= _settings.MaxWidthMeters + k_Eps; w += _settings.SizeStepMeters)
                for (float l = _settings.MinLengthMeters; l <= _settings.MaxLengthMeters + k_Eps; l += _settings.SizeStepMeters)
                    yield return new ArenaSize(w, l);
        }

        [Test]
        public void Targets_KeepMarginAndReach_AtEveryAllowedSize()
        {
            Assert.AreEqual(5, _layout.Spots.Count);
            int sizes = 0;
            foreach (ArenaSize size in AllowedSizes())
            {
                sizes++;
                foreach (TargetLayout.Spot spot in _layout.Spots)
                {
                    TargetPlacement p = ArenaLayout.Place(size, spot, _settings.TargetMarginMeters);
                    string where = $"{size.Width}×{size.Length} m, mục tiêu {p.Position}";
                    Assert.GreaterOrEqual(ArenaLayout.DistanceInside(size, p.Position),
                        _settings.TargetMarginMeters - k_Eps, where);
                    Assert.LessOrEqual(p.Position.magnitude, k_MaxTargetDistanceMeters, where);
                    Assert.AreEqual(spot.HeightMeters, p.Position.y, k_Eps, where);
                }
            }
            Assert.AreEqual(7 * 9, sizes, "Phải xét mọi kích thước cho phép");
        }

        [Test]
        public void Targets_DoNotOverlap_AtSmallestSize()
        {
            var size = new ArenaSize(_settings.MinWidthMeters, _settings.MinLengthMeters);
            var positions = new List<Vector3>();
            foreach (TargetLayout.Spot spot in _layout.Spots)
            {
                Vector3 p = ArenaLayout.Place(size, spot, _settings.TargetMarginMeters).Position;
                foreach (Vector3 other in positions)
                    Assert.Greater(Vector3.Distance(p, other), 0.6f, "Hai tấm bia bán kính 0,3 m không được chạm nhau");
                positions.Add(p);
            }
        }

        [Test]
        public void Target_FacesArenaOrigin()
        {
            foreach (TargetLayout.Spot spot in _layout.Spots)
            {
                TargetPlacement p = ArenaLayout.Place(_size, spot, _settings.TargetMarginMeters);
                Vector3 facing = Quaternion.AngleAxis(p.YawDegrees, Vector3.up) * Vector3.forward;
                Vector3 toOrigin = new Vector3(-p.Position.x, 0f, -p.Position.z).normalized;
                Assert.AreEqual(1f, Vector3.Dot(facing, toOrigin), k_Eps);
            }
        }

        [TestCase(0f, 2.5f, 2f)]
        [TestCase(1.5f, 2.5f, 0.5f)]
        [TestCase(-1.5f, 2.5f, 0.5f)]
        [TestCase(0f, 0.2f, 0.2f)]
        [TestCase(0f, 4.9f, 0.1f)]
        [TestCase(0f, -1f, -1f)]
        [TestCase(2.5f, 2.5f, -0.5f)]
        public void DistanceInside_IgnoresHeight(float x, float z, float expected)
        {
            Assert.AreEqual(expected, ArenaLayout.DistanceInside(_size, new Vector3(x, 1.6f, z)), k_Eps);
        }

        // ── Các bước đặt sân ────────────────────────────────────────────────

        [Test]
        public void Flow_StartsWaiting_WithDefaultSize()
        {
            Assert.AreEqual(ArenaSetupStep.WaitingForOrigin, _flow.Step);
            Assert.AreEqual(4f, _flow.Size.Width, k_Eps);
            Assert.AreEqual(5f, _flow.Size.Length, k_Eps);
        }

        [Test]
        public void Flow_CannotResizeOrConfirm_WithoutOrigin()
        {
            _flow.ResizeWidth(1);
            _flow.Confirm();
            Assert.AreEqual(4f, _flow.Size.Width, k_Eps);
            _flow.SetHasOrigin(true);
            Assert.AreEqual(ArenaSetupStep.Adjusting, _flow.Step);
        }

        [Test]
        public void Flow_ResizeStopsAtLimits()
        {
            _flow.SetHasOrigin(true);
            for (int i = 0; i < 50; i++) { _flow.ResizeWidth(1); _flow.ResizeLength(-1); }
            Assert.AreEqual(_settings.MaxWidthMeters, _flow.Size.Width, k_Eps);
            Assert.AreEqual(_settings.MinLengthMeters, _flow.Size.Length, k_Eps);
            Assert.IsFalse(_flow.CanResizeWidth(1));
            Assert.IsTrue(_flow.CanResizeWidth(-1));
            Assert.IsFalse(_flow.CanResizeLength(-1));
        }

        [Test]
        public void Flow_ConfirmLocksSize_EditUnlocks()
        {
            _flow.SetHasOrigin(true);
            _flow.Confirm();
            Assert.AreEqual(ArenaSetupStep.Confirmed, _flow.Step);
            _flow.ResizeWidth(1);
            Assert.AreEqual(4f, _flow.Size.Width, k_Eps, "Sân đã xác nhận thì không đổi kích thước");
            _flow.Edit();
            _flow.ResizeWidth(1);
            Assert.AreEqual(4.5f, _flow.Size.Width, k_Eps);
        }

        [Test]
        public void Flow_RescanKeepsConfirmedSize()
        {
            _flow.SetHasOrigin(true);
            _flow.ResizeLength(1);
            _flow.Confirm();
            _flow.SetHasOrigin(false);
            Assert.AreEqual(ArenaSetupStep.WaitingForOrigin, _flow.Step);
            _flow.SetHasOrigin(true);
            Assert.AreEqual(ArenaSetupStep.Confirmed, _flow.Step);
            Assert.AreEqual(5.5f, _flow.Size.Length, k_Eps);
        }

        [Test]
        public void Flow_RaisesChanged_OnlyOnRealChange()
        {
            int count = 0;
            _flow.Changed += () => count++;
            _flow.SetHasOrigin(false);
            _flow.Edit();
            Assert.AreEqual(0, count);
            _flow.SetHasOrigin(true);
            _flow.ResizeWidth(1);
            _flow.Confirm();
            _flow.Confirm();
            Assert.AreEqual(3, count);
        }

        // ── Cảnh báo biên ────────────────────────────────────────────────────

        private BoundaryZone At(float insideMeters) =>
            _boundary.Evaluate(_size, new Vector3(_size.Width * 0.5f - insideMeters, 1.5f, 2.5f));

        [Test]
        public void Boundary_WarnsAndClearsWithHysteresis()
        {
            Assert.AreEqual(BoundaryZone.Inside, At(0.55f));
            Assert.AreEqual(BoundaryZone.NearEdge, At(0.45f));
            Assert.AreEqual(BoundaryZone.NearEdge, At(0.55f), "Chưa vào đủ sâu thì giữ cảnh báo");
            Assert.AreEqual(BoundaryZone.Inside, At(0.7f));
            Assert.AreEqual(BoundaryZone.Inside, At(0.55f), "Đã tắt thì 0,55 m chưa bật lại");
        }

        [Test]
        public void Boundary_OutsideNeedsToComeBackIn()
        {
            Assert.AreEqual(BoundaryZone.Outside, At(-0.01f));
            Assert.AreEqual(BoundaryZone.Outside, At(0.05f));
            Assert.AreEqual(BoundaryZone.NearEdge, At(0.15f));
            Assert.AreEqual(BoundaryZone.Outside, At(-0.01f));
            Assert.AreEqual(BoundaryZone.Inside, At(2f), "Đi thẳng vào giữa sân phải tắt cảnh báo ngay");
        }

        [Test]
        public void Boundary_ShakingAtThreshold_DoesNotFlicker()
        {
            int changes = 0;
            BoundaryZone last = At(1f);
            for (int i = 0; i < 100; i++)
            {
                BoundaryZone zone = At(0.5f + (i % 2 == 0 ? 0.05f : -0.05f));
                if (zone != last) changes++;
                last = zone;
            }
            Assert.AreEqual(1, changes);
        }

        // ── Asset ────────────────────────────────────────────────────────────

        [Test]
        public void TargetPrefab_FiveTargetsStayUnderTriangleBudget()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/PracticeTarget.prefab");
            Assert.IsNotNull(prefab);
            long indices = 0;
            foreach (MeshFilter filter in prefab.GetComponentsInChildren<MeshFilter>(true))
            {
                Assert.IsNotNull(filter.sharedMesh, filter.name);
                Mesh mesh = filter.sharedMesh;
                for (int i = 0; i < mesh.subMeshCount; i++) indices += mesh.GetIndexCount(i);
                var renderer = filter.GetComponent<MeshRenderer>();
                Assert.AreEqual(mesh.subMeshCount, renderer.sharedMaterials.Length, filter.name);
                foreach (Material material in renderer.sharedMaterials)
                    Assert.That(material.shader.name, Is.EqualTo("Universal Render Pipeline/Unlit").Or.EqualTo("ARLaserTag/Neon Model"));
            }
            Assert.Less(indices / 3 * _layout.Spots.Count, 20000);
        }
    }
}
