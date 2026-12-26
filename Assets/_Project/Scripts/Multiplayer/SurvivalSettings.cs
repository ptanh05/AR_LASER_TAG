using System;
using System.Collections.Generic;
using UnityEngine;

namespace ARLaserTag.Multiplayer
{
    /// <summary>Huy chương của một trận Sinh Tồn, theo số đợt đã vượt qua.</summary>
    public enum SurvivalMedal
    {
        None,
        Bronze,
        Silver,
        Gold
    }

    /// <summary>Thông số một loại robot.</summary>
    [Serializable]
    public struct EnemyDefinition
    {
        [SerializeField] private string _name;
        [SerializeField, Min(1f)] private float _health;
        [Tooltip("Vùng trúng đạn hình cầu; hình robot trong game dùng cùng bán kính.")]
        [SerializeField, Min(0.05f)] private float _radiusMeters;
        [Tooltip("Bay chậm để không ai phải chạy theo hoặc giật mình.")]
        [SerializeField, Range(0f, 1.5f)] private float _metersPerSecond;
        [SerializeField, Min(0.5f)] private float _fireSeconds;
        [SerializeField, Min(1)] private int _firstWave;
        [Tooltip("Tỉ lệ xuất hiện so với các loại thường khác.")]
        [SerializeField, Min(0f)] private float _weight;
        [Tooltip("0 là loại thường, chọn ngẫu nhiên. Lớn hơn 0 là chỉ huy: mỗi chừng này đợt có một con, và luôn có ở đợt cuối.")]
        [SerializeField, Min(0)] private int _leadsEveryWaves;
        [SerializeField] private Color _color;

        public EnemyDefinition(string name, float health, float radiusMeters, float metersPerSecond, float fireSeconds,
            int firstWave, float weight, int leadsEveryWaves, Color color)
        {
            _name = name;
            _health = health;
            _radiusMeters = radiusMeters;
            _metersPerSecond = metersPerSecond;
            _fireSeconds = fireSeconds;
            _firstWave = firstWave;
            _weight = weight;
            _leadsEveryWaves = leadsEveryWaves;
            _color = color;
        }

        /// <summary>Tên để dễ tìm trong Inspector, không hiện trong game.</summary>
        public string Name => _name;
        public float Health => _health;
        public float RadiusMeters => _radiusMeters;
        public float MetersPerSecond => _metersPerSecond;
        public float FireSeconds => _fireSeconds;
        public int FirstWave => _firstWave;
        public float Weight => _weight;
        public bool IsLeader => _leadsEveryWaves > 0;
        public Color Color => _color;

        public bool LeadsWave(int wave, int lastWave) =>
            IsLeader && (wave == lastWave || wave % _leadsEveryWaves == 0);
    }

    /// <summary>Thông số chế độ Sinh Tồn; chơi cùng phòng và chơi một mình mỗi kiểu dùng một bộ.</summary>
    [CreateAssetMenu(menuName = "AR Laser Tag/Sinh tồn", fileName = "SurvivalSettings")]
    public sealed class SurvivalSettings : ScriptableObject
    {
        [Header("Trận")]
        [Tooltip("Số đợt để chủ phòng chọn khi tạo phòng.")]
        [SerializeField] private int[] _waveOptions = { 5, 8, 12 };
        [SerializeField, Min(0f)] private float _breakSeconds = 5f;
        [Tooltip("Hết mỗi đợt, người còn đứng được hồi chừng này phần máu.")]
        [SerializeField, Range(0f, 1f)] private float _healPerWave = 1f;
        [Tooltip("Rớt mạng chưa quá chừng này thì vẫn tính là còn đứng.")]
        [SerializeField, Min(0f)] private float _graceSeconds = 10f;
        [Tooltip("Vượt qua chừng này phần số đợt thì được huy chương bạc.")]
        [SerializeField, Range(0f, 1f)] private float _silverRatio = 0.5f;

        [Header("Số robot")]
        [SerializeField, Min(1f)] private float _firstWaveCount = 3f;
        [SerializeField, Min(0f)] private float _countPerWave = 1.5f;
        [Tooltip("Mỗi người thêm vào làm số robot tăng chừng này lần.")]
        [SerializeField, Min(0f)] private float _countPerExtraPlayer = 0.5f;
        [SerializeField, Range(1, 12)] private int _maxAlive = 6;
        [SerializeField, Min(0.1f)] private float _spawnSeconds = 1f;
        [Tooltip("Tắt: chỉ huy ra đầu tiên. Bật: chỉ huy ra sau khi mọi robot thường đã ra.")]
        [SerializeField] private bool _leadersLast;
        [Tooltip("Ở đợt có chỉ huy, số robot thường còn chừng này lần.")]
        [SerializeField, Range(0f, 1f)] private float _escortRatio = 1f;

