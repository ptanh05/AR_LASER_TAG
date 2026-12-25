using ARLaserTag.Utilities;
using NUnit.Framework;

namespace ARLaserTag.Tests.EditMode
{
    /// <summary>Kiểm tra FrameRateCounter: thời gian cửa sổ, ranh giới, Reset, bỏ qua dt không hợp lệ.</summary>
    [TestFixture]
    public class FrameRateCounterTests
    {
        private const float Window = 1.0f;
        private const float Tolerance = 0.5f; // dung sai FPS cho cửa sổ trượt

        // ---------------------------------------------------------------------------
        // Trạng thái ban đầu
        // ---------------------------------------------------------------------------

        [Test]
        public void Initial_FpsIsZero()
        {
            var counter = new FrameRateCounter(Window);
            Assert.AreEqual(0f, counter.FramesPerSecond);
        }

        // ---------------------------------------------------------------------------
        // Trước khi cửa sổ đầu tiên được lấp đầy
        // ---------------------------------------------------------------------------

        [Test]
        public void BeforeWindowFull_FpsIsZero()
        {
            var counter = new FrameRateCounter(Window);
            // 9 khung, mỗi 0.1 s → tổng 0.9 s < 1.0 s
            for (int i = 0; i < 9; i++)
                counter.Tick(0.1f);
            Assert.AreEqual(0f, counter.FramesPerSecond);
        }

        // ---------------------------------------------------------------------------
        // Ranh giới chính xác: đúng bằng cửa sổ
        // ---------------------------------------------------------------------------

        [Test]
        public void ExactBoundary_WindowFull_FpsBecomesPositive()
        {
            var counter = new FrameRateCounter(Window);
            // 10 khung × 0.1 s = đúng 1.0 s
            for (int i = 0; i < 10; i++)
                counter.Tick(0.1f);
            Assert.Greater(counter.FramesPerSecond, 0f);
        }

        // ---------------------------------------------------------------------------
        // Giá trị FPS gần đúng
        // ---------------------------------------------------------------------------

        [Test]
        public void SteadyRate_FpsApproximatelyCorrect()
        {
            var counter = new FrameRateCounter(Window);
            // Tốc độ ổn định 10 FPS: 20 khung × 0.1 s
            for (int i = 0; i < 20; i++)
                counter.Tick(0.1f);
            Assert.AreEqual(10f, counter.FramesPerSecond, Tolerance);
        }

        [Test]
        public void SteadyRate_60Fps_ApproximatelyCorrect()
        {
            var counter = new FrameRateCounter(Window);
            float dt = 1f / 60f;
            // Tick đủ để lấp đầy và ổn định
            for (int i = 0; i < 120; i++)
                counter.Tick(dt);
            Assert.AreEqual(60f, counter.FramesPerSecond, 1f);
        }

        // ---------------------------------------------------------------------------
        // Bỏ qua dt không dương
        // ---------------------------------------------------------------------------

        [Test]
        public void Zero_DeltaTime_IsIgnored()
        {
            var counter = new FrameRateCounter(Window);
            counter.Tick(0f);
            Assert.AreEqual(0f, counter.FramesPerSecond);
        }

        [Test]
        public void Negative_DeltaTime_IsIgnored()
        {
            var counter = new FrameRateCounter(Window);
            counter.Tick(-0.1f);
            Assert.AreEqual(0f, counter.FramesPerSecond);
        }

        [Test]
        public void NonPositiveDt_DoesNotContributeToWindow()
        {
            var counter = new FrameRateCounter(Window);
            // 9 khung hợp lệ
            for (int i = 0; i < 9; i++)
                counter.Tick(0.1f);
            // Nhiều dt không hợp lệ
            counter.Tick(0f);
            counter.Tick(-1f);
            // Vẫn chưa đủ cửa sổ
            Assert.AreEqual(0f, counter.FramesPerSecond);
        }

        // ---------------------------------------------------------------------------
        // Reset
        // ---------------------------------------------------------------------------

        [Test]
        public void Reset_ClearsFps()
        {
            var counter = new FrameRateCounter(Window);
            // Lấp đầy cửa sổ
            for (int i = 0; i < 10; i++)
                counter.Tick(0.1f);
            Assert.Greater(counter.FramesPerSecond, 0f);

            counter.Reset();
            Assert.AreEqual(0f, counter.FramesPerSecond);
        }

        [Test]
        public void Reset_RequiresNewWindowToComputeFps()
        {
            var counter = new FrameRateCounter(Window);
            for (int i = 0; i < 10; i++)
                counter.Tick(0.1f);
            counter.Reset();

            // Chỉ 5 khung sau reset → chưa đủ cửa sổ
            for (int i = 0; i < 5; i++)
                counter.Tick(0.1f);
            Assert.AreEqual(0f, counter.FramesPerSecond);
        }

        // ---------------------------------------------------------------------------
        // Cửa sổ trượt: trạng thái ổn định
        // ---------------------------------------------------------------------------

        [Test]
        public void SlidingWindow_StaysStableAfterManyTicks()
        {
            var counter = new FrameRateCounter(Window);
            float dt = 0.1f; // 10 FPS
            // Chạy nhiều khung để ổn định
            for (int i = 0; i < 50; i++)
                counter.Tick(dt);
            Assert.AreEqual(10f, counter.FramesPerSecond, Tolerance);
        }
    }
}
