#if UNITY_EDITOR
using System;
using System.IO;
using ARLaserTag.Weapons;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace ARLaserTag.Editor
{
    /// <summary>
    /// Ghép mô hình, vật liệu, hiệu ứng và âm thanh thành prefab. Prefab được dựng lại mỗi lần chạy;
    /// file thông số (WeaponPresentation, WeaponSounds) đã có thì giữ nguyên.
    /// </summary>
    public static class WeaponArtBuilder
    {
        private const string k_ModelDir = "Assets/_Project/Models";
        private const string k_MaterialDir = "Assets/_Project/Art/Weapons";
        private const string k_EffectDir = "Assets/_Project/Art/Effects";
        private const string k_AudioDir = "Assets/_Project/Audio/Weapons";
        private const string k_WeaponPrefabDir = "Assets/_Project/Prefabs/Weapons";
        private const string k_TargetPrefabDir = "Assets/_Project/Prefabs/Targets";
        private const string k_EffectsPrefabPath = "Assets/_Project/Prefabs/ShotEffects.prefab";
        private const string k_PresentationDir = "Assets/_Project/ScriptableObjects/Weapons";
        private const string k_SoundsPath = "Assets/_Project/ScriptableObjects/WeaponSounds.asset";
        private const int k_BeamPool = 16;

        /// <summary>Vật liệu chung của mọi mô hình.</summary>
        public static Material ModelMaterial => GetOrCreateMaterial($"{k_MaterialDir}/NeonModel.mat", "ARLaserTag/Neon Model");

        [MenuItem("AR Laser Tag/Dựng lại asset súng")]
        public static void Rebuild()
        {
            ConfigureModels();
            ConfigureAudio();
            ConfigureSprites();
            BuildWeapons();
            BuildEnemyPrefab("Drone");
            BuildEnemyPrefab("Boss");
            BuildEffectsPrefab();
            GetOrCreateSounds();
            AssetDatabase.SaveAssets();
            Debug.Log("[ARLT] Đã dựng asset súng.");
        }

        public static ShotEffects EffectsPrefab => AssetDatabase.LoadAssetAtPath<ShotEffects>(k_EffectsPrefabPath);

        /// <summary>Đặt một mô hình đích làm con của <paramref name="parent"/>.</summary>
        public static Transform PlaceModel(string model, string objectName, Transform parent)
        {
            ConfigureModel($"{k_ModelDir}/Targets/{model}.fbx");
            GameObject instance = InstantiateModel($"Targets/{model}");
            instance.name = objectName;
            instance.transform.SetParent(parent, false);
            return instance.transform;
        }

        // ── Nhập file ────────────────────────────────────────────────────────

        private static void ConfigureModels()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { k_ModelDir }))
                ConfigureModel(AssetDatabase.GUIDToAssetPath(guid));
        }

        private static void ConfigureModel(string path)
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            if (importer.materialImportMode == ModelImporterMaterialImportMode.None) return;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.animationType = ModelImporterAnimationType.None;
            importer.importAnimation = false;
            importer.importBlendShapes = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importTangents = ModelImporterTangents.None;
            importer.isReadable = false;
            importer.SaveAndReimport();
        }

        private static void ConfigureAudio()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { k_AudioDir }))
            {
                var importer = (AudioImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid));
                AudioImporterSampleSettings settings = importer.defaultSampleSettings;
                if (settings.compressionFormat == AudioCompressionFormat.ADPCM) continue;
                // Âm rất ngắn: giải nén sẵn để phát ngay khi bấm bắn.
                settings.compressionFormat = AudioCompressionFormat.ADPCM;
                settings.loadType = AudioClipLoadType.DecompressOnLoad;
                importer.defaultSampleSettings = settings;
                importer.SaveAndReimport();
            }
        }

        private static void ConfigureSprites()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { k_EffectDir }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                // Ảnh của Kenney vẽ trắng trên nền đen, không có kênh alpha; ảnh tia tự tạo thì có.
                TextureImporterAlphaSource alpha = path.EndsWith("T_FX_Beam.png")
                    ? TextureImporterAlphaSource.FromInput
                    : TextureImporterAlphaSource.FromGrayScale;
                if (importer.maxTextureSize == 256 && importer.alphaSource == alpha) continue;
                importer.alphaSource = alpha;
                importer.maxTextureSize = 256;
                importer.alphaIsTransparency = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.SaveAndReimport();
            }
        }

        // ── Súng ─────────────────────────────────────────────────────────────

        private static void BuildWeapons()
        {
            // Đọc danh sách trước để file thông số bắn chắc chắn đã có.
            WeaponAssetBuilder.GetOrCreateSettings();
            Build("LaserPistol", new Vector3(0.105f, -0.165f, 0.36f), 0.018f, 5f, 0.14f, 0.11f,
                Part("Slide", back: 0.02f));
            Build("LaserRifle", new Vector3(0.105f, -0.165f, 0.34f), 0.012f, 1.2f, 0.09f, 0.12f,
                Part("Bolt", back: 0.025f));
            Build("PlasmaGun", new Vector3(0.12f, -0.2f, 0.36f), 0.025f, 3f, 0.22f, 0.18f,
                Part("Core", spin: 220f));
            Build("EnergyCannon", new Vector3(0.14f, -0.2f, 0.36f), 0.06f, 7f, 0.5f, 0.35f,
                Part("Ring1", back: 0.03f), Part("Ring2", back: 0.045f), Part("Ring3", back: 0.06f));
            Build("LaserSniper", new Vector3(0.105f, -0.165f, 0.32f), 0.045f, 5f, 0.35f, 0.2f,
                Part("Bolt", back: 0.05f));
            Build("DualLasers", new Vector3(0f, -0.165f, 0.4f), 0.008f, 1f, 0.09f, 0.1f,
                Part("Slide_R", back: 0.02f), Part("Slide_L", back: 0.02f, left: true));
        }

        private static WeaponPresentation.MovingPart Part(string name, float back = 0f, float spin = 0f, bool left = false) =>
            new WeaponPresentation.MovingPart
            {
                Name = name,
                RecoilOffset = Vector3.back * back,
                SpinPerSecond = Vector3.forward * spin,
                FollowsLeftMuzzle = left,
            };

        private static void Build(
            string file, Vector3 hold, float kickMeters, float kickDegrees, float kickSeconds, float flash,
            params WeaponPresentation.MovingPart[] parts)
        {
            WeaponView view = BuildViewPrefab(file);
            var weapon = AssetDatabase.LoadAssetAtPath<WeaponDefinition>($"{k_PresentationDir}/{file}.asset");
            string path = $"{k_PresentationDir}/{file}_Presentation.asset";
            var look = AssetDatabase.LoadAssetAtPath<WeaponPresentation>(path);
            if (look == null)
            {
                look = ArenaArtBuilder.GetOrCreateScriptableObject<WeaponPresentation>(path);
                var so = new SerializedObject(look);
                so.FindProperty("_holdPosition").vector3Value = hold;
                so.FindProperty("_kickMeters").floatValue = kickMeters;
                so.FindProperty("_kickDegrees").floatValue = kickDegrees;
                so.FindProperty("_kickSeconds").floatValue = kickSeconds;
                so.FindProperty("_flashMeters").floatValue = flash;
                SetSound(so, "_fire", $"SFX_Fire_{file}", 0.85f);
                if (weapon.FireMode == WeaponFireMode.Projectile)
                    SetSound(so, "_blast", file == "EnergyCannon" ? "SFX_Blast_Cannon" : "SFX_Blast_Plasma", 1f);

                SerializedProperty list = so.FindProperty("_movingParts");
                list.arraySize = parts.Length;
                for (int i = 0; i < parts.Length; i++)
                {
                    SerializedProperty item = list.GetArrayElementAtIndex(i);
                    item.FindPropertyRelative("Name").stringValue = parts[i].Name;
                    item.FindPropertyRelative("RecoilOffset").vector3Value = parts[i].RecoilOffset;
                    item.FindPropertyRelative("SpinPerSecond").vector3Value = parts[i].SpinPerSecond;
                    item.FindPropertyRelative("FollowsLeftMuzzle").boolValue = parts[i].FollowsLeftMuzzle;
                }
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            SetReference(look, "_viewPrefab", view);
            SetReference(weapon, "_presentation", look);
        }

        private static WeaponView BuildViewPrefab(string file)
        {
            GameObject root = InstantiateModel($"Weapons/SM_Weapon_{file}");
            try
            {
                Transform right = root.transform.Find("Socket_Muzzle_R");
                Transform muzzle = right != null ? right : root.transform.Find("Socket_Muzzle");
                if (muzzle == null) throw new InvalidOperationException($"[ARLT] {file} không có điểm đầu nòng.");

                var so = new SerializedObject(root.AddComponent<WeaponView>());
                so.FindProperty("_muzzle").objectReferenceValue = muzzle;
                so.FindProperty("_leftMuzzle").objectReferenceValue = root.transform.Find("Socket_Muzzle_L");
                Transform magazine = root.transform.Find("Magazine");
                SetArray(so.FindProperty("_magazines"), magazine != null
                    ? new UnityEngine.Object[] { magazine }
                    : new UnityEngine.Object[] { root.transform.Find("Magazine_R"), root.transform.Find("Magazine_L") });
                SetArray(so.FindProperty("_renderers"), root.GetComponentsInChildren<Renderer>());
                so.ApplyModifiedPropertiesWithoutUndo();
                return SavePrefab(root, k_WeaponPrefabDir, file).GetComponent<WeaponView>();
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        // Chỉ có hình; luật chơi của drone và boss thuộc M7.
        private static void BuildEnemyPrefab(string file)
        {
            GameObject root = InstantiateModel($"Targets/SM_Target_{file}");
            try
            {
                SavePrefab(root, k_TargetPrefabDir, file);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static GameObject InstantiateModel(string model)
        {
            string path = $"{k_ModelDir}/{model}.fbx";
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null) throw new FileNotFoundException("[ARLT] Thiếu mô hình, hãy chạy Tools/blender/build_models.py.", path);

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(asset);
            foreach (Renderer part in instance.GetComponentsInChildren<Renderer>())
            {
                part.sharedMaterial = ModelMaterial;
                DisableSceneLighting(part);
            }
            return instance;
        }

        private static void DisableSceneLighting(Renderer target)
        {
            target.shadowCastingMode = ShadowCastingMode.Off;
            target.receiveShadows = false;
            target.lightProbeUsage = LightProbeUsage.Off;
            target.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        // ── Âm thanh ─────────────────────────────────────────────────────────

        public static WeaponSounds GetOrCreateSounds()
        {
            var existing = AssetDatabase.LoadAssetAtPath<WeaponSounds>(k_SoundsPath);
            if (existing != null) return existing;

            var sounds = ArenaArtBuilder.GetOrCreateScriptableObject<WeaponSounds>(k_SoundsPath);
            var so = new SerializedObject(sounds);
            SetSound(so, "_switch", "SFX_Switch", 0.7f);
            SetSound(so, "_reloadStart", "SFX_ReloadStart", 0.8f);
            SetSound(so, "_reloadEnd", "SFX_ReloadEnd", 0.8f);
            SetSound(so, "_impact", "SFX_Impact", 0.7f);
            SetSound(so, "_targetHit", "SFX_TargetHit", 0.8f);
            SetSound(so, "_targetBreak", "SFX_TargetBreak", 1f);
            so.ApplyModifiedPropertiesWithoutUndo();
            return sounds;
        }

        private static void SetSound(SerializedObject so, string property, string clip, float volume)
        {
            var asset = AssetDatabase.LoadAssetAtPath<AudioClip>($"{k_AudioDir}/{clip}.wav");
            if (asset == null) throw new FileNotFoundException("[ARLT] Thiếu âm thanh, hãy chạy Tools/prepare_sfx.py.", clip);
            so.FindProperty(property).FindPropertyRelative("_clip").objectReferenceValue = asset;
            so.FindProperty(property).FindPropertyRelative("_volume").floatValue = volume;
        }

        /// <summary>Tạo bộ nguồn phát cho súng.</summary>
        public static WeaponAudio AddAudio(GameObject owner)
        {
            var so = new SerializedObject(owner.AddComponent<WeaponAudio>());
            so.FindProperty("_sounds").objectReferenceValue = GetOrCreateSounds();
            SetArray(so.FindProperty("_near"), CreateSources(owner.transform, "Near Voice", 8, 0f));
            SetArray(so.FindProperty("_placed"), CreateSources(owner.transform, "Placed Voice", 8, 1f));
            so.ApplyModifiedPropertiesWithoutUndo();
            return owner.GetComponent<WeaponAudio>();
        }

        private static AudioSource[] CreateSources(Transform parent, string objectName, int count, float spatialBlend)
        {
            var sources = new AudioSource[count];
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject(objectName);
                go.transform.SetParent(parent, false);
                AudioSource source = sources[i] = go.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = spatialBlend;
                source.dopplerLevel = 0f;
                source.minDistance = 2f;
                source.maxDistance = 25f;
            }
            return sources;
        }

        // ── Hiệu ứng ─────────────────────────────────────────────────────────

        private static void BuildEffectsPrefab()
        {
            var root = new GameObject("ShotEffects");
            try
            {
                var so = new SerializedObject(root.AddComponent<ShotEffects>());
                so.FindProperty("_settings").objectReferenceValue = WeaponAssetBuilder.GetOrCreateSettings();

                var beams = new UnityEngine.Object[k_BeamPool];
                for (int i = 0; i < k_BeamPool; i++) beams[i] = CreateBeam(root.transform);
                SetArray(so.FindProperty("_beams"), beams);

                // Tổng số hạt tối đa: 24 + 80 + 12 + 12 + 144 + 16 = 288, dưới ngân sách 300 của M0.
                so.FindProperty("_flash").objectReferenceValue = CreateParticles(root.transform, "Flash", 24, 0.09f, 0.7f, 1.2f, true);
                so.FindProperty("_glow").objectReferenceValue = CreateParticles(root.transform, "Glow", 80, 0.22f, 1f, 0.5f, false);
                so.FindProperty("_ring").objectReferenceValue = CreateParticles(root.transform, "Ring", 12, 0.35f, 0.25f, 1.3f, false);
                so.FindProperty("_electric").objectReferenceValue = CreateParticles(root.transform, "Electric", 12, 0.22f, 0.7f, 1.2f, true);
                so.FindProperty("_sparks").objectReferenceValue = CreateSparks(root.transform);
                so.FindProperty("_projectiles").objectReferenceValue = CreateParticles(root.transform, "Projectiles", 16, 1f, 1f, 1f, false, "Glow");
                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, k_EffectsPrefabPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static LineRenderer CreateBeam(Transform parent)
        {
            var go = new GameObject("Beam");
            go.transform.SetParent(parent, false);
            var beam = go.AddComponent<LineRenderer>();
            beam.positionCount = 2;
            beam.useWorldSpace = true;
            beam.alignment = LineAlignment.View;
            beam.textureMode = LineTextureMode.Stretch;
            beam.sharedMaterial = EffectMaterial("Beam");
            DisableSceneLighting(beam);
            beam.enabled = false;
            return beam;
        }

        /// <summary>Hệ hạt không tự phát; code phát từng hạt với vị trí, cỡ và màu riêng.</summary>
        private static ParticleSystem CreateParticles(
            Transform parent, string objectName, int max, float lifetime, float startScale, float endScale,
            bool randomRotation, string sprite = null)
        {
            var go = new GameObject(objectName);
            go.transform.SetParent(parent, false);
            var system = go.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = system.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = max;
            main.startLifetime = lifetime;
            main.startSpeed = 0f;
            if (randomRotation) main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            ParticleSystem.EmissionModule emission = system.emission;
            emission.enabled = false;
            ParticleSystem.ShapeModule shape = system.shape;
            shape.enabled = false;

            if (!Mathf.Approximately(startScale, endScale))
            {
                ParticleSystem.SizeOverLifetimeModule size = system.sizeOverLifetime;
                size.enabled = true;
                size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                    new Keyframe(0f, startScale, 0f, (endScale - startScale) * 2f), new Keyframe(1f, endScale, 0f, 0f)));
            }
            if (objectName != "Projectiles")
            {
                ParticleSystem.ColorOverLifetimeModule color = system.colorOverLifetime;
                color.enabled = true;
                var gradient = new Gradient();
                gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f) },
                    new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.6f, 0.4f), new GradientAlphaKey(0f, 1f) });
                color.color = gradient;
            }

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = EffectMaterial(sprite ?? objectName);
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.maxParticleSize = 4f;
            DisableSceneLighting(renderer);
            return system;
        }

        private static ParticleSystem CreateSparks(Transform parent)
        {
            ParticleSystem system = CreateParticles(parent, "Sparks", 144, 0.4f, 1f, 0.3f, false, "Glow");
            ParticleSystem.MainModule main = system.main;
            main.gravityModifier = 0.35f;
            var renderer = system.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.velocityScale = 0.05f;
            renderer.lengthScale = 1.5f;
            return system;
        }

        private static Material EffectMaterial(string sprite)
        {
            Material material = GetOrCreateMaterial($"{k_EffectDir}/FX_{sprite}.mat", "ARLaserTag/Neon Glow");
            if (material.GetTexture("_BaseMap") == null)
                material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{k_EffectDir}/T_FX_{sprite}.png"));
            return material;
        }

        // ── Tiện ích ─────────────────────────────────────────────────────────

        private static Material GetOrCreateMaterial(string path, string shaderName)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;

            ArenaArtBuilder.EnsureFolder(Path.GetDirectoryName(path)!.Replace('\\', '/'));
            Shader shader = Shader.Find(shaderName);
            if (shader == null) throw new InvalidOperationException($"[ARLT] Không thấy shader {shaderName}.");
            var material = new Material(shader);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static GameObject SavePrefab(GameObject root, string folder, string file)
        {
            ArenaArtBuilder.EnsureFolder(folder);
            return PrefabUtility.SaveAsPrefabAsset(root, $"{folder}/{file}.prefab");
        }

        private static void SetReference(UnityEngine.Object target, string property, UnityEngine.Object value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(property).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetArray(SerializedProperty list, UnityEngine.Object[] values)
        {
            list.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }
    }
}
#endif
