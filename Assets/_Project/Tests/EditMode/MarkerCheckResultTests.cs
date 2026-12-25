using ARLaserTag.Core;
using NUnit.Framework;
using UnityEngine;

namespace ARLaserTag.Tests.EditMode
{
    /// <summary>
    /// Kiểm tra MarkerCheckResult.Compute: bốn trục sân, dấu lỗi khoảng cách/ngang/hướng,
    /// lệch 10 cm cho ra lỗi 10 cm, lỗi góc xoay, IsWithin.
    /// </summary>
    [TestFixture]
    public class MarkerCheckResultTests
    {
        const float k_Eps = 1e-4f;

        static CalibrationQuality DummyQuality =>
            new CalibrationQuality(10, 9, 0.001f, 0.1f);

        // ---------------------------------------------------------------------------
        // Trục +Z (marker phía trước)
        // ---------------------------------------------------------------------------

        [Test]
        public void Compute_PlusZ_ExactDistance_NoError()
        {
            var result = MarkerCheckResult.Compute(new Vector3(0f, 0f, 5f), 0f, 5f, DummyQuality);
            Assert.That(result.DistanceErrorMeters, Is.EqualTo(0f).Within(k_Eps),
                "Marker đúng vị trí trên trục +Z: lỗi khoảng cách phải bằng 0");
            Assert.That(result.LateralErrorMeters, Is.EqualTo(0f).Within(k_Eps),
                "Marker đúng vị trí trên trục +Z: lỗi ngang phải bằng 0");
            Assert.That(result.PositionErrorMeters, Is.EqualTo(0f).Within(k_Eps),
                "Marker đúng vị trí: lỗi vị trí 3D phải bằng 0");
        }

        [Test]
        public void Compute_PlusZ_MarkerFarther_PositiveDistanceError()
        {
            // Máy đo thấy marker ở 5.1 m thay vì 5 m
            var result = MarkerCheckResult.Compute(new Vector3(0f, 0f, 5.1f), 0f, 5f, DummyQuality);
            Assert.That(result.DistanceErrorMeters, Is.EqualTo(0.1f).Within(k_Eps),
                "Marker xa hơn thước: lỗi khoảng cách dương");
        }

        [Test]
        public void Compute_PlusZ_MarkerCloser_NegativeDistanceError()
        {
            var result = MarkerCheckResult.Compute(new Vector3(0f, 0f, 4.9f), 0f, 5f, DummyQuality);
            Assert.That(result.DistanceErrorMeters, Is.EqualTo(-0.1f).Within(k_Eps),
                "Marker gần hơn thước: lỗi khoảng cách âm");
        }

        [Test]
        public void Compute_PlusZ_LateralRight_PositiveLateralError()
        {
            // Lệch 10 cm sang phải trên trục +Z
            // Trục +Z: axis=(0,0,1), right=(1,0,0)
            var result = MarkerCheckResult.Compute(new Vector3(0.1f, 0f, 5f), 0f, 5f, DummyQuality);
            Assert.That(result.LateralErrorMeters, Is.EqualTo(0.1f).Within(k_Eps),
                "Lệch sang phải của trục +Z: lỗi ngang dương");
        }

        [Test]
        public void Compute_PlusZ_LateralLeft_NegativeLateralError()
        {
            var result = MarkerCheckResult.Compute(new Vector3(-0.1f, 0f, 5f), 0f, 5f, DummyQuality);
            Assert.That(result.LateralErrorMeters, Is.EqualTo(-0.1f).Within(k_Eps),
                "Lệch sang trái của trục +Z: lỗi ngang âm");
        }

        // ---------------------------------------------------------------------------
        // Trục -Z (marker phía sau)
        // ---------------------------------------------------------------------------

