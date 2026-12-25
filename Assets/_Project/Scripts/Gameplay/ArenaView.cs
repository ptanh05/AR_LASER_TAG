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
        [SerializeField] private PracticeTarget _targetPrefab;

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

        public ArenaLayoutSettings Settings => _settings;
        public ArenaSetupFlow Flow { get; private set; }
        public Transform ArenaRoot => _arenaRoot;
        public IReadOnlyList<PracticeTarget> Targets => _targets;

        /// <summary>Gọi một lần trước khi phiên AR bắt đầu.</summary>
        public void Setup(IArenaCoordinateSystem arena, ArenaSetupFlow flow)
        {
            if (Flow != null) throw new InvalidOperationException("ArenaView đã được thiết lập.");
            _arena = arena ?? throw new ArgumentNullException(nameof(arena));
            Flow = flow ?? throw new ArgumentNullException(nameof(flow));

            foreach (TargetLayout.Spot _ in _targetLayout.Spots)
                _targets.Add(Instantiate(_targetPrefab, _targetsRoot));

            Flow.Changed += ApplyLayout;
            _arenaRoot.gameObject.SetActive(false);
            ApplyLayout();
        }

        /// <summary>Mọi mục tiêu đầy máu và hiện lại ngay.</summary>
        public void RestoreTargets()
        {
            foreach (PracticeTarget target in _targets) target.Restore();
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

            for (int i = 0; i < _cornerPosts.Length; i++)
            {
                Transform post = _cornerPosts[i];
                post.localPosition = new Vector3(
                    i % 2 == 0 ? -halfWidth : halfWidth,
                    post.localScale.y * 0.5f,
                    i < 2 ? 0f : size.Length);
            }

            _targetsRoot.gameObject.SetActive(Flow.Step == ArenaSetupStep.Confirmed);
            for (int i = 0; i < _targets.Count; i++)
                _targets[i].Place(ArenaLayout.Place(size, _targetLayout.Spots[i], _settings.TargetMarginMeters));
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
