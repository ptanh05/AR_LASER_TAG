using System;
using System.Collections.Generic;
using ARLaserTag.Core;
using UnityEngine;

namespace ARLaserTag.Gameplay
{
    /// <summary>
    /// Hiển thị biên sân và mục tiêu. Mọi thứ nằm dưới một đối tượng gốc được đặt lại theo gốc sân
    /// mỗi khung hình, nên mục tiêu không lệch nhau khi AR chỉnh lại tọa độ thế giới.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ArenaView : MonoBehaviour
    {
        [SerializeField] private ArenaLayoutSettings _settings;
        [SerializeField] private TargetLayout _targetLayout;

        [Header("Đối tượng trong scene")]
        [SerializeField] private Transform _arenaRoot;
        [SerializeField] private Transform _targetsRoot;

        [Tooltip("Bốn cạnh: gần, xa, trái, phải. Mỗi cạnh là khối dài theo trục X hoặc Z.")]
        [SerializeField] private Transform _nearEdge;
        [SerializeField] private Transform _farEdge;
        [SerializeField] private Transform _leftEdge;
        [SerializeField] private Transform _rightEdge;

        [Tooltip("Cột ở bốn góc: gần trái, gần phải, xa trái, xa phải.")]
        [SerializeField] private Transform[] _cornerPosts;

        private readonly List<PracticeTarget> _targets = new List<PracticeTarget>();
        private IArenaCoordinateSystem _arena;
        private float _motionSeconds;

        public ArenaLayoutSettings Settings => _settings;
        public ArenaSetupFlow Flow { get; private set; }
        public Transform ArenaRoot => _arenaRoot;

        /// <summary>Cha của mọi thứ để bắn; ẩn khi chưa xác nhận sân.</summary>
        public Transform TargetsRoot => _targetsRoot;

        public IReadOnlyList<PracticeTarget> Targets => _targets;

        /// <summary>Một mục tiêu vừa bị hạ, kèm số điểm của nó.</summary>
        public event Action<int> TargetKilled;

        /// <summary>Gọi một lần trước khi phiên AR bắt đầu.</summary>
        public void Setup(IArenaCoordinateSystem arena, ArenaSetupFlow flow)
        {
            if (Flow != null) throw new InvalidOperationException("ArenaView đã được thiết lập.");
            _arena = arena ?? throw new ArgumentNullException(nameof(arena));
            Flow = flow ?? throw new ArgumentNullException(nameof(flow));

            foreach (TargetLayout.Spot spot in _targetLayout.Spots)
            {
                PracticeTarget target = Instantiate(spot.Prefab, _targetsRoot);
                target.Killed += points => TargetKilled?.Invoke(points);
                _targets.Add(target);
            }

            Flow.Changed += ApplyLayout;
            _arenaRoot.gameObject.SetActive(false);
            ApplyLayout();
        }

        /// <summary>Vị trí trong tọa độ sân, theo kích thước sân hiện tại.</summary>
        public TargetPlacement Place(TargetLayout.Spot spot) =>
            ArenaLayout.Place(Flow.Size, spot, _settings.TargetMarginMeters);

        /// <summary>Mọi mục tiêu về vị trí gốc, đầy máu và hiện lại ngay.</summary>
        public void RestoreTargets()
        {
            _motionSeconds = 0f;
            foreach (PracticeTarget target in _targets) target.Restore();
            PlaceTargets();
        }

        /// <summary>Cho mục tiêu di chuyển; chỉ gọi khi ván đang chạy.</summary>
        public void Tick(float deltaTime)
        {
            _motionSeconds += deltaTime;
            PlaceTargets();
        }

        /// <summary>Rút các mục tiêu thường để nhường sân cho boss, hoặc đưa chúng trở lại với đầy máu.</summary>
        public void SetTargetsWithdrawn(bool withdrawn)
        {
            foreach (PracticeTarget target in _targets)
            {
                if (target == null) continue;
                if (!withdrawn) target.Restore();
                target.gameObject.SetActive(!withdrawn);
            }
        }

        private void OnDestroy()
        {
            if (Flow != null) Flow.Changed -= ApplyLayout;
        }

        // Chạy sau khi dịch vụ căn chỉnh cập nhật gốc sân trong Update.
        private void LateUpdate()
        {
            if (Flow == null) return;

            Flow.SetHasOrigin(_arena.HasOrigin);

            bool visible = _arena.HasOrigin && _arena.IsReliable;
            if (_arenaRoot.gameObject.activeSelf != visible)
                _arenaRoot.gameObject.SetActive(visible);
            if (!visible) return;

            ArenaFrame frame = _arena.Frame;
            _arenaRoot.SetPositionAndRotation(frame.Origin, Quaternion.AngleAxis(frame.YawDegrees, Vector3.up));
        }

        private void ApplyLayout()
        {
            ArenaSize size = Flow.Size;
            float halfWidth = size.Width * 0.5f;

            PlaceEdge(_nearEdge, new Vector3(0f, 0f, 0f), alongX: true, size.Width);
            PlaceEdge(_farEdge, new Vector3(0f, 0f, size.Length), alongX: true, size.Width);
            PlaceEdge(_leftEdge, new Vector3(-halfWidth, 0f, size.Length * 0.5f), alongX: false, size.Length);
            PlaceEdge(_rightEdge, new Vector3(halfWidth, 0f, size.Length * 0.5f), alongX: false, size.Length);

            bool showEdges = !Flow.Automatic;
            _nearEdge.gameObject.SetActive(showEdges);
            _farEdge.gameObject.SetActive(showEdges);
            _leftEdge.gameObject.SetActive(showEdges);
            _rightEdge.gameObject.SetActive(showEdges);

            for (int i = 0; i < _cornerPosts.Length; i++)
            {
                Transform post = _cornerPosts[i];
                post.gameObject.SetActive(showEdges);
                post.localPosition = new Vector3(
                    i % 2 == 0 ? -halfWidth : halfWidth,
                    post.localScale.y * 0.5f,
                    i < 2 ? 0f : size.Length);
            }

            _targetsRoot.gameObject.SetActive(Flow.Step == ArenaSetupStep.Confirmed);
            PlaceTargets();
        }

        private void PlaceTargets()
        {
            for (int i = 0; i < _targets.Count; i++)
            {
                TargetMotion motion = _targets[i].Settings.Motion;
                _targets[i].Place(Place(motion.At(_targetLayout.Spots[i], _motionSeconds)), motion.IsVisible(_motionSeconds));
            }
        }

        // Bề dày và bề cao của cạnh lấy từ scene; chỉ chiều dài thay đổi theo kích thước sân.
        private static void PlaceEdge(Transform edge, Vector3 center, bool alongX, float length)
        {
            Vector3 scale = edge.localScale;
            edge.localPosition = center;
            edge.localScale = alongX
                ? new Vector3(length, scale.y, scale.z)
                : new Vector3(scale.x, scale.y, length);
        }
    }
}
