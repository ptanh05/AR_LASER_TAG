using System;
using ARLaserTag.AR;
using ARLaserTag.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ARLaserTag.Bootstrap
{
    /// <summary>
    /// Hiển thị trạng thái căn chỉnh sân và cho phép người dùng đặt sân ngay trên sàn (chơi một mình),
    /// quét marker A, kiểm tra bằng marker B, đo độ trôi (chỉ bản phát triển) hoặc chuyển sang bước đặt sân.
    /// </summary>
    public sealed class CalibrationPanel : MonoBehaviour
    {
        [SerializeField] private GameObject _content;
        [SerializeField] private TMP_Text _instructionText;
        [SerializeField] private TMP_Text _resultText;
        [SerializeField] private GameObject _markerPicture;
        [SerializeField] private Button _floorButton;
        [SerializeField] private Button _startButton;
        [SerializeField] private TMP_Text _startButtonLabel;
        [SerializeField] private Button _checkButton;
        [SerializeField] private GameObject _tapeRow;
        [SerializeField] private Button _tapeMinusButton;
        [SerializeField] private Button _tapePlusButton;
        [SerializeField] private TMP_Text _tapeText;
        [SerializeField] private Button _driftButton;
        [SerializeField] private Button _continueButton;
        [SerializeField] private TMP_Text _continueText;

        private IArenaCalibrationService _calibration;
        private IArPlaneService _planes;
        private IArSessionService _session;
        private CalibrationSettings _settings;
        private bool _open = true;
        private bool _inRoom;

        // Đặt sân trên sàn xong thì sang thẳng bước chỉnh kích thước, vì không có gì để kiểm tra thêm.
        private bool _placingOnFloor;

        // Khoảng cách thước lưu bằng số bước để cộng trừ nhiều lần không tích lũy sai số.
        private int _tapeSteps;

        /// <summary>Người chơi muốn chuyển sang bước đặt sân.</summary>
        public event Action ContinueRequested;

        // -----------------------------------------------------------------
        // Khởi tạo
        // -----------------------------------------------------------------

        /// <summary>
        /// Gọi một lần sau khi người dùng chấp nhận cảnh báo an toàn,
        /// trước khi bắt đầu phiên AR.
        /// </summary>
        public void Setup(
            IArenaCalibrationService calibration,
            IArPlaneService planes,
            IArSessionService session,
            CalibrationSettings settings)
        {
            _calibration = calibration;
            _planes = planes;
            _session = session;
            _settings = settings;

            _tapeSteps = Mathf.Clamp(StepsFromMin(settings.DefaultTapeDistanceMeters), 0, MaxTapeSteps);

            _calibration.Changed += Refresh;
            _calibration.PhaseChanged += OnCalibrationPhaseChanged;
            _planes.PlanesChanged += Refresh;
            _session.PhaseChanged += OnSessionPhaseChanged;

            _floorButton.onClick.AddListener(OnFloorClicked);
            _startButton.onClick.AddListener(OnStartClicked);
            _checkButton.onClick.AddListener(OnCheckClicked);
            _driftButton.onClick.AddListener(OnDriftClicked);
            _continueButton.onClick.AddListener(OnContinueClicked);
            _tapeMinusButton.onClick.AddListener(() => StepTape(-1));
            _tapePlusButton.onClick.AddListener(() => StepTape(1));

            RefreshTapeText();
            OnSessionPhaseChanged(_session.Phase);
        }

        // -----------------------------------------------------------------
        // Unity lifecycle
        // -----------------------------------------------------------------

        private void OnDestroy()
        {
            // Người dùng có thể thoát trước khi chấp nhận cảnh báo, lúc đó Setup chưa chạy.
            if (_calibration == null) return;
            _calibration.Changed -= Refresh;
            _calibration.PhaseChanged -= OnCalibrationPhaseChanged;
            _planes.PlanesChanged -= Refresh;
            _session.PhaseChanged -= OnSessionPhaseChanged;
        }

        // -----------------------------------------------------------------
        // Trình xử lý sự kiện
        // -----------------------------------------------------------------

        private void OnSessionPhaseChanged(ArSessionPhase phase)
        {
            // Chưa có phiên AR thì không căn chỉnh được, nên ẩn cả bảng.
            _content.SetActive(_open && phase == ArSessionPhase.Running);
            Refresh();
        }

        /// <summary>Hiện hoặc nhường chỗ cho giao diện đặt sân.</summary>
        public void SetOpen(bool open)
        {
            _open = open;
            OnSessionPhaseChanged(_session.Phase);
        }

        /// <summary>Trong phòng nhiều người thì mọi máy phải quét chung marker A, không đặt trên sàn được.</summary>
        public void SetInRoom(bool inRoom)
        {
            _inRoom = inRoom;
            Refresh();
        }

        private void OnCalibrationPhaseChanged(CalibrationPhase phase)
        {
            if (!_placingOnFloor || phase == CalibrationPhase.Sampling) return;
            _placingOnFloor = false;
            if (phase == CalibrationPhase.Calibrated && _open) ContinueRequested?.Invoke();
        }

        private void OnFloorClicked()
        {
            _placingOnFloor = true;
            if (!_calibration.PlaceOnFloor()) _placingOnFloor = false;
        }

        private void OnStartClicked() => _calibration.StartCalibration();

        private void OnCheckClicked() => _calibration.StartMarkerCheck(CurrentTapeMeters);

        private void OnDriftClicked() => _calibration.StartDriftCheck();

        private void OnContinueClicked() => ContinueRequested?.Invoke();

        private void StepTape(int delta)
        {
            _tapeSteps = Mathf.Clamp(_tapeSteps + delta, 0, MaxTapeSteps);
            RefreshTapeText();
        }

        // -----------------------------------------------------------------
        // Làm mới giao diện (chỉ khi có sự kiện)
        // -----------------------------------------------------------------

        private void Refresh()
        {
            CalibrationPhase phase = _calibration.Phase;

            bool fromMarker = _calibration.OriginFromMarker;
            string floorText = _inRoom || _calibration.CheckPhase != MarkerCheckPhase.Idle
                ? null
                : CalibrationText.ForFloor(phase, _calibration.FailureReason, _calibration.FloorInView, fromMarker);
            _instructionText.text = floorText ?? CalibrationText.Instruction(
                phase,
                _calibration.FailureReason,
                _calibration.ViewIssue,
                _calibration.CheckPhase,
                _calibration.SampleCount,
                _calibration.TargetSampleCount,
                _planes.HorizontalPlaneCount > 0,
                _calibration.VerificationSuggested,
                _calibration.CheckKind);
            _resultText.text = CalibrationText.Measurements(
                _calibration, _settings.MaxCheckErrorMeters, _settings.MaxDriftMeters);

            _markerPicture.SetActive(phase == CalibrationPhase.SearchingMarker);

            bool canPlace = !_inRoom && _calibration.CheckPhase == MarkerCheckPhase.Idle
                && phase != CalibrationPhase.Sampling && phase != CalibrationPhase.Suspended;
            _floorButton.gameObject.SetActive(canPlace);
            _floorButton.interactable = _calibration.FloorInView;

            string startLabel = CalibrationText.StartButtonLabel(phase, _calibration.CheckPhase, fromMarker);
            _startButton.gameObject.SetActive(startLabel != null);
            if (startLabel != null) _startButtonLabel.text = startLabel;

            // Chỉ đo hoặc đặt sân được khi đã có gốc sân và không có lần đo nào đang chạy.
            bool canCheck = phase == CalibrationPhase.Calibrated
                && _calibration.CheckPhase == MarkerCheckPhase.Idle;
            _checkButton.gameObject.SetActive(canCheck);
            _tapeRow.SetActive(canCheck && fromMarker);
            _driftButton.gameObject.SetActive(canCheck && Debug.isDebugBuild);
            _continueText.text = fromMarker ? "Đặt sân" : "Giữ sân cũ";
            _continueButton.gameObject.SetActive(canCheck);
        }

        private void RefreshTapeText() => _tapeText.text = CalibrationText.TapeDisplay(CurrentTapeMeters);

        private int MaxTapeSteps => StepsFromMin(_settings.MaxTapeDistanceMeters);

        private float CurrentTapeMeters =>
            _settings.MinTapeDistanceMeters + _tapeSteps * _settings.TapeDistanceStepMeters;

        private int StepsFromMin(float meters) =>
            Mathf.RoundToInt((meters - _settings.MinTapeDistanceMeters) / _settings.TapeDistanceStepMeters);
    }
}
