using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using ARLaserTag.Bootstrap;
using ARLaserTag.Core;
using NUnit.Framework;
using UnityEngine;

namespace ARLaserTag.Tests.EditMode
{
    /// <summary>
    /// Kiểm tra CalibrationText: mọi giá trị enum trả về chuỗi hợp lệ,
    /// chỉ chứa ký tự trong bộ font tĩnh và không rỗng.
    /// </summary>
    [TestFixture]
    public class CalibrationTextTests
    {
        // Bộ ký tự được phép – tái dựng logic từ SmokeTestSceneBuilder.BuildCharacterSet().
        private static readonly HashSet<char> s_AllowedChars = BuildAllowedChars();

        private static HashSet<char> BuildAllowedChars()
        {
            var set = new HashSet<char>();
            // ASCII in
            for (char c = ' '; c <= '~'; c++)
                set.Add(c);
            // Ký tự tiếng Việt tổng hợp
            foreach (char c in "ÀÁÂÃÈÉÊÌÍÒÓÔÕÙÚÝàáâãèéêìíòóôõùúýĂăĐđĨĩŨũƠơƯư")
                set.Add(c);
            // U+1EA0–U+1EF9 (Ạ…ỹ)
            for (char c = '\u1EA0'; c <= '\u1EF9'; c++)
                set.Add(c);
            // Ký hiệu đặc biệt được phép
            foreach (char c in "\u00A0\u201C\u201D\u2018\u2019\u2013\u2014\u2026\u2022\u00B0\u00D7\u2265\u2264")
                set.Add(c);
            // Dòng mới được dùng trong hướng dẫn nhiều dòng
            set.Add('\n');
            return set;
        }

        // Loại bỏ tag rich-text trước khi kiểm tra ký tự.
        private static string StripRichText(string s)
        {
            return Regex.Replace(s, "<[^>]*>", "");
        }

        private void AssertValidString(string text, string context)
        {
            Assert.IsFalse(string.IsNullOrEmpty(text),
                context + ": chuỗi không được rỗng");

            string stripped = StripRichText(text);
            foreach (char c in stripped)
            {
                Assert.IsTrue(s_AllowedChars.Contains(c),
                    string.Format("{0}: ký tự U+{1:X4} '{2}' không có trong font",
                        context, (int)c, c));
            }
        }

        // -----------------------------------------------------------------
        // ForPhase – mọi CalibrationPhase × FailureReason (hợp lệ)
        // -----------------------------------------------------------------

        [Test]
        public void ForPhase_AllValues_NonEmptyValidChars()
        {
            foreach (CalibrationPhase phase in Enum.GetValues(typeof(CalibrationPhase)))
            {
                if (phase == CalibrationPhase.Failed)
                {
                    // Thử từng lý do thất bại
                    foreach (CalibrationFailureReason reason in Enum.GetValues(typeof(CalibrationFailureReason)))
                    {
                        string text = CalibrationText.ForPhase(phase, reason);
                        AssertValidString(text, "ForPhase(" + phase + "," + reason + ")");
                    }
                }
                else
                {
                    string text = CalibrationText.ForPhase(phase, CalibrationFailureReason.None);
                    AssertValidString(text, "ForPhase(" + phase + ")");
                }
            }
        }

        // -----------------------------------------------------------------
        // ForFailureReason – mọi CalibrationFailureReason
        // -----------------------------------------------------------------

        [Test]
        public void ForFailureReason_AllValues_NonEmptyValidChars()
        {
            foreach (CalibrationFailureReason reason in Enum.GetValues(typeof(CalibrationFailureReason)))
            {
                string text = CalibrationText.ForFailureReason(reason);
                AssertValidString(text, "ForFailureReason(" + reason + ")");
            }
        }

        [Test]
        public void ForCheckFailure_AllValues_NonEmptyValidCharsAndNamesMarkerB()
        {
            foreach (CalibrationFailureReason reason in Enum.GetValues(typeof(CalibrationFailureReason)))
            {
                string text = CalibrationText.ForCheckFailure(reason);
                AssertValidString(text, "ForCheckFailure(" + reason + ")");
                StringAssert.Contains("marker B", text);
            }
        }

