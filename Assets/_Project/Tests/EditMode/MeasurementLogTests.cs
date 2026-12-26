using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using ARLaserTag.Bootstrap;
using ARLaserTag.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace ARLaserTag.Tests.EditMode
{
    /// <summary>
    /// Kiểm tra MeasurementLog: ghi CSV đúng định dạng,
    /// xử lý lỗi IO không gây crash, và hủy đăng ký sự kiện khi Dispose.
    /// </summary>
    [TestFixture]
    public class MeasurementLogTests
    {
        private string _tempDir;
        private string _csvPath;

        [SetUp]
        public void SetUp()
        {
            _tempDir = Path.Combine(Path.GetTempPath(), "arlt_test_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempDir);
            _csvPath = Path.Combine(_tempDir, "arlt-marker-checks.csv");
        }

        [TearDown]
        public void TearDown()
        {
            try { Directory.Delete(_tempDir, recursive: true); } catch { }
        }

        // -----------------------------------------------------------------
        // Stub dịch vụ căn chỉnh tối giản
        // -----------------------------------------------------------------

        private sealed class FakeCalibration : IArenaCalibrationService
        {
            public CalibrationPhase Phase => CalibrationPhase.Calibrated;
            public CalibrationFailureReason FailureReason => CalibrationFailureReason.None;
            public MarkerViewIssue ViewIssue => MarkerViewIssue.None;
            public int SampleCount => 0;
            public int TargetSampleCount => 30;
            public CalibrationQuality? Quality => null;
            public MarkerCheckPhase CheckPhase => MarkerCheckPhase.Idle;
            public MarkerCheckKind CheckKind => MarkerCheckKind.MarkerB;
            public CalibrationFailureReason CheckFailureReason => CalibrationFailureReason.None;
            public MarkerCheckResult? LastCheck => null;
            public DriftResult? LastDrift => null;
            public bool VerificationSuggested => false;
            public bool FloorInView => false;
            public bool OriginFromMarker => true;
            public bool PlaceOnFloor() => false;
            public bool PlaceAroundPlayer() => false;

            // MeasurementLog không dùng ba sự kiện này.
            public event Action<DriftResult> DriftMeasured { add { } remove { } }
            public event Action<CalibrationPhase> PhaseChanged { add { } remove { } }
            public event Action Changed { add { } remove { } }
            public event Action<MarkerCheckResult> MarkerChecked;

            public bool StartCalibration() => false;
            public bool StartMarkerCheck(float tape) => false;
            public bool StartDriftCheck() => false;

            public void FireMarkerChecked(MarkerCheckResult r) => MarkerChecked?.Invoke(r);
        }

        private static MarkerCheckResult MakeResult(float tapeM = 5f, float offsetZ = 0f)
        {
            var q = new CalibrationQuality(30, 25, 0.01f, 0.5f);
            return MarkerCheckResult.Compute(
                new Vector3(0f, 0f, tapeM + offsetZ), 0f, tapeM, q);
        }

        // -----------------------------------------------------------------
        // Kiểm tra ghi file
        // -----------------------------------------------------------------

        [Test]
        public void FirstCheck_CreatesFileWithHeader()
        {
            var fake = new FakeCalibration();
            var fixedTime = new DateTime(2026, 1, 15, 10, 30, 0, DateTimeKind.Utc);
            using (var log = new MeasurementLog(_tempDir, fake,
                utcNow: () => fixedTime, deviceModel: "TestDevice"))
            {
                fake.FireMarkerChecked(MakeResult());
            }

            Assert.IsTrue(File.Exists(_csvPath), "File CSV phải được tạo");
            string[] lines = File.ReadAllLines(_csvPath);
            Assert.GreaterOrEqual(lines.Length, 2, "Phải có header và ít nhất một dòng dữ liệu");
            StringAssert.StartsWith("timestamp", lines[0],
                "Dòng đầu phải là header bắt đầu bằng 'timestamp'");
        }

        [Test]
        public void FirstCheck_DataLineContainsTimestamp()
        {
            var fake = new FakeCalibration();
            var fixedTime = new DateTime(2026, 1, 15, 10, 30, 0, DateTimeKind.Utc);
            using (var log = new MeasurementLog(_tempDir, fake,
                utcNow: () => fixedTime, deviceModel: "TestDevice"))
            {
                fake.FireMarkerChecked(MakeResult());
            }

            string content = File.ReadAllText(_csvPath);
            // ISO 8601 UTC sẽ chứa 'Z' hoặc '+00:00'
            Assert.IsTrue(content.Contains("2026-01-15"),
                "Dòng dữ liệu phải chứa ngày ISO 8601: " + content);
        }

        [Test]
        public void FirstCheck_DataLineContainsDeviceModel()
        {
            var fake = new FakeCalibration();
            using (var log = new MeasurementLog(_tempDir, fake,
                utcNow: () => DateTime.UtcNow, deviceModel: "TestPhone123"))
            {
                fake.FireMarkerChecked(MakeResult());
            }

            string content = File.ReadAllText(_csvPath);
            Assert.IsTrue(content.Contains("TestPhone123"),
                "Dòng dữ liệu phải chứa tên thiết bị: " + content);
        }

        [Test]
        public void MultipleChecks_AppendLines()
        {
            var fake = new FakeCalibration();
            using (var log = new MeasurementLog(_tempDir, fake,
                utcNow: () => DateTime.UtcNow, deviceModel: "Dev"))
            {
                fake.FireMarkerChecked(MakeResult(5f, 0f));
                fake.FireMarkerChecked(MakeResult(3f, 0.1f));
                fake.FireMarkerChecked(MakeResult(4f, -0.05f));
            }

            string[] lines = File.ReadAllLines(_csvPath);
            // Header + 3 dòng dữ liệu
            Assert.AreEqual(4, lines.Length,
                "Phải có header và 3 dòng dữ liệu");
        }

        [Test]
        public void SubsequentRuns_AppendToExistingFile()
        {
            var fake1 = new FakeCalibration();
            using (var log = new MeasurementLog(_tempDir, fake1,
                utcNow: () => DateTime.UtcNow, deviceModel: "Dev"))
            {
                fake1.FireMarkerChecked(MakeResult());
            }

            // Chạy lần hai – không được ghi thêm header.
            var fake2 = new FakeCalibration();
            using (var log = new MeasurementLog(_tempDir, fake2,
                utcNow: () => DateTime.UtcNow, deviceModel: "Dev"))
            {
                fake2.FireMarkerChecked(MakeResult(3f));
            }

            string[] lines = File.ReadAllLines(_csvPath);
            int headerCount = 0;
            foreach (var line in lines)
                if (line.StartsWith("timestamp")) headerCount++;
            Assert.AreEqual(1, headerCount,
                "Chỉ được có đúng một dòng header dù chạy nhiều lần");
            Assert.AreEqual(3, lines.Length,
                "Phải có header và 2 dòng dữ liệu (lần 1 + lần 2)");
        }

        [Test]
        public void DataLine_EveryColumnMatchesResult()
        {
            var quality = new CalibrationQuality(30, 25, 0.01f, 0.5f);
            var result = MarkerCheckResult.Compute(new Vector3(0.1f, 0.02f, 5.2f), 3f, 5f, quality);
            var fake = new FakeCalibration();
            using (new MeasurementLog(_tempDir, fake, utcNow: () => DateTime.UtcNow, deviceModel: "Dev"))
                fake.FireMarkerChecked(result);

            Dictionary<string, string> row = ReadSingleRow();
            AssertColumn(row, "tape_m", 5f);
            AssertColumn(row, "error_3d_m", result.PositionErrorMeters);
            AssertColumn(row, "error_along_m", 0.2f);
            AssertColumn(row, "error_lateral_m", 0.1f);
            AssertColumn(row, "error_height_m", 0.02f);
            AssertColumn(row, "error_yaw_deg", 3f);
            AssertColumn(row, "error_direction_deg", result.DirectionErrorDegrees);
            AssertColumn(row, "measured_x", 0.1f);
            AssertColumn(row, "measured_y", 0.02f);
            AssertColumn(row, "measured_z", 5.2f);
            AssertColumn(row, "expected_x", 0f);
            AssertColumn(row, "expected_y", 0f);
            AssertColumn(row, "expected_z", 5f);
            AssertColumn(row, "sample_count", 30f);
            AssertColumn(row, "used_count", 25f);
            AssertColumn(row, "pos_spread_m", 0.01f);
            AssertColumn(row, "yaw_spread_deg", 0.5f);
        }

        [Test]
        public void DataLine_VietnameseCulture_StillUsesDotAndSameColumnCount()
        {
            // Điện thoại đặt tiếng Việt dùng dấu phẩy thập phân, sẽ phá cột CSV nếu ghi theo ngôn ngữ máy.
            CultureInfo saved = CultureInfo.CurrentCulture;
            CultureInfo.CurrentCulture = new CultureInfo("vi-VN");
            try
            {
                var fake = new FakeCalibration();
                using (new MeasurementLog(_tempDir, fake, utcNow: () => DateTime.UtcNow, deviceModel: "Dev"))
                    fake.FireMarkerChecked(MakeResult(5.5f, 0.25f));

                AssertColumn(ReadSingleRow(), "tape_m", 5.5f);
            }
            finally
            {
                CultureInfo.CurrentCulture = saved;
            }
        }

        // Chỉ dùng với deviceModel không có dấu phẩy.
        private Dictionary<string, string> ReadSingleRow()
        {
            string[] lines = File.ReadAllLines(_csvPath);
            Assert.AreEqual(2, lines.Length, "Phải có header và đúng một dòng dữ liệu");
            string[] names = lines[0].Split(',');
            string[] values = lines[1].Split(',');
            Assert.AreEqual(names.Length, values.Length, "Số cột dữ liệu phải bằng số cột header");

            var row = new Dictionary<string, string>();
            for (int i = 0; i < names.Length; i++)
                row.Add(names[i], values[i]);
            return row;
        }

        private static void AssertColumn(Dictionary<string, string> row, string column, float expected)
        {
            Assert.IsTrue(row.TryGetValue(column, out string text), "Thiếu cột " + column);
            float actual = float.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture);
            Assert.AreEqual(expected, actual, 1e-4f, "Sai giá trị cột " + column);
        }

        [Test]
        public void DeviceModel_WithComma_IsEscaped()
        {
            var fake = new FakeCalibration();
            using (var log = new MeasurementLog(_tempDir, fake,
                utcNow: () => DateTime.UtcNow, deviceModel: "Brand, Model X"))
            {
                fake.FireMarkerChecked(MakeResult());
            }

            string content = File.ReadAllText(_csvPath);
            // Trường chứa dấu phẩy phải được bọc nháy kép
            Assert.IsTrue(content.Contains("\"Brand, Model X\""),
                "Trường chứa dấu phẩy phải được bọc nháy kép: " + content);
        }

        // -----------------------------------------------------------------
        // Dispose hủy đăng ký sự kiện
        // -----------------------------------------------------------------

        [Test]
        public void AfterDispose_MarkerChecked_DoesNotWrite()
        {
            var fake = new FakeCalibration();
            var log = new MeasurementLog(_tempDir, fake,
                utcNow: () => DateTime.UtcNow, deviceModel: "Dev");
            fake.FireMarkerChecked(MakeResult()); // ghi dòng đầu
            log.Dispose();

            // Sau Dispose, sự kiện không còn ghi thêm.
            fake.FireMarkerChecked(MakeResult(3f));

            string[] lines = File.ReadAllLines(_csvPath);
            Assert.AreEqual(2, lines.Length,
                "Sau Dispose không được ghi thêm dòng (header + 1 dòng dữ liệu)");
        }

        [Test]
        public void Dispose_CalledTwice_DoesNotThrow()
        {
            var fake = new FakeCalibration();
            var log = new MeasurementLog(_tempDir, fake,
                utcNow: () => DateTime.UtcNow, deviceModel: "Dev");
            Assert.DoesNotThrow(() =>
            {
                log.Dispose();
                log.Dispose();
            }, "Gọi Dispose() nhiều lần không được ném ngoại lệ");
        }

        // -----------------------------------------------------------------
        // Lỗi IO không làm crash
        // -----------------------------------------------------------------

        [Test]
        public void InvalidDirectory_DoesNotThrow()
        {
            // Đường dẫn nằm dưới một file nên hệ thống nào cũng không ghi được.
            string file = Path.Combine(_tempDir, "not_a_directory");
            File.WriteAllText(file, "");
            string badDir = Path.Combine(file, "child");
            var fake = new FakeCalibration();
            LogAssert.Expect(LogType.Warning, new Regex("Không ghi được nhật ký đo"));

            // Constructor không ghi file → không ném ngoại lệ.
            Assert.DoesNotThrow(() =>
            {
                using (var log = new MeasurementLog(badDir, fake,
                    utcNow: () => DateTime.UtcNow, deviceModel: "Dev"))
                {
                    // Ghi vào thư mục không hợp lệ phải bắt ngoại lệ nội bộ.
                    Assert.DoesNotThrow(() => fake.FireMarkerChecked(MakeResult()),
                        "IO exception khi ghi không được ném ra ngoài");
                }
            }, "Constructor với thư mục không hợp lệ không được ném ngoại lệ");
        }
    }
}
