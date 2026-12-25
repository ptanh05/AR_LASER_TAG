using ARLaserTag.Gameplay;
using TMPro;
using UnityEngine;

namespace ARLaserTag.UI
{
    /// <summary>Đồng hồ, điểm, chuỗi hạ và số đếm ngược trong ván chơi.</summary>
    public sealed class MatchHud : MonoBehaviour
    {
        [SerializeField] private TMP_Text _timeText;
        [SerializeField] private TMP_Text _scoreText;
        [SerializeField] private TMP_Text _multiplierText;
        [SerializeField] private TMP_Text _countdownText;
        [SerializeField] private Color _timeColor = Color.white;
        [SerializeField] private Color _lastSecondsColor = new Color(1f, 0.54f, 0f);
        [SerializeField, Min(0)] private int _lastSeconds = 10;

        private PracticeMatch _match;
        private int _shownTime;
        private int _shownScore;
        private int _shownMultiplier;
        private int _shownCountdown;

        /// <summary>Theo dõi một ván; null để ẩn.</summary>
        public void Show(PracticeMatch match)
        {
            _match = match;
            _shownTime = _shownScore = _shownMultiplier = _shownCountdown = -1;
            gameObject.SetActive(match != null);
            _countdownText.gameObject.SetActive(false);
            if (match != null) Update();
        }

        // Chỉ ghi lại chữ khi giá trị đổi, vì mỗi lần ghi là một lần dựng lại lưới chữ.
        private void Update()
        {
            if (_match == null) return;

            int time = _match.Mode.IsTimed ? Mathf.CeilToInt(_match.TimeRemaining) : Mathf.FloorToInt(_match.Elapsed);
            if (time != _shownTime)
            {
                _shownTime = time;
                _timeText.text = TextCatalog.Clock(time);
                _timeText.color = _match.Mode.IsTimed && time <= _lastSeconds ? _lastSecondsColor : _timeColor;
            }
            if (_match.Score != _shownScore)
            {
                _shownScore = _match.Score;
                _scoreText.text = _shownScore.ToString("N0", TextCatalog.Numbers);
            }
            if (_match.Multiplier != _shownMultiplier)
            {
                _shownMultiplier = _match.Multiplier;
                _multiplierText.gameObject.SetActive(_shownMultiplier > 1);
                _multiplierText.SetText("×{0}", _shownMultiplier);
            }
            if (_match.CountdownNumber != _shownCountdown)
            {
                _shownCountdown = _match.CountdownNumber;
                _countdownText.gameObject.SetActive(_shownCountdown > 0);
                _countdownText.SetText("{0}", _shownCountdown);
            }
        }
    }
}