        // -----------------------------------------------------------------
        // ForViewIssue – mọi MarkerViewIssue
        // -----------------------------------------------------------------

        [Test]
        public void ForViewIssue_AllValues_NonEmptyValidChars()
        {
            foreach (MarkerViewIssue issue in Enum.GetValues(typeof(MarkerViewIssue)))
            {
                string text = CalibrationText.ForViewIssue(issue);
                AssertValidString(text, "ForViewIssue(" + issue + ")");
            }
        }

        // -----------------------------------------------------------------
        // ForCheckPhase – mọi MarkerCheckPhase
        // -----------------------------------------------------------------

        [Test]
        public void ForCheckPhase_AllValues_NonEmptyValidChars()
        {
            foreach (MarkerCheckPhase phase in Enum.GetValues(typeof(MarkerCheckPhase)))
            {
                string text = CalibrationText.ForCheckPhase(phase, 5, 30);
                AssertValidString(text, "ForCheckPhase(" + phase + ")");
            }
        }

        // -----------------------------------------------------------------
        // StartButtonLabel – mọi CalibrationPhase (kể cả trả về null)
        // -----------------------------------------------------------------

        [Test]
        public void StartButtonLabel_AllValues_NullOrValidChars()
        {
            // Đảm bảo mọi giá trị enum đều được xử lý (không ném ngoại lệ).
            foreach (CalibrationPhase phase in Enum.GetValues(typeof(CalibrationPhase)))
            {
                // Gọi phải không ném ngoại lệ dù trả về null.
                string text = CalibrationText.StartButtonLabel(phase, MarkerCheckPhase.Idle);
                if (text != null)
                    AssertValidString(text, "StartButtonLabel(" + phase + ")");
            }
        }

        [Test]
        public void StartButtonLabel_NotStarted_ReturnsNonEmpty()
        {
            string text = CalibrationText.StartButtonLabel(CalibrationPhase.NotStarted, MarkerCheckPhase.Idle);
            AssertValidString(text, "StartButtonLabel(NotStarted)");
        }

        [Test]
        public void StartButtonLabel_Failed_ReturnsNonEmpty()
        {
            string text = CalibrationText.StartButtonLabel(CalibrationPhase.Failed, MarkerCheckPhase.Idle);
            AssertValidString(text, "StartButtonLabel(Failed)");
        }

        [Test]
        public void StartButtonLabel_Calibrated_ReturnsNonEmpty()
        {
            string text = CalibrationText.StartButtonLabel(CalibrationPhase.Calibrated, MarkerCheckPhase.Idle);
            AssertValidString(text, "StartButtonLabel(Calibrated)");
        }

        [Test]
        public void StartButtonLabel_NeedsRescan_ReturnsNonEmpty()
        {
            string text = CalibrationText.StartButtonLabel(CalibrationPhase.NeedsRescan, MarkerCheckPhase.Idle);
            AssertValidString(text, "StartButtonLabel(NeedsRescan)");
        }

        [Test]
        public void StartButtonLabel_SearchingMarker_ReturnsNull()
        {
            Assert.IsNull(CalibrationText.StartButtonLabel(CalibrationPhase.SearchingMarker, MarkerCheckPhase.Idle));
        }

        [Test]
        public void StartButtonLabel_Sampling_ReturnsNull()
        {
            Assert.IsNull(CalibrationText.StartButtonLabel(CalibrationPhase.Sampling, MarkerCheckPhase.Idle));
        }

        [Test]
        public void StartButtonLabel_Suspended_ReturnsNull()
        {
            Assert.IsNull(CalibrationText.StartButtonLabel(CalibrationPhase.Suspended, MarkerCheckPhase.Idle));
        }

        [Test]
        [TestCase(MarkerCheckPhase.SearchingMarker)]
        [TestCase(MarkerCheckPhase.Sampling)]
        public void StartButtonLabel_WhileCheckingMarkerB_ReturnsNull(MarkerCheckPhase checkPhase)
        {
            Assert.IsNull(CalibrationText.StartButtonLabel(CalibrationPhase.Calibrated, checkPhase));
        }

        // -----------------------------------------------------------------
        // TapeDisplay
        // -----------------------------------------------------------------

