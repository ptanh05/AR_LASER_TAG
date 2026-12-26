using System;
using System.Globalization;
using ARLaserTag.Bootstrap;
using ARLaserTag.Core;
using ARLaserTag.Gameplay;
using NUnit.Framework;
using TMPro;
using UnityEditor;

namespace ARLaserTag.Tests.EditMode
{
    [TestFixture]
    public class ArenaSetupTextTests
    {
        [Test]
        public void Sizes_UseVietnameseDecimalComma_OnAnyDeviceLanguage()
        {
            CultureInfo saved = CultureInfo.CurrentCulture;
            CultureInfo.CurrentCulture = new CultureInfo("en-US");
            try
            {
                Assert.AreEqual("Rộng: 4,5 m", ArenaSetupText.Width(4.5f));
                Assert.AreEqual("Dài: 5,0 m", ArenaSetupText.Length(5f));
            }
            finally
            {
                CultureInfo.CurrentCulture = saved;
            }
        }

        [Test]
        public void EveryText_CanBeDrawnWithShippedFont()
        {
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/_Project/Art/Fonts/ARLaserTag_Vi.asset");
            Assert.IsNotNull(font);
            foreach (ArenaSetupStep step in Enum.GetValues(typeof(ArenaSetupStep)))
                foreach (CalibrationPhase phase in Enum.GetValues(typeof(CalibrationPhase)))
                {
                    AssertDrawable(font, ArenaSetupText.Instruction(step, phase, CalibrationFailureReason.None, true));
                    AssertDrawable(font, ArenaSetupText.Instruction(step, phase, CalibrationFailureReason.None, false, false));
                }
            AssertDrawable(font, ArenaSetupText.Boundary(BoundaryZone.NearEdge));
            AssertDrawable(font, ArenaSetupText.Boundary(BoundaryZone.Outside));
            Assert.IsNull(ArenaSetupText.Boundary(BoundaryZone.Inside));
        }

        private static void AssertDrawable(TMP_FontAsset font, string text)
        {
            Assert.IsNotEmpty(text);
            foreach (char c in text)
                if (c != '\n') Assert.IsTrue(font.HasCharacter(c), $"Font thiếu '{c}' trong: {text}");
        }

        [Test]
        public void Suspended_ExplainsTrackingInsteadOfSetup()
        {
            string text = ArenaSetupText.Instruction(
                ArenaSetupStep.Confirmed, CalibrationPhase.Suspended, CalibrationFailureReason.None, false);
            Assert.AreEqual(CalibrationText.ForPhase(CalibrationPhase.Suspended, CalibrationFailureReason.None), text);
        }

        [Test]
        public void FloorOrigin_NeverMentionsTheMarker()
        {
            foreach (ArenaSetupStep step in System.Enum.GetValues(typeof(ArenaSetupStep)))
                StringAssert.DoesNotContain("marker", ArenaSetupText.Instruction(
                    step, CalibrationPhase.Calibrated, CalibrationFailureReason.None, false, false));
            StringAssert.DoesNotContain("marker", ArenaSetupText.OriginButton(false));
        }

        [Test]
        public void VerificationSuggested_AddsReminder()
        {
            string text = ArenaSetupText.Instruction(
                ArenaSetupStep.Confirmed, CalibrationPhase.Calibrated, CalibrationFailureReason.None, true);
            StringAssert.Contains("kiểm tra lại bằng marker", text);
        }
    }
}
