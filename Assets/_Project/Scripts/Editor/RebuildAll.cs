#if UNITY_EDITOR
using UnityEditor;

namespace ARLaserTag.Editor
{
    /// <summary>Dựng lại mọi thứ sinh bằng code theo đúng thứ tự phụ thuộc.</summary>
    public static class RebuildAll
    {
        [MenuItem("AR Laser Tag/Dựng lại tất cả")]
        public static void Run()
        {
            ProjectConfigurator.ConfigureAll();
            WeaponArtBuilder.Rebuild();
            ArenaArtBuilder.Rebuild();
            TargetArtBuilder.Rebuild();
            SmokeTestSceneBuilder.Build();
        }
    }
}
#endif
