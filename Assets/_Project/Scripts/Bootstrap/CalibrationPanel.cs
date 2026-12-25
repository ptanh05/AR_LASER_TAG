using System;
using ARLaserTag.AR;
using ARLaserTag.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ARLaserTag.Bootstrap
{
    /// <summary>
    /// Hiển thị trạng thái căn chỉnh sân và cho phép người dùng bắt đầu, kiểm tra bằng marker B,
    /// đo độ trôi (chỉ bản phát triển) hoặc chuyển sang bước đặt sân.
    /// </summary>
    public sealed class CalibrationPanel : MonoBehaviour
    {
        [SerializeField] private GameObject _content;
        [SerializeField] private TMP_Text _instructionText;
        [SerializeField] private TMP_Text _resultText;
        [SerializeField] private Button _startButton;
        [SerializeField] private TMP_Text _startButtonLabel;
        [SerializeField] private Button _checkButton;
        [SerializeField] private GameObject _tapeRow;
        [SerializeField] private Button _tapeMinusButton;
        [SerializeField] private Button _tapePlusButton;
        [SerializeField] private TMP_Text _tapeText;
        [SerializeField] private Button _driftButton;
        [SerializeField] private Button _continueButton;

        private IArenaCalibrationService _calibration;
        private IArPlaneService _planes;
        private IArSessionService _session;
        private CalibrationSettings _settings;
        private bool _open = true;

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
            _planes.PlanesChanged += Refresh;
            _session.PhaseChanged += OnSessionPhaseChanged;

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

            _instructionText.text = CalibrationText.Instruction(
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

            string startLabel = CalibrationText.StartButtonLabel(phase, _calibration.CheckPhase);
            _startButton.gameObject.SetActive(startLabel != null);
            if (startLabel != null) _startButtonLabel.text = startLabel;

            // Chỉ đo hoặc đặt sân được khi đã có gốc sân và không có lần đo nào đang chạy.
            bool canCheck = phase == CalibrationPhase.Calibrated
                && _calibration.CheckPhase == MarkerCheckPhase.Idle;
            _checkButton.gameObject.SetActive(canCheck);
            _tapeRow.SetActive(canCheck);
            _driftButton.gameObject.SetActive(canCheck && Debug.isDebugBuild);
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