        [Test]
        public void Compute_MinusZ_ExactDistance_NoError()
        {
            var result = MarkerCheckResult.Compute(new Vector3(0f, 0f, -5f), 0f, 5f, DummyQuality);
            Assert.That(result.DistanceErrorMeters, Is.EqualTo(0f).Within(k_Eps),
                "Marker đúng vị trí trên trục -Z: lỗi khoảng cách phải bằng 0");
            Assert.That(result.LateralErrorMeters, Is.EqualTo(0f).Within(k_Eps),
                "Marker đúng vị trí trên trục -Z: lỗi ngang phải bằng 0");
        }

        [Test]
        public void Compute_MinusZ_RightIsMinusX()
        {
            // Trục -Z: axis=(0,0,-1), right=(-1,0,0) nên lệch về -X là "phải"
            // Vị trí (-0.1, 0, -5): dot với right=(-1,0,0) = 0.1 (dương = phải)
            var result = MarkerCheckResult.Compute(new Vector3(-0.1f, 0f, -5f), 0f, 5f, DummyQuality);
            Assert.That(result.LateralErrorMeters, Is.EqualTo(0.1f).Within(k_Eps),
                "Trục -Z: lệch -X là lệch phải, lỗi ngang dương");
        }

        // ---------------------------------------------------------------------------
        // Trục +X (marker bên phải)
        // ---------------------------------------------------------------------------

        [Test]
        public void Compute_PlusX_ExactDistance_NoError()
        {
            var result = MarkerCheckResult.Compute(new Vector3(5f, 0f, 0f), 0f, 5f, DummyQuality);
            Assert.That(result.DistanceErrorMeters, Is.EqualTo(0f).Within(k_Eps),
                "Marker đúng vị trí trên trục +X: lỗi khoảng cách phải bằng 0");
            Assert.That(result.LateralErrorMeters, Is.EqualTo(0f).Within(k_Eps),
                "Marker đúng vị trí trên trục +X: lỗi ngang phải bằng 0");
        }

        [Test]
        public void Compute_PlusX_FarAndLateral()
        {
            // Trục +X: axis=(1,0,0), right=(0,0,-1) nên Z âm là "phải"
            // Vị trí (5.2, 0, -0.1): along=5.2, lateral=-0.1*(-1)=...
            // right=(0,0,-1), dot((5.2,0,-0.1),(0,0,-1))=0.1 (dương = phải)
            var result = MarkerCheckResult.Compute(new Vector3(5.2f, 0f, -0.1f), 0f, 5f, DummyQuality);
            Assert.That(result.DistanceErrorMeters, Is.EqualTo(0.2f).Within(k_Eps),
                "Trục +X: marker xa 0.2m: lỗi khoảng cách 0.2");
            Assert.That(result.LateralErrorMeters, Is.EqualTo(0.1f).Within(k_Eps),
                "Trục +X: lệch 0.1m sang phải (Z âm)");
        }

        // ---------------------------------------------------------------------------
        // Trục -X (marker bên trái)
        // ---------------------------------------------------------------------------

        [Test]
        public void Compute_MinusX_ExactDistance_NoError()
        {
            var result = MarkerCheckResult.Compute(new Vector3(-5f, 0f, 0f), 0f, 5f, DummyQuality);
            Assert.That(result.DistanceErrorMeters, Is.EqualTo(0f).Within(k_Eps),
                "Marker đúng vị trí trên trục -X: lỗi khoảng cách phải bằng 0");
        }

        // ---------------------------------------------------------------------------
        // Lệch 10 cm cho ra lỗi vị trí 3D đúng 10 cm
        // ---------------------------------------------------------------------------

        [Test]
        public void Compute_10cmLateralDisplacement_Gives10cmPositionError()
        {
            // Lệch thuần túy về ngang 0.1 m
            var result = MarkerCheckResult.Compute(new Vector3(0.1f, 0f, 5f), 0f, 5f, DummyQuality);
            // PositionErrorMeters = dist((0.1,0,5), (0,0,5)) = 0.1
            Assert.That(result.PositionErrorMeters, Is.EqualTo(0.1f).Within(k_Eps),
                "Lệch thuần 10 cm ngang phải cho lỗi vị trí đúng 10 cm");
        }

