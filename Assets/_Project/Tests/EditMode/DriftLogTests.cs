using System;
using System.IO;
using ARLaserTag.AR;
using ARLaserTag.Bootstrap;
using ARLaserTag.Core;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ARLaserTag.Tests.EditMode
{
    /// <summary>Quãng đường đã đi và file CSV của phép đo độ trôi.</summary>
    [TestFixture]
    public class DriftLogTests
    {
        private const float k_Eps = 1e-3f;
        private string _dir;
        private CalibrationSettings _settings;

        [SetUp]
        public void SetUp()
        {
            _dir = Path.Combine(Path.GetTempPath(), "arlt_drift_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_dir);
            _settings = CalibrationSettingsFactory.Make();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_settings);
            Directory.Delete(_dir, recursive: true);
        }

        [Test]
        public void Walked_IgnoresShakeAndHeight()
        {
            var walked = new WalkedDistance(0.1f);
            for (int i = 0; i < 200; i++)
                walked.Add(new Vector3(i % 2 * 0.04f, 1.5f + i % 2, 0f));
            Assert.AreEqual(0f, walked.Meters);
        }

        [Test]
        public void Walked_SlowMovementStillCounts()
        {
            var walked = new WalkedDistance(0.1f);
            for (int i = 0; i <= 500; i++) walked.Add(new Vector3(0f, 0f, i * 0.01f));
            Assert.AreEqual(5f, walked.Meters, 0.1f);
        }

        [Test]
        public void Walked_BreakSkipsJump_ResetClears()
        {
            var walked = new WalkedDistance(0.1f);
            walked.Add(Vector3.zero);
            walked.Add(Vector3.forward);
            walked.Break();
            walked.Add(Vector3.forward * 10f);
            walked.Add(Vector3.forward * 11f);
            Assert.AreEqual(2f, walked.Meters, k_Eps);
            walked.Reset();
            Assert.AreEqual(0f, walked.Meters);
        }

        [Test]
        public void DriftMeasured_WritesRowWithWalkedDistance()
        {
            var tracker = new FakeMarkerTracker();
            var factory = new FakeSyncAnchorFactory();
            var arena = new ArenaCoordinateSystem();
            using (var calibration = new ArenaCalibration(
                _settings, tracker, factory, new FakeTrackingMonitor(), arena,
                () => new Pose(Vector3.up, Quaternion.identity)))
            {
                var log = new DriftLog(_dir, calibration, arena, () => new DateTime(2026, 1, 2), "Máy, thử");
                factory.Anchor.WorldPose = new Pose(Vector3.zero, Quaternion.identity);
                tracker.SetMarker(_settings.OriginMarkerName, new Pose(Vector3.zero, Quaternion.identity));

                log.Tick(Vector3.zero);
                log.Tick(Vector3.forward * 50f); // chưa có gốc sân nên không được tính
                calibration.StartCalibration();
                for (int i = 0; i < 20; i++) calibration.Tick(0.1f);
                Assert.AreEqual(CalibrationPhase.Calibrated, calibration.Phase);

                log.Tick(Vector3.zero);
                log.Tick(Vector3.forward * 2f);
                log.Tick(Vector3.zero);
                calibration.StartDriftCheck();
                for (int i = 0; i < 20; i++) calibration.Tick(0.1f);
                log.Dispose();

                // Sau Dispose không được ghi thêm.
                calibration.StartDriftCheck();
                for (int i = 0; i < 20; i++) calibration.Tick(0.1f);
            }

            string[] lines = File.ReadAllLines(Path.Combine(_dir, "arlt-drift.csv"));
            Assert.AreEqual(2, lines.Length);
            StringAssert.Contains("\"Máy, thử\"", lines[1]);
            string[] header = lines[0].Split(',');
            string[] row = lines[1].Replace("\"Máy, thử\"", "may").Split(',');
            Assert.AreEqual(header.Length, row.Length);
            Assert.AreEqual("4", row[Array.IndexOf(header, "walked_m")]);
            Assert.AreEqual("0", row[Array.IndexOf(header, "drift_m")]);
        }
    }
}
