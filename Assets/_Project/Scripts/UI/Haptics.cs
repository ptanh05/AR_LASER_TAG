using UnityEngine;

namespace ARLaserTag.UI
{
    /// <summary>Rung nhẹ khi hạ mục tiêu và khi hết giờ. Chỉ có tác dụng trên điện thoại Android.</summary>
    public sealed class Haptics : System.IDisposable
    {
        public bool Enabled { get; set; } = true;

#if UNITY_ANDROID && !UNITY_EDITOR
        private AndroidJavaObject _vibrator;
        private AndroidJavaClass _effects;
        private bool _tried;

        /// <param name="amplitude">Độ mạnh từ 1 tới 255; máy không chỉnh được độ mạnh sẽ bỏ qua.</param>
        public void Pulse(long milliseconds, int amplitude)
        {
            if (!Enabled) return;
            try
            {
                if (!_tried) Find();
                if (_vibrator == null) return;
                using (var effect = _effects.CallStatic<AndroidJavaObject>("createOneShot", milliseconds, amplitude))
                    _vibrator.Call("vibrate", effect);
            }
            catch (AndroidJavaException e)
            {
                Debug.LogWarning($"[ARLT] Không rung được: {e.Message}");
                Dispose();
            }
        }

        public void Dispose()
        {
            _vibrator?.Dispose();
            _effects?.Dispose();
            _vibrator = null;
            _effects = null;
        }

        private void Find()
        {
            _tried = true;
            using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                _vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
            _effects = new AndroidJavaClass("android.os.VibrationEffect");
            if (!_vibrator.Call<bool>("hasVibrator")) Dispose();
        }

        // Unity chỉ thêm quyền VIBRATE vào manifest khi thấy code có gọi Handheld.Vibrate.
        [UnityEngine.Scripting.Preserve]
        private static void RequestPermissionInManifest() => Handheld.Vibrate();
#else
        public void Pulse(long milliseconds, int amplitude) { }
        public void Dispose() { }
#endif
    }
}
