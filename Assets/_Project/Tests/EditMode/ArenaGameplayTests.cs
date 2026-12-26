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

        // ── Sân tự đặt ───────────────────────────────────────────────────────

        [Test]
        public void AutomaticArena_KeepsSize_UntilThePlayerChoosesOne()
        {
            _flow.SetHasOrigin(true);
            _flow.ResizeWidth(1);
            float width = _flow.Size.Width;
            _flow.ConfirmAutomatic();
            Assert.AreEqual(ArenaSetupStep.Confirmed, _flow.Step);
            Assert.IsTrue(_flow.Automatic);
            Assert.AreEqual(width, _flow.Size.Width, k_Eps);

            _flow.DropAutomatic();
            Assert.AreEqual(ArenaSetupStep.Adjusting, _flow.Step);
            _flow.Confirm();
            Assert.IsFalse(_flow.Automatic);
            _flow.DropAutomatic();
            Assert.AreEqual(ArenaSetupStep.Confirmed, _flow.Step, "sân tự chọn thì không bị bỏ");
        }

        [Test]
        public void AutomaticArena_EndsWhenTheHostLocksTheSize()
        {
            _flow.ConfirmAutomatic();
            _flow.Lock(_size);
            Assert.IsFalse(_flow.Automatic, "trong phòng phải có cảnh báo biên");
            Assert.AreEqual(ArenaSetupStep.Confirmed, _flow.Step);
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
                foreach (TargetLayout.Spot home in _layout.Spots)
                for (int step = 0; step < 40; step++)
                {
                    TargetLayout.Spot spot = home.Prefab.Settings.Motion.At(home, step * 0.7f);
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
            var spots = _layout.Spots;
            var positions = new Vector3[spots.Count];
            // Các chu kỳ khác nhau nên phải xét đủ lâu mới gặp hết những lúc gần nhau nhất.
            for (float seconds = 0f; seconds < 600f; seconds += 0.1f)
                for (int i = 0; i < spots.Count; i++)
                {
                    TargetLayout.Spot spot = spots[i].Prefab.Settings.Motion.At(spots[i], seconds);
                    positions[i] = ArenaLayout.Place(size, spot, _settings.TargetMarginMeters).Position;
                    for (int j = 0; j < i; j++)
                    {
                        bool boards = IsBoard(spots[i]) && IsBoard(spots[j]);
                        Assert.Greater(Vector3.Distance(positions[i], positions[j]), boards ? 0.6f : 0.5f,
                            $"{spots[i].Prefab.name} chạm {spots[j].Prefab.name} ở giây {seconds:F1}");
                    }
                }
        }

        private static bool IsBoard(TargetLayout.Spot spot) => spot.Prefab.name is "PracticeTarget" or "SlidingBoard";

        [Test]
        public void Targets_AreFiveKinds_WithOwnHealthPointsAndMotion()
        {
            var kinds = new HashSet<PracticeTargetSettings>();
            foreach (TargetLayout.Spot spot in _layout.Spots)
            {
                PracticeTargetSettings settings = spot.Prefab.Settings;
                Assert.IsTrue(kinds.Add(settings), $"{spot.Prefab.name} dùng chung thông số");
                Assert.Greater(settings.MaxHealth, 0f);
                Assert.Greater(settings.Points, 0);
                Assert.AreEqual(1, spot.Prefab.GetComponentsInChildren<Collider>(true).Length,
                    $"{spot.Prefab.name}: nhiều vùng trúng đạn sẽ làm vụ nổ tính sát thương nhiều lần");
                foreach (Transform part in spot.Prefab.GetComponentsInChildren<Transform>(true))
                    Assert.AreEqual(spot.Prefab.gameObject.layer, part.gameObject.layer, part.name);
            }
            Assert.AreEqual(5, kinds.Count);
        }

        [TestCase(TargetMotionKind.None)]
        [TestCase(TargetMotionKind.Slide)]
        [TestCase(TargetMotionKind.Fly)]
        [TestCase(TargetMotionKind.Jump)]
        public void Motion_StartsAtHome_StaysWithinAmplitude(TargetMotionKind kind)
        {
            var home = new TargetLayout.Spot(0.5f, 0.5f, 1.5f);
            var motion = new TargetMotion
            {
                Kind = kind, Across = 0.2f, Along = 0.1f, HeightMeters = 0.3f, PeriodSeconds = 4f, HiddenSeconds = 1f
            };
            TargetLayout.Spot start = motion.At(home, 0f);
            Assert.AreEqual(home.Across, start.Across, k_Eps);
            Assert.AreEqual(home.Along, start.Along, k_Eps);
            Assert.AreEqual(home.HeightMeters, start.HeightMeters, k_Eps);

            float farthest = 0f;
            for (float t = 0f; t < 30f; t += 0.05f)
            {
                TargetLayout.Spot spot = motion.At(home, t);
                Assert.LessOrEqual(Mathf.Abs(spot.Across - 0.5f), 0.2f + k_Eps);
                Assert.LessOrEqual(Mathf.Abs(spot.Along - 0.5f), 0.1f + k_Eps);
                Assert.LessOrEqual(Mathf.Abs(spot.HeightMeters - 1.5f), 0.3f + k_Eps);
                farthest = Mathf.Max(farthest, Mathf.Abs(spot.Across - 0.5f));
            }
            Assert.AreEqual(kind == TargetMotionKind.None ? 0f : 0.2f, farthest, 0.01f);
        }

        [Test]
        public void Jump_MovesOnlyWhileHidden()
        {
            var home = new TargetLayout.Spot(0.5f, 0.5f, 1.5f);
            var motion = new TargetMotion { Kind = TargetMotionKind.Jump, Along = 0.2f, PeriodSeconds = 4.2f, HiddenSeconds = 1.2f };
            float last = motion.At(home, 0f).Along;
            int moves = 0;
            for (float t = 0.02f; t < 40f; t += 0.02f)
            {
                float along = motion.At(home, t).Along;
                if (!Mathf.Approximately(along, last))
                {
                    moves++;
                    Assert.IsFalse(motion.IsVisible(t - 0.03f), $"Đang hiện mà nhảy ở giây {t:F2}");
                }
                last = along;
            }
            Assert.AreEqual(9, moves);
            Assert.IsTrue(motion.IsVisible(2.9f));
            Assert.IsFalse(motion.IsVisible(3.1f));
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
            var targets = new List<GameObject>();
            foreach (TargetLayout.Spot spot in _layout.Spots) targets.Add(spot.Prefab.gameObject);
            Assert.Less(CountTriangles(targets), 25000);
        }

        [Test]
        public void Boss_WithAllItsOrbs_StaysUnderTriangleBudget()
        {
            var boss = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Targets/Boss.prefab");
            var orb = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Targets/BossOrb.prefab");
            Assert.AreEqual(1, orb.GetComponentsInChildren<Collider>(true).Length);
            Assert.Less(CountTriangles(new[] { boss, orb, orb, orb, orb }), 25000);
        }

        private static long CountTriangles(IEnumerable<GameObject> prefabs)
        {
            long indices = 0;
            foreach (GameObject prefab in prefabs)
            foreach (MeshFilter filter in prefab.GetComponentsInChildren<MeshFilter>(true))
            {
                Assert.IsNotNull(filter.sharedMesh, filter.name);
                Mesh mesh = filter.sharedMesh;
                for (int i = 0; i < mesh.subMeshCount; i++) indices += mesh.GetIndexCount(i);
                var renderer = filter.GetComponent<MeshRenderer>();
                Assert.AreEqual(mesh.subMeshCount, renderer.sharedMaterials.Length, filter.name);
                foreach (Material material in renderer.sharedMaterials)
                    Assert.That(material.shader.name, Is.EqualTo("Universal Render Pipeline/Unlit").Or.EqualTo("ARLaserTag/Neon Model")
                        .Or.EqualTo("ARLaserTag/Hologram"));
            }
            return indices / 3;
        }
    }
}
