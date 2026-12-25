using System.IO;
using System.Xml;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace ARLaserTag.Editor
{
    /// <summary>
    /// Bỏ quyền INTERNET khỏi bản phát hành. Unity tự thêm quyền này vì vài package có nhắc tới lớp mạng,
    /// còn game thì chơi ngoại tuyến và chính sách quyền riêng tư nói rõ như vậy.
    /// Bản thử giữ nguyên vì Profiler cần mạng. Khi làm chơi mạng (M8) phải bỏ lớp này
    /// và viết lại chính sách quyền riêng tư.
    /// </summary>
#pragma warning disable 0618
    sealed class ReleaseManifest : IPreprocessBuildWithReport, IPostGenerateGradleAndroidProject
#pragma warning restore 0618
    {
        const string k_Android = "http://schemas.android.com/apk/res/android";
        const string k_Tools = "http://schemas.android.com/tools";
        const string k_Internet = "android.permission.INTERNET";

        static bool s_development;

        // Chạy sau ARCore (thứ tự 2) để sửa manifest cuối cùng
        public int callbackOrder => 100;

        public void OnPreprocessBuild(BuildReport report) =>
            s_development = (report.summary.options & BuildOptions.Development) != 0;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            if (s_development)
                return;
            string file = Path.Combine(path, "src/main/AndroidManifest.xml");
            var document = new XmlDocument();
            document.Load(file);
            RemoveInternet(document);
            document.Save(file);
        }

        /// <summary>Đánh dấu "remove" thay vì chỉ xóa dòng, để thư viện khác cũng không đưa quyền này vào lại.</summary>
        static void RemoveInternet(XmlDocument document)
        {
            XmlElement permission = null;
            foreach (XmlElement element in document.GetElementsByTagName("uses-permission"))
                if (element.GetAttribute("name", k_Android) == k_Internet)
                    permission = element;

            if (permission == null)
            {
                permission = document.CreateElement("uses-permission");
                permission.SetAttribute("name", k_Android, k_Internet);
                document.DocumentElement.AppendChild(permission);
            }
            permission.SetAttribute("node", k_Tools, "remove");
        }
    }
}
