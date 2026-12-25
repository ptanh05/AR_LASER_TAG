using UnityEngine;

namespace ARLaserTag.Gameplay
{
    /// <summary>Quay đều một bộ phận trang trí, như cánh quạt của drone.</summary>
    [DisallowMultipleComponent]
    public sealed class Spinner : MonoBehaviour
    {
        [SerializeField] private Vector3 _axis = Vector3.up;
        [SerializeField] private float _degreesPerSecond = 90f;

        private void Update() => transform.Rotate(_axis, _degreesPerSecond * Time.deltaTime, Space.Self);
    }
}
