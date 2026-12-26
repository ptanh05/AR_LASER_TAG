using System.Collections.Generic;
using ARLaserTag.Multiplayer;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ARLaserTag.UI
{
    /// <summary>Phòng chờ: mã phòng, người trong phòng, súng mang theo và các bước trước khi đấu.</summary>
    public sealed class LobbyScreen : MenuScreen
    {
        [SerializeField] private TMP_Text _codeText;
        [SerializeField] private TMP_Text _rulesText;
        [SerializeField] private LobbyRow[] _rows;
        [SerializeField] private WeaponCell _primarySlot;
        [SerializeField] private WeaponCell _secondarySlot;
        [SerializeField] private Button _calibrateButton;
        [SerializeField] private TMP_Text _calibrateText;
        [SerializeField] private Button _readyButton;
        [SerializeField] private TMP_Text _readyText;
        [SerializeField] private Button _startButton;
        [SerializeField] private TMP_Text _hintText;

        private RoomClient _client;
        private string _code;
        private bool _online;

        public Button PrimaryButton => _primarySlot.Button;
        public Button SecondaryButton => _secondarySlot.Button;
        public Button CalibrateButton => _calibrateButton;
        public Button ReadyButton => _readyButton;
        public Button StartButton => _startButton;
        public IReadOnlyList<LobbyRow> Rows => _rows;
        public string Code => _codeText.text;
        public string Hint => _hintText.text;

        public void Show(RoomClient client, string code, bool online)
        {
            _client = client;
            _code = code;
            _online = online;
            if (IsOpen) Refresh();
        }

        protected override void Refresh()
        {
            RoomState state = _client?.State;
            if (state == null) return;
            RoomPlayer me = _client.Me;

            _codeText.text = _code;
            _rulesText.text = Texts.Format("lobby.rules", state.Rules.DurationSeconds / 60,
                CreateRoomScreen.KillLimitText(Texts, state.Rules.KillLimit));
            for (int i = 0; i < _rows.Length; i++)
            {
                RoomPlayer player = i < state.Players.Count ? state.Players[i] : null;
                _rows[i].Show(player, player != null && player == me, Context.Weapons, Texts);
            }
            _primarySlot.Show(Context.Primary, Texts.Get("weapon.primary"), false);
            _secondarySlot.Show(Context.Secondary, Texts.Get("weapon.secondary"), false);

            bool host = me != null && me.IsHost;
            bool calibrated = me != null && me.Calibrated;
            bool ready = me != null && me.Ready;
            _calibrateText.text = Texts.Get(calibrated ? "lobby.recalibrate" : "lobby.calibrate");
            _calibrateButton.interactable = _online;
            _readyButton.gameObject.SetActive(!host);
            _readyButton.interactable = _online && calibrated;
            _readyText.text = Texts.Get(ready ? "lobby.cancel_ready" : "lobby.get_ready");
            _startButton.gameObject.SetActive(host);
            _startButton.interactable = _online && state.CanStart;
            _hintText.text = Texts.Get(Hints(state, host, calibrated, ready));
        }

        // Luôn nói việc cần làm tiếp theo.
        private string Hints(RoomState state, bool host, bool calibrated, bool ready)
        {
            if (!_online) return "lobby.hint_reconnecting";
            if (!calibrated) return "lobby.hint_calibrate";
            if (!host) return ready ? "lobby.hint_wait_host" : "lobby.hint_ready";
            if (state.Players.Count < 2) return "lobby.hint_need_players";
            return state.CanStart ? "lobby.hint_start" : "lobby.hint_wait_players";
        }
    }
}
