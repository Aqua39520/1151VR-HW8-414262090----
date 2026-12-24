using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Skybound.Editor
{
    public static class SkyboundBuilder
    {
        const string Root = "Assets/Skybound/";
        const string Output = Root + "Generated/";
        const string Label = "SkyboundPhase1";
        const string Game = Output + "Scenes/GameScene.unity";
        const string Clear = Output + "Scenes/ClearScene.unity";
        const string Controller = Output + "Animation/Cat.controller";
        const string Idle = Output + "Animation/Idle.anim";
        const string Walk = Output + "Animation/Walk.anim";
        const string Player = Output + "Prefabs/Player.prefab";
        const string Cloud = Output + "Prefabs/Cloud.prefab";
        const string Flag = Output + "Prefabs/GoalFlag.prefab";

        [MenuItem("Tools/Skybound/Build Phase 1")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode ||
                !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            foreach (string path in new[] { Game, Clear, Controller, Idle, Walk, Player, Cloud, Flag })
            {
                if (!File.Exists(path)) continue;
                var asset = AssetDatabase.LoadMainAssetAtPath(path);
                if (!asset || !AssetDatabase.GetLabels(asset).Contains(Label))
                    throw new InvalidOperationException("保留未標記的資產 " + path);
            }
            foreach (string folder in new[] { "Animation", "Prefabs", "Scenes" })
                Directory.CreateDirectory(Output + folder);
            AssetDatabase.Refresh();

            foreach (string name in new[] { "cat_idle", "cat_walk1", "cat_walk2", "cat_walk3",
                                             "cloud", "flag", "sky", "clear_title", "replay" })
                ImportSprite(name);

            var controller = BuildAnimation();
            var level = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var player = CreatePlayer(controller);
            var cloud = CreateCloud();
            var flag = CreateFlag();

            // 相鄰雲頂高差 2.1，起跳速度 13，留出落地修正空間。
            float[] xs = { 0, 2.9f, 0, -2.9f, 0, 2.9f, 0 };
            for (int i = 0; i < xs.Length; i++)
                Place(cloud, xs[i], i * 2.1f - .39f);
            var hero = Place(player, 0, .46f);
            Place(flag, .38f, (xs.Length - 1) * 2.1f + .96f);
            var camera = CreateCamera();
            camera.transform.position = new Vector3(0, 2.46f, -10);
            camera.AddComponent<CameraFollow>().target = hero.transform;
            CreateTitle();
            Save(level, Game);

            var result = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateCamera();
            CreateUI();
            Save(result, Clear);

            var rest = EditorBuildSettings.scenes.Where(s => s.path != Game && s.path != Clear);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Game, true),
                new EditorBuildSettingsScene(Clear, true) }.Concat(rest).ToArray();
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(Game);
            Debug.Log("SKYBOUND Phase 1 built");
        }

        static void Mark(string path)
        {
            var obj = AssetDatabase.LoadMainAssetAtPath(path);
            AssetDatabase.SetLabels(obj, AssetDatabase.GetLabels(obj).Append(Label).Distinct().ToArray());
        }

        static void Save(Scene scene, string path)
        {
            if (!EditorSceneManager.SaveScene(scene, path)) throw new IOException(path);
            Mark(path);
        }

        static string Art(string name) => Root + "Art/" + name + ".png";

        internal static void ImportSprite(string name)
        {
            var importer = AssetImporter.GetAtPath(Art(name)) as TextureImporter;
            if (!importer) throw new FileNotFoundException(Art(name));
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = name.StartsWith("cat_") ? 210 : name == "cloud" ? 220 : 200;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = 4096;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }

        internal static Sprite ArtSprite(string name)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Art(name));
            if (!sprite) throw new InvalidOperationException(Art(name));
            return sprite;
        }

        static AnimationClip Clip(string path, params string[] names)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (!clip)
            {
                clip = new AnimationClip();
                AssetDatabase.CreateAsset(clip, path);
                Mark(path);
            }
            clip.frameRate = 9;
            var binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
            var keys = names.Select((n, i) => new ObjectReferenceKeyframe
                { time = i / clip.frameRate, value = ArtSprite(n) }).ToArray();
            AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            EditorUtility.SetDirty(clip);
            return clip;
        }

        static AnimatorController BuildAnimation()
        {
            var idleClip = Clip(Idle, "cat_idle");
            var walkClip = Clip(Walk, "cat_walk1", "cat_walk2", "cat_walk3", "cat_walk2");
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(Controller);
            if (!controller)
            {
                controller = AnimatorController.CreateAnimatorControllerAtPath(Controller);
                Mark(Controller);
            }
            if (!controller.parameters.Any(p => p.name == "Walking"))
                controller.AddParameter("Walking", AnimatorControllerParameterType.Bool);
            var machine = controller.layers[0].stateMachine;
            foreach (var child in machine.states) machine.RemoveState(child.state);
            var idle = machine.AddState("Idle", new Vector3(280, 60));
            var walk = machine.AddState("Walk", new Vector3(540, 60));
            machine.defaultState = idle;
            idle.motion = idleClip;
            walk.motion = walkClip;
            Connect(idle, walk, AnimatorConditionMode.If);
            Connect(walk, idle, AnimatorConditionMode.IfNot);
            EditorUtility.SetDirty(controller);
            return controller;
        }

        static void Connect(AnimatorState from, AnimatorState to, AnimatorConditionMode mode)
        {
            var transition = from.AddTransition(to);
            transition.hasExitTime = false;
            transition.duration = 0;
            transition.AddCondition(mode, 0, "Walking");
        }

        static GameObject SpriteObject(string name, string art, int order)
        {
            var obj = new GameObject(name);
            var renderer = obj.AddComponent<SpriteRenderer>();
            renderer.sprite = ArtSprite(art);
            renderer.sortingOrder = order;
            renderer.sharedMaterial = AssetDatabase.GetBuiltinExtraResource<Material>("Sprites-Default.mat");
            return obj;
        }

        static GameObject Prefab(GameObject source, string path)
        {
            var prefab = PrefabUtility.SaveAsPrefabAsset(source, path);
            if (!prefab) throw new IOException(path);
            Mark(path);
            Object.DestroyImmediate(source);
            return prefab;
        }

        static GameObject Place(GameObject prefab, float x, float y)
        {
            var obj = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            obj.transform.position = new Vector3(x, y, 0);
            PrefabUtility.RecordPrefabInstancePropertyModifications(obj.transform);
            return obj;
        }

        static GameObject CreatePlayer(AnimatorController controller)
        {
            var obj = new GameObject("Player");
            var visual = SpriteObject("Cat", "cat_idle", 5);
            visual.transform.SetParent(obj.transform, false);
            visual.transform.localPosition = new Vector3(-.09f, .13f);
            visual.AddComponent<Animator>().runtimeAnimatorController = controller;
            var body = obj.AddComponent<Rigidbody2D>();
            body.gravityScale = 3;
            body.freezeRotation = true;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            obj.AddComponent<CircleCollider2D>().radius = .42f;
            obj.AddComponent<PlayerController>();
            AddSound(obj, "Jump", false);
            return Prefab(obj, Player);
        }

        static GameObject CreateCloud()
        {
            var obj = SpriteObject("Cloud", "cloud", 0);
            obj.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Static;
            var box = obj.AddComponent<BoxCollider2D>();
            box.size = new Vector2(2.55f, .44f);
            box.offset = new Vector2(0, .17f);
            return Prefab(obj, Cloud);
        }

        static GameObject CreateFlag()
        {
            var obj = SpriteObject("GoalFlag", "flag", 2);
            var box = obj.AddComponent<BoxCollider2D>();
            box.size = new Vector2(1.05f, 1.88f);
            box.offset = Vector2.zero;
            box.isTrigger = true;
            obj.AddComponent<GoalFlag>();
            return Prefab(obj, Flag);
        }

        static GameObject CreateCamera()
        {
            var obj = new GameObject("Main Camera") { tag = "MainCamera" };
            var view = obj.AddComponent<Camera>();
            view.orthographic = true;
            view.orthographicSize = 5.5f;
            view.clearFlags = CameraClearFlags.SolidColor;
            obj.transform.position = new Vector3(0, 0, -10);
            obj.AddComponent<AudioListener>();
            var sky = SpriteObject("Sky", "sky", -100);
            sky.transform.SetParent(obj.transform, false);
            sky.transform.localPosition = Vector3.forward * 15;
            sky.transform.localScale = new Vector3(1.84f, 1.84f, 1);
            obj.AddComponent<SkyBackdrop>().sky = sky.GetComponent<SpriteRenderer>();
            return obj;
        }

        internal static void AddSound(GameObject obj, string name, bool playOnAwake)
        {
            string path = Root + "Audio/" + name + ".wav";
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (!clip) throw new FileNotFoundException(path);
            var source = obj.AddComponent<AudioSource>();
            source.clip = clip;
            source.playOnAwake = playOnAwake;
            source.volume = playOnAwake ? .85f : .65f;
        }

        static GameObject ScreenCanvas(string name)
        {
            var ui = new GameObject(name, typeof(Canvas), typeof(CanvasScaler));
            ui.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = ui.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 900);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            return ui;
        }

        static Text Caption(GameObject ui, string value, int size, float y)
        {
            var label = new GameObject(value, typeof(Text)).GetComponent<Text>();
            label.rectTransform.SetParent(ui.transform, false);
            label.rectTransform.sizeDelta = new Vector2(900, size * 1.6f);
            label.rectTransform.anchoredPosition = new Vector2(0, y);
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = size;
            label.alignment = TextAnchor.MiddleCenter;
            label.raycastTarget = false;
            label.text = value;
            return label;
        }

        internal static void CreateTitle()
        {
            var title = Caption(ScreenCanvas("HUD"), "SKYBOUND", 34, 0);
            title.fontStyle = FontStyle.Bold;
            title.alignment = TextAnchor.UpperLeft;
            var rect = title.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
            rect.sizeDelta = new Vector2(260, 56);
            rect.anchoredPosition = new Vector2(32, -24);
        }

        internal static void CreateUI()
        {
            var ui = ScreenCanvas("Clear Screen");
            ui.AddComponent<ClearScreen>();
            AddSound(ui, "Clear", true);
            CreateClearPictures(ui);
        }

        internal static void CreateClearPictures(GameObject ui)
        {
            Picture(ui, "Shade", null, 0, new Vector2(1, 1));
            Picture(ui, "Title", "clear_title", 144, new Vector2(1200, 280));
            Picture(ui, "Cat", "cat_idle", -116, new Vector2(240, 192));
            Picture(ui, "Replay", "replay", -305, new Vector2(800, 100));
        }

        static void Picture(GameObject ui, string name, string art, float y, Vector2 size)
        {
            var image = new GameObject(name, typeof(Image)).GetComponent<Image>();
            var rect = image.rectTransform;
            rect.SetParent(ui.transform, false);
            if (art == null)
            {
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.sizeDelta = Vector2.zero;
                image.color = new Color(.025f, .035f, .15f, .46f);
                return;
            }
            image.sprite = ArtSprite(art);
            rect.sizeDelta = size;
            rect.anchoredPosition = new Vector2(0, y);
        }
    }
}
