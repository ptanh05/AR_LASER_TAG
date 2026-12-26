using System.IO;
using System.Xml;
using UnityEditor.Android;

namespace ARLaserTag.Editor
{
    /// <summary>
    /// Khai báo các quyền mạng. INTERNET để mở cổng khi chơi qua Wi-Fi và gọi bảng xếp hạng, quyền còn lại để nghe lời rao phòng.
    /// Ghi rõ ở đây vì Unity chỉ tự thêm INTERNET khi đoán rằng game có dùng mạng.
    /// Khi nâng targetSdk lên 37 phải xin thêm ACCESS_LOCAL_NETWORK lúc chạy.
    /// </summary>
    sealed class NetworkManifest : IPostGenerateGradleAndroidProject
    {
        const string k_Android = "http://schemas.android.com/apk/res/android";

        static readonly string[] s_Permissions =
        {
            "android.permission.INTERNET",
            "android.permission.CHANGE_WIFI_MULTICAST_STATE",
        };

        // Chạy sau ARCore (thứ tự 2) để sửa manifest cuối cùng
        public int callbackOrder => 100;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            string file = Path.Combine(path, "src/main/AndroidManifest.xml");
            var document = new XmlDocument();
            document.Load(file);
            foreach (string permission in s_Permissions) Add(document, permission);
            document.Save(file);
        }

        static void Add(XmlDocument document, string permission)
        {
            foreach (XmlElement element in document.GetElementsByTagName("uses-permission"))
                if (element.GetAttribute("name", k_Android) == permission)
                    return;

            XmlElement added = document.CreateElement("uses-permission");
            added.SetAttribute("name", k_Android, permission);
            document.DocumentElement.AppendChild(added);
        }
    }
}
