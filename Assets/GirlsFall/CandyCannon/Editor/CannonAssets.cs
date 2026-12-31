using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace GirlsFall.Cannon.Editor
{
    // 大砲のマテリアルとPrefabを作る。シーンには触れない。
    public static class CannonAssets
    {
        public const string Root = "Assets/GirlsFall/CandyCannon/";
        static readonly string[] Names = { "CN_Cream", "CN_Pink", "CN_DeepPink", "CN_White", "CN_Choco", "CN_Dark", "CN_Cherry", "CN_Gold", "CN_Cookie", "CN_Wafer", "CN_Mint" };
        static readonly Color[] Colors = { new Color(1f,.87f,.60f), new Color(.98f,.52f,.72f), new Color(.90f,.24f,.50f), new Color(1,.97f,.95f), new Color(.36f,.18f,.11f), new Color(.12f,.05f,.04f), new Color(.85f,.07f,.14f), new Color(1,.78f,.28f), new Color(.80f,.53f,.29f), new Color(.92f,.69f,.40f), new Color(.55f,.90f,.80f) };

        static T Save<T>(T value, string path) where T : Object
        {
            var old = AssetDatabase.LoadAssetAtPath<T>(path); if (!old) { AssetDatabase.CreateAsset(value, path); return value; }
            EditorUtility.CopySerialized(value, old); Object.DestroyImmediate(value); EditorUtility.SetDirty(old); return old;
        }
        public static Material Mat(string name) { return AssetDatabase.LoadAssetAtPath<Material>(Root + "Materials/" + name + ".mat"); }
        public static GameObject Model(string name) { return AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Models/" + name + ".fbx"); }
        public static Mesh MeshOf(string name) { return Model(name).GetComponentInChildren<MeshFilter>().sharedMesh; }

        public static void Materials()
        {
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            for (int i = 0; i < Names.Length; i++)
            {
                var m = new Material(lit) { name = Names[i], enableInstancing = true }; m.SetColor("_BaseColor", Colors[i]);
                m.SetFloat("_Smoothness", Names[i] == "CN_Cookie" || Names[i] == "CN_Wafer" ? .15f : .55f); m.SetFloat("_Metallic", 0f); Save(m, Root + "Materials/" + Names[i] + ".mat");
            }
            foreach (var n in new[] { "CannonSpark", "CannonLine" })
            {
                var m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")) { name = n, enableInstancing = true }; m.SetColor("_BaseColor", Color.white); Save(m, Root + "Materials/" + n + ".mat");
            }
            foreach (var path in Directory.GetFiles(Root + "Models", "*.fbx"))
            {
                var im = (ModelImporter)AssetImporter.GetAtPath(path.Replace('\\', '/')); im.importAnimation = false; im.animationType = ModelImporterAnimationType.None; im.importCameras = im.importLights = false; im.isReadable = true;
                foreach (var n in Names) im.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), n), Mat(n)); im.SaveAndReimport();
            }
        }
        public static GameObject Place(string model, Transform parent, Vector3 local)
        {
            var g = (GameObject)PrefabUtility.InstantiatePrefab(Model(model)); g.transform.SetParent(parent, false); g.transform.localPosition = local; return g;
        }
        static ParticleSystem Particles(string name, Transform parent, bool loop, int burst, float rate, float speed, float life, float size, float angle, float gravity, Mesh mesh, bool world)
        {
            var g = new GameObject(name); g.transform.SetParent(parent, false); var p = g.AddComponent<ParticleSystem>(); p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = p.main; main.loop = loop; main.playOnAwake = false; main.duration = 1f; main.startLifetime = new ParticleSystem.MinMaxCurve(life * .6f, life); main.startSpeed = new ParticleSystem.MinMaxCurve(speed * .4f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(size * .5f, size); main.gravityModifier = gravity; main.maxParticles = 160; main.startRotation3D = true;
            main.startRotationX = main.startRotationY = main.startRotationZ = new ParticleSystem.MinMaxCurve(0f, 6.28f); main.simulationSpace = world ? ParticleSystemSimulationSpace.World : ParticleSystemSimulationSpace.Local;
            var gradient = new Gradient { mode = GradientMode.Fixed }; gradient.SetKeys(new[] { new GradientColorKey(new Color(1, .5f, .75f), .3f), new GradientColorKey(Color.white, .55f), new GradientColorKey(new Color(1, .85f, .35f), .8f), new GradientColorKey(new Color(.5f, .95f, .85f), 1f) }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, 1) });
            main.startColor = new ParticleSystem.MinMaxGradient(gradient) { mode = ParticleSystemGradientMode.RandomColor };
            var em = p.emission; em.rateOverTime = rate; if (burst > 0) em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)burst) });
            var sh = p.shape; sh.shapeType = angle > 80f ? ParticleSystemShapeType.Sphere : ParticleSystemShapeType.Cone; sh.angle = angle; sh.radius = .3f;
            var sz = p.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0, 1, 1, 0));
            var r = g.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Mesh; r.mesh = mesh; r.sharedMaterial = Mat("CannonSpark"); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return p;
        }
        static GameObject Prefab(GameObject g, string name) { var p = PrefabUtility.SaveAsPrefabAsset(g, Root + "Prefabs/" + name + ".prefab"); Object.DestroyImmediate(g); return p; }

        static T Cannon<T>(string name, float scale, GameObject trail, GameObject land) where T : CandyCannon
        {
            var root = new GameObject(name); root.transform.localScale = Vector3.one * scale; var c = root.AddComponent<T>();
            Place("Cannon_Base", root.transform, Vector3.zero);
            var barrel = new GameObject("BarrelPivot").transform; barrel.SetParent(root.transform, false); barrel.localPosition = new Vector3(0, 1.45f, -.25f);
            var visual = Place("Cannon_Barrel", barrel, Vector3.zero);
            var box = root.AddComponent<BoxCollider>(); box.center = new Vector3(0, .42f, .2f); box.size = new Vector3(1.9f, .8f, 2.2f);
            var tube = barrel.gameObject.AddComponent<CapsuleCollider>(); tube.direction = 2; tube.radius = .56f; tube.height = 2.8f; tube.center = new Vector3(0, 0, .5f);
            c.Barrel = barrel; c.BarrelVisual = visual.transform;
            c.Seat = new GameObject("Seat").transform; c.Seat.SetParent(barrel, false); c.Seat.localPosition = new Vector3(0, 0, 1.95f - .8f / scale);
            c.Muzzle = new GameObject("Muzzle").transform; c.Muzzle.SetParent(barrel, false); c.Muzzle.localPosition = new Vector3(0, 0, 2.0f);
            var star = MeshOf("Star_Particle"); c.ChargeEffect = Particles("ChargeSugar", c.Muzzle, true, 0, 30, 1.2f, .6f, .1f, 60, 0, star, true); c.FireEffect = Particles("FireCandyBurst", c.Muzzle, false, 90, 0, 13, 1.5f, .34f, 28, 1f, star, true);
            c.TrailPrefab = trail; c.LandPrefab = land; c.Audio = root.AddComponent<AudioSource>(); c.Audio.playOnAwake = false; c.Audio.spatialBlend = .5f;
            c.ChargeSound = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "Audio/CannonCharge.wav"); c.FireSound = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "Audio/CannonPop.wav"); c.LandSound = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "Audio/CannonLand.wav");
            return c;
        }
        public static string Prefabs()
        {
            var star = MeshOf("Star_Particle");
            var t = new GameObject("CannonTrail"); var tp = Particles("Sugar", t.transform, true, 0, 42, .8f, 1.1f, .22f, 90, .1f, star, true); var tm = tp.main; tm.playOnAwake = true; var trail = Prefab(t, "CannonTrail");
            var l = new GameObject("CannonLand"); var lp = Particles("Puff", l.transform, false, 26, 0, 4.5f, .7f, .24f, 90, .8f, star, true); var lm = lp.main; lm.playOnAwake = true; var land = Prefab(l, "CannonLand");
            var f = Cannon<FixedCandyCannon>("FixedCandyCannon", 1.25f, trail, land); f.BoardDistance = 3.4f; f.Flight.Gravity = 14f; f.ApexAboveTarget = 30f; f.Barrel.localRotation = Quaternion.Euler(-48, 0, 0); f.gameObject.AddComponent<GirlsFall.CandyAreaGraybox.GrayboxStageSurface>().stage = 2; Prefab(f.gameObject, "FixedCandyCannon");
            var p = Cannon<PlacedCandyCannon>("PlaceableCandyCannon", .62f, trail, land); p.BoardDistance = 2.2f; p.Flight.Gravity = 16f; p.Flight.SteerAcceleration = 9f; p.Flight.MaxSteerSpeed = 5f; p.Flight.ChargeTime = .6f; p.Barrel.localRotation = Quaternion.Euler(-55, 0, 0); p.PreviewMaterial = Mat("CannonLine"); Prefab(p.gameObject, "PlaceableCandyCannon");
            AssetDatabase.SaveAssets(); return "prefabs ok";
        }
        // 交換所の商品画像（512px）。
        public static void Icon()
        {
            var g = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Prefabs/PlaceableCandyCannon.prefab")); g.transform.position = new Vector3(0, -900, 0);
            string path = Root + "Icons/CandyCannonItem.png"; CannonShots.Render(path, new Vector3(-2.3f, -898.0f, 2.9f), new Vector3(0, -898.95f, .25f), 0, 512, 512, 34, new Color(0, 0, 0, 0), true); Object.DestroyImmediate(g);
            AssetDatabase.ImportAsset(path); var im = (TextureImporter)AssetImporter.GetAtPath(path); im.textureType = TextureImporterType.Sprite; im.spriteImportMode = SpriteImportMode.Single; im.alphaIsTransparency = true; im.mipmapEnabled = false; im.maxTextureSize = 512; im.SaveAndReimport();
        }
        public static string Catalog(int price)
        {
            var c = AssetDatabase.LoadAssetAtPath<CandyExchangeCatalog>("Assets/GirlsFall/Exchange/Resources/CandyExchangeCatalog.asset"); if (c.Find("candy_cannon") != null) return "already";
            var item = new ExchangeItemDefinition { id = "candy_cannon", displayName = "キャンディ大砲", kind = ExchangeItemKind.Cannon, price = price, prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Prefabs/PlaceableCandyCannon.prefab"), icon = AssetDatabase.LoadAssetAtPath<Sprite>(Root + "Icons/CandyCannonItem.png") };
            c.items = c.items.Concat(new[] { item }).ToArray(); EditorUtility.SetDirty(c); AssetDatabase.SaveAssetIfDirty(c); return "added";
        }
    }
}
