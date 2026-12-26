using System;
using System.Collections.Generic;
using System.Net;
using ARLaserTag.Multiplayer;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ARLaserTag.UI
{
    /// <summary>Danh sách phòng trong cùng Wi-Fi, ô nhập mã phòng và lối sang tạo phòng.</summary>
    public sealed class JoinRoomScreen : MenuScreen
    {
        [SerializeField] private RoomRow[] _rows;
        [SerializeField] private TMP_Text _listText;
        [SerializeField] private TMP_InputField _codeInput;
        [SerializeField] private TMP_Text _codeText;
        [SerializeField] private Color _codeHintColor = Color.gray;
        [SerializeField] private Color _codeErrorColor = new Color(1f, 0.54f, 0f);
        [SerializeField] private Button _joinButton;
        [SerializeField] private Button _createButton;
        [SerializeField] private GameObject _busy;
        [SerializeField] private Button _cancelButton;

        private readonly List<RoomNotice> _shown = new List<RoomNotice>();

        public TMP_InputField CodeInput => _codeInput;
        public Button JoinButton => _joinButton;
        public Button CreateButton => _createButton;
        public Button CancelButton => _cancelButton;
        public IReadOnlyList<RoomRow> Rows => _rows;
        public bool IsBusy => _busy.activeSelf;

        public event Action<IPAddress, int> JoinRequested;

        /// <param name="listening">Máy này nghe được tin báo phòng hay không.</param>
        public void ShowRooms(IReadOnlyList<RoomNotice> rooms, string version, bool listening)
        {
            _shown.Clear();
            for (int i = 0; i < _rows.Length; i++)
            {
                bool used = i < rooms.Count;
                _rows[i].gameObject.SetActive(used);
                if (!used) continue;
                _shown.Add(rooms[i]);
                _rows[i].Show(rooms[i], version, Texts);
            }
            _listText.gameObject.SetActive(_shown.Count == 0);
            _listText.text = Texts.Get(listening ? "join.searching" : "join.cannot_search");
        }

        /// <summary>Đang kết nối thì che danh sách, chỉ còn nút hủy.</summary>
        public void SetBusy(bool busy) => _busy.SetActive(busy);

        protected override void OnSetup()
        {
            for (int i = 0; i < _rows.Length; i++)
            {
                int index = i;
                _rows[i].Button.onClick.AddListener(() =>
                {
                    if (index < _shown.Count) JoinRequested?.Invoke(_shown[index].Address, _shown[index].Port);
                });
            }
            _codeInput.characterLimit = 15;
            _codeInput.onSubmit.AddListener(_ => JoinByCode());
            _codeInput.onValueChanged.AddListener(_ => ShowCodeHint());
            _joinButton.onClick.AddListener(JoinByCode);
        }

        protected override void Refresh() => ShowCodeHint();

        private void ShowCodeHint()
        {
            _codeText.text = Texts.Get("join.code_hint");
            _codeText.color = _codeHintColor;
        }

        private void JoinByCode()
        {
            if (RoomCode.TryDecode(_codeInput.text, out IPAddress address))
            {
                JoinRequested?.Invoke(address, 0);
                return;
            }
            _codeText.text = Texts.Get("join.bad_code");
            _codeText.color = _codeErrorColor;
        }
    }
}
