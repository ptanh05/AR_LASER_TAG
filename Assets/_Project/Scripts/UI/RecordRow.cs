using System;
using ARLaserTag.Player;
using TMPro;
using UnityEngine;

namespace ARLaserTag.UI
{
    /// <summary>Một dòng trong bảng xếp hạng.</summary>
    [DisallowMultipleComponent]
    public sealed class RecordRow : MonoBehaviour
    {
        [SerializeField] private TMP_Text _rankText;
        [SerializeField] private TMP_Text _scoreText;
        [SerializeField] private TMP_Text _killsText;
        [SerializeField] private TMP_Text _accuracyText;
        [SerializeField] private TMP_Text _dateText;

        public void Show(int rank, MatchRecord record, TextCatalog texts)
        {
            _rankText.text = rank.ToString();
            _scoreText.text = record.score.ToString("N0", TextCatalog.Numbers);
            _killsText.text = record.kills.ToString("N0", TextCatalog.Numbers);
            _accuracyText.text = texts.Format("format.percent", record.shots > 0 ? 100f * record.hits / record.shots : 0f);
            _dateText.text = new DateTime(record.utcTicks, DateTimeKind.Utc).ToLocalTime()
                .ToString("dd/MM/yyyy", System.Globalization.CultureInfo.InvariantCulture);
        }
    }
}
