using System.Collections.Generic;
using ARLaserTag.Player;
using TMPro;
using UnityEngine;

namespace ARLaserTag.UI
{
    /// <summary>Kinh nghiệm vừa nhận sau một ván, đặt trong các màn hình kết quả.</summary>
    [DisallowMultipleComponent]
    public sealed class XpStrip : MonoBehaviour
    {
        [SerializeField] private TMP_Text _gainText;
        [SerializeField] private TMP_Text _newsText;
        [SerializeField] private LevelBar _level;

        public string News => _newsText.text;

        public void Show(TextCatalog texts, ProgressReport report)
        {
            _gainText.text = texts.Format("progress.gained", report.Xp);
            _level.Show(texts, report.After, report.Title);

            var news = new List<string>();
            if (report.LeveledUp) news.Add(texts.Format("progress.level_up", report.After.Level));
            if (report.TitleIsNew) news.Add(texts.Format("progress.new_title", report.Title.Name));
            if (report.Completed.Count > 0) news.Add(texts.Format("progress.quests_done", report.Completed.Count));
            // Dòng này dài và ván nào sau đó cũng báo lại, nên nhường chỗ cho tin vui.
            if (report.Capped && news.Count == 0) news.Add(texts.Get("progress.capped"));
            _newsText.text = string.Join("  ·  ", news);
        }
    }
}
