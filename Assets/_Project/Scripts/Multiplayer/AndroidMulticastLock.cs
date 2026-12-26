using System;
using UnityEngine;

namespace ARLaserTag.Multiplayer
{
    /// <summary>
    /// Android tắt nhận gói quảng bá qua Wi-Fi để tiết kiệm pin; giữ khóa này thì mới nghe được lời rao phòng.
    /// Chỉ giữ trong lúc màn Tham gia phòng đang mở.
    /// </summary>
    internal sealed class AndroidMulticastLock : IDisposable
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        private AndroidJavaObject _lock;

        public AndroidMulticastLock()
        {
            try
            {
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                using var context = activity.Call<AndroidJavaObject>("getApplicationContext");
                using var wifi = context.Call<AndroidJavaObject>("getSystemService", "wifi");
                _lock = wifi?.Call<AndroidJavaObject>("createMulticastLock", "ARLaserTag");
                _lock?.Call("acquire");
            }
            catch (AndroidJavaException e)
            {
                Debug.LogWarning($"[ARLT] Không giữ được khóa nhận gói quảng bá: {e.Message}");
            }
        }

        public void Dispose()
        {
            if (_lock == null) return;
            if (_lock.Call<bool>("isHeld")) _lock.Call("release");
            _lock.Dispose();
            _lock = null;
        }
#else
        public void Dispose()
        {
        }
#endif
    }
}
