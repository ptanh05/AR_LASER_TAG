using UnityEngine;

namespace ARLaserTag.Weapons
{
    /// <summary>
    /// Tia laser, chớp đầu nòng, tia lửa và vụ nổ. Mọi hạt nằm trong vài hệ hạt có giới hạn số lượng
    /// và mọi tia được tạo sẵn, nên bắn không tạo đối tượng mới.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ShotEffects : MonoBehaviour
    {
        [SerializeField] private WeaponSettings _settings;
        [SerializeField] private LineRenderer[] _beams = { };
        [SerializeField] private ParticleSystem _flash;
        [SerializeField] private ParticleSystem _glow;
        [SerializeField] private ParticleSystem _ring;
        [SerializeField] private ParticleSystem _electric;
        [SerializeField] private ParticleSystem _sparks;
        [Tooltip("Đạn đang bay; vị trí được đặt lại mỗi khung hình.")]
        [SerializeField] private ParticleSystem _projectiles;

        private Color[] _beamColors;
        private float[] _beamAges;
        private ParticleSystem.Particle[] _projectileParticles;
        private int _nextBeam;
        private int _projectileCount;

        /// <summary>Tổng số hạt đang sống, dùng để kiểm tra ngân sách.</summary>
        public int LiveParticles =>
            _flash.particleCount + _glow.particleCount + _ring.particleCount + _electric.particleCount
            + _sparks.particleCount + _projectiles.particleCount;

        public int VisibleBeams
        {
            get
            {
                int count = 0;
                foreach (LineRenderer beam in _beams)
                    if (beam.enabled) count++;
                return count;
            }
        }

        private void Awake()
        {
            _beamColors = new Color[_beams.Length];
            _beamAges = new float[_beams.Length];
            _projectileParticles = new ParticleSystem.Particle[_projectiles.main.maxParticles];
            foreach (LineRenderer beam in _beams) beam.enabled = false;
        }

        public void PlayMuzzleFlash(Vector3 muzzle, float size, Color color)
        {
            Emit(_flash, muzzle, Vector3.zero, size, color);
            Emit(_glow, muzzle, Vector3.zero, size * 1.6f, color);
        }

        public void PlayBeam(Vector3 from, Vector3 to, Color color)
        {
            if ((to - from).sqrMagnitude < 1e-6f) return;
            LineRenderer beam = _beams[_nextBeam];
            beam.SetPosition(0, from);
            beam.SetPosition(1, to);
            _beamColors[_nextBeam] = color;
            _beamAges[_nextBeam] = 0f;
            ShowBeam(_nextBeam, 1f);
            beam.enabled = true;
            _nextBeam = (_nextBeam + 1) % _beams.Length;
        }

        /// <summary>Tia lửa bắn ngược về phía người bắn.</summary>
        public void PlayImpact(Vector3 point, Vector3 shotDirection, Color color)
        {
            float size = _settings.ImpactMeters;
            Emit(_glow, point, Vector3.zero, size * 2f, color);
            Emit(_flash, point, Vector3.zero, size * 1.5f, color);
            EmitSparks(point, -shotDirection, _settings.ImpactSparks, _settings.SparkSpeed, color);
        }

        public void PlayBlast(Vector3 point, float radius, Color color)
        {
            // Vòng sáng nở tới đúng bán kính gây sát thương.
            Emit(_ring, point, Vector3.zero, radius * 2f, color);
            Emit(_flash, point, Vector3.zero, radius * 1.6f, color);
            Emit(_glow, point, Vector3.zero, radius * 1.8f, color);
            Emit(_electric, point, Vector3.zero, radius * 1.4f, color);
            EmitSparks(point, Vector3.zero, _settings.BlastSparks, _settings.SparkSpeed * (1f + radius), color);
        }

        /// <summary>Mục tiêu vừa vỡ.</summary>
        public void PlayBreak(Vector3 point, Color color) => PlayBlast(point, _settings.BreakMeters, color);

        /// <summary>Đặt viên đạn thứ <paramref name="index"/> cho khung hình này; gọi trước <see cref="ShowProjectiles"/>.</summary>
        public void SetProjectile(int index, Vector3 position, float radius, Color color, bool leaveTrail)
        {
            if (index >= _projectileParticles.Length) return;
            ref ParticleSystem.Particle p = ref _projectileParticles[index];
            p.position = position;
            p.startSize = radius * _settings.ProjectileGlowScale;
            p.startColor = color;
            // Hạt sống tới khi danh sách được đặt lại ở khung hình sau.
            p.startLifetime = p.remainingLifetime = 1f;
            if (leaveTrail) Emit(_glow, position, Vector3.zero, radius * 3f, color);
        }

        public void ShowProjectiles(int count)
        {
            count = Mathf.Min(count, _projectileParticles.Length);
            if (count == 0 && _projectileCount == 0) return;
            _projectiles.SetParticles(_projectileParticles, count);
            _projectileCount = count;
        }

        /// <summary>Xóa ngay mọi hiệu ứng, vì vị trí của chúng không còn khớp với phòng thật.</summary>
        public void Clear()
        {
            ShowProjectiles(0);
            _flash.Clear();
            _glow.Clear();
            _ring.Clear();
            _electric.Clear();
            _sparks.Clear();
            foreach (LineRenderer beam in _beams) beam.enabled = false;
        }

        private void Update()
        {
            for (int i = 0; i < _beams.Length; i++)
            {
                if (!_beams[i].enabled) continue;
                _beamAges[i] += Time.deltaTime;
                float left = 1f - _beamAges[i] / _settings.BeamSeconds;
                if (left <= 0f) _beams[i].enabled = false;
                else ShowBeam(i, left);
            }
        }

        private void ShowBeam(int index, float strength)
        {
            LineRenderer beam = _beams[index];
            beam.widthMultiplier = _settings.BeamMeters * Mathf.Lerp(0.4f, 1f, strength);
            Color color = _beamColors[index];
            color.a = strength;
            beam.startColor = beam.endColor = color;
        }

        private void EmitSparks(Vector3 point, Vector3 bias, int count, float speed, Color color)
        {
            for (int i = 0; i < count; i++)
            {
                Vector3 direction = (Random.onUnitSphere + bias).normalized;
                Emit(_sparks, point, direction * (speed * Random.Range(0.4f, 1f)),
                    _settings.SparkMeters * Random.Range(0.6f, 1f), color);
            }
        }

        private static void Emit(ParticleSystem system, Vector3 position, Vector3 velocity, float size, Color color)
        {
            var particle = new ParticleSystem.EmitParams
            {
                position = position,
                velocity = velocity,
                startSize = size,
                startColor = color,
            };
            system.Emit(particle, 1);
        }
    }
}
