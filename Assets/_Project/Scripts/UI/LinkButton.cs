using UnityEngine;
using UnityEngine.UI;

namespace ARLaserTag.UI
{
    /// <summary>Nút mở một trang web bằng trình duyệt của điện thoại.</summary>
    [RequireComponent(typeof(Button))]
    public sealed class LinkButton : MonoBehaviour
    {
        [SerializeField] private string _url;

        public string Url => _url;

        private void Awake() => GetComponent<Button>().onClick.AddListener(() => Application.OpenURL(_url));
    }
}
