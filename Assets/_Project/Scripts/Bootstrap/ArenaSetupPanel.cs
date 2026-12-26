using System;
using ARLaserTag.Core;
using ARLaserTag.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ARLaserTag.Bootstrap
{
    /// <summary>Giao diện chỉnh kích thước sân, xác nhận sân và cảnh báo biên.</summary>
    public sealed class ArenaSetupPanel : MonoBehaviour
    {
        [SerializeField] private GameObject _content;
        [SerializeField] private TMP_Text _instructionText;

        [Header("Kích thước")]
        [SerializeField] private GameObject _sizeRow;
        [SerializeField] private Button _widthMinusButton;
        [SerializeField] private Button _widthPlusButton;
        [SerializeField] private TMP_Text _widthText;
        [SerializeField] private Button _lengthMinusButton;
        [SerializeField] private Button _lengthPlusButton;
        [SerializeField] private TMP_Text _lengthText;

        [Header("Lệnh")]
        [SerializeField] private Button _confirmButton;
        [SerializeField] private Button _editButton;
        [SerializeField] private Button _markerButton;
        [SerializeField] private TMP_Text _markerText;
        [SerializeField] private Button _playButton;
        [SerializeField] private TMP_Text _playText;

        [Header("Cảnh báo biên")]
        [SerializeField] private Image _boundaryBanner;
        [SerializeField] private TMP_Text _boundaryText;
        [SerializeField] private Color _nearEdgeColor = new Color(1f, 0.55f, 0f, 0.9f);
        [SerializeField] private Color _nearEdgeTextColor = Color.black;
        [SerializeField] private Color _outsideColor = new Color(0.85f, 0.05f, 0.1f, 0.95f);
        [SerializeField] private Color _outsideTextColor = Color.white;

        private ArenaSetupFlow _flow;
        private ArenaBoundaryMonitor _boundary;
        private IArenaCalibrationService _calibration;
        private IArSessionService _session;
        private bool _open;
        private bool _inRoom;

        /// <summary>Người chơi muốn mở phần căn chỉnh để đặt lại sân hoặc kiểm tra marker.</summary>
        public event Action MarkerRequested;

        /// <summary>Người chơi muốn bắt đầu bắn; chỉ xảy ra khi sân đã được xác nhận.</summary>
        public event Action PlayRequested;

        public void Setup(
            ArenaSetupFlow flow,
            ArenaBoundaryMonitor boundary,
            IArenaCalibrationService calibration,
            IArSessionService session)
        {
            _flow = flow;
            _boundary = boundary;
            _calibration = calibration;
            _session = session;

            _flow.Changed += Refresh;
            _calibration.Changed += Refresh;
            _session.PhaseChanged += OnSessionPhaseChanged;
            _boundary.ZoneChanged += RefreshBoundary;

            _widthMinusButton.onClick.AddListener(() => _flow.ResizeWidth(-1));
            _widthPlusButton.onClick.AddListener(() => _flow.ResizeWidth(1));
            _lengthMinusButton.onClick.AddListener(() => _flow.ResizeLength(-1));
            _lengthPlusButton.onClick.AddListener(() => _flow.ResizeLength(1));
            _confirmButton.onClick.AddListener(_flow.Confirm);
            _editButton.onClick.AddListener(_flow.Edit);
            _markerButton.onClick.AddListener(() => MarkerRequested?.Invoke());
            _playButton.onClick.AddListener(() => PlayRequested?.Invoke());

            Refresh();
            RefreshBoundary(_boundary.Zone);
        }

        /// <summary>Trong phòng nhiều người, sân xong thì quay lại phòng chờ chứ chưa bắn.</summary>
        public void SetInRoom(bool inRoom)
        {
            _inRoom = inRoom;
            Refresh();
        }

        public void SetOpen(bool open)
        {
            _open = open;
            Refresh();
        }

        private void OnDestroy()
        {
            // Người dùng có thể thoát trước khi chấp nhận cảnh báo, lúc đó Setup chưa chạy.
            if (_flow == null) return;
            _flow.Changed -= Refresh;
            _calibration.Changed -= Refresh;
            _session.PhaseChanged -= OnSessionPhaseChanged;
            _boundary.ZoneChanged -= RefreshBoundary;
        }

        private void OnSessionPhaseChanged(ArSessionPhase phase) => Refresh();

        private void Refresh()
        {
            bool visible = _open && _session.Phase == ArSessionPhase.Running;
            _content.SetActive(visible);
            if (!visible) return;

            ArenaSetupStep step = _flow.Step;
            bool tracked = _calibration.Phase == CalibrationPhase.Calibrated;
            bool adjusting = tracked && step == ArenaSetupStep.Adjusting;

            _instructionText.text = ArenaSetupText.Instruction(
                step, _calibration.Phase, _calibration.FailureReason, _calibration.VerificationSuggested,
                _calibration.OriginFromMarker);

            ArenaSize size = _flow.Size;
            _widthText.text = ArenaSetupText.Width(size.Width);
            _lengthText.text = ArenaSetupText.Length(size.Length);
            _widthMinusButton.interactable = _flow.CanResizeWidth(-1);
            _widthPlusButton.interactable = _flow.CanResizeWidth(1);
            _lengthMinusButton.interactable = _flow.CanResizeLength(-1);
            _lengthPlusButton.interactable = _flow.CanResizeLength(1);

            _sizeRow.SetActive(adjusting);
            _confirmButton.gameObject.SetActive(adjusting);
            bool confirmed = tracked && step == ArenaSetupStep.Confirmed;
            _editButton.gameObject.SetActive(confirmed && !_flow.Locked);
            _playText.text = _inRoom ? "Xong" : "Bắt đầu tập bắn";
            _playButton.gameObject.SetActive(confirmed);
            _markerText.text = ArenaSetupText.OriginButton(_calibration.OriginFromMarker);
            _markerButton.gameObject.SetActive(tracked);
        }

        // Cảnh báo biên hiện cả khi đang mở phần marker, vì người chơi vẫn đang đi lại trong phòng.
        private void RefreshBoundary(BoundaryZone zone)
        {
            string warning = ArenaSetupText.Boundary(zone);
            _boundaryBanner.gameObject.SetActive(warning != null);
            if (warning == null) return;
            _boundaryText.text = warning;
            bool outside = zone == BoundaryZone.Outside;
            _boundaryBanner.color = outside ? _outsideColor : _nearEdgeColor;
            _boundaryText.color = outside ? _outsideTextColor : _nearEdgeTextColor;
        }
    }
}