        [Test]
        [TestCase(1f)]
        [TestCase(5f)]
        [TestCase(8f)]
        [TestCase(1.05f)]
        [TestCase(2.5f)]
        public void TapeDisplay_ValidValues_NonEmptyValidChars(float meters)
        {
            string text = CalibrationText.TapeDisplay(meters);
            AssertValidString(text, "TapeDisplay(" + meters + ")");
        }

        [Test]
        public void TapeDisplay_UsesCommaDecimal()
        {
            // 1.5 m phải hiển thị là "1,50 m"
            string text = CalibrationText.TapeDisplay(1.5f);
            Assert.IsTrue(text.Contains(","),
                "TapeDisplay phải dùng dấu phẩy làm dấu thập phân: " + text);
            Assert.IsFalse(text.Contains("."),
                "TapeDisplay không được dùng dấu chấm làm dấu thập phân: " + text);
        }

        [Test]
        public void TapeDisplay_SaysWhatTheNumberIs()
        {
            Assert.AreEqual("Thước đo từ A đến B: 1,50 m", CalibrationText.TapeDisplay(1.5f));
        }

        // -----------------------------------------------------------------
        // QualityText
        // -----------------------------------------------------------------

        [Test]
        public void QualityText_ValidChars()
        {
            var q = new CalibrationQuality(30, 25, 0.015f, 1.2f);
            string text = CalibrationText.QualityText(q);
            AssertValidString(text, "QualityText");
        }

        [Test]
        public void QualityText_ContainsDaoDoong()
        {
            var q = new CalibrationQuality(30, 25, 0.015f, 1.2f);
            string text = CalibrationText.QualityText(q);
            Assert.IsTrue(text.Contains("Độ dao động mẫu"),
                "QualityText phải chứa 'Độ dao động mẫu': " + text);
        }

        [Test]
        public void QualityText_UsesCommaDecimal()
        {
            var q = new CalibrationQuality(30, 25, 0.015f, 1.2f);
            string text = CalibrationText.QualityText(q);
            Assert.IsTrue(text.Contains(","),
                "QualityText phải dùng dấu phẩy làm dấu thập phân: " + text);
        }

        // -----------------------------------------------------------------
        // ResultText
        // -----------------------------------------------------------------

        [Test]
        public void ResultText_WithinLimit_ValidChars()
        {
            var q = new CalibrationQuality(30, 25, 0.01f, 0.5f);
            var result = MarkerCheckResult.Compute(
                new Vector3(0f, 0f, 5f), 0f, 5f, q);
            string text = CalibrationText.ResultText(result, 0.1f);
            AssertValidString(text, "ResultText(within)");
        }

        [Test]
        public void ResultText_ExceedsLimit_ValidChars()
        {
            var q = new CalibrationQuality(30, 25, 0.01f, 0.5f);
            // Vị trí đo cách xa vị trí kỳ vọng để sai số vượt 10 cm.
            var result = MarkerCheckResult.Compute(
                new Vector3(0f, 0f, 5.5f), 0f, 5f, q);
            string text = CalibrationText.ResultText(result, 0.1f);
            AssertValidString(text, "ResultText(exceeds)");
        }

        [Test]
        public void ResultText_ContainsSaiSoThat()
        {
            var q = new CalibrationQuality(30, 25, 0.01f, 0.5f);
            var result = MarkerCheckResult.Compute(
                new Vector3(0f, 0f, 5f), 0f, 5f, q);
            string text = CalibrationText.ResultText(result, 0.1f);
            Assert.IsTrue(text.Contains("Sai số thật"),
                "ResultText phải chứa 'Sai số thật': " + text);
        }

        [Test]
        public void ResultText_WithinLimit_SuggestsNoRecalibration()
        {
            var q = new CalibrationQuality(30, 25, 0.005f, 0.3f);
            var result = MarkerCheckResult.Compute(
                new Vector3(0f, 0f, 5.01f), 0f, 5f, q);
            string text = CalibrationText.ResultText(result, 0.1f);
            // Khi trong giới hạn không nhắc "căn chỉnh lại"
            Assert.IsFalse(text.Contains("căn chỉnh lại"),
                "Khi trong giới hạn không nên nhắc căn chỉnh lại: " + text);
        }