        [Test]
        public void Compute_10cmDistanceDisplacement_Gives10cmPositionError()
        {
            var result = MarkerCheckResult.Compute(new Vector3(0f, 0f, 5.1f), 0f, 5f, DummyQuality);
            Assert.That(result.PositionErrorMeters, Is.EqualTo(0.1f).Within(k_Eps),
                "Lệch thuần 10 cm dọc phải cho lỗi vị trí đúng 10 cm");
        }

        // ---------------------------------------------------------------------------
        // Lỗi góc xoay marker B
        // ---------------------------------------------------------------------------

        [Test]
        public void Compute_NonZeroYaw_YawErrorMatchesDeltaAngle()
        {
            float markerYaw = 15f;
            var result = MarkerCheckResult.Compute(new Vector3(0f, 0f, 5f), markerYaw, 5f, DummyQuality);
            Assert.That(result.YawErrorDegrees, Is.EqualTo(15f).Within(k_Eps),
                "Góc xoay marker 15°: YawError phải bằng 15°");
        }

        [Test]
        public void Compute_NegativeYaw_YawErrorNegative()
        {
            var result = MarkerCheckResult.Compute(new Vector3(0f, 0f, 5f), -20f, 5f, DummyQuality);
            Assert.That(result.YawErrorDegrees, Is.EqualTo(-20f).Within(k_Eps),
                "Góc xoay marker -20°: YawError phải âm");
        }

        // ---------------------------------------------------------------------------
        // Lỗi hướng (DirectionErrorDegrees)
        // ---------------------------------------------------------------------------

        [Test]
        public void Compute_PureForward_DirectionErrorZero()
        {
            var result = MarkerCheckResult.Compute(new Vector3(0f, 0f, 5f), 0f, 5f, DummyQuality);
            Assert.That(result.DirectionErrorDegrees, Is.EqualTo(0f).Within(k_Eps),
                "Marker thẳng trục: lỗi hướng phải bằng 0°");
        }

        [Test]
        public void Compute_LateralDisplacement_DirectionErrorPositiveWhenRight()
        {
            // Lateral dương (phải), along > 0: Atan2(lateral, along) > 0 (hướng lệch phải)
            var result = MarkerCheckResult.Compute(new Vector3(1f, 0f, 5f), 0f, 5f, DummyQuality);
            Assert.That(result.DirectionErrorDegrees, Is.GreaterThan(0f),
                "Marker lệch phải: lỗi hướng dương");
            float expected = Mathf.Atan2(1f, 5f) * Mathf.Rad2Deg;
            Assert.That(result.DirectionErrorDegrees, Is.EqualTo(expected).Within(0.001f),
                "Lỗi hướng phải bằng Atan2(lateral, along)");
        }

        [Test]
        public void Compute_LateralLeft_DirectionErrorNegative()
        {
            var result = MarkerCheckResult.Compute(new Vector3(-1f, 0f, 5f), 0f, 5f, DummyQuality);
            Assert.That(result.DirectionErrorDegrees, Is.LessThan(0f),
                "Marker lệch trái: lỗi hướng âm");
        }

        // ---------------------------------------------------------------------------
        // ExpectedPosition
        // ---------------------------------------------------------------------------

        [Test]
        public void Compute_ExpectedPosition_OnAxisScaledByTape()
        {
            var result = MarkerCheckResult.Compute(new Vector3(0f, 0f, 4.5f), 0f, 5f, DummyQuality);
            Assert.That(result.ExpectedPosition.z, Is.EqualTo(5f).Within(k_Eps),
                "ExpectedPosition phải ở đúng khoảng cách thước trên trục");
            Assert.That(result.ExpectedPosition.x, Is.EqualTo(0f).Within(k_Eps),
                "ExpectedPosition không có thành phần X");
        }

        // ---------------------------------------------------------------------------
        // HeightError
        // ---------------------------------------------------------------------------

