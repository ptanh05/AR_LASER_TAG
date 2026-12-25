using System;

namespace ARLaserTag.AR
{
    public enum CameraPermissionResult
    {
        Granted,
        Denied,
        Blocked
    }

    /// <summary>Trừu tượng hoá việc kiểm tra và xin quyền camera.</summary>
    public interface ICameraPermission
    {
        bool IsGranted { get; }

        /// <summary>
        /// Yêu cầu quyền camera. Callback gọi đúng một lần trên luồng chính.
        /// </summary>
        void Request(Action<CameraPermissionResult> onCompleted);
    }

    /// <summary>Luôn trả về Granted; dùng trong Editor và trên nền tảng không phải Android.</summary>
    internal sealed class AlwaysGrantedCameraPermission : ICameraPermission
    {
        public bool IsGranted => true;

        public void Request(Action<CameraPermissionResult> onCompleted)
        {
            onCompleted?.Invoke(CameraPermissionResult.Granted);
        }
    }
}

#if UNITY_ANDROID && !UNITY_EDITOR
namespace ARLaserTag.AR
{
    using UnityEngine.Android;

    /// <summary>Xin quyền camera trên Android bằng PermissionCallbacks của Unity.</summary>
    internal sealed class AndroidCameraPermission : ICameraPermission
    {
        private const string k_CameraPermission = "android.permission.CAMERA";

        public bool IsGranted => Permission.HasUserAuthorizedPermission(k_CameraPermission);

        public void Request(Action<CameraPermissionResult> onCompleted)
        {
            if (IsGranted)
            {
                onCompleted?.Invoke(CameraPermissionResult.Granted);
                return;
            }

            var callbacks = new PermissionCallbacks();
            bool fired = false;

            callbacks.PermissionGranted += _ =>
            {
                if (fired) return;
                fired = true;
                onCompleted?.Invoke(CameraPermissionResult.Granted);
            };

            callbacks.PermissionDenied += _ =>
            {
                if (fired) return;
                fired = true;
                // ShouldShowRequestPermissionRationale == true nghĩa là người dùng từ chối
                // nhưng hệ thống vẫn cho hỏi lại; false nghĩa là "không hỏi nữa" (blocked).
                bool canAskAgain = Permission.ShouldShowRequestPermissionRationale(k_CameraPermission);
                onCompleted?.Invoke(canAskAgain
                    ? CameraPermissionResult.Denied
                    : CameraPermissionResult.Blocked);
            };

            // Người dùng tắt hộp thoại mà không chọn gì: hệ thống vẫn cho hỏi lại,
            // nên coi là "từ chối lần này" chứ không phải "bị chặn".
            callbacks.PermissionRequestDismissed += _ =>
            {
                if (fired) return;
                fired = true;
                onCompleted?.Invoke(CameraPermissionResult.Denied);
            };

            // Trên Android 11 trở lên, sự kiện này cũng bắn khi người dùng từ chối hai lần.
#pragma warning disable CS0618
            callbacks.PermissionDeniedAndDontAskAgain += _ =>
            {
                if (fired) return;
                fired = true;
                onCompleted?.Invoke(CameraPermissionResult.Blocked);
            };
#pragma warning restore CS0618

            Permission.RequestUserPermission(k_CameraPermission, callbacks);
        }
    }
}
#endif
