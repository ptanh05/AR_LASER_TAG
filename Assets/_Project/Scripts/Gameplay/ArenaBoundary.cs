using System;
using UnityEngine;

namespace ARLaserTag.Gameplay
{
    public enum BoundaryZone
    {
        Inside,
        NearEdge,
        Outside
    }

    /// <summary>
    /// Xác định người chơi ở trong sân, gần biên hay ngoài sân. Ngưỡng tắt cảnh báo sâu hơn
    /// ngưỡng bật để cảnh báo không nhấp nháy khi người chơi đứng ngay tại ngưỡng.
    /// </summary>
    public sealed class ArenaBoundary
    {
        private readonly ArenaLayoutSettings _settings;

        public ArenaBoundary(ArenaLayoutSettings settings)
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            _settings = settings;
        }

        public BoundaryZone Zone { get; private set; } = BoundaryZone.Inside;

        public void Reset() => Zone = BoundaryZone.Inside;

        public BoundaryZone Evaluate(ArenaSize size, Vector3 arenaPoint)
        {
            float inside = ArenaLayout.DistanceInside(size, arenaPoint);

            float outsideLimit = Zone == BoundaryZone.Outside ? _settings.OutsideClearMeters : 0f;
            float edgeLimit = Zone == BoundaryZone.Inside ? _settings.EdgeWarningMeters : _settings.EdgeClearMeters;

            Zone = inside < outsideLimit ? BoundaryZone.Outside
                : inside < edgeLimit ? BoundaryZone.NearEdge
                : BoundaryZone.Inside;
            return Zone;
        }
    }
}
