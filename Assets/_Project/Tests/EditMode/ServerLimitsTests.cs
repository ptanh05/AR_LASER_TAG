using System.IO;
using ARLaserTag.Editor;
using NUnit.Framework;

namespace ARLaserTag.Tests.EditMode
{
    public sealed class ServerLimitsTests
    {
        [Test]
        public void ServerFile_MatchesGameSettings()
        {
            if (!File.Exists(ServerLimitsExporter.OutputPath))
                Assert.Ignore("Bản này không kèm thư mục máy chủ.");

            Assert.AreEqual(ServerLimitsExporter.BuildJson(), File.ReadAllText(ServerLimitsExporter.OutputPath),
                "Thông số game đã đổi. Chạy menu \"AR Laser Tag/Xuất giới hạn điểm cho máy chủ\".");
        }
    }
}