        [Test]
        public void ResultText_ExceedsLimit_SuggestsRecalibration()
        {
            var q = new CalibrationQuality(30, 25, 0.01f, 0.5f);
            var result = MarkerCheckResult.Compute(
                new Vector3(0f, 0f, 5.5f), 0f, 5f, q);
            string text = CalibrationText.ResultText(result, 0.1f);
            Assert.IsTrue(text.Contains("căn chỉnh lại"),
                "Khi vượt giới hạn phải nhắc căn chỉnh lại: " + text);
        }

        [Test]
        public void ResultDetailText_NamesEachDirection()
        {
            var far = MarkerCheckResult.Compute(new Vector3(0.1f, 0.02f, 5.2f), 0f, 5f, default);
            string text = CalibrationText.ResultDetailText(far);
            AssertValidString(text, "ResultDetailText");
            Assert.AreEqual("Máy đo xa hơn thước 20,0 cm, lệch phải 10,0 cm, cao hơn 2,0 cm, hướng lệch 1,1°", text);

            var near = MarkerCheckResult.Compute(new Vector3(-0.1f, -0.02f, 4.8f), 0f, 5f, default);
            Assert.AreEqual("Máy đo gần hơn thước 20,0 cm, lệch trái 10,0 cm, thấp hơn 2,0 cm, hướng lệch 1,2°",
                CalibrationText.ResultDetailText(near));
        }

        // -----------------------------------------------------------------
        // Measurements – độ dao động mẫu và sai số thật phải tách riêng
        // -----------------------------------------------------------------

        private sealed class StubCalibration : IArenaCalibrationService
        {
            public CalibrationPhase Phase { get; set; } = CalibrationPhase.Calibrated;
            public CalibrationFailureReason FailureReason => CalibrationFailureReason.None;
            public MarkerViewIssue ViewIssue => MarkerViewIssue.None;
            public int SampleCount => 0;
            public int TargetSampleCount => 30;
            public CalibrationQuality? Quality { get; set; } = new CalibrationQuality(30, 25, 0.015f, 1.2f);
            public MarkerCheckPhase CheckPhase { get; set; }
            public MarkerCheckKind CheckKind { get; set; }
            public CalibrationFailureReason CheckFailureReason { get; set; }
            public MarkerCheckResult? LastCheck { get; set; }
            public DriftResult? LastDrift { get; set; }
            public bool VerificationSuggested => false;
            public bool FloorInView => false;
            public bool OriginFromMarker => true;
            public bool PlaceOnFloor() => false;
            public bool PlaceAroundPlayer() => false;
            public event Action<CalibrationPhase> PhaseChanged { add { } remove { } }
            public event Action Changed { add { } remove { } }
            public event Action<MarkerCheckResult> MarkerChecked { add { } remove { } }
            public bool StartCalibration() => false;
            public event Action<DriftResult> DriftMeasured { add { } remove { } }
            public bool StartMarkerCheck(float tapeDistanceMeters) => false;
            public bool StartDriftCheck() => false;
        }

        private static MarkerCheckResult AnyCheck() =>
            MarkerCheckResult.Compute(new Vector3(0f, 0f, 5.5f), 0f, 5f, default);

        [Test]
        public void Measurements_BeforeAnyCheck_ShowsOnlySpread()
        {
            string text = CalibrationText.Measurements(new StubCalibration(), 0.1f, 0.1f);
            AssertValidString(text, "Measurements");
            StringAssert.Contains("Độ dao động mẫu", text);
            StringAssert.DoesNotContain("Sai số thật", text);
        }

        [Test]
        public void Measurements_AfterCheck_ShowsSpreadAndTrueErrorOnSeparateLines()
        {
            string text = CalibrationText.Measurements(new StubCalibration { LastCheck = AnyCheck() }, 0.1f, 0.1f);
            AssertValidString(text, "Measurements");
            string[] lines = text.Split('\n');
            Assert.AreEqual(3, lines.Length, text);
            StringAssert.StartsWith("Độ dao động mẫu", lines[0]);
            StringAssert.StartsWith("Sai số thật", lines[1]);
            StringAssert.StartsWith("Máy đo", lines[2]);
        }

