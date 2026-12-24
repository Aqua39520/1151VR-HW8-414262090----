using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Skybound.Editor
{
    public static class SkyboundPhase2
    {
        const string Root = "Assets/Skybound/Generated/";
        const string Game = Root + "Scenes/GameScene.unity";
        const string Original = Root + "Prefabs/Cloud.prefab";
        const string Folder = Root + "Clouds/";
        const string Label = "SkyboundPhase2";
        static readonly string[] Types = { "Normal", "Vanishing", "Moving", "Bounce", "Ice", "Thunder" };
        static readonly string[] Tints = { "FFFFFF", "FFDD92", "80C5FF", "65E6CC", "C1F3FF", "534581" };
        static string PathFor(string type) => Folder + type + "Cloud.prefab";

        static void Guard(string path, string label = Label)
        {
            if (!File.Exists(path)) return;
            var asset = AssetDatabase.LoadMainAssetAtPath(path);
            if (!asset || !AssetDatabase.GetLabels(asset).Contains(label))
                throw new InvalidOperationException("保留未標記的資產 " + path);
        }

        static void Mark(string path)
        {
            var asset = AssetDatabase.LoadMainAssetAtPath(path);
            if (!asset) throw new IOException(path);
            AssetDatabase.SetLabels(asset,AssetDatabase.GetLabels(asset).Append(Label).Distinct().ToArray());
        }

        [MenuItem("Tools/Skybound/Build Phase 2")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode ||
                !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Guard(Game,"SkyboundPhase1");
            Guard(Original,"SkyboundPhase1");
            foreach (string type in Types) Guard(PathFor(type));
            foreach (string type in Types.Skip(1).Append("Star")) Guard(Folder+type+".png");
            Guard(Folder+"Ice.physicsMaterial2D");
            Guard(Folder+"Starlight.mat");

            var scene = EditorSceneManager.OpenScene(Game);
            var roots = scene.GetRootGameObjects();
            var flag = roots.Single(o=>o.GetComponent<GoalFlag>());
            var original = AssetDatabase.LoadAssetAtPath<GameObject>(Original);
            if (!original) throw new FileNotFoundException(Original);
            Directory.CreateDirectory(Folder);
            AssetDatabase.Refresh();
            var ice = Asset<PhysicsMaterial2D>("Ice.physicsMaterial2D",()=>new PhysicsMaterial2D("Ice"));
            ice.friction = 0;
            ice.bounciness = 0;
            EditorUtility.SetDirty(ice);
            var mat = Asset<Material>("Starlight.mat",()=>new Material(original.GetComponent<SpriteRenderer>().sharedMaterial));
            mat.mainTexture = Symbol("Star").texture;
            EditorUtility.SetDirty(mat);

            var prefabs = new GameObject[Types.Length];
            for (int i=0;i<Types.Length;i++)
            {
                var obj = Object.Instantiate(original);
                try
                {
                    string type = Types[i];
                    obj.name = type+"Cloud";
                    ColorUtility.TryParseHtmlString("#"+Tints[i],out var tint);
                    obj.GetComponent<SpriteRenderer>().color = tint;
                    if (i>0)
                    {
                        var icon = new GameObject(type+" Crest").AddComponent<SpriteRenderer>();
                        icon.transform.SetParent(obj.transform,false);
                        icon.transform.localPosition = new Vector3(0,.025f,0);
                        icon.sprite = Symbol(type);
                        icon.sharedMaterial = original.GetComponent<SpriteRenderer>().sharedMaterial;
                        icon.sortingOrder = 1;
                    }
                    switch (type)
                    {
                        case "Vanishing": obj.AddComponent<VanishingCloud>(); break;
                        case "Moving":
                            obj.GetComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
                            OneWay(obj);
                            obj.AddComponent<MovingCloud>();
                            Particles(obj,mat,tint,true);
                            break;
                        case "Bounce":
                            obj.AddComponent<BounceCloud>().sparks = Particles(obj,mat,tint);
                            break;
                        case "Ice":
                            obj.GetComponent<BoxCollider2D>().sharedMaterial = ice;
                            obj.AddComponent<IceCloud>();
                            break;
                        case "Thunder":
                            obj.AddComponent<ThunderCloud>().sparks = Particles(obj,mat,new Color(1,.87f,.51f));
                            break;
                    }
                    prefabs[i] = PrefabUtility.SaveAsPrefabAsset(obj,PathFor(type));
                    if (!prefabs[i]) throw new IOException(PathFor(type));
                    Mark(PathFor(type));
                }
                finally { Object.DestroyImmediate(obj); }
            }

            ClearRoute(roots);

            int index = 0;
            float top = 0;
            void Place(int kind, float x, bool passThrough = false)
            {
                var step = (GameObject)PrefabUtility.InstantiatePrefab(prefabs[kind],scene);
                step.name = $"Skybound Step {index++:00} {Types[kind]}";
                step.transform.position = new Vector3(x,top-.39f,0);
                if (passThrough)
                {
                    OneWay(step);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(step.GetComponent<BoxCollider2D>());
                }
                PrefabUtility.RecordPrefabInstancePropertyModifications(step);
                PrefabUtility.RecordPrefabInstancePropertyModifications(step.transform);
            }
            Place(0,0);
            for (int kind=1;kind<Types.Length;kind++)
            for (int side=1;side>=-1;side-=2)
            {
                top += 2.1f;
                Place(kind,side*2.9f);
                top += Types[kind]=="Bounce" ? 4.85f : 2.1f;
                Place(0,0,Types[kind]=="Bounce" || Types[kind]=="Moving");
            }
            flag.transform.position = new Vector3(.38f,top+.96f,0);
            PrefabUtility.RecordPrefabInstancePropertyModifications(flag.transform);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException(Game);
            AssetDatabase.SaveAssets();
            Debug.Log("SKYBOUND Phase 2 built");
        }

        internal static void ClearRoute(GameObject[] roots)
        {
            // 僅替換第一階段指定位置的原始平台，以及本工具命名的路線實例。
            float[] oldX = { 0,2.9f,0,-2.9f,0,2.9f,0 };
            foreach (var obj in roots)
            {
                if (obj.name == SkyboundPhase3.GroupName)
                {
                    SkyboundPhase3.RemoveLevel(obj);
                    continue;
                }
                string path = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(obj);
                bool old = path == Original && obj.name == "Cloud" &&
                    oldX.Select((x,i)=>new Vector3(x,i*2.1f-.39f,0)).Any(p=>Vector3.Distance(p,obj.transform.position)<.001f);
                if (old || (obj.name.StartsWith("Skybound Step ") && Types.Any(t=>PathFor(t)==path)))
                {
                    if ((obj.transform.childCount > 0 && old) || PrefabUtility.GetAddedGameObjects(obj).Count > 0 ||
                        PrefabUtility.GetAddedComponents(obj).Any(c=>!(c.instanceComponent is PlatformEffector2D)))
                        throw new InvalidOperationException("保留有額外物件或元件的平台 " + obj.name);
                    Object.DestroyImmediate(obj);
                }
            }
        }

        // 彈起或移動雲靠近時可從下方穿越接應平台，落下時仍由頂面支撐。
        internal static void OneWay(GameObject obj)
        {
            var effector = obj.AddComponent<PlatformEffector2D>();
            effector.useOneWay = true;
            effector.surfaceArc = 150;
            obj.GetComponent<BoxCollider2D>().usedByEffector = true;
        }

        static T Asset<T>(string name, Func<T> create) where T : Object
        {
            string path = Folder+name;
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset) return asset;
            asset = create();
            AssetDatabase.CreateAsset(asset,path);
            Mark(path);
            return asset;
        }

        static Sprite Symbol(string type)
        {
            string path = Folder+type+".png";
            if (!File.Exists(path))
            {
                var texture = CloudArt.Draw(type);
                File.WriteAllBytes(path,texture.EncodeToPNG());
                Object.DestroyImmediate(texture);
                AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 164;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
                Mark(path);
            }
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (!sprite) throw new IOException(path);
            return sprite;
        }

        static ParticleSystem Particles(GameObject obj, Material mat, Color tint, bool wind = false)
        {
            var child = new GameObject(wind ? "Wind" : "Sparks");
            child.transform.SetParent(obj.transform,false);
            child.transform.localPosition = new Vector3(0,wind ? -.17f : .32f,0);
            child.transform.localRotation = Quaternion.Euler(0,0,wind ? -90 : 0);
            var ps = child.AddComponent<ParticleSystem>();
            ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = wind;
            main.loop = wind;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.32f,.66f);
            main.startSpeed = 0;
            main.startSize3D = true;
            main.startSizeX = wind ? .8f : .28f;
            main.startSizeY = wind ? .07f : .2f;
            main.startColor = tint;
            main.maxParticles = 48;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = wind ? new Vector3(.32f,2.3f,.01f) : new Vector3(2.15f,.08f,.01f);
            var velocity = ps.velocityOverLifetime;
            velocity.enabled = true;
            velocity.x = new ParticleSystem.MinMaxCurve(-.3f,.3f);
            velocity.y = new ParticleSystem.MinMaxCurve(1.3f,3f);
            velocity.z = new ParticleSystem.MinMaxCurve(0,0);
            var emission = ps.emission;
            emission.enabled = wind;
            emission.rateOverTime = 18;
            var fade = ps.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
                new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(0,1)});
            fade.color = gradient;
            var renderer = child.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = mat;
            renderer.sortingOrder = 3;
            return ps;
        }
    }
}
