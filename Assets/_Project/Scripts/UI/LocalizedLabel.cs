using TMPro;
using UnityEngine;

namespace ARLaserTag.UI
{
    /// <summary>Gắn một dòng chữ cố định trên giao diện với khóa trong <see cref="TextCatalog"/>.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(TMP_Text))]
    public sealed class LocalizedLabel : MonoBehaviour
    {
        [SerializeField] private string _key;

        public string Key => _key;

        public void Apply(TextCatalog texts) => GetComponent<TMP_Text>().text = texts.Get(_key);
    }
}
