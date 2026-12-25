using System;
using System.Collections.Generic;
using System.Globalization;
using ARLaserTag.Bootstrap;
using ARLaserTag.Core;
using NUnit.Framework;
using UnityEngine;

namespace ARLaserTag.Tests.EditMode
{
    /// <summary>
    /// Kiểm tra ArStatusText: mọi giá trị enum trả về chuỗi tiếng Việt khác rỗng,
    /// không chứa tên enum thô, và các giai đoạn/lý do có thể phân biệt được.
    /// </summary>
    [TestFixture]
    public class ArStatusTextTests
    {
        // Tên enum thô không được xuất hiện trong kết quả
        private static readonly string[] s_RawEnumNames =
        {
            // ArSessionPhase
            "NotStarted", "CheckingSupport", "InstallingServices",
            "RequestingCameraPermission", "Starting", "Running", "Failed",
            // ArFailureReason
            "DeviceNotSupported", "ServicesInstallFailed",
            "CameraPermissionDenied", "CameraPermissionBlocked",
            // TrackingQuality
            "NotAvailable", "Lost", "Good",
            // TrackingIssue
            "Initializing", "Relocalizing", "InsufficientLight",
            "InsufficientFeatures", "ExcessiveMotion", "CameraUnavailable",
            "Unknown",
        };

        // ---------------------------------------------------------------------------
        // ForPhase – mọi giá trị ArSessionPhase
        // ---------------------------------------------------------------------------

        [Test]
        [TestCase(ArSessionPhase.NotStarted, ArFailureReason.None)]
        [TestCase(ArSessionPhase.CheckingSupport, ArFailureReason.None)]
        [TestCase(ArSessionPhase.InstallingServices, ArFailureReason.None)]
        [TestCase(ArSessionPhase.RequestingCameraPermission, ArFailureReason.None)]
        [TestCase(ArSessionPhase.Starting, ArFailureReason.None)]
        [TestCase(ArSessionPhase.Running, ArFailureReason.None)]
        [TestCase(ArSessionPhase.Failed, ArFailureReason.None)]
        [TestCase(ArSessionPhase.Failed, ArFailureReason.DeviceNotSupported)]
        [TestCase(ArSessionPhase.Failed, ArFailureReason.ServicesInstallFailed)]
        [TestCase(ArSessionPhase.Failed, ArFailureReason.CameraPermissionDenied)]
        [TestCase(ArSessionPhase.Failed, ArFailureReason.CameraPermissionBlocked)]
        [TestCase(ArSessionPhase.Failed, ArFailureReason.Unknown)]
        public void ForPhase_ReturnsNonEmptyString(ArSessionPhase phase, ArFailureReason reason)
        {
            string text = ArStatusText.ForPhase(phase, reason);
            Assert.IsFalse(string.IsNullOrWhiteSpace(text),
                $"ForPhase({phase}, {reason}) phải trả về chuỗi khác rỗng");
        }

        [Test]
        [TestCase(ArSessionPhase.NotStarted, ArFailureReason.None)]
        [TestCase(ArSessionPhase.CheckingSupport, ArFailureReason.None)]
        [TestCase(ArSessionPhase.InstallingServices, ArFailureReason.None)]
        [TestCase(ArSessionPhase.RequestingCameraPermission, ArFailureReason.None)]
        [TestCase(ArSessionPhase.Starting, ArFailureReason.None)]
        [TestCase(ArSessionPhase.Running, ArFailureReason.None)]
        [TestCase(ArSessionPhase.Failed, ArFailureReason.DeviceNotSupported)]
        [TestCase(ArSessionPhase.Failed, ArFailureReason.ServicesInstallFailed)]
        [TestCase(ArSessionPhase.Failed, ArFailureReason.CameraPermissionDenied)]
        [TestCase(ArSessionPhase.Failed, ArFailureReason.CameraPermissionBlocked)]
        [TestCase(ArSessionPhase.Failed, ArFailureReason.Unknown)]
        public void ForPhase_NoRawEnumNames(ArSessionPhase phase, ArFailureReason reason)
        {
            string text = ArStatusText.ForPhase(phase, reason);
            foreach (string raw in s_RawEnumNames)
            {
                Assert.IsFalse(text.Contains(raw, StringComparison.OrdinalIgnoreCase),
                    $"ForPhase({phase}, {reason}) chứa tên enum thô \"{raw}\": \"{text}\"");
            }
        }

        // ---------------------------------------------------------------------------
        // ForPhase – phân biệt được giữa các giai đoạn và lý do
        // ---------------------------------------------------------------------------

        [Test]
        public void ForPhase_DifferentPhases_AreDistinguishable()
        {
            var seen = new HashSet<string>();
            ArSessionPhase[] phases =
            {
                ArSessionPhase.NotStarted,
                ArSessionPhase.CheckingSupport,
                ArSessionPhase.InstallingServices,
                ArSessionPhase.RequestingCameraPermission,
                ArSessionPhase.Starting,
                ArSessionPhase.Running,
            };
            foreach (var phase in phases)
            {
                string text = ArStatusText.ForPhase(phase, ArFailureReason.None);
                Assert.IsTrue(seen.Add(text),
                    $"Giai đoạn {phase} có cùng văn bản với giai đoạn khác: \"{text}\"");
            }
        }

