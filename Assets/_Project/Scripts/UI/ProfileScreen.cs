using ARLaserTag.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ARLaserTag.UI
{
    /// <summary>Đổi tên, đổi ảnh đại diện và xem thống kê.</summary>
    public sealed class ProfileScreen : MenuScreen
    {
        [SerializeField] private AvatarSet _avatars;
        [SerializeField] private Image _avatar;
        [SerializeField] private TMP_InputField _nameInput;
        [SerializeField] private LevelBar _level;

        [Tooltip("Mỗi nút ứng với một ảnh trong bộ, theo thứ tự.")]
        [SerializeField] private Button[] _avatarButtons;
        [SerializeField] private GameObject[] _avatarMarks;

        [Header("Thống kê")]
        [SerializeField] private TMP_Text _matchesText;
        [SerializeField] private TMP_Text _killsText;
        [SerializeField] private TMP_Text _accuracyText;
        [SerializeField] private TMP_Text _timeText;
        [SerializeField] private TMP_Text _versusText;
        [SerializeField] private TMP_Text _survivalText;
        [SerializeField] private TMP_Text _soloSurvivalText;

        protected override void OnSetup()
        {
            _nameInput.characterLimit = PlayerDataService.MaxNameLength;
            _nameInput.onEndEdit.AddListener(SetName);
            for (int i = 0; i < _avatarButtons.Length; i++)
            {
                int index = i;
                _avatarButtons[i].onClick.AddListener(() =>
                {
                    Context.Player.SetAvatar(index);
                    Refresh();
                });
            }
        }

        protected override void Refresh()
        {
            PlayerDataService player = Context.Player;
            _nameInput.SetTextWithoutNotify(player.Name);
            _level.Show(Texts, Context.Progress);
            Sprite current = _avatars.Get(player.Avatar);
            _avatar.sprite = current;
            for (int i = 0; i < _avatarMarks.Length; i++) _avatarMarks[i].SetActive(_avatars.Get(i) == current);

            PlayerStats stats = player.Stats;
            _matchesText.text = stats.matches.ToString("N0", TextCatalog.Numbers);
            _killsText.text = stats.kills.ToString("N0", TextCatalog.Numbers);
            _accuracyText.text = Texts.Format("format.percent", stats.shots > 0 ? 100f * stats.hits / stats.shots : 0f);
            _timeText.text = Texts.Format("format.minutes", stats.playSeconds / 60f);
            _versusText.text = Texts.Format("profile.versus_value", stats.versusMatches, stats.versusWins);
            _survivalText.text = Texts.Format("profile.survival_value", stats.survivalBestWave, stats.survivalGold);
            _soloSurvivalText.text = Texts.Format("profile.survival_solo_value", stats.soloSurvivalBestWave);
        }

        private void SetName(string name)
        {
            // Rời màn hình cũng kết thúc việc gõ; chỉ lưu khi tên thật sự đổi.
            if (PlayerDataService.CleanName(name) != Context.Player.Name) Context.Player.SetName(name);
            Refresh();
        }
    }
}