        [Test]
        public void Measurements_CheckFailed_ShowsReasonInsteadOfOldResult()
        {
            var stub = new StubCalibration
            {
                LastCheck = AnyCheck(),
                CheckFailureReason = CalibrationFailureReason.MarkerNotFound
            };
            string text = CalibrationText.Measurements(stub, 0.1f, 0.1f);
            StringAssert.Contains("Không tìm thấy marker B", text);
            StringAssert.DoesNotContain("Sai số thật", text);
        }

        [Test]
        public void Measurements_WhileChecking_HidesOldResult()
        {
            var stub = new StubCalibration { LastCheck = AnyCheck(), CheckPhase = MarkerCheckPhase.Sampling };
            StringAssert.DoesNotContain("Sai số thật", CalibrationText.Measurements(stub, 0.1f, 0.1f));
        }

        [Test]
        public void Measurements_WithoutOrigin_IsEmpty(
            [Values(CalibrationPhase.NotStarted, CalibrationPhase.SearchingMarker, CalibrationPhase.Sampling,
                CalibrationPhase.NeedsRescan, CalibrationPhase.Failed)] CalibrationPhase phase)
        {
            Assert.AreEqual("", CalibrationText.Measurements(new StubCalibration { Phase = phase }, 0.1f, 0.1f));
        }

        // -----------------------------------------------------------------
        // Instruction – kiểm tra cơ bản
        // -----------------------------------------------------------------

        [Test]
        public void Instruction_AllPhasesCombined_ValidChars()
        {
            foreach (CalibrationPhase phase in Enum.GetValues(typeof(CalibrationPhase)))
            {
                foreach (MarkerViewIssue issue in Enum.GetValues(typeof(MarkerViewIssue)))
                {
                    string text = CalibrationText.Instruction(
                        phase, CalibrationFailureReason.None, issue,
                        MarkerCheckPhase.Idle, 10, 30, true, false);
                    AssertValidString(text, "Instruction(" + phase + "," + issue + ")");
                }
            }
        }

        [Test]
        public void ForFloor_AllCombinations_NullOrValidChars()
        {
            foreach (CalibrationPhase phase in Enum.GetValues(typeof(CalibrationPhase)))
            foreach (bool inView in new[] { false, true })
            foreach (bool fromMarker in new[] { false, true })
            {
                string text = CalibrationText.ForFloor(phase, CalibrationFailureReason.MarkerNotFound, inView, fromMarker);
                if (text != null) AssertValidString(text, $"ForFloor({phase}, {inView}, {fromMarker})");
            }
        }

        [Test]
        public void ForFloor_NamesTheButtonOnlyWhenItWorks()
        {
            StringAssert.Contains("Đặt sân ở đây", CalibrationText.ForFloor(
                CalibrationPhase.NotStarted, CalibrationFailureReason.None, true, true));
            StringAssert.DoesNotContain("Đặt sân ở đây", CalibrationText.ForFloor(
                CalibrationPhase.NotStarted, CalibrationFailureReason.None, false, true));
        }

        [Test]
        public void Instruction_SearchingUnseenMarker_SaysItOnce()
        {
            string text = CalibrationText.Instruction(
                CalibrationPhase.SearchingMarker, CalibrationFailureReason.None, MarkerViewIssue.NotVisible,
                MarkerCheckPhase.Idle, 0, 30, true, false);
            StringAssert.DoesNotContain("\n", text);
        }

        [Test]
        public void Instruction_FloorNotDetected_ContainsWarning()
        {
            string text = CalibrationText.Instruction(
                CalibrationPhase.SearchingMarker, CalibrationFailureReason.None,
                MarkerViewIssue.None, MarkerCheckPhase.Idle, 0, 30, false, false);
            Assert.IsTrue(text.Contains("sàn"),
                "Phải cảnh báo chưa phát hiện sàn: " + text);
        }

        [Test]
        public void Instruction_VerificationSuggested_ContainsMarkerB()
        {
            string text = CalibrationText.Instruction(
                CalibrationPhase.Calibrated, CalibrationFailureReason.None,
                MarkerViewIssue.None, MarkerCheckPhase.Idle, 0, 30, true, true);
            Assert.IsTrue(text.Contains("marker B"),
                "Phải gợi ý kiểm tra bằng marker B: " + text);
        }