        [Test]
        public void Compute_HeightError_PositiveWhenAboveOrigin()
        {
            var result = MarkerCheckResult.Compute(new Vector3(0f, 0.2f, 5f), 0f, 5f, DummyQuality);
            // expected = (0,0,5), measured.y = 0.2, expected.y = 0
            Assert.That(result.HeightErrorMeters, Is.EqualTo(0.2f).Within(k_Eps),
                "Marker cao hơn gốc sân: HeightError dương");
        }

        // ---------------------------------------------------------------------------
        // TapeDistance lưu lại đúng
        // ---------------------------------------------------------------------------

        [Test]
        public void Compute_TapeDistance_StoredCorrectly()
        {
            var result = MarkerCheckResult.Compute(Vector3.forward * 5f, 0f, 3.75f, DummyQuality);
            Assert.That(result.TapeDistanceMeters, Is.EqualTo(3.75f).Within(k_Eps),
                "TapeDistanceMeters phải lưu đúng giá trị thước");
        }

        // ---------------------------------------------------------------------------
        // IsWithin
        // ---------------------------------------------------------------------------

        [Test]
        public void IsWithin_ExactMatch_ReturnsTrue()
        {
            var result = MarkerCheckResult.Compute(new Vector3(0f, 0f, 5f), 0f, 5f, DummyQuality);
            Assert.IsTrue(result.IsWithin(0f), "Lỗi 0: IsWithin(0) phải true");
        }

        [Test]
        public void IsWithin_SmallError_ReturnsTrueWhenThresholdLarger()
        {
            var result = MarkerCheckResult.Compute(new Vector3(0.05f, 0f, 5f), 0f, 5f, DummyQuality);
            Assert.IsTrue(result.IsWithin(0.1f), "Lỗi 5 cm: IsWithin(10 cm) phải true");
            Assert.IsFalse(result.IsWithin(0.04f), "Lỗi 5 cm: IsWithin(4 cm) phải false");
        }

        // ---------------------------------------------------------------------------
        // Quality được lưu lại
        // ---------------------------------------------------------------------------

        [Test]
        public void Compute_Quality_StoredCorrectly()
        {
            var q = new CalibrationQuality(20, 18, 0.005f, 0.5f);
            var result = MarkerCheckResult.Compute(Vector3.forward * 5f, 0f, 5f, q);
            Assert.AreEqual(20, result.Quality.SampleCount, "SampleCount phải được lưu");
            Assert.AreEqual(18, result.Quality.UsedSampleCount, "UsedSampleCount phải được lưu");
        }

        // ---------------------------------------------------------------------------
        // Trục được chọn tự động (cạnh lớn hơn)
        // ---------------------------------------------------------------------------

        [Test]
        public void Compute_AxisAutoSelection_PrefersLargerComponent()
        {
            // |z| = 5 > |x| = 3: trục phải là Z
            var result = MarkerCheckResult.Compute(new Vector3(3f, 0f, 5f), 0f, 5f, DummyQuality);
            // expected = (0, 0, 5)
            Assert.That(result.ExpectedPosition.x, Is.EqualTo(0f).Within(k_Eps),
                "Khi |z| > |x|, trục là Z, expected.X = 0");
            Assert.That(result.ExpectedPosition.z, Is.EqualTo(5f).Within(k_Eps),
                "Khi |z| > |x|, trục là Z, expected.Z = tape");
        }

        [Test]
        public void Compute_AxisAutoSelection_PrefersXWhenLarger()
        {
            // |x| = 5 > |z| = 3: trục phải là X
            var result = MarkerCheckResult.Compute(new Vector3(5f, 0f, 3f), 0f, 5f, DummyQuality);
            // expected = (5, 0, 0)
            Assert.That(result.ExpectedPosition.x, Is.EqualTo(5f).Within(k_Eps),
                "Khi |x| > |z|, trục là X, expected.X = tape");
            Assert.That(result.ExpectedPosition.z, Is.EqualTo(0f).Within(k_Eps),
                "Khi |x| > |z|, trục là X, expected.Z = 0");
        }
    }
}
