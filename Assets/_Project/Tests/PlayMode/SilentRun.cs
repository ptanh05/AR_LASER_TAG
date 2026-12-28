using NUnit.Framework;
using UnityEngine;

namespace ARLaserTag.Tests.PlayMode
{
    /// <summary>
    /// Tắt loa của máy tính trong lúc chạy test. Chỉ hạ đầu ra cuối cùng,
    /// nên các bài kiểm tra tiếng nào đang phát vẫn đúng.
    /// </summary>
    [SetUpFixture]
    public sealed class SilentRun
    {
        private float _volume;

        [OneTimeSetUp]
        public void Silence()
        {
            _volume = AudioListener.volume;
            AudioListener.volume = 0f;
        }

        [OneTimeTearDown]
        public void Restore() => AudioListener.volume = _volume;
    }
}
