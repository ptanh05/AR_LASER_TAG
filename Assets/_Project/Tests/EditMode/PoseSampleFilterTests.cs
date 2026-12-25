using System;
using ARLaserTag.AR;
using ARLaserTag.Core;
using NUnit.Framework;
using UnityEngine;

namespace ARLaserTag.Tests.EditMode
{
    /// <summary>
    /// Kiểm tra PoseSampleFilter: tham số ctor, Add/Count/Clear,
    /// TrySolve cơ bản, loại mẫu lệch, yaw quanh ±180°, quá ít mẫu, trải rộng quá,
    /// tính toán trải rộng bằng tay, Add khi đầy.
    /// </summary>
    [TestFixture]
    public class PoseSampleFilterTests
    {
        const float k_Eps = 1e-4f;
        const float k_EpsSpread = 2e-4f;

        // ---------------------------------------------------------------------------
        // Tham số ctor không hợp lệ
        // ---------------------------------------------------------------------------

        [Test]
        public void Ctor_ZeroCapacity_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new PoseSampleFilter(0, 1, 0.1f, 5f, 0.5f, 10f),
                "capacity = 0 phải ném ArgumentOutOfRangeException");
        }

        [Test]
        public void Ctor_NegativeCapacity_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new PoseSampleFilter(-1, 1, 0.1f, 5f, 0.5f, 10f),
                "capacity âm phải ném ArgumentOutOfRangeException");
        }

        [Test]
        public void Ctor_ZeroMinUsedSamples_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new PoseSampleFilter(10, 0, 0.1f, 5f, 0.5f, 10f),
                "minUsedSamples = 0 phải ném ArgumentOutOfRangeException");
        }

        [Test]
        public void Ctor_NegativeMinUsedSamples_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new PoseSampleFilter(10, -1, 0.1f, 5f, 0.5f, 10f),
                "minUsedSamples âm phải ném ArgumentOutOfRangeException");
        }

        [Test]
        public void Ctor_NegativeOutlierDistance_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new PoseSampleFilter(10, 2, -0.01f, 5f, 0.5f, 10f),
                "outlierDistance âm phải ném ArgumentOutOfRangeException");
        }

        [Test]
        public void Ctor_NegativeOutlierYaw_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new PoseSampleFilter(10, 2, 0.1f, -1f, 0.5f, 10f),
                "outlierYaw âm phải ném ArgumentOutOfRangeException");
        }

        [Test]
        public void Ctor_NegativeMaxPositionSpread_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new PoseSampleFilter(10, 2, 0.1f, 5f, -0.01f, 10f),
                "maxPositionSpread âm phải ném ArgumentOutOfRangeException");
        }

        [Test]
        public void Ctor_NegativeMaxYawSpread_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new PoseSampleFilter(10, 2, 0.1f, 5f, 0.5f, -1f),
                "maxYawSpread âm phải ném ArgumentOutOfRangeException");
        }

        [Test]
        public void Ctor_ValidParams_DoesNotThrow()
        {
            Assert.DoesNotThrow(
                () => new PoseSampleFilter(1, 1, 0f, 0f, 0f, 0f),
                "Tham số hợp lệ tối thiểu không được ném ngoại lệ");
        }

        // ---------------------------------------------------------------------------
        // Add / Count / Clear
        // ---------------------------------------------------------------------------

        [Test]
        public void Count_StartsAtZero()
        {
            var f = new PoseSampleFilter(10, 2, 1f, 45f, 1f, 45f);
            Assert.AreEqual(0, f.Count, "Count phải bắt đầu từ 0");
        }

        [Test]
        public void Add_IncrementsCount()
        {
            var f = new PoseSampleFilter(10, 2, 1f, 45f, 1f, 45f);
            f.Add(Vector3.zero, 0f);
            Assert.AreEqual(1, f.Count, "Count phải tăng thêm 1 sau Add");
            f.Add(Vector3.one, 10f);
            Assert.AreEqual(2, f.Count, "Count phải tăng thêm 1 sau Add lần 2");
        }

        [Test]
        public void Clear_ResetsCountToZero()
        {
            var f = new PoseSampleFilter(10, 2, 1f, 45f, 1f, 45f);
            f.Add(Vector3.zero, 0f);
            f.Add(Vector3.one, 5f);
            f.Clear();
            Assert.AreEqual(0, f.Count, "Count phải về 0 sau Clear");
        }

        [Test]
        public void Add_WhenFull_ThrowsInvalidOperationException()
        {
            var f = new PoseSampleFilter(3, 2, 1f, 45f, 1f, 45f);
            f.Add(Vector3.zero, 0f);
            f.Add(Vector3.one, 5f);
            f.Add(Vector3.forward, 10f);
            Assert.Throws<InvalidOperationException>(
                () => f.Add(Vector3.up, 15f),
                "Add khi đầy phải ném InvalidOperationException");
        }

        [Test]
        public void Clear_AllowsAddAgain()
        {
            var f = new PoseSampleFilter(2, 1, 1f, 45f, 1f, 45f);
            f.Add(Vector3.zero, 0f);
            f.Add(Vector3.one, 5f);
            f.Clear();
            Assert.DoesNotThrow(() => f.Add(Vector3.zero, 0f),
                "Sau Clear có thể Add lại từ đầu");
        }

        // ---------------------------------------------------------------------------
        // TrySolve – trường hợp cơ bản: 3 mẫu giống nhau
        // ---------------------------------------------------------------------------

        [Test]
        public void TrySolve_IdenticalSamples_ReturnsTrueWithZeroSpread()
        {
            var f = new PoseSampleFilter(5, 2, 0.5f, 10f, 0.5f, 10f);
            var pos = new Vector3(1f, 0.5f, -2f);
            const float yaw = 30f;
            f.Add(pos, yaw);
            f.Add(pos, yaw);
            f.Add(pos, yaw);

            bool ok = f.TrySolve(out var result);
            Assert.IsTrue(ok, "Tất cả mẫu giống nhau: TrySolve phải true");
            Assert.That(result.Position.x, Is.EqualTo(pos.x).Within(k_Eps), "Position.x phải bằng mẫu");
            Assert.That(result.Position.z, Is.EqualTo(pos.z).Within(k_Eps), "Position.z phải bằng mẫu");
            Assert.That(result.YawDegrees, Is.EqualTo(yaw).Within(k_Eps), "YawDegrees phải bằng mẫu");
            Assert.That(result.Quality.PositionSpreadMeters, Is.EqualTo(0f).Within(k_Eps),
                "Trải rộng vị trí phải là 0 khi mẫu giống nhau");
            Assert.That(result.Quality.YawSpreadDegrees, Is.EqualTo(0f).Within(k_Eps),
                "Trải rộng góc phải là 0 khi mẫu giống nhau");
            Assert.AreEqual(3, result.Quality.SampleCount, "SampleCount phải bằng số mẫu đã thêm");
            Assert.AreEqual(3, result.Quality.UsedSampleCount, "UsedSampleCount phải bằng SampleCount khi không lọc");
        }

        // ---------------------------------------------------------------------------
        // TrySolve – quá ít mẫu
        // ---------------------------------------------------------------------------

        [Test]
        public void TrySolve_NoSamples_ReturnsFalseDefaultResult()
        {
            var f = new PoseSampleFilter(10, 2, 0.5f, 10f, 0.5f, 10f);
            bool ok = f.TrySolve(out var result);
            Assert.IsFalse(ok, "Không có mẫu: TrySolve phải false");
            // result phải là default
            Assert.That(result.Position, Is.EqualTo(Vector3.zero), "result phải là default khi không có mẫu");
        }

        [Test]
        public void TrySolve_BelowMinUsed_ReturnsFalse()
        {
            // minUsedSamples = 3 nhưng chỉ thêm 2 mẫu
            var f = new PoseSampleFilter(10, 3, 0.5f, 10f, 0.5f, 10f);
            f.Add(Vector3.zero, 0f);
            f.Add(Vector3.one, 1f);
            bool ok = f.TrySolve(out _);
            Assert.IsFalse(ok, "2 mẫu < minUsedSamples=3: TrySolve phải false");
        }

        // ---------------------------------------------------------------------------
        // TrySolve – loại mẫu lệch vị trí
        // ---------------------------------------------------------------------------

        [Test]
        public void TrySolve_OutlierPosition_IsRejected()
        {
            // 4 mẫu tại (0,0,0), 1 mẫu outlier tại (5,0,0) với outlierDist=0.5
            var f = new PoseSampleFilter(10, 3, 0.5f, 90f, 1f, 90f);
            f.Add(new Vector3(0f, 0f, 0f), 0f);
            f.Add(new Vector3(0f, 0f, 0f), 0f);
            f.Add(new Vector3(0f, 0f, 0f), 0f);
            f.Add(new Vector3(0f, 0f, 0f), 0f);
            f.Add(new Vector3(5f, 0f, 0f), 0f); // outlier

            bool ok = f.TrySolve(out var result);
            Assert.IsTrue(ok, "Sau khi loại outlier: đủ mẫu, TrySolve phải true");
            Assert.AreEqual(5, result.Quality.SampleCount, "SampleCount phải bao gồm cả outlier");
            Assert.AreEqual(4, result.Quality.UsedSampleCount,
                "UsedSampleCount phải không bao gồm outlier");
            Assert.That(result.Position.x, Is.EqualTo(0f).Within(0.01f),
                "Vị trí kết quả không được bị kéo bởi outlier");
        }

        // ---------------------------------------------------------------------------
        // TrySolve – loại mẫu lệch góc
        // ---------------------------------------------------------------------------

        [Test]
        public void TrySolve_OutlierYaw_IsRejected()
        {
            // 4 mẫu tại yaw=0, 1 mẫu outlier tại yaw=90 với outlierYaw=10°
            var f = new PoseSampleFilter(10, 3, 1f, 10f, 1f, 90f);
            f.Add(Vector3.zero, 0f);
            f.Add(Vector3.zero, 0f);
            f.Add(Vector3.zero, 0f);
            f.Add(Vector3.zero, 0f);
            f.Add(Vector3.zero, 90f); // outlier yaw

            bool ok = f.TrySolve(out var result);
            Assert.IsTrue(ok, "Sau khi loại outlier yaw: đủ mẫu");
            Assert.AreEqual(4, result.Quality.UsedSampleCount,
                "Mẫu outlier yaw phải bị loại");
        }

        // ---------------------------------------------------------------------------
        // TrySolve – quá ít mẫu sau khi loại outlier
        // ---------------------------------------------------------------------------

        [Test]
        public void TrySolve_TooFewAfterOutlierRejection_ReturnsFalse()
        {
            // Mẫu lệch nằm về hai phía nên trung vị là x = 0: chỉ còn 2 mẫu hợp lệ < minUsedSamples = 3
            var f = new PoseSampleFilter(10, 3, 0.1f, 90f, 1f, 90f);
            f.Add(new Vector3(0f, 0f, 0f), 0f);
            f.Add(new Vector3(0f, 0f, 0f), 0f);
            f.Add(new Vector3(5f, 0f, 0f), 0f);  // lệch phải
            f.Add(new Vector3(-5f, 0f, 0f), 0f); // lệch trái

            bool ok = f.TrySolve(out var result);
            Assert.AreEqual(2, result.Quality.UsedSampleCount, "Phải loại đúng hai mẫu lệch");
            Assert.IsFalse(ok,
                "Chỉ 2 mẫu hợp lệ < minUsedSamples=3: TrySolve phải false");
        }

        // ---------------------------------------------------------------------------
        // TrySolve – trải rộng vị trí quá lớn
        // ---------------------------------------------------------------------------

        [Test]
        public void TrySolve_PositionSpreadTooLarge_ReturnsFalse()
        {
            // maxPositionSpread = 0.001f (rất chặt), mẫu phân tán 1m
            var f = new PoseSampleFilter(5, 2, 2f, 90f, 0.001f, 90f);
            f.Add(new Vector3(0f, 0f, 0f), 0f);
            f.Add(new Vector3(1f, 0f, 0f), 0f);
            f.Add(new Vector3(2f, 0f, 0f), 0f);

            bool ok = f.TrySolve(out _);
            Assert.IsFalse(ok,
                "Mẫu phân tán 1m > maxPositionSpread=0.001m: TrySolve phải false");
        }

        // ---------------------------------------------------------------------------
        // TrySolve – trải rộng góc quá lớn
        // ---------------------------------------------------------------------------

        [Test]
        public void TrySolve_YawSpreadTooLarge_ReturnsFalse()
        {
            // maxYawSpread = 0.1° (rất chặt), mẫu phân tán 90°
            var f = new PoseSampleFilter(5, 2, 2f, 90f, 2f, 0.1f);
            f.Add(Vector3.zero, 0f);
            f.Add(Vector3.zero, 45f);
            f.Add(Vector3.zero, 90f);

            bool ok = f.TrySolve(out _);
            Assert.IsFalse(ok,
                "Mẫu phân tán 90° > maxYawSpread=0.1°: TrySolve phải false");
        }

        // ---------------------------------------------------------------------------
        // TrySolve – tính trải rộng bằng tay (3 mẫu tại 3 vị trí)
        // ---------------------------------------------------------------------------

        [Test]
        public void TrySolve_ThreeSamples_SpreadComputedByHand()
        {
            // Mẫu: (0,0,0), (1,0,0), (2,0,0) – median = (1,0,0)
            // Tất cả cách median <= 1m (outlierDist=1.5) nên đều hợp lệ
            // Mean = (1,0,0)
            // RMS position spread = sqrt(mean([1^2, 0^2, 1^2])) = sqrt(2/3) ≈ 0.8165
            var f = new PoseSampleFilter(5, 2, 1.5f, 90f, 2f, 90f);
            f.Add(new Vector3(0f, 0f, 0f), 0f);
            f.Add(new Vector3(1f, 0f, 0f), 0f);
            f.Add(new Vector3(2f, 0f, 0f), 0f);

            bool ok = f.TrySolve(out var result);
            Assert.IsTrue(ok, "3 mẫu hợp lệ, trải rộng < max: TrySolve phải true");

            float expectedSpread = Mathf.Sqrt(2f / 3f);
            Assert.That(result.Quality.PositionSpreadMeters,
                Is.EqualTo(expectedSpread).Within(0.001f),
                "Trải rộng vị trí RMS phải bằng sqrt(2/3) ≈ 0.816");

            Assert.That(result.Position.x, Is.EqualTo(1f).Within(k_Eps),
                "Vị trí trung bình X phải là 1");
        }

        // ---------------------------------------------------------------------------
        // TrySolve – yaw quanh ±180° (xử lý wrap-around)
        // ---------------------------------------------------------------------------

        [Test]
        public void TrySolve_YawAroundPlusMinus180_HandlesWrapAround()
        {
            // Mẫu: 170°, 175°, -175°, -170° — median ≈ 180°
            // Tất cả cách median <= 15° nên đều hợp lệ với outlierYaw=20°
            var f = new PoseSampleFilter(10, 3, 2f, 20f, 2f, 15f);
            f.Add(Vector3.zero, 170f);
            f.Add(Vector3.zero, 175f);
            f.Add(Vector3.zero, -175f);
            f.Add(Vector3.zero, -170f);

            bool ok = f.TrySolve(out var result);
            Assert.IsTrue(ok, "Mẫu quanh ±180°: sau xử lý wrap phải hội tụ");

            // Circular mean ≈ 180° hoặc -180°; cả hai đều đúng vì góc này bằng nhau
            float yaw = result.YawDegrees;
            float distTo180 = Mathf.Abs(Mathf.DeltaAngle(yaw, 180f));
            Assert.That(distTo180, Is.EqualTo(0f).Within(1f),
                "Circular mean của {170,175,-175,-170} phải gần 180°");
        }

        [Test]
        public void TrySolve_YawWrapAround_AllSamplesKept()
        {
            // Nếu 4 mẫu đều cách nhau <= outlierYaw sau khi unwrap, tất cả phải được giữ
            var f = new PoseSampleFilter(10, 3, 2f, 20f, 2f, 90f);
            f.Add(Vector3.zero, 170f);
            f.Add(Vector3.zero, 175f);
            f.Add(Vector3.zero, -175f);
            f.Add(Vector3.zero, -170f);

            f.TrySolve(out var result);
            Assert.AreEqual(4, result.Quality.UsedSampleCount,
                "Tất cả 4 mẫu quanh 180° phải được giữ sau khi xử lý wrap-around");
        }

        // ---------------------------------------------------------------------------
        // TrySolve – result được tính dù TrySolve trả false (khi đủ 1 mẫu hợp lệ)
        // ---------------------------------------------------------------------------

        [Test]
        public void TrySolve_TooFewSamples_ResultFilledWhenAtLeastOneKept()
        {
            // minUsedSamples=3 nhưng chỉ 1 mẫu -> false, nhưng result phải có dữ liệu
            var f = new PoseSampleFilter(5, 3, 2f, 90f, 2f, 90f);
            f.Add(new Vector3(1f, 2f, 3f), 45f);

            bool ok = f.TrySolve(out var result);
            Assert.IsFalse(ok, "1 mẫu < minUsedSamples=3: phải trả false");
            Assert.That(result.Position.x, Is.EqualTo(1f).Within(k_Eps),
                "result phải được tính dù false (1 mẫu được giữ)");
        }

        [Test]
        public void TrySolve_NoSamplesAdded_ResultIsZero()
        {
            // Với 0 mẫu, result phải là default (tất cả trường bằng 0)
            var f = new PoseSampleFilter(5, 1, 2f, 90f, 2f, 90f);
            f.TrySolve(out var result);
            Assert.That(result.Position, Is.EqualTo(Vector3.zero),
                "Không có mẫu: result.Position phải là zero");
            Assert.That(result.YawDegrees, Is.EqualTo(0f).Within(k_Eps),
                "Không có mẫu: result.YawDegrees phải là 0");
            Assert.AreEqual(0, result.Quality.SampleCount,
                "Không có mẫu: result.Quality.SampleCount phải là 0");
        }

        // ---------------------------------------------------------------------------
        // TrySolve – circular mean yaw trong (-180, 180]
        // ---------------------------------------------------------------------------

        [Test]
        public void TrySolve_YawResult_InExpectedRange()
        {
            var f = new PoseSampleFilter(5, 2, 2f, 90f, 2f, 90f);
            f.Add(Vector3.zero, 170f);
            f.Add(Vector3.zero, -170f);
            f.Add(Vector3.zero, 175f);

            f.TrySolve(out var result);
            Assert.That(result.YawDegrees, Is.GreaterThan(-180f),
                "YawDegrees phải nằm trong khoảng (-180°, 180°]");
            Assert.That(result.YawDegrees, Is.LessThanOrEqualTo(180f),
                "YawDegrees phải nằm trong khoảng (-180°, 180°]");
        }

        // ---------------------------------------------------------------------------
        // TrySolve sau Clear – hoạt động lại bình thường
        // ---------------------------------------------------------------------------

        [Test]
        public void TrySolve_AfterClear_UsesNewSamples()
        {
            var f = new PoseSampleFilter(5, 2, 2f, 90f, 2f, 90f);
            f.Add(new Vector3(100f, 0f, 0f), 0f);
            f.Add(new Vector3(100f, 0f, 0f), 0f);
            f.TrySolve(out _);
            f.Clear();

            f.Add(new Vector3(5f, 0f, 0f), 90f);
            f.Add(new Vector3(5f, 0f, 0f), 90f);
            f.TrySolve(out var result);

            Assert.That(result.Position.x, Is.EqualTo(5f).Within(k_Eps),
                "Sau Clear, kết quả phải dựa trên mẫu mới");
            Assert.That(result.YawDegrees, Is.EqualTo(90f).Within(k_Eps),
                "Sau Clear, góc phải dựa trên mẫu mới");
        }

        // ---------------------------------------------------------------------------
        // TrySolve – Quality.SampleCount bao gồm cả outlier
        // ---------------------------------------------------------------------------

        [Test]
        public void TrySolve_Quality_SampleCountIncludesOutliers()
        {
            var f = new PoseSampleFilter(10, 2, 0.1f, 90f, 2f, 90f);
            // 3 mẫu gần nhau + 2 outlier xa
            f.Add(Vector3.zero, 0f);
            f.Add(Vector3.zero, 0f);
            f.Add(Vector3.zero, 0f);
            f.Add(new Vector3(5f, 0f, 0f), 0f); // outlier
            f.Add(new Vector3(5f, 0f, 0f), 0f); // outlier

            f.TrySolve(out var result);
            Assert.AreEqual(5, result.Quality.SampleCount,
                "SampleCount phải bao gồm cả outlier");
            Assert.AreEqual(3, result.Quality.UsedSampleCount,
                "UsedSampleCount phải chỉ tính mẫu được giữ");
        }
    }
}
