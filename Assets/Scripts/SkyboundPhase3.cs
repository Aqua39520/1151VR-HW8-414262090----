using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Skybound.Editor
{
    public static class SkyboundPhase3
    {
        const string Root = "Assets/Skybound/Generated/";
        const string Game = Root + "Scenes/GameScene.unity";
        internal const string GroupName = "Skybound | Platforms";
        const int Checkpoint = 8;

        // 平台類型、水平位置、相對上一座的高度。先練基本跳躍，再接特殊雲。
        static readonly (string type, float x, float rise)[] Route =
        {
            ("Normal",     0,     0),
            ("Normal",     2.8f,  1.85f),
            ("Normal",     0,     1.95f),
            ("Moving",    -2.9f,  2),
            ("Normal",      .1f,  2),
            ("Vanishing",  3.1f,  2.05f),
            ("Normal",      .1f,  2.1f),
            ("Ice",       -2.95f, 2.1f),
            ("Normal",     0,     2.1f), // 檢查點
            ("Moving",     3.05f, 2.1f),
            ("Normal",     0,     2.15f),
            ("Bounce",    -3.1f,  2.15f),
            ("Normal",     0,     4.85f),
            ("Normal",     3.2f,  2.2f), // 等待雷電放電結束
            ("Thunder",    0,     2.2f),
            ("Normal",    -3.25f, 2.25f)
        };

        static string CloudPath(string type) => Root + "Clouds/" + type + "Cloud.prefab";

        [MenuItem("Tools/Skybound/Build Phase 3")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode ||
                !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var asset = AssetDatabase.LoadAssetAtPath<SceneAsset>(Game);
            if (!asset || !AssetDatabase.GetLabels(asset).Contains("SkyboundPhase1"))
                throw new InvalidOperationException("找不到原始 GameScene 生成標記。");

            var clouds = Route.Select(s => AssetDatabase.LoadAssetAtPath<GameObject>(CloudPath(s.type))).ToArray();
            if (clouds.Any(c => !c)) throw new InvalidOperationException("缺少第二階段雲朵 Prefab。");
            foreach (string name in new[] { "controls", "checkpoint", "saved" })
                SkyboundBuilder.ImportSprite(name);

            var scene = EditorSceneManager.OpenScene(Game);
            var roots = scene.GetRootGameObjects();
            var flag = roots.Single(o => o.GetComponent<GoalFlag>());
            SkyboundPhase2.ClearRoute(roots);
            var group = new GameObject(GroupName).transform;
            float top = 0;
            for (int i = 0; i < Route.Length; i++)
            {
                var (type, x, rise) = Route[i];
                top += rise;
                var obj = (GameObject)PrefabUtility.InstantiatePrefab(clouds[i], group);
                string label = i == 0 ? "Start" : i == Checkpoint ? "Checkpoint" :
                    i == Route.Length - 1 ? "Finish" : type;
                obj.name = $"{i+1:00}  {label}";
                var box = obj.GetComponent<BoxCollider2D>();
                obj.transform.position = new Vector3(x, top - box.offset.y - box.size.y / 2);
                if (i > 0 && (Route[i-1].type == "Bounce" || Route[i-1].type == "Moving"))
                {
                    SkyboundPhase2.OneWay(obj);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(box);
                }
                PrefabUtility.RecordPrefabInstancePropertyModifications(obj);
                PrefabUtility.RecordPrefabInstancePropertyModifications(obj.transform);
                if (i == 0) Sign(group, "controls", top - 1.7f, 1.25f);
                if (i == Checkpoint)
                {
                    var checkpoint = obj.AddComponent<CheckpointCloud>();
                    checkpoint.sign = Sign(group, "checkpoint", top - 1.24f, .94f);
                    checkpoint.savedSign = SkyboundBuilder.ArtSprite("saved");
                }
            }
            flag.transform.position = new Vector3(Route.Last().x + .38f, top + .96f);
            PrefabUtility.RecordPrefabInstancePropertyModifications(flag.transform);
            if (!EditorSceneManager.SaveScene(scene)) throw new System.IO.IOException(Game);
            Debug.Log("SKYBOUND Phase 3 built");
        }

        static SpriteRenderer Sign(Transform parent, string name, float y, float scale)
        {
            var sign = new GameObject("Sign - " + name).AddComponent<SpriteRenderer>();
            sign.transform.SetParent(parent, false);
            sign.transform.localPosition = Vector3.up * y;
            sign.transform.localScale = Vector3.one * scale;
            sign.sharedMaterial = AssetDatabase.GetBuiltinExtraResource<Material>("Sprites-Default.mat");
            sign.sprite = SkyboundBuilder.ArtSprite(name);
            sign.sortingOrder = 2;
            return sign;
        }

        // 第二、三階段共用清理入口，遇到自行新增的物件或元件就保留。
        internal static void RemoveLevel(GameObject group)
        {
            if (group.GetComponents<Component>().Length != 1 || !group.GetComponentInChildren<CheckpointCloud>(true))
                throw new InvalidOperationException("保留同名群組 " + group.name);
            foreach (Transform child in group.transform)
            {
                var obj = child.gameObject;
                if ((obj.name == "Sign - controls" || obj.name == "Sign - checkpoint") &&
                    child.childCount == 0 && obj.GetComponent<SpriteRenderer>() &&
                    obj.GetComponents<Component>().Length == 2) continue;
                string path = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(obj);
                if (!Route.Any(s => CloudPath(s.type) == path) ||
                    PrefabUtility.GetAddedGameObjects(obj).Count != 0 ||
                    PrefabUtility.GetAddedComponents(obj).Any(c =>
                        !(c.instanceComponent is CheckpointCloud || c.instanceComponent is PlatformEffector2D)))
                    throw new InvalidOperationException("保留額外內容 " + obj.name);
            }
            Object.DestroyImmediate(group);
        }
    }
}
