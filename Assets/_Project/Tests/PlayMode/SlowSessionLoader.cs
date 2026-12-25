using System;
using System.Collections.Generic;
using UnityEngine.XR.ARSubsystems;
using UnityEngine.XR.Management;

namespace ARLaserTag.Tests.PlayMode
{
    /// <summary>
    /// Phiên AR giả trả lời chậm như trên điện thoại. XR Simulation trả lời ngay lập tức nên không
    /// tạo được tình huống component bị tắt giữa lúc đang kiểm tra thiết bị hoặc đang cài dịch vụ.
    /// </summary>
    public sealed class SlowSessionLoader : XRLoaderHelper
    {
        private const string k_SubsystemId = "ARLT-SlowSession";
        private const int k_WaitFrames = 5;

        private static readonly List<XRSessionSubsystemDescriptor> s_Descriptors =
            new List<XRSessionSubsystemDescriptor>();
        private static bool s_Registered;

        /// <summary>Câu trả lời của lần kiểm tra thiết bị kế tiếp.</summary>
        public static SessionAvailability Availability { get; set; }

        /// <summary>Kết quả của lần cài dịch vụ kế tiếp.</summary>
        public static SessionInstallationStatus InstallStatus { get; set; }

        public static int InstallCount { get; private set; }

        public static void ResetAnswers()
        {
            Availability = SessionAvailability.Supported | SessionAvailability.Installed;
            InstallStatus = SessionInstallationStatus.Success;
            InstallCount = 0;
        }

        public override bool Initialize()
        {
            if (!s_Registered)
            {
                XRSessionSubsystemDescriptor.Register(new XRSessionSubsystemDescriptor.Cinfo
                {
                    id = k_SubsystemId,
                    providerType = typeof(SlowProvider),
                    subsystemTypeOverride = typeof(SlowSessionSubsystem),
                    supportsInstall = true,
                    supportsMatchFrameRate = false
                });
                s_Registered = true;
            }

            CreateSubsystem<XRSessionSubsystemDescriptor, XRSessionSubsystem>(s_Descriptors, k_SubsystemId);
            return GetLoadedSubsystem<XRSessionSubsystem>() != null;
        }

        public override bool Deinitialize()
        {
            DestroySubsystem<XRSessionSubsystem>();
            return base.Deinitialize();
        }

        private sealed class SlowSessionSubsystem : XRSessionSubsystem { }

        private sealed class SlowProvider : XRSessionSubsystem.Provider
        {
            public override Promise<SessionAvailability> GetAvailabilityAsync() =>
                new SlowPromise<SessionAvailability>(() => Availability);

            public override Promise<SessionInstallationStatus> InstallAsync()
            {
                InstallCount++;
                return new SlowPromise<SessionInstallationStatus>(() => InstallStatus);
            }

            public override void Start() { }
            public override void Stop() { }
            public override void Destroy() { }
        }

        private sealed class SlowPromise<T> : Promise<T>
        {
            private readonly Func<T> _answer;
            private int _polls;

            public SlowPromise(Func<T> answer) => _answer = answer;

            // Giống ARCore: chỉ tiến triển khi có người hỏi keepWaiting.
            protected override void OnKeepWaiting()
            {
                if (++_polls == k_WaitFrames) Resolve(_answer());
            }
        }
    }
}
