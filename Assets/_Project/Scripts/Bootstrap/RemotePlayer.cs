using ARLaserTag.Combat;
using ARLaserTag.Multiplayer;
using TMPro;
using UnityEngine;

namespace ARLaserTag.Bootstrap
{
    /// <summary>
    /// Hình người chơi khác, ghép từ mũ, áo giáp và khẩu súng ở đúng chỗ điện thoại của họ.
    /// Vùng va chạm chỉ để tia bắn dừng lại cho đẹp; mất máu hay không do chủ phòng kết luận.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class RemotePlayer : MonoBehaviour, IDamageable
    {
        private static readonly int s_BaseColor = Shader.PropertyToID("_BaseColor");

        [SerializeField] private CapsuleCollider _collider;
        [SerializeField] private Transform _head;
        [SerializeField] private Transform _torso;
        [SerializeField] private Transform _gun;
        [SerializeField] private Transform _label;
        [SerializeField] private TMP_Text _nameText;
        [SerializeField] private GameObject _lostText;
        [SerializeField] private GameObject _shield;

        [Tooltip("Các phần đổi màu theo người chơi.")]
        [SerializeField] private Renderer[] _tinted;

        [Tooltip("Khoảng từ đỉnh đầu xuống giữa mũ, tính bằng mét.")]
        [SerializeField, Min(0f)] private float _headBelowTop = 0.16f;

        [Tooltip("Khoảng từ đỉnh đầu xuống giữa áo giáp, tính bằng mét.")]
        [SerializeField, Min(0f)] private float _torsoBelowTop = 0.55f;

        [SerializeField, Min(0f)] private float _labelAboveTop = 0.18f;

        /// <summary>Giữa người, trong tọa độ thế giới.</summary>
        public Vector3 Center => _torso.position;

        public bool IsShown => gameObject.activeSelf;

        /// <param name="isAlly">Đồng đội không chặn tia bắn của mình.</param>
        public void Setup(string playerName, Color color, bool isAlly)
        {
            _collider.enabled = !isAlly;
            _nameText.text = playerName;
            _nameText.color = color;
            var tint = new MaterialPropertyBlock();
            tint.SetColor(s_BaseColor, color);
            foreach (Renderer part in _tinted) part.SetPropertyBlock(tint);
            Hide();
        }

        public void Hide()
        {
            if (gameObject.activeSelf) gameObject.SetActive(false);
        }

        /// <param name="phone">Vị trí điện thoại trong tọa độ sân.</param>
        public void Show(Pose phone, MultiplayerSettings settings, bool isTracking, bool isProtected, Vector3 viewer)
        {
            if (!gameObject.activeSelf) gameObject.SetActive(true);
            var body = new PlayerBody(phone, settings);
            transform.localPosition = body.Foot;
            _collider.radius = body.Radius;
            _collider.height = body.Height;
            _collider.center = new Vector3(0f, body.Height * 0.5f, 0f);

            Quaternion yaw = Quaternion.Euler(0f, Core.ArenaFrame.HorizontalYaw(phone.rotation), 0f);
            _head.localPosition = new Vector3(0f, body.Height - _headBelowTop, 0f);
            _head.localRotation = phone.rotation;
            _torso.localPosition = new Vector3(0f, Mathf.Max(0.2f, body.Height - _torsoBelowTop), 0f);
            _torso.localRotation = yaw;
            _gun.localPosition = phone.position - body.Foot;
            _gun.localRotation = phone.rotation;

            _label.localPosition = new Vector3(0f, body.Height + _labelAboveTop, 0f);
            // Chữ luôn quay mặt về người đang nhìn.
            Vector3 away = _label.position - viewer;
            away.y = 0f;
            if (away.sqrMagnitude > 0.0001f) _label.rotation = Quaternion.LookRotation(away);

            if (_lostText.activeSelf == isTracking) _lostText.SetActive(!isTracking);
            if (_shield.activeSelf != isProtected) _shield.SetActive(isProtected);
        }

        public DamageResult TakeDamage(float amount) => DamageResult.None;
    }
}