        // -----------------------------------------------------------------
        // Kiểm tra không có ký tự cấm phổ biến
        // -----------------------------------------------------------------

        [Test]
        public void NoForbiddenCharacters_InAllOutputs()
        {
            // Các ký tự bị cấm theo spec font
            char[] forbidden = { '\u00B1', '\u2713', '\u2192', '\u2212' };
            // ± ✓ → −

            var outputs = new List<string>();
            foreach (CalibrationPhase phase in Enum.GetValues(typeof(CalibrationPhase)))
                outputs.Add(CalibrationText.ForPhase(phase, CalibrationFailureReason.None));
            foreach (CalibrationFailureReason r in Enum.GetValues(typeof(CalibrationFailureReason)))
                outputs.Add(CalibrationText.ForFailureReason(r));
            foreach (MarkerViewIssue i in Enum.GetValues(typeof(MarkerViewIssue)))
                outputs.Add(CalibrationText.ForViewIssue(i));
            foreach (MarkerCheckPhase p in Enum.GetValues(typeof(MarkerCheckPhase)))
                outputs.Add(CalibrationText.ForCheckPhase(p, 5, 30));
            outputs.Add(CalibrationText.DriftText(Drift(new Vector3(-0.1f, -0.1f, -0.1f), -2f), 0.1f));

            foreach (string s in outputs)
            {
                foreach (char bad in forbidden)
                {
                    Assert.IsFalse(s.Contains(bad),
                        string.Format("Chuỗi chứa ký tự bị cấm U+{0:X4}: \"{1}\"", (int)bad, s));
                }
            }
        }

        // -----------------------------------------------------------------
        // Đo độ trôi
        // -----------------------------------------------------------------

        private static DriftResult Drift(Vector3 offset, float yaw) =>
            new DriftResult(offset, yaw, 300f, new CalibrationQuality(30, 28, 0.004f, 0.3f));

        [Test]
        public void DriftText_ShowsDistanceAgeAndDirections()
        {
            string text = CalibrationText.DriftText(Drift(new Vector3(0.03f, 0f, -0.04f), 1.5f), 0.1f);
            AssertValidString(text, "DriftText");
            StringAssert.Contains("5,0 phút", text);
            StringAssert.Contains("5,0 cm", text);
            StringAssert.Contains("trong giới hạn", text);
            StringAssert.Contains("phải 3,0 cm", text);
            StringAssert.Contains("về sau 4,0 cm", text);
        }

        [Test]
        public void DriftText_OverLimit_AsksToCalibrateAgain()
        {
            string text = CalibrationText.DriftText(Drift(new Vector3(0.2f, 0f, 0f), 0f), 0.1f);
            StringAssert.Contains("vượt giới hạn", text);
            StringAssert.Contains("căn chỉnh lại", text);
        }

        [Test]
        public void DriftCheck_TextsNameMarkerA()
        {
            StringAssert.Contains("marker A", CalibrationText.ForCheckPhase(
                MarkerCheckPhase.SearchingMarker, 0, 30, MarkerCheckKind.Drift));
            foreach (CalibrationFailureReason reason in Enum.GetValues(typeof(CalibrationFailureReason)))
            {
                string text = CalibrationText.ForCheckFailure(reason, MarkerCheckKind.Drift);
                AssertValidString(text, "ForCheckFailure(" + reason + ", Drift)");
                StringAssert.DoesNotContain("marker B", text);
            }
        }

        [Test]
        public void Measurements_AfterDriftCheck_ShowsDriftInsteadOfMarkerB()
        {
            var stub = new StubCalibration
            {
                LastCheck = AnyCheck(),
                CheckKind = MarkerCheckKind.Drift,
                LastDrift = Drift(new Vector3(0.02f, 0f, 0f), 0f)
            };
            string text = CalibrationText.Measurements(stub, 0.1f, 0.1f);
            StringAssert.Contains("Độ trôi sau", text);
            StringAssert.DoesNotContain("Sai số thật", text);
        }
    }
}
