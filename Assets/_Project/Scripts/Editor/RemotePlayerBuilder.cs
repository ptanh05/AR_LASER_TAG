using System.Collections.Generic;
using ARLaserTag.Bootstrap;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace ARLaserTag.Editor
{
    /// <summary>Prefab hình người chơi khác, ghép từ các khối như phần còn lại của sân.</summary>
    internal static class RemotePlayerBuilder
    {
        private const string k_Folder = "Assets/_Project/Prefabs";
        private const string k_Path = k_Folder + "/RemotePlayer.prefab";

        internal static RemotePlayer Rebuild()
        {
            Material dark = ArenaArtBuilder.DarkMaterial, glow = ArenaArtBuilder.EdgeMaterial;
            var tinted = new List<Object>();
            var root = new GameObject("RemotePlayer");
            var body = root.AddComponent<CapsuleCollider>();

            Transform head = Group("Head");
            Block("Helmet", head, new Vector3(0f, 0f, 0f), new Vector3(0.22f, 0.24f, 0.26f), dark);
            Block("Visor", head, new Vector3(0f, 0.01f, 0.135f), new Vector3(0.19f, 0.075f, 0.02f), glow);
            Block("Crest", head, new Vector3(0f, 0.135f, -0.01f), new Vector3(0.035f, 0.04f, 0.2f), glow);

            Transform torso = Group("Torso");
            Block("Chest", torso, Vector3.zero, new Vector3(0.38f, 0.42f, 0.2f), dark);
            Block("Core", torso, new Vector3(0f, 0.05f, 0.105f), new Vector3(0.11f, 0.11f, 0.02f), glow);
            Block("StripeFront", torso, new Vector3(0f, -0.1f, 0.105f), new Vector3(0.3f, 0.03f, 0.015f), glow);
            Block("StripeBack", torso, new Vector3(0f, 0.05f, -0.105f), new Vector3(0.3f, 0.05f, 0.015f), glow);
            Block("ShoulderLeft", torso, new Vector3(-0.235f, 0.16f, 0f), new Vector3(0.09f, 0.08f, 0.18f), glow);
            Block("ShoulderRight", torso, new Vector3(0.235f, 0.16f, 0f), new Vector3(0.09f, 0.08f, 0.18f), glow);
            Block("Waist", torso, new Vector3(0f, -0.29f, 0f), new Vector3(0.28f, 0.14f, 0.16f), dark);

            Transform gun = Group("Gun");
            Block("GunBody", gun, Vector3.zero, new Vector3(0.05f, 0.075f, 0.24f), dark);
            Block("Barrel", gun, new Vector3(0f, 0.015f, 0.17f), new Vector3(0.022f, 0.022f, 0.12f), glow);

            Transform shield = Group("Shield");
            for (int i = 0; i < 4; i++)
            {
                float angle = (45f + i * 90f) * Mathf.Deg2Rad;
                Transform post = ArenaArtBuilder.CreateBlock($"Post{i}", shield, new Vector3(0.02f, 1.5f, 0.02f),
                    ArenaArtBuilder.PostMaterial);
                post.localPosition = new Vector3(Mathf.Sin(angle) * 0.36f, 0.75f, Mathf.Cos(angle) * 0.36f);
            }
            shield.gameObject.SetActive(false);

            Transform label = Group("Label");
            TextMeshPro playerName = Text("NameText", label, 1.4f, Vector3.zero);
            TextMeshPro lost = Text("LostText", label, 0.9f, new Vector3(0f, 0.13f, 0f));
            lost.text = UiKit.Texts.Get("versus.lost_position");
            lost.color = UiKit.FireColor;
            lost.gameObject.SetActive(false);

            UiKit.Wire(root.AddComponent<RemotePlayer>(),
                ("_collider", body), ("_head", head), ("_torso", torso), ("_gun", gun), ("_label", label),
                ("_nameText", playerName), ("_lostText", lost.gameObject), ("_shield", shield.gameObject), ("_tinted", tinted));

            ArenaArtBuilder.EnsureFolder(k_Folder);
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, k_Path);
            Object.DestroyImmediate(root);
            return prefab.GetComponent<RemotePlayer>();

            Transform Group(string name)
            {
                var group = new GameObject(name).transform;
                group.SetParent(root.transform, false);
                return group;
            }

            void Block(string name, Transform parent, Vector3 position, Vector3 scale, Material material)
            {
                Transform block = ArenaArtBuilder.CreateBlock(name, parent, scale, material);
                block.localPosition = position;
                if (material == glow) tinted.Add(block.GetComponent<Renderer>());
            }

            static TextMeshPro Text(string name, Transform parent, float size, Vector3 position)
            {
                var text = new GameObject(name).AddComponent<TextMeshPro>();
                text.transform.SetParent(parent, false);
                text.font = UiKit.BodyFont;
                text.fontSize = size;
                text.fontStyle = FontStyles.Bold;
                text.alignment = TextAlignmentOptions.Center;
                text.textWrappingMode = TextWrappingModes.NoWrap;
                text.rectTransform.sizeDelta = new Vector2(2f, 0.2f);
                text.transform.localPosition = position;
                return text;
            }
        }
    }
}
