using ARLaserTag.AR;
using NUnit.Framework;
using UnityEngine.XR.ARFoundation;

namespace ARLaserTag.Tests.EditMode
{
    public class ArSupportCheckTests
    {
        [TestCase(ARSessionState.None, true, false)]
        [TestCase(ARSessionState.Unsupported, true, false)]
        [TestCase(ARSessionState.NeedsInstall, true, true)]
        [TestCase(ARSessionState.NeedsInstall, false, false)]
        [TestCase(ARSessionState.Installing, false, false)]
        [TestCase(ARSessionState.Installing, true, true)]
        [TestCase(ARSessionState.Ready, true, true)]
        [TestCase(ARSessionState.Ready, false, true)]
        public void IsSupported_FollowsArServiceAndGyroscope(ARSessionState state, bool gyroscope, bool expected) =>
            Assert.AreEqual(expected, ArSupportCheck.IsSupported(state, gyroscope));

        [TestCase(ARSessionState.NeedsInstall, true)]
        [TestCase(ARSessionState.Installing, true)]
        [TestCase(ARSessionState.Ready, false)]
        [TestCase(ARSessionState.Unsupported, false)]
        public void NeedsInstall_OnlyWhileServiceIsMissing(ARSessionState state, bool expected) =>
            Assert.AreEqual(expected, ArSupportCheck.NeedsInstall(state));
    }
}