        [Test]
        public void ForPhase_DifferentFailureReasons_AreDistinguishable()
        {
            var seen = new HashSet<string>();
            ArFailureReason[] reasons =
            {
                ArFailureReason.DeviceNotSupported,
                ArFailureReason.ServicesInstallFailed,
                ArFailureReason.CameraPermissionDenied,
                ArFailureReason.CameraPermissionBlocked,
                ArFailureReason.Unknown,
            };
            foreach (var reason in reasons)
            {
                string text = ArStatusText.ForPhase(ArSessionPhase.Failed, reason);
                Assert.IsTrue(seen.Add(text),
                    $"Lý do {reason} có cùng văn bản với lý do khác: \"{text}\"");
            }
        }

        // ---------------------------------------------------------------------------
        // ForTracking – mọi giá trị TrackingStatus
        // ---------------------------------------------------------------------------

        [Test]
        public void ForTracking_NotAvailable_ReturnsNonEmpty()
        {
            string text = ArStatusText.ForTracking(TrackingStatus.NotAvailable);
            Assert.IsFalse(string.IsNullOrWhiteSpace(text));
        }

        [Test]
        public void ForTracking_Good_ReturnsNonEmpty()
        {
            string text = ArStatusText.ForTracking(TrackingStatus.Good);
            Assert.IsFalse(string.IsNullOrWhiteSpace(text));
        }

        [Test]
        [TestCase(TrackingIssue.Initializing)]
        [TestCase(TrackingIssue.Relocalizing)]
        [TestCase(TrackingIssue.InsufficientLight)]
        [TestCase(TrackingIssue.InsufficientFeatures)]
        [TestCase(TrackingIssue.ExcessiveMotion)]
        [TestCase(TrackingIssue.CameraUnavailable)]
        [TestCase(TrackingIssue.Unknown)]
        public void ForTracking_Lost_AllIssues_ReturnsNonEmpty(TrackingIssue issue)
        {
            string text = ArStatusText.ForTracking(TrackingStatus.Lost(issue));
            Assert.IsFalse(string.IsNullOrWhiteSpace(text),
                $"ForTracking(Lost({issue})) phải trả về chuỗi khác rỗng");
        }

        [Test]
        [TestCase(TrackingIssue.Initializing)]
        [TestCase(TrackingIssue.Relocalizing)]
        [TestCase(TrackingIssue.InsufficientLight)]
        [TestCase(TrackingIssue.InsufficientFeatures)]
        [TestCase(TrackingIssue.ExcessiveMotion)]
        [TestCase(TrackingIssue.CameraUnavailable)]
        [TestCase(TrackingIssue.Unknown)]
        public void ForTracking_Lost_NoRawEnumNames(TrackingIssue issue)
        {
            string text = ArStatusText.ForTracking(TrackingStatus.Lost(issue));
            foreach (string raw in s_RawEnumNames)
            {
                Assert.IsFalse(text.Contains(raw, StringComparison.OrdinalIgnoreCase),
                    $"ForTracking(Lost({issue})) chứa tên enum thô \"{raw}\": \"{text}\"");
            }
        }

        // ---------------------------------------------------------------------------
        // ForTracking – phân biệt được
        // ---------------------------------------------------------------------------

        [Test]
        public void ForTracking_AllStatuses_AreDistinguishable()
        {
            var seen = new HashSet<string>();
            var statuses = new[]
            {
                TrackingStatus.NotAvailable,
                TrackingStatus.Good,
                TrackingStatus.Lost(TrackingIssue.Initializing),
                TrackingStatus.Lost(TrackingIssue.Relocalizing),
                TrackingStatus.Lost(TrackingIssue.InsufficientLight),
                TrackingStatus.Lost(TrackingIssue.InsufficientFeatures),
                TrackingStatus.Lost(TrackingIssue.ExcessiveMotion),
                TrackingStatus.Lost(TrackingIssue.CameraUnavailable),
                TrackingStatus.Lost(TrackingIssue.Unknown),
            };
            foreach (var status in statuses)
            {
                string text = ArStatusText.ForTracking(status);
                Assert.IsTrue(seen.Add(text),
                    $"TrackingStatus {status} có cùng văn bản với trạng thái khác: \"{text}\"");
            }
        }

        // ---------------------------------------------------------------------------
        // Diagnostics – không phụ thuộc ngôn ngữ của máy
        // ---------------------------------------------------------------------------

        [Test]
        [TestCase("vi-VN")]
        [TestCase("en-US")]
        [TestCase("ar-SA")]
        public void Diagnostics_SameTextInEveryDeviceLanguage(string culture)
        {
            var previous = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = new CultureInfo(culture);
                Assert.AreEqual(
                    "Vị trí: (0,12; -0,05; 1,67) m   Khung hình/giây: 30   Đồ họa: Vulkan",
                    ArStatusText.Diagnostics(new Vector3(0.12f, -0.05f, 1.67f), 29.8f, "Vulkan"));
            }
            finally
            {
                CultureInfo.CurrentCulture = previous;
            }
        }
    }
}
