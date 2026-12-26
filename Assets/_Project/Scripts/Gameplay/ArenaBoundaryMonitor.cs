using System;
using ARLaserTag.Core;
using UnityEngine;

namespace ARLaserTag.Gameplay
{
    /// <summary>
    /// Theo dõi vị trí người chơi so với biên sân mỗi khung hình. Chỉ hoạt động khi sân đã được
    /// xác nhận và tọa độ đáng tin; sân do game tự đặt thì không có biên để cảnh báo.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ArenaBoundaryMonitor : MonoBehaviour
    {
        private IArenaCoordinateSystem _arena;
        private ArenaSetupFlow _flow;
        private Transform _player;
        private ArenaBoundary _boundary;

        public BoundaryZone Zone => _boundary?.Zone ?? BoundaryZone.Inside;

        public event Action<BoundaryZone> ZoneChanged;

        public void Setup(
            IArenaCoordinateSystem arena, ArenaSetupFlow flow, Transform player, ArenaLayoutSettings settings)
        {
            _arena = arena;
            _flow = flow;
            _player = player;
            _boundary = new ArenaBoundary(settings);
        }

        private void LateUpdate()
        {
            if (_boundary == null) return;

            BoundaryZone before = _boundary.Zone;
            if (_flow.Step == ArenaSetupStep.Confirmed && !_flow.Automatic && _arena.IsReliable)
                _boundary.Evaluate(_flow.Size, _arena.Frame.WorldToArena(_player.position));
            else
                _boundary.Reset();

            if (_boundary.Zone != before) ZoneChanged?.Invoke(_boundary.Zone);
        }
    }
}
