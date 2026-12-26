using System;
using ARLaserTag.Player;
using TMPro;
using UnityEngine;

namespace ARLaserTag.UI
{
    /// <summary>Một nhiệm vụ hôm nay: việc cần làm và đã làm được bao nhiêu.</summary>
    [DisallowMultipleComponent]
    public sealed class QuestRow : MonoBehaviour
    {
        [SerializeField] private TMP_Text _nameText;
        [SerializeField] private TMP_Text _amountText;
        [SerializeField] private RectTransform _fill;
        [SerializeField] private GameObject _doneMark;

        public void Show(TextCatalog texts, QuestStatus status)
        {
            int target = status.Quest.Target;
            _nameText.text = texts.Format(KeyOf(status.Quest.Kind), target);
            _amountText.text = texts.Format("quest.amount", Mathf.FloorToInt(status.Amount), target);
            _amountText.gameObject.SetActive(!status.Done);
            _doneMark.SetActive(status.Done);
            _fill.anchorMax = new Vector2(status.Done ? 1f : status.Amount / target, 1f);
        }

        private static string KeyOf(QuestKind kind) => kind switch
        {
            QuestKind.Hits => "quest.hits",
            QuestKind.Kills => "quest.kills",
            QuestKind.Matches => "quest.matches",
            QuestKind.Minutes => "quest.minutes",
            QuestKind.Waves => "quest.waves",
            QuestKind.Orbs => "quest.orbs",
            QuestKind.Accuracy => "quest.accuracy",
            QuestKind.Boss => "quest.boss",
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        };
    }
}
