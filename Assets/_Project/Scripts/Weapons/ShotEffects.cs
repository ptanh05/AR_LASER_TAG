using UnityEngine;

namespace ARLaserTag.Weapons
{
    /// <summary>
    /// Hiệu ứng tạm cho tia laser, đạn bay và vụ nổ; M5 sẽ thay bằng hiệu ứng chính thức.
    /// Mọi đối tượng được tạo sẵn một lần rồi dùng lại, không tạo mới khi bắn.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ShotEffects : MonoBehaviour
    {
        private const int k_PoolSize = 16;
        private static readonly int s_BaseColor = Shader.PropertyToID("_BaseColor");

        [SerializeField] private WeaponSettings _settings;
        [SerializeField] private Material _material;
        [SerializeField] private Mesh _beamMesh;
        [SerializeField] private Mesh _ballMesh;

        private sealed class Effect
        {
            public Renderer Renderer;
            public Vector3 StartScale;
            public Vector3 EndScale;
            public Color Color;
            public float Seconds;
            public float Age;
        }

        private readonly Effect[] _beams = new Effect[k_PoolSize];
        private readonly Effect[] _bursts = new Effect[k_PoolSize];
        private readonly Renderer[] _projectiles = new Renderer[k_PoolSize];
        private MaterialPropertyBlock _block;
        private int _nextBeam;
        private int _nextBurst;
        private int _shownProjectiles;

        private void Awake()
        {
            _block = new MaterialPropertyBlock();
            for (int i = 0; i < k_PoolSize; i++)
            {
                _beams[i] = new Effect { Renderer = CreateRenderer("Beam", _beamMesh) };
                _bursts[i] = new Effect { Renderer = CreateRenderer("Burst", _ballMesh) };
                _projectiles[i] = CreateRenderer("Projectile", _ballMesh);
            }
        }

        public void PlayBeam(Vector3 from, Vector3 to, Color color)
        {
            Vector3 path = to - from;
            float length = path.magnitude;
            if (length < 1e-3f) return;

            float thickness = _settings.BeamThicknessMeters;
            Play(_beams[_nextBeam], (from + to) * 0.5f, Quaternion.LookRotation(path),
                new Vector3(thickness, thickness, length), new Vector3(0f, 0f, length), color, _settings.BeamSeconds);
            _nextBeam = (_nextBeam + 1) % k_PoolSize;
        }

        public void PlayImpact(Vector3 point, Color color) => PlayBlast(point, _settings.ImpactRadiusMeters, color);

        public void PlayBlast(Vector3 point, float radius, Color color)
        {
            Play(_bursts[_nextBurst], point, Quaternion.identity,
                Vector3.one * (radius * 0.5f), Vector3.one * (radius * 2f), color, _settings.BurstSeconds);
            _nextBurst = (_nextBurst + 1) % k_PoolSize;
        }

        /// <summary>Hiện viên đạn thứ <paramref name="index"/>; gọi lại mỗi khung hình.</summary>
        public void ShowProjectile(int index, Vector3 position, float radius, Color color)
        {
            if (index >= k_PoolSize) return;
            Renderer ball = _projectiles[index];
            ball.transform.position = position;
            ball.transform.localScale = Vector3.one * (radius * 2f);
            SetColor(ball, color);
        }

        public void SetProjectileCount(int count)
        {
            count = Mathf.Min(count, k_PoolSize);
            if (count == _shownProjectiles) return;
            for (int i = 0; i < k_PoolSize; i++) _projectiles[i].enabled = i < count;
            _shownProjectiles = count;
        }

        private void Update()
        {
            Advance(_beams);
            Advance(_bursts);
        }

        private void Advance(Effect[] effects)
        {
            foreach (Effect effect in effects)
            {
                if (!effect.Renderer.enabled) continue;
                effect.Age += Time.deltaTime;
                float t = effect.Age / effect.Seconds;
                if (t >= 1f)
                {
                    effect.Renderer.enabled = false;
                    continue;
                }
                effect.Renderer.transform.localScale = Vector3.Lerp(effect.StartScale, effect.EndScale, t);
                Color color = effect.Color;
                color.a *= 1f - t;
                SetColor(effect.Renderer, color);
            }
        }

        private void Play(
            Effect effect, Vector3 position, Quaternion rotation, Vector3 startScale, Vector3 endScale, Color color,
            float seconds)
        {
            effect.StartScale = startScale;
            effect.EndScale = endScale;
            effect.Color = color;
            effect.Seconds = seconds;
            effect.Age = 0f;
            effect.Renderer.transform.SetPositionAndRotation(position, rotation);
            effect.Renderer.transform.localScale = startScale;
            SetColor(effect.Renderer, color);
            effect.Renderer.enabled = true;
        }

        private void SetColor(Renderer target, Color color)
        {
            _block.SetColor(s_BaseColor, color);
            target.SetPropertyBlock(_block);
        }

        private Renderer CreateRenderer(string objectName, Mesh mesh)
        {
            var go = new GameObject(objectName);
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var meshRenderer = go.AddComponent<MeshRenderer>();
            meshRenderer.sharedMaterial = _material;
            meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            meshRenderer.receiveShadows = false;
            meshRenderer.enabled = false;
            return meshRenderer;
        }
    }
}