        [Header("Chỗ bay, trong sân")]
        [SerializeField, Min(0.3f)] private float _lowestMeters = 1.2f;
        [SerializeField, Min(0.3f)] private float _highestMeters = 2f;
        [SerializeField, Min(0f)] private float _edgeMeters = 0.3f;
        [SerializeField, Min(0f)] private float _spawnDistanceMeters = 1.5f;
        [Tooltip("Đường bay cố giữ cách người chơi chừng này.")]
        [SerializeField, Min(0f)] private float _keepDistanceMeters = 1.2f;
        [SerializeField, Min(0f)] private float _apartMeters = 0.7f;

        [Header("Cầu năng lượng")]
        [SerializeField, Min(0f)] private float _firstShotSeconds = 3f;
        [Tooltip("Mỗi đợt sau bắn nhanh hơn chừng này.")]
        [SerializeField, Range(0f, 0.5f)] private float _fasterPerWave = 0.05f;
        [SerializeField, Range(0.1f, 1f)] private float _fastestRatio = 0.5f;
        [Tooltip("Bay chậm để kịp bắn vỡ mà không phải chạy né.")]
        [SerializeField, Range(0.2f, 3f)] private float _orbMetersPerSecond = 1.1f;
        [SerializeField, Min(0.02f)] private float _orbRadiusMeters = 0.17f;
        [SerializeField, Min(0f)] private float _orbDamage = 20f;
        [Tooltip("Bắn vỡ một quả cầu thì được hồi chừng này máu, để quay sang bắn cầu đáng công hơn là mặc kệ nó.")]
        [SerializeField, Min(0f)] private float _orbHeal;
        [SerializeField, Min(0.5f)] private float _orbSeconds = 8f;
        [SerializeField, Range(1, 12)] private int _maxOrbs = 4;

        [Header("Các loại robot, cùng thứ tự với hình robot trong SurvivalView")]
        [SerializeField] private EnemyDefinition[] _enemies =
        {
            new EnemyDefinition("Trinh Sát", 40f, 0.25f, 0.6f, 5f, 1, 3f, 0, new Color(0f, 0.898f, 1f)),
            new EnemyDefinition("Hộ Vệ", 90f, 0.27f, 0.35f, 4f, 2, 1f, 0, new Color(1f, 0.54f, 0f)),
            new EnemyDefinition("Chỉ Huy", 400f, 0.42f, 0.3f, 2.5f, 1, 0f, 4, new Color(0.69f, 0.15f, 1f))
        };

        public IReadOnlyList<int> WaveOptions => _waveOptions;
        public float BreakSeconds => _breakSeconds;
        public float HealPerWave => _healPerWave;
        public float GraceSeconds => _graceSeconds;
        public int MaxAlive => _maxAlive;
        public float SpawnSeconds => _spawnSeconds;
        public bool LeadersLast => _leadersLast;
        public float LowestMeters => _lowestMeters;
        public float HighestMeters => Mathf.Max(_lowestMeters, _highestMeters);
        public float EdgeMeters => _edgeMeters;
        public float SpawnDistanceMeters => _spawnDistanceMeters;
        public float KeepDistanceMeters => _keepDistanceMeters;
        public float ApartMeters => _apartMeters;
        public float FirstShotSeconds => _firstShotSeconds;
        public float OrbMetersPerSecond => _orbMetersPerSecond;
        public float OrbRadiusMeters => _orbRadiusMeters;
        public float OrbDamage => _orbDamage;
        public float OrbHeal => _orbHeal;
        public float OrbSeconds => _orbSeconds;
        public int MaxOrbs => _maxOrbs;
        public IReadOnlyList<EnemyDefinition> Enemies => _enemies;

        /// <summary>Số robot thường của một đợt, chưa kể chỉ huy.</summary>
        public int CountFor(int wave, int players) => Mathf.Max(1, Mathf.CeilToInt(
            (_firstWaveCount + _countPerWave * (wave - 1)) * (1f + _countPerExtraPlayer * (players - 1)) - 0.001f));

        /// <summary>Số robot thường đi cùng chỉ huy.</summary>
        public int EscortFor(int wave, int players) => Mathf.CeilToInt(CountFor(wave, players) * _escortRatio - 0.001f);

        /// <summary>Khoảng cách giữa hai phát bắn của một robot ở một đợt.</summary>
        public float FireSecondsFor(int kind, int wave) =>
            _enemies[kind].FireSeconds * Mathf.Max(_fastestRatio, 1f - _fasterPerWave * (wave - 1));

        public bool HasLeader(int wave, int lastWave)
        {
            foreach (EnemyDefinition enemy in _enemies)
                if (enemy.LeadsWave(wave, lastWave)) return true;
            return false;
        }

        public SurvivalMedal MedalFor(int cleared, int waves)
        {
            if (cleared <= 0) return SurvivalMedal.None;
            if (cleared >= waves) return SurvivalMedal.Gold;
            return cleared >= waves * _silverRatio ? SurvivalMedal.Silver : SurvivalMedal.Bronze;
        }
    }
}
