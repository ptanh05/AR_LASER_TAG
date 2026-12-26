using System;
using ARLaserTag.Gameplay;
using UnityEngine;

namespace ARLaserTag.UI
{
    public sealed class ModeSelectScreen : MenuScreen
    {
        [Tooltip("Mỗi thẻ ứng với một chế độ trong MatchSettings, theo thứ tự.")]
        [SerializeField] private ModeCard[] _cards;

        public event Action<MatchMode> Selected;

        protected override void OnSetup()
        {
            for (int i = 0; i < _cards.Length; i++)
            {
                MatchMode mode = Context.Matches.Modes[i];
                _cards[i].Button.onClick.AddListener(() => Selected?.Invoke(mode));
            }
        }

        protected override void Refresh()
        {
            for (int i = 0; i < _cards.Length; i++)
            {
                MatchMode mode = Context.Matches.Modes[i];
                string bestText;
                if (mode.IsSurvival)
                {
                    int best = Context.Player.SoloSurvivalBestWave;
                    bestText = best > 0
                        ? Texts.Format("mode.survival_best", best)
                        : Texts.Get("mode.no_record");
                }
                else
                {
                    int best = Context.Player.BestScore(mode.Id);
                    bestText = !mode.IsTimed ? Texts.Get("mode.unranked")
                        : best > 0 ? Texts.Format("mode.best", best)
                        : Texts.Get("mode.no_best");
                }
                _cards[i].Show(Context.ModeName(mode), Texts.Get($"mode.{mode.Id}.desc"), bestText);
            }
        }
    }
}
