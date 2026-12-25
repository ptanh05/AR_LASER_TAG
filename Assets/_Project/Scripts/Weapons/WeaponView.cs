using System;
using UnityEngine;

namespace ARLaserTag.Weapons
{
    /// <summary>Mô hình một khẩu súng trên màn hình. Chỉ hiển thị trạng thái được đưa vào, không tự quyết định gì.</summary>
    [DisallowMultipleComponent]
    public sealed class WeaponView : MonoBehaviour
    {
        private static readonly int s_Glow = Shader.PropertyToID("_Glow");

        [SerializeField] private Transform _muzzle;
        [Tooltip("Chỉ có ở súng đôi.")]
        [SerializeField] private Transform _leftMuzzle;
        [SerializeField] private Transform[] _magazines = { };
        [SerializeField] private Renderer[] _renderers = { };

        private Transform[] _parts;
        private Vector3[] _partPositions;
        private Vector3[] _magazinePositions;
        private MaterialPropertyBlock _block;
        private WeaponPresentation _presentation;
        private float _shownGlow = -1f;

        public Vector3 MuzzlePosition(bool left) => (left && _leftMuzzle != null ? _leftMuzzle : _muzzle).position;

        public void Setup(WeaponPresentation presentation)
        {
            _presentation = presentation;
            _block = new MaterialPropertyBlock();

            int count = presentation.MovingParts.Count;
            _parts = new Transform[count];
            _partPositions = new Vector3[count];
            for (int i = 0; i < count; i++)
            {
                string part = presentation.MovingParts[i].Name;
                _parts[i] = transform.Find(part);
                if (_parts[i] == null) throw new InvalidOperationException($"{name} không có bộ phận {part}.");
                _partPositions[i] = _parts[i].localPosition;
            }

            _magazinePositions = new Vector3[_magazines.Length];
            for (int i = 0; i < _magazines.Length; i++) _magazinePositions[i] = _magazines[i].localPosition;
        }

        /// <summary>Đặt các bộ phận theo độ giật của từng nòng và vị trí băng đạn.</summary>
        public void Pose(float kick, float leftKick, float magazineOut, float magazineDrop, float deltaTime)
        {
            for (int i = 0; i < _parts.Length; i++)
            {
                WeaponPresentation.MovingPart motion = _presentation.MovingParts[i];
                float amount = motion.FollowsLeftMuzzle ? leftKick : kick;
                _parts[i].localPosition = _partPositions[i] + motion.RecoilOffset * amount;
                if (motion.SpinPerSecond != Vector3.zero)
                    _parts[i].localRotation *= Quaternion.Euler(motion.SpinPerSecond * deltaTime);
            }

            for (int i = 0; i < _magazines.Length; i++)
            {
                _magazines[i].localPosition = _magazinePositions[i] + Vector3.down * (magazineDrop * magazineOut);
                _magazines[i].gameObject.SetActive(magazineOut < 1f);
            }
        }

        public void SetGlow(float glow)
        {
            if (Mathf.Approximately(glow, _shownGlow)) return;
            _shownGlow = glow;
            _block.SetFloat(s_Glow, glow);
            foreach (Renderer part in _renderers) part.SetPropertyBlock(_block);
        }
    }
}
