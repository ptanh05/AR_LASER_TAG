using System.Collections.Generic;
using UnityEngine;

namespace ARLaserTag.Multiplayer
{
    /// <summary>Thông số phòng chơi mạng nội bộ và luật đấu giữa người với người.</summary>
    [CreateAssetMenu(menuName = "AR Laser Tag/Chơi mạng", fileName = "MultiplayerSettings")]
    public sealed class MultiplayerSettings : ScriptableObject
    {
        [Header("Phòng")]
        [SerializeField, Range(1024, 65535)] private int _gamePort = 47777;
        [SerializeField, Range(1024, 65535)] private int _discoveryPort = 47778;
        [Tooltip("Sân trong nhà chỉ rộng vài mét nên đông người dễ va vào nhau.")]
        [SerializeField, Range(2, 8)] private int _maxPlayers = 4;
        [SerializeField, Min(0.1f)] private float _beaconSeconds = 1f;
        [Tooltip("Không nghe thấy phòng trong khoảng này thì bỏ khỏi danh sách.")]
        [SerializeField, Min(1f)] private float _roomForgetSeconds = 4f;

        [Header("Kết nối")]
        [SerializeField, Min(1f)] private float _connectSeconds = 7f;
        [SerializeField, Min(1f)] private float _silenceSeconds = 6f;
        [Tooltip("Giữ chỗ cho người rớt mạng giữa trận.")]
        [SerializeField, Min(0f)] private float _reconnectSeconds = 60f;
        [Tooltip("Thời gian của mỗi lần thử nối trước khi bỏ và thử lại.")]
        [SerializeField, Min(0.5f)] private float _retrySeconds = 2f;

        [Header("Đồng bộ vị trí")]
        [SerializeField, Range(5, 60)] private int _posesPerSecond = 30;
        [Tooltip("Hiện người khác chậm lại một chút để chuyển động mượt khi mạng giật.")]
        [SerializeField, Range(0f, 0.5f)] private float _interpolationSeconds = 0.12f;
        [Tooltip("Chủ phòng chỉ lùi thời gian tối đa chừng này khi xét phát bắn.")]
        [SerializeField, Range(0f, 1f)] private float _maxRewindSeconds = 0.35f;

        [Header("Vùng trúng đạn của người chơi")]
        [SerializeField, Min(0.05f)] private float _bodyRadiusMeters = 0.3f;
        [Tooltip("Người đứng sau điện thoại chừng này.")]
        [SerializeField, Min(0f)] private float _bodyBehindPhoneMeters = 0.3f;
        [Tooltip("Đỉnh đầu cao hơn điện thoại chừng này.")]
        [SerializeField, Min(0f)] private float _headAbovePhoneMeters = 0.25f;

        [Header("Kiểm tra phát bắn")]
        [Tooltip("Điểm bắn được lệch tối đa chừng này so với vị trí điện thoại mà chủ phòng biết.")]
        [SerializeField, Min(0.05f)] private float _aimToleranceMeters = 0.5f;
        [SerializeField, Range(1f, 1.5f)] private float _fireRateTolerance = 1.1f;
        [Tooltip("Mạng dồn gói thì nhiều phát tới cùng lúc; cho dồn tối đa số phát của chừng này giây.")]
        [SerializeField, Range(0f, 1f)] private float _burstSeconds = 0.3f;
        [SerializeField, Range(0f, 1f)] private float _reloadToleranceSeconds = 0.25f;

        [Header("Luật đấu")]
        [SerializeField, Min(1f)] private float _health = 100f;
        [SerializeField, Min(0f)] private float _respawnSeconds = 5f;
        [SerializeField, Min(0f)] private float _spawnProtectionSeconds = 2f;
        [SerializeField, Min(0f)] private float _countdownSeconds = 5f;
        [SerializeField] private int[] _durationsSeconds = { 180, 300, 600 };
        [Tooltip("Số lần hạ để thắng sớm; 0 là không giới hạn.")]
        [SerializeField] private int[] _killLimits = { 0, 10, 20 };
        [Tooltip("Màu nhận diện của hai đội; tên đội trong vi.txt phải khớp với màu.")]
        [SerializeField] private Color[] _teamColors = { new Color(0f, 0.898f, 1f), new Color(1f, 0.54f, 0f) };

        [SerializeField] private SurvivalSettings _survival;

        public int GamePort => _gamePort;
        public int DiscoveryPort => _discoveryPort;
        public int MaxPlayers => _maxPlayers;
        public float BeaconSeconds => _beaconSeconds;
        public float RoomForgetSeconds => _roomForgetSeconds;
        public float ConnectSeconds => _connectSeconds;
        public float SilenceSeconds => _silenceSeconds;
        public float ReconnectSeconds => _reconnectSeconds;
        public float RetrySeconds => _retrySeconds;
        public float PoseInterval => 1f / _posesPerSecond;
        public float InterpolationSeconds => _interpolationSeconds;
        public float MaxRewindSeconds => _maxRewindSeconds;
        public float BodyRadiusMeters => _bodyRadiusMeters;
        public float BodyBehindPhoneMeters => _bodyBehindPhoneMeters;
        public float HeadAbovePhoneMeters => _headAbovePhoneMeters;
        public float AimToleranceMeters => _aimToleranceMeters;
        public float FireRateTolerance => _fireRateTolerance;
        public float BurstSeconds => _burstSeconds;
        public float ReloadToleranceSeconds => _reloadToleranceSeconds;
        public float Health => _health;
        public float RespawnSeconds => _respawnSeconds;
        public float SpawnProtectionSeconds => _spawnProtectionSeconds;
        public float CountdownSeconds => _countdownSeconds;
        public IReadOnlyList<int> DurationsSeconds => _durationsSeconds;
        public IReadOnlyList<int> KillLimits => _killLimits;
        public IReadOnlyList<Color> TeamColors => _teamColors;
        public SurvivalSettings Survival { get => _survival; internal set => _survival = value; }
    }
}
