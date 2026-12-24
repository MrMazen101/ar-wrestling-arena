using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.UI;
using Vuforia;
using Vuforia.EditorClasses;
using Image = UnityEngine.UI.Image;

/// <summary>
/// Builds the complete AR scene with one click:
/// Tools -> AR John Cena -> Build Complete AR Scene
///
/// Sizes are in "arena units". ArenaRoot is scaled by 0.1, so 1 unit = 10 cm.
/// The ring is 1.4 units (0.14 m) and the full arena is 2.8 units (0.28 m).
/// </summary>
public static class ARJohnCenaBuilder
{
    public const string Root = "Assets/_Project";
    public const string ScenePath = Root + "/Scenes/ARJohnCenaScene.unity";
    private const string DatabasePath = "Vuforia/JohnCenaDB.xml";
    private const string TargetName = "JohnCenaTarget";
    private const float TargetWidth = 0.3f;
    private const float TargetHeight = 0.225f;

    private const float UnitsToMeters = 0.1f;
    private const float FloorY = 0.04f;             // top of the arena floor
    private const float RingZ = -0.2f;              // the ring is a little in front of the centre
    private const float RingHalf = 0.7f;
    private const float RingTop = FloorY + 0.22f;
    private const float TrussY = 1.5f;
    private const int CrowdLayer = 8;               // the real spotlights ignore this layer

    private static readonly Color Red = new Color(0.86f, 0.05f, 0.1f);
    private static readonly Color Blue = new Color(0.05f, 0.25f, 0.95f);
    private static readonly Color Gold = new Color(1f, 0.72f, 0.2f);
    private static readonly Color Navy = new Color(0.02f, 0.035f, 0.09f);

    private static readonly Dictionary<string, Material> Materials = new Dictionary<string, Material>();
    private static Font font;

    [MenuItem("Tools/AR John Cena/Build Complete AR Scene")]
    public static void BuildScene()
    {
        Materials.Clear();
        PrepareAssets();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        Camera camera = CreateARCamera();
        Light sun = CreateMainLight();
        GameObject target = CreateImageTarget();

        Transform arena = Group("ArenaRoot", target.transform);
        arena.localScale = Vector3.one * UnitsToMeters / target.transform.lossyScale.x;

        CreateFloor(arena);
        CreateRing(Group("WrestlingRing", arena));
        GameObject champion = CreateChampion(Group("JohnCenaDisplay", arena), out Collider championCollider);
        Transform[] people = CreateAudience(Group("Audience", arena));
        CreateStage(Group("EntranceStage", arena));

        // The scripts live on ImageTarget, because ArenaRoot is switched off when the card is lost.
        var tracking = target.AddComponent<ARTrackingController>();
        var arenaController = target.AddComponent<ArenaController>();
        var entrance = target.AddComponent<EntranceSequence>();
        var crowd = target.AddComponent<CrowdController>();
        var lighting = target.AddComponent<ArenaLighting>();
        var audio = target.AddComponent<ArenaAudioManager>();
        var info = target.AddComponent<ChampionInfo>();
        var interaction = target.AddComponent<ArenaInteraction>();

        crowd.people = people;
        lighting.mainLight = sun;
        CreateLighting(Group("ArenaLighting", arena), Group("VisualEffects", arena), lighting, entrance);
        CreateAudio(Group("AudioSystem", arena), target, audio);

        entrance.arenaLighting = lighting;
        entrance.audioManager = audio;
        entrance.crowdController = crowd;
        entrance.championDisplay = champion;
        entrance.arenaInteraction = interaction;

        info.arCamera = camera;
        info.championCollider = championCollider;
        info.career = "One of the most successful wrestlers in WWE history. He made his main-roster debut in 2002 and " +
                      "won a record 17 world championships, the last one at WrestleMania 41 in 2025. " +
                      "He wrestled his final match on December 13, 2025. He is also an actor and is known for " +
                      "granting hundreds of wishes through the Make-A-Wish charity.";

        UIController ui = CreateUI();
        ui.arenaController = arenaController;
        ui.audioManager = audio;
        ui.championInfo = info;
        info.uiController = ui;

        arenaController.arenaRoot = arena;
        arenaController.trackingController = tracking;
        arenaController.entranceSequence = entrance;
        arenaController.arenaLighting = lighting;
        arenaController.audioManager = audio;
        arenaController.crowdController = crowd;
        arenaController.championInfo = info;

        tracking.arenaRoot = arena.gameObject;
        tracking.entranceSequence = entrance;
        tracking.audioManager = audio;
        tracking.arenaController = arenaController;
        tracking.uiController = ui;

        arenaController.arenaInteraction = interaction;
        interaction.championInfo = info;
        interaction.championAnimator = champion.GetComponent<ChampionAnimator>();
        interaction.referee = CreateReferee(Group("RingCrew", arena));
        interaction.crowdController = crowd;
        interaction.arenaLighting = lighting;
        interaction.audioManager = audio;
        interaction.trackingController = tracking;
        interaction.ropes = arena.Find("WrestlingRing/RingRopes");
        interaction.stageSparks = entrance.sparks;
        interaction.confettiBurst = entrance.confetti;
        CreateTapZones(Group("TapZones", arena), interaction);
        interaction.wrestler = CreateWrestler(arena.Find("RingCrew"), interaction, crowd);
        entrance.wrestler = interaction.wrestler.gameObject;

        CreateEventSystem();
        ConfigureRendering();

        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
        Debug.Log("AR John Cena: scene built with " + people.Length + " moving audience objects (people and signs).");
    }

    // =====================================================================
    //  Import settings and materials
    // =====================================================================

    private static void PrepareAssets()
    {
        foreach (string folder in new[] { "Materials", "Meshes", "Scenes" })
            if (!AssetDatabase.IsValidFolder(Root + "/" + folder)) AssetDatabase.CreateFolder(Root, folder);
        AssetDatabase.Refresh();

        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Root + "/Art" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            string name = System.IO.Path.GetFileNameWithoutExtension(path);
            bool isUI = name.StartsWith("UI_") || name.StartsWith("Icon_") || name == "ChampionPortrait";
            bool repeats = name == "LedStrip" || name == "BrushedMetal" || name == "ArenaFloor";
            importer.textureType = isUI ? TextureImporterType.Sprite : TextureImporterType.Default;
            if (isUI) importer.spriteImportMode = SpriteImportMode.Single;
            if (name.StartsWith("UI_") && name != "UI_ScanFrame" && name != "UI_TapMarker") importer.spriteBorder = Vector4.one * 26f;
            importer.alphaIsTransparency = importer.DoesSourceTextureHaveAlpha();
            importer.mipmapEnabled = !isUI;
            importer.wrapMode = repeats ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            importer.anisoLevel = 4;
            importer.maxTextureSize = 2048;
            importer.SaveAndReimport();
        }
        foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { Root + "/Audio" }))
        {
            var importer = (AudioImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid));
            importer.forceToMono = true;
            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            settings.loadType = AudioClipLoadType.CompressedInMemory;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = 0.7f;
            importer.defaultSampleSettings = settings;
            importer.SaveAndReimport();
        }
    }

    private static Texture2D Tex(string name) { return Load<Texture2D>("Art/" + name + ".png"); }
    private static Sprite Spr(string name) { return Load<Sprite>("Art/" + name + ".png"); }

    private static T Load<T>(string path) where T : Object
    {
        T asset = AssetDatabase.LoadAssetAtPath<T>(Root + "/" + path);
        if (asset == null) throw new System.IO.FileNotFoundException("Missing asset: " + path);
        return asset;
    }

    // Creates a material once and reuses it afterwards.
    private static Material Mat(string name, string shaderName, System.Action<Material> setup)
    {
        if (Materials.TryGetValue(name, out Material ready)) return ready;
        Shader shader = Shader.Find(shaderName);
        if (shader == null) throw new System.Exception("Shader not found: " + shaderName);
        string path = Root + "/Materials/" + name + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, path);
        }
        material.shader = shader;
        setup(material);
        EditorUtility.SetDirty(material);
        Materials[name] = material;
        return material;
    }

    private static Material Standard(string name, Color color, float metallic, float smoothness, string texture = null, float tiling = 1f)
    {
        return Mat(name, "Standard", m =>
        {
            m.color = color;
            m.SetFloat("_Metallic", metallic);
            m.SetFloat("_Glossiness", smoothness);
            m.mainTexture = texture == null ? null : Tex(texture);
            m.mainTextureScale = Vector2.one * tiling;
        });
    }

    private static Material Steel { get { return Standard("Steel", new Color(1.9f, 1.95f, 2.05f), 0.55f, 0.6f, "BrushedMetal", 2f); } }
    private static Material DarkMetal { get { return Standard("DarkMetal", new Color(0.1f, 0.11f, 0.14f), 0.6f, 0.5f); } }
    private static Material GoldMetal { get { return Standard("GoldMetal", new Color(1f, 0.68f, 0.18f), 0.95f, 0.78f); } }
    private static Material NavyPaint { get { return Standard("NavyPaint", Navy, 0.25f, 0.6f); } }

    private static Material Led(string name, Color color, float power)
    {
        return Mat(name, "ARJohnCena/LedStrip", m => m.SetColor("_Color", color * power));
    }

    private static Material Clear(string name, string texture, Color color, bool solid, CullMode cull = CullMode.Off)
    {
        return Mat(name, "ARJohnCena/Transparent", m =>
        {
            m.mainTexture = texture == null ? null : Tex(texture);
            m.color = color;
            m.SetFloat("_ZWrite", solid ? 1f : 0f);
            m.SetFloat("_Cutoff", solid ? 0.35f : 0f);
            m.SetFloat("_Cull", (float)cull);
        });
    }

    private static Material Glow(string name, string texture, Color color, bool followBeams)
    {
        return Mat(name, "ARJohnCena/Glow", m =>
        {
            m.mainTexture = Tex(texture);
            m.SetColor("_Color", color);
            m.SetFloat("_UseBeamGlow", followBeams ? 1f : 0f);
        });
    }

    // =====================================================================
    //  Small object helpers
    // =====================================================================

    private static Transform Group(string name, Transform parent)
    {
        Transform t = new GameObject(name).transform;
        t.SetParent(parent, false);
        return t;
    }

    private static GameObject Part(string name, Transform parent, MeshMaker maker, Material material, bool castShadow = true)
    {
        return Part(name, parent, maker.Save(name), material, castShadow);
    }

    private static GameObject Part(string name, Transform parent, Mesh mesh, Material material, bool castShadow = true)
    {
        GameObject part = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        part.transform.SetParent(parent, false);
        part.GetComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer renderer = part.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = castShadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
        renderer.lightProbeUsage = LightProbeUsage.Off;
        return part;
    }

    private static readonly Rect FullUV = new Rect(0f, 0f, 1f, 1f);

    // =====================================================================
    //  Vuforia objects
    // =====================================================================

    private static Camera CreateARCamera()
    {
        GameObject cameraObject = GameObjectFactory.CreateARCamera();
        cameraObject.name = "ARCamera";
        cameraObject.tag = "MainCamera";
        cameraObject.transform.position = new Vector3(0f, 0.32f, -0.36f);
        cameraObject.transform.rotation = Quaternion.Euler(38f, 0f, 0f);
        Camera camera = cameraObject.GetComponent<Camera>();
        camera.nearClipPlane = 0.02f;
        camera.farClipPlane = 20f;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = Color.black;
        if (cameraObject.GetComponent<AudioListener>() == null) cameraObject.AddComponent<AudioListener>();
        return camera;
    }

    private static Light CreateMainLight()
    {
        Light light = new GameObject("Directional Light").AddComponent<Light>();
        light.type = LightType.Directional;
        light.transform.rotation = Quaternion.Euler(52f, -28f, 0f);
        light.color = new Color(1f, 0.95f, 0.87f);
        light.intensity = 0.9f;
        light.shadows = LightShadows.Soft;
        light.shadowStrength = 0.65f;
        light.shadowBias = 0.01f;
        light.shadowNormalBias = 0.1f;
        light.renderMode = LightRenderMode.ForcePixel;
        return light;
    }

    // Creates the official Vuforia ImageTarget and connects it to our database.
    private static GameObject CreateImageTarget()
    {
        GameObject target = GameObjectFactory.CreateImageTarget();
        target.name = "ImageTarget";
        target.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);

        var serialized = new SerializedObject(target.GetComponent<ImageTargetBehaviour>());
        serialized.FindProperty("mImageTargetType").intValue = (int)ImageTargetType.PREDEFINED;
        serialized.FindProperty("mDataSetPath").stringValue = DatabasePath;
        serialized.FindProperty("mTrackableName").stringValue = TargetName;
        serialized.FindProperty("mWidth").floatValue = TargetWidth;
        serialized.FindProperty("mHeight").floatValue = TargetHeight;
        serialized.FindProperty("mAspectRatio").floatValue = TargetHeight / TargetWidth;
        serialized.FindProperty("mInitializedInEditor").boolValue = true;
        serialized.ApplyModifiedPropertiesWithoutUndo();

        // Our own ARTrackingController does this job, so the default handler is not needed.
        var defaultHandler = target.GetComponent<DefaultObserverEventHandler>();
        if (defaultHandler != null) Object.DestroyImmediate(defaultHandler);
        return target;
    }

    // =====================================================================
    //  Arena floor and ring
    // =====================================================================

    private static void CreateFloor(Transform arena)
    {
        Transform floor = Group("ArenaFloor", arena);
        Part("FloorBase", floor, new MeshMaker().Box(new Vector3(0f, FloorY / 2f, -0.1f), new Vector3(2.84f, FloorY, 2.66f), 0.012f),
            Standard("ArenaFloor", new Color(0.8f, 0.85f, 1f), 0.2f, 0.62f, "ArenaFloor", 0.5f));

        MeshMaker glow = new MeshMaker();
        foreach (float x in new[] { -1.425f, 1.425f }) glow.Box(new Vector3(x, 0.018f, -0.1f), new Vector3(0.008f, 0.01f, 2.6f), 0.002f);
        glow.Box(new Vector3(0f, 0.018f, 1.235f), new Vector3(2.76f, 0.01f, 0.008f), 0.002f);
        Part("FloorLedEdge", floor, glow, Led("LedBlue", Blue, 1.6f), false);

        // Soft dark area below the ring: a cheap contact shadow that works on every phone.
        MeshMaker shadow = new MeshMaker();
        shadow.At(new Vector3(0f, FloorY + 0.003f, RingZ), new Vector3(90f, 0f, 0f)).Quad(1.95f, 1.95f, FullUV);
        Part("RingContactShadow", floor, shadow, Clear("ContactShadow", "ContactShadow", new Color(1f, 1f, 1f, 0.85f), false), false);
    }

    private static void CreateRing(Transform ring)
    {
        ring.localPosition = new Vector3(0f, 0f, RingZ);
        float size = RingHalf * 2f;

        // Platform: a dark core with a steel edge at the top and the bottom.
        Transform platform = Group("RingPlatform", ring);
        Part("PlatformCore", platform, new MeshMaker().Box(new Vector3(0f, FloorY + 0.1f, 0f), new Vector3(size - 0.03f, 0.2f, size - 0.03f), 0.01f), DarkMetal);
        MeshMaker trim = new MeshMaker();
        for (int side = 0; side < 4; side++)
        {
            trim.Matrix = Matrix4x4.Rotate(Quaternion.Euler(0f, side * 90f, 0f));
            trim.Box(new Vector3(0f, RingTop - 0.012f, -RingHalf), new Vector3(size + 0.03f, 0.026f, 0.03f), 0.007f);
            trim.Box(new Vector3(0f, FloorY + 0.008f, -RingHalf), new Vector3(size + 0.02f, 0.016f, 0.02f), 0.004f);
        }
        Part("PlatformTrim", platform, trim, Steel);

        // Canvas: slightly smaller than the platform, with a padded edge.
        Transform canvas = Group("RingCanvas", ring);
        Material canvasMaterial = Standard("RingCanvas", new Color(0.74f, 0.75f, 0.78f), 0f, 0.18f, "Canvas");
        Part("CanvasPad", canvas, new MeshMaker().Box(new Vector3(0f, RingTop, 0f), new Vector3(size - 0.02f, 0.016f, size - 0.02f), 0.007f),
            Standard("CanvasEdge", new Color(0.8f, 0.82f, 0.87f), 0f, 0.2f));
        Part("CanvasTop", canvas, new MeshMaker().At(new Vector3(0f, RingTop + 0.0092f, 0f), new Vector3(90f, 0f, 0f)).Quad(size - 0.04f, size - 0.04f, FullUV), canvasMaterial, false);

        // Apron: the printed cloth around the ring, with small folds.
        MeshMaker apron = new MeshMaker();
        const int Folds = 28;
        for (int side = 0; side < 4; side++)
        {
            apron.Matrix = Matrix4x4.Rotate(Quaternion.Euler(0f, side * 90f, 0f));
            for (int i = 0; i < Folds; i++)
            {
                float a = (float)i / Folds, b = (float)(i + 1) / Folds;
                float za = -RingHalf - (i % 2) * 0.006f, zb = -RingHalf - ((i + 1) % 2) * 0.006f;
                float xa = Mathf.Lerp(-RingHalf, RingHalf, a), xb = Mathf.Lerp(-RingHalf, RingHalf, b);
                apron.QuadPoints(new Vector3(xa, FloorY + 0.014f, za), new Vector3(xa, RingTop - 0.024f, -RingHalf),
                    new Vector3(xb, RingTop - 0.024f, -RingHalf), new Vector3(xb, FloorY + 0.014f, zb), new Rect(a, 0f, b - a, 1f));
            }
        }
        Part("ApronCloth", Group("RingApron", ring), apron, Standard("RingApron", new Color(1.7f, 1.7f, 1.8f), 0f, 0.3f, "Apron"));

        // Posts, turnbuckles and ropes.
        const float Post = 0.665f, Rope = 0.6f;
        float[] ropeHeights = { RingTop + 0.13f, RingTop + 0.235f, RingTop + 0.34f };
        MeshMaker posts = new MeshMaker(), caps = new MeshMaker(), hooks = new MeshMaker();
        MeshMaker redPads = new MeshMaker(), bluePads = new MeshMaker();
        for (int corner = 0; corner < 4; corner++)
        {
            Quaternion turn = Quaternion.Euler(0f, corner * 90f, 0f);
            Vector3 post = turn * new Vector3(Post, 0f, Post), rope = turn * new Vector3(Rope, 0f, Rope);
            posts.At(post).Lathe(20, new Vector2(0.03f, FloorY), new Vector2(0.03f, RingTop + 0.02f), new Vector2(0.022f, RingTop + 0.03f),
                new Vector2(0.022f, RingTop + 0.4f), new Vector2(0.026f, RingTop + 0.405f), new Vector2(0.026f, RingTop + 0.42f));
            caps.At(post + Vector3.up * (RingTop + 0.42f)).Lathe(20, new Vector2(0.026f, 0f), new Vector2(0.024f, 0.012f), new Vector2(0.015f, 0.021f), new Vector2(0f, 0.024f));
            foreach (float h in ropeHeights)
            {
                hooks.Matrix = Matrix4x4.identity;
                hooks.Tube(0.006f, 8, post + Vector3.up * h, rope + Vector3.up * h);
                MeshMaker pads = corner % 2 == 0 ? redPads : bluePads;
                pads.Matrix = Matrix4x4.TRS(Vector3.Lerp(rope, post, 0.12f) + Vector3.up * h, turn * Quaternion.Euler(0f, 45f, 0f), Vector3.one);
                pads.Box(Vector3.zero, new Vector3(0.09f, 0.062f, 0.036f), 0.013f);
            }
        }
        Transform cornerPosts = Group("CornerPosts", ring);
        Part("Posts", cornerPosts, posts, Steel);
        Part("PostCaps", cornerPosts, caps, GoldMetal);

        Transform turnbuckles = Group("Turnbuckles", ring);
        Part("TurnbucklePadsRed", turnbuckles, redPads, Standard("PadRed", Red, 0f, 0.45f));
        Part("TurnbucklePadsBlue", turnbuckles, bluePads, Standard("PadBlue", Blue, 0f, 0.45f));
        Part("TurnbuckleHooks", turnbuckles, hooks, Steel);

        Transform ropes = Group("RingRopes", ring);
        string[] ropeNames = { "RopesBlue", "RopesWhite", "RopesRed" };
        Color[] ropeColors = { Blue, new Color(0.95f, 0.96f, 1f), Red };
        for (int level = 0; level < 3; level++)
        {
            MeshMaker maker = new MeshMaker();
            for (int side = 0; side < 4; side++)
            {
                Quaternion turn = Quaternion.Euler(0f, side * 90f, 0f);
                Vector3[] path = new Vector3[9];
                for (int i = 0; i < path.Length; i++)
                {
                    float t = i / 8f;
                    float sag = Mathf.Sin(t * Mathf.PI) * 0.007f;       // a real rope hangs a little
                    path[i] = turn * new Vector3(Mathf.Lerp(-Rope, Rope, t), ropeHeights[level] - sag, -Rope);
                }
                maker.Tube(0.0095f, 10, path);
            }
            Part(ropeNames[level], ropes, maker, Standard(ropeNames[level], ropeColors[level], 0f, 0.5f));
        }

        // Two sets of steel steps, on opposite corners.
        MeshMaker steps = new MeshMaker(), treads = new MeshMaker();
        for (int set = 0; set < 2; set++)
        {
            Matrix4x4 place = Matrix4x4.Rotate(Quaternion.Euler(0f, set * 180f, 0f));
            steps.Matrix = treads.Matrix = place;
            for (int i = 0; i < 3; i++)
            {
                float height = 0.066f * (i + 1), x = RingHalf + 0.142f - i * 0.05f;
                steps.Box(new Vector3(x, FloorY + height / 2f, -0.48f), new Vector3(0.05f, height, 0.24f), 0.006f);
                treads.Box(new Vector3(x, FloorY + height + 0.002f, -0.48f), new Vector3(0.036f, 0.005f, 0.21f), 0.002f);
            }
        }
        Transform steelSteps = Group("SteelSteps", ring);
        Part("Steps", steelSteps, steps, Steel);
        Part("StepTreads", steelSteps, treads, DarkMetal);
    }

    // =====================================================================
    //  John Cena display
    // =====================================================================

    private static GameObject CreateChampion(Transform display, out Collider tapCollider)
    {
        display.localPosition = new Vector3(0f, RingTop + 0.009f, RingZ + 0.34f);

        // Round trophy base with gold rings.
        Transform champion = Group("ChampionDisplay", display);
        Part("PedestalBody", champion, new MeshMaker().Lathe(48, new Vector2(0.215f, 0f), new Vector2(0.215f, 0.018f), new Vector2(0.19f, 0.03f),
            new Vector2(0.178f, 0.04f), new Vector2(0.178f, 0.125f), new Vector2(0.19f, 0.135f), new Vector2(0.19f, 0.15f), new Vector2(0f, 0.15f)), NavyPaint);
        Part("PedestalGold", champion, new MeshMaker()
            .Lathe(48, new Vector2(0.216f, 0.018f), new Vector2(0.218f, 0.024f), new Vector2(0.19f, 0.033f))
            .Lathe(48, new Vector2(0.192f, 0.133f), new Vector2(0.196f, 0.142f), new Vector2(0.192f, 0.152f), new Vector2(0.176f, 0.154f))
            .Lathe(48, new Vector2(0.168f, 0.15f), new Vector2(0.168f, 0.182f), new Vector2(0.164f, 0.188f), new Vector2(0.158f, 0.186f), new Vector2(0.158f, 0.15f)), GoldMetal);
        MeshMaker baseLight = new MeshMaker().Lathe(48, new Vector2(0.1795f, 0.044f), new Vector2(0.1805f, 0.047f), new Vector2(0.1795f, 0.05f));
        Transform glowRing = Part("PedestalLed", champion, baseLight, Led("LedGold", Gold, 1.8f), false).transform;

        // The photograph is a flat standee. Several outline layers behind it look like thick acrylic.
        const float Height = 0.74f, Width = Height * 940f / 1640f;
        Transform pivot = Group("PhotoPivot", champion);
        pivot.localPosition = new Vector3(0f, 0.156f, 0f);
        Vector3 center = new Vector3(-0.012f, Height / 2f, 0f);
        Part("ChampionPhoto", pivot, new MeshMaker().At(center).Quad(Width, Height, FullUV),
            Clear("ChampionPhoto", "ChampionCutout", Color.white, true, CullMode.Back), false).GetComponent<Renderer>().sharedMaterial.renderQueue = 2460;
        MeshMaker edge = new MeshMaker();
        for (int i = 0; i < 6; i++) edge.At(center + Vector3.forward * (0.003f + i * 0.0022f)).Quad(Width, Height, FullUV);
        Part("AcrylicEdge", pivot, edge, Clear("AcrylicEdge", "ChampionOutline", new Color(1f, 0.74f, 0.26f), true), false).GetComponent<Renderer>().sharedMaterial.renderQueue = 2455;
        MeshMaker back = new MeshMaker().At(center + Vector3.forward * 0.018f, new Vector3(0f, 180f, 0f)).Quad(Width, Height, new Rect(1f, 0f, -1f, 1f));
        Part("AcrylicBack", pivot, back, Clear("AcrylicBack", "ChampionOutline", new Color(0.05f, 0.1f, 0.3f), true, CullMode.Back), false).GetComponent<Renderer>().sharedMaterial.renderQueue = 2455;

        CreateBelt(Group("ChampionshipBelt", display));

        Transform plate = Group("NamePlate", display);
        plate.localPosition = new Vector3(0f, 0.045f, -0.29f);
        plate.localRotation = Quaternion.Euler(28f, 0f, 0f);
        Part("NamePlateFrame", plate, new MeshMaker().Box(new Vector3(0f, 0f, 0.008f), new Vector3(0.4f, 0.108f, 0.014f), 0.005f), GoldMetal);
        Part("NamePlateText", plate, new MeshMaker().At(new Vector3(0f, 0f, -0.0008f)).Quad(0.384f, 0.096f, FullUV), Clear("NamePlate", "NamePlate", Color.white, true, CullMode.Back), false);

        BoxCollider box = display.gameObject.AddComponent<BoxCollider>();
        box.center = new Vector3(0f, 0.45f, -0.04f);
        box.size = new Vector3(0.46f, 0.92f, 0.5f);
        tapCollider = box;
        ChampionAnimator animator = display.gameObject.AddComponent<ChampionAnimator>();
        animator.photoPivot = pivot;
        animator.glowRing = glowRing;
        return display.gameObject;
    }

    // An original referee figure made of simple moving parts.
    private static RefereeController CreateReferee(Transform crew)
    {
        crew.localPosition = new Vector3(0f, RingTop + 0.01f, RingZ + 0.05f);
        Transform body = Group("Referee", crew);
        body.localScale = Vector3.one * 1.9f;
        Color C(float r, float g, float b) { Color c = new Color(r, g, b).linear; c.a = 0f; return c; }
        Color black = C(0.05f, 0.05f, 0.06f), white = C(0.93f, 0.93f, 0.95f), skin = C(0.78f, 0.56f, 0.4f), hair = C(0.12f, 0.08f, 0.06f);
        Material material = Mat("Referee", "ARJohnCena/Crowd", m => { m.color = Color.white; m.enableInstancing = true; });

        MeshMaker torso = new MeshMaker { Matrix = Matrix4x4.Scale(new Vector3(1.2f, 1f, 0.8f)) };
        for (int i = 0; i < 8; i++)
        {
            float a = i / 8f, b = (i + 1) / 8f;
            float Radius(float t) { return Mathf.Lerp(0.021f, 0.029f, Mathf.Sin(t * 1.9f)); }
            torso.Color = i % 2 == 0 ? white : black;
            torso.Lathe(12, new Vector2(Radius(a), Mathf.Lerp(0.068f, 0.138f, a)), new Vector2(Radius(b), Mathf.Lerp(0.068f, 0.138f, b)));
        }
        torso.Color = white;
        torso.Lathe(12, new Vector2(0.0285f, 0.138f), new Vector2(0.01f, 0.147f), new Vector2(0f, 0.148f));
        torso.Color = skin;
        torso.At(new Vector3(0f, 0.166f, 0.002f)).Sphere(0.0175f, 12, 8);
        torso.Color = hair;
        torso.At(new Vector3(0f, 0.1705f, -0.0035f)).Sphere(0.018f, 12, 7);
        Part("RefereeBody", body, torso, material);

        MeshMaker leg = new MeshMaker { Color = black };
        leg.Box(new Vector3(0f, -0.031f, 0f), new Vector3(0.021f, 0.066f, 0.024f), 0.006f);
        leg.Box(new Vector3(0f, -0.064f, 0.006f), new Vector3(0.022f, 0.012f, 0.036f), 0.005f);
        Mesh legMesh = leg.Save("RefereeLeg");
        MeshMaker arm = new MeshMaker { Color = black };
        arm.Tube(0.0085f, 8, Vector3.zero, new Vector3(0f, -0.024f, 0f));
        arm.Color = skin;
        arm.Tube(0.0065f, 8, new Vector3(0f, -0.022f, 0f), new Vector3(0f, -0.058f, 0.004f));
        arm.At(new Vector3(0f, -0.06f, 0.004f)).Sphere(0.0085f, 8, 6);
        Mesh armMesh = arm.Save("RefereeArm");

        RefereeController referee = body.gameObject.AddComponent<RefereeController>();
        Transform Limb(string name, Vector3 joint, Mesh mesh)
        {
            Transform limb = Group(name, body);
            limb.localPosition = joint;
            Part(name + "Mesh", limb, mesh, material);
            return limb;
        }
        referee.leftLeg = Limb("LeftLeg", new Vector3(-0.0135f, 0.07f, 0f), legMesh);
        referee.rightLeg = Limb("RightLeg", new Vector3(0.0135f, 0.07f, 0f), legMesh);
        referee.leftArm = Limb("LeftArm", new Vector3(-0.036f, 0.133f, 0f), armMesh);
        referee.rightArm = Limb("RightArm", new Vector3(0.036f, 0.133f, 0f), armMesh);
        return referee;
    }

    // NILE FALCON: an original masked wrestler. Every joint is a Transform, so a script can move it.
    private static WrestlerAnimator CreateWrestler(Transform crew, ArenaInteraction interaction, CrowdController crowd)
    {
        Transform root = Group("NileFalcon", crew);
        root.localPosition = new Vector3(0.05f, 0f, -0.3f);
        root.localRotation = Quaternion.Euler(0f, 180f, 0f);    // he faces the viewer
        root.localScale = Vector3.one * 0.41f;                  // modelled in meters, 1.85 m tall
        Color C(float r, float g, float b) { Color c = new Color(r, g, b).linear; c.a = 0f; return c; }
        Color skin = C(0.66f, 0.43f, 0.28f), teal = C(0.0f, 0.62f, 0.58f), dark = C(0.02f, 0.2f, 0.24f), gold = C(1f, 0.7f, 0.12f), white = C(0.97f, 0.97f, 0.97f);
        Material material = Mat("Wrestler", "ARJohnCena/Crowd", m => { m.color = Color.white; m.enableInstancing = false; });

        // An oval muscle or body part.
        void Oval(MeshMaker m, Vector3 center, Vector3 size, Color color)
        {
            m.Color = color;
            m.Matrix = Matrix4x4.TRS(center, Quaternion.identity, size);
            m.Sphere(1f, 18, 12);
            m.Matrix = Matrix4x4.identity;
        }
        Transform Joint(string name, Transform parent, Vector3 position, MeshMaker mesh)
        {
            Transform joint = Group(name, parent);
            joint.localPosition = position;
            if (mesh != null) Part("Falcon" + name, joint, mesh, material);
            return joint;
        }

        MeshMaker pelvis = new MeshMaker();
        Oval(pelvis, new Vector3(0f, 0f, 0f), new Vector3(0.185f, 0.13f, 0.14f), teal);
        pelvis.Color = gold;
        pelvis.Matrix = Matrix4x4.TRS(new Vector3(0f, 0.075f, 0f), Quaternion.identity, new Vector3(1.22f, 1f, 0.95f));
        pelvis.Lathe(24, new Vector2(0.13f, -0.025f), new Vector2(0.146f, -0.02f), new Vector2(0.146f, 0.02f), new Vector2(0.13f, 0.025f));
        Transform hips = Joint("Hips", root, new Vector3(0f, 0.95f, 0f), pelvis);

        MeshMaker chest = new MeshMaker();
        chest.Color = skin;
        chest.Matrix = Matrix4x4.Scale(new Vector3(1.28f, 1f, 0.86f));
        chest.Lathe(28, new Vector2(0.125f, 0f), new Vector2(0.128f, 0.08f), new Vector2(0.146f, 0.17f), new Vector2(0.168f, 0.27f), new Vector2(0.172f, 0.35f), new Vector2(0.15f, 0.41f), new Vector2(0.09f, 0.455f), new Vector2(0.055f, 0.475f), new Vector2(0.05f, 0.54f));
        foreach (int s in new[] { -1, 1 })
        {
            Oval(chest, new Vector3(s * 0.088f, 0.315f, 0.105f), new Vector3(0.094f, 0.068f, 0.056f), skin);
            Oval(chest, new Vector3(s * 0.12f, 0.42f, -0.01f), new Vector3(0.1f, 0.052f, 0.07f), skin);
            for (int i = 0; i < 3; i++) Oval(chest, new Vector3(s * 0.038f, 0.065f + i * 0.062f, 0.102f + i * 0.006f), new Vector3(0.034f, 0.028f, 0.022f), skin);
            chest.Color = teal;     // two crossing straps with gold edges
            chest.Tube(0.017f, 8, new Vector3(s * 0.15f, 0.44f, 0.03f), new Vector3(s * 0.115f, 0.38f, 0.14f), new Vector3(0f, 0.27f, 0.172f), new Vector3(-s * 0.1f, 0.12f, 0.12f), new Vector3(-s * 0.14f, 0.02f, 0.05f));
            chest.Tube(0.017f, 8, new Vector3(s * 0.15f, 0.44f, 0.03f), new Vector3(s * 0.11f, 0.4f, -0.12f), new Vector3(0f, 0.26f, -0.152f), new Vector3(-s * 0.13f, 0.02f, -0.06f));
        }
        chest.Color = gold;
        chest.Matrix = Matrix4x4.TRS(new Vector3(0f, 0.275f, 0.182f), Quaternion.Euler(0f, 180f, 0f), Vector3.one);
        chest.Plate(Outline(12, 0.05f, 0.034f), 0.014f, 0.25f);
        Transform spine = Joint("Spine", hips, new Vector3(0f, 0.08f, 0f), chest);

        // Falcon mask: teal hood, gold wings on both sides, a crest and a small beak.
        MeshMaker face = new MeshMaker();
        Oval(face, new Vector3(0f, 0.115f, 0f), new Vector3(0.094f, 0.125f, 0.108f), teal);
        Oval(face, new Vector3(0f, 0.058f, 0.03f), new Vector3(0.068f, 0.062f, 0.078f), skin);
        foreach (int s in new[] { -1, 1 })
        {
            Oval(face, new Vector3(s * 0.037f, 0.128f, 0.092f), new Vector3(0.024f, 0.013f, 0.012f), white);
            face.Color = gold;
            face.Matrix = Matrix4x4.identity;
            for (int i = 0; i < 3; i++)
            {
                float y = 0.105f + i * 0.036f, reach = 0.115f + i * 0.02f;
                face.Polygon(Vector3.right * s, new Vector3(s * 0.088f, y - 0.014f, 0.04f), new Vector3(s * 0.09f, y + 0.022f, 0.04f), new Vector3(s * (reach + 0.012f), y + 0.062f, -0.09f - i * 0.01f));
                face.Polygon(Vector3.left * s, new Vector3(s * 0.086f, y - 0.014f, 0.04f), new Vector3(s * 0.088f, y + 0.022f, 0.04f), new Vector3(s * (reach + 0.01f), y + 0.062f, -0.09f - i * 0.01f));
            }
        }
        face.Color = gold;
        face.Tube(0.013f, 8, new Vector3(0f, 0.17f, 0.095f), new Vector3(0f, 0.235f, 0.055f), new Vector3(0f, 0.262f, -0.02f), new Vector3(0f, 0.235f, -0.1f), new Vector3(0f, 0.17f, -0.13f));
        face.At(new Vector3(0f, 0.112f, 0.1f), new Vector3(118f, 0f, 0f)).Lathe(10, new Vector2(0.018f, 0f), new Vector2(0.012f, 0.026f), new Vector2(0f, 0.044f));
        Transform head = Joint("Head", spine, new Vector3(0f, 0.5f, 0f), face);

        Transform[] arms = new Transform[2], elbows = new Transform[2], legs = new Transform[2], knees = new Transform[2], feet = new Transform[2];
        for (int i = 0; i < 2; i++)
        {
            float s = i == 0 ? -1f : 1f;
            string side = i == 0 ? "L" : "R";
            MeshMaker upperArm = new MeshMaker();
            Oval(upperArm, new Vector3(0f, -0.01f, 0f), new Vector3(0.078f, 0.082f, 0.08f), skin);
            Oval(upperArm, new Vector3(0f, -0.14f, 0.012f), new Vector3(0.058f, 0.13f, 0.066f), skin);
            upperArm.Color = gold;
            upperArm.At(new Vector3(0f, -0.09f, 0.008f)).Lathe(16, new Vector2(0.056f, -0.012f), new Vector2(0.068f, -0.01f), new Vector2(0.068f, 0.01f), new Vector2(0.056f, 0.012f));
            arms[i] = Joint("Arm" + side, spine, new Vector3(s * 0.235f, 0.395f, 0f), upperArm);
            MeshMaker foreArm = new MeshMaker();
            Oval(foreArm, new Vector3(0f, -0.1f, 0f), new Vector3(0.05f, 0.125f, 0.052f), skin);
            foreArm.Color = teal;
            foreArm.At(new Vector3(0f, -0.185f, 0f)).Lathe(16, new Vector2(0.034f, -0.045f), new Vector2(0.044f, -0.04f), new Vector2(0.05f, 0.035f), new Vector2(0.038f, 0.045f));
            Oval(foreArm, new Vector3(0f, -0.268f, 0.004f), new Vector3(0.045f, 0.052f, 0.052f), skin);
            elbows[i] = Joint("Elbow" + side, arms[i], new Vector3(0f, -0.27f, 0f), foreArm);

            MeshMaker thigh = new MeshMaker();
            Oval(thigh, new Vector3(0f, -0.16f, 0.006f), new Vector3(0.092f, 0.225f, 0.1f), teal);
            thigh.Color = gold;     // lightning line on the outside of the leg
            thigh.Tube(0.011f, 6, new Vector3(s * 0.082f, -0.02f, 0f), new Vector3(s * 0.096f, -0.13f, 0.03f), new Vector3(s * 0.094f, -0.16f, -0.02f), new Vector3(s * 0.076f, -0.31f, 0.01f));
            legs[i] = Joint("Leg" + side, hips, new Vector3(s * 0.095f, -0.03f, 0f), thigh);
            MeshMaker shin = new MeshMaker();
            Oval(shin, new Vector3(0f, 0f, 0.022f), new Vector3(0.066f, 0.066f, 0.06f), gold);
            Oval(shin, new Vector3(0f, -0.15f, -0.012f), new Vector3(0.066f, 0.19f, 0.072f), dark);
            shin.Color = gold;
            shin.At(new Vector3(0f, -0.075f, -0.004f)).Lathe(16, new Vector2(0.058f, -0.012f), new Vector2(0.074f, -0.01f), new Vector2(0.074f, 0.01f), new Vector2(0.058f, 0.012f));
            shin.Color = dark;
            shin.At(Vector3.zero).Tube(0.045f, 12, new Vector3(0f, -0.24f, -0.005f), new Vector3(0f, -0.4f, 0f));
            Oval(shin, new Vector3(0f, -0.405f, 0.045f), new Vector3(0.052f, 0.042f, 0.115f), dark);
            shin.Color = gold;
            shin.At(Vector3.zero).Box(new Vector3(0f, -0.442f, 0.04f), new Vector3(0.1f, 0.022f, 0.235f), 0.009f);
            knees[i] = Joint("Knee" + side, legs[i], new Vector3(0f, -0.43f, 0f), shin);
            feet[i] = Joint("Foot" + side, knees[i], new Vector3(0f, -0.453f, 0.04f), null);
        }

        WrestlerAnimator w = root.gameObject.AddComponent<WrestlerAnimator>();
        w.hips = hips; w.spine = spine; w.head = head;
        w.armL = arms[0]; w.armR = arms[1]; w.elbowL = elbows[0]; w.elbowR = elbows[1];
        w.legL = legs[0]; w.legR = legs[1]; w.kneeL = knees[0]; w.kneeR = knees[1]; w.footL = feet[0]; w.footR = feet[1];
        w.arenaInteraction = interaction;
        w.crowdController = crowd;
        BoxCollider zone = Group("WrestlerZone", interaction.ringZone.transform.parent).gameObject.AddComponent<BoxCollider>();
        zone.center = new Vector3(0.05f, RingTop + 0.4f, RingZ - 0.25f);
        zone.size = new Vector3(0.46f, 0.78f, 0.3f);
        interaction.wrestlerZone = zone;
        return w;
    }

    // Invisible boxes that tell the Raycast which part of the arena was touched.
    private static void CreateTapZones(Transform zones, ArenaInteraction interaction)
    {
        Collider Zone(string name, Vector3 center, Vector3 size)
        {
            BoxCollider box = Group(name, zones).gameObject.AddComponent<BoxCollider>();
            box.center = center;
            box.size = size;
            return box;
        }
        interaction.ringZone = Zone("RingZone", new Vector3(0f, 0.16f, RingZ), new Vector3(1.4f, 0.24f, 1.4f));
        interaction.stageZone = Zone("StageZone", new Vector3(0f, 0.62f, 1.05f), new Vector3(2.5f, 1.15f, 0.4f));
        interaction.crowdZones = new[]
        {
            Zone("CrowdZoneLeft", new Vector3(-1.14f, 0.22f, -0.17f), new Vector3(0.46f, 0.36f, 1.6f)),
            Zone("CrowdZoneRight", new Vector3(1.14f, 0.22f, -0.17f), new Vector3(0.46f, 0.36f, 1.6f)),
            Zone("CrowdZoneFront", new Vector3(0f, 0.17f, -1.2f), new Vector3(2.7f, 0.28f, 0.36f))
        };
    }

    // An original title belt that wraps around the trophy base.
    private static void CreateBelt(Transform belt)
    {
        const float Radius = 0.186f, Y = 0.086f;
        MeshMaker strap = new MeshMaker(), gold = new MeshMaker(), star = new MeshMaker(), red = new MeshMaker(), blue = new MeshMaker();

        const int Parts = 36;
        for (int i = 0; i < Parts; i++)
        {
            float a = Mathf.Lerp(-115f, 115f, (float)i / Parts), b = Mathf.Lerp(-115f, 115f, (float)(i + 1) / Parts);
            Vector3 A(float angle, float y, float r) { return Quaternion.Euler(0f, angle, 0f) * new Vector3(0f, y, -r); }
            strap.QuadPoints(A(b, Y - 0.03f, Radius), A(b, Y + 0.03f, Radius), A(a, Y + 0.03f, Radius), A(a, Y - 0.03f, Radius), FullUV);
            strap.QuadPoints(A(b, Y + 0.03f, Radius), A(b, Y + 0.03f, Radius - 0.01f), A(a, Y + 0.03f, Radius - 0.01f), A(a, Y + 0.03f, Radius), FullUV);
        }

        // Main plate: a shield with ten points, a raised ring, a star and small gems.
        Vector3 front = new Vector3(0f, Y, -Radius);
        gold.At(front).Plate(Outline(20, 0.074f, 0.064f), 0.01f, 0.08f);
        blue.At(front + Vector3.back * 0.01f).Plate(Outline(32, 0.052f, 0.052f), 0.003f, 0.04f);
        gold.At(front + Vector3.back * 0.013f).Plate(Outline(10, 0.044f, 0.0185f), 0.006f, 0.35f);
        red.At(front + Vector3.back * 0.018f).Sphere(0.0085f, 12, 8);
        for (int i = 0; i < 10; i++)
        {
            float w = (i * 36f + 18f) * Mathf.Deg2Rad;
            (i % 2 == 0 ? red : blue).At(front + new Vector3(Mathf.Cos(w) * 0.059f, Mathf.Sin(w) * 0.059f, -0.01f)).Sphere(0.0042f, 8, 6);
        }
        // Two side plates on each side.
        foreach (float angle in new[] { -62f, -36f, 36f, 62f })
        {
            Quaternion turn = Quaternion.Euler(0f, angle, 0f);
            Matrix4x4 place = Matrix4x4.TRS(turn * front + Vector3.up * (Y - (turn * front).y), turn, Vector3.one);
            gold.Matrix = place;
            gold.Plate(Outline(8, 0.031f, 0.031f), 0.007f, 0.12f);
            red.Matrix = place * Matrix4x4.Translate(Vector3.back * 0.007f);
            red.Plate(Outline(10, 0.018f, 0.0075f), 0.003f, 0.3f);
        }
        Part("BeltStrap", belt, strap, Standard("BeltLeather", new Color(0.035f, 0.03f, 0.035f), 0f, 0.42f));
        Part("BeltGold", belt, gold, GoldMetal);
        Part("BeltRedGems", belt, red, Standard("GemRed", new Color(0.8f, 0.02f, 0.06f), 0.3f, 0.92f));
        Part("BeltBlueGems", belt, blue, Standard("GemBlue", new Color(0.03f, 0.12f, 0.62f), 0.3f, 0.9f));
    }

    // Outline with two radii. Equal radii give a polygon, different radii give a star.
    private static Vector2[] Outline(int points, float outer, float inner)
    {
        Vector2[] result = new Vector2[points];
        for (int i = 0; i < points; i++)
        {
            float w = Mathf.PI / 2f + i * Mathf.PI * 2f / points, r = i % 2 == 0 ? outer : inner;
            result[i] = new Vector2(Mathf.Cos(w), Mathf.Sin(w)) * r;
        }
        return result;
    }

    // =====================================================================
    //  Audience
    // =====================================================================

    private static Transform[] CreateAudience(Transform audience)
    {
        Random.InitState(2026);         // the same "random" crowd every time we build
        Transform[] rows = { Group("FrontRow", audience), Group("MiddleRow", audience), Group("BackRow", audience) };
        Transform signs = Group("CrowdSigns", audience);
        Mesh[] bodies = CreatePeopleMeshes();
        Color[] shirts = { Red, Blue, new Color(0.9f, 0.9f, 0.92f), new Color(0.95f, 0.6f, 0.08f), new Color(0.08f, 0.55f, 0.3f), new Color(0.35f, 0.12f, 0.55f), new Color(0.13f, 0.14f, 0.18f) };
        Material[] shirtMaterials = shirts.Select((c, i) => Mat("CrowdShirt" + i, "ARJohnCena/Crowd", m => { m.color = c; m.enableInstancing = true; })).ToArray();

        // Seating: three concrete levels on the left, on the right and in front.
        MeshMaker stands = new MeshMaker(), edges = new MeshMaker();
        var seats = new List<(Vector3 position, int row)>();
        for (int row = 0; row < 3; row++)
        {
            float sideTop = FloorY + 0.045f + row * 0.07f, frontTop = FloorY + 0.02f + row * 0.03f;
            float sideX = 0.98f + row * 0.15f, frontZ = -1.09f - row * 0.115f;
            foreach (int side in new[] { -1, 1 })
            {
                stands.Box(new Vector3(side * sideX, (FloorY + sideTop) / 2f, -0.17f), new Vector3(0.149f, sideTop - FloorY, 1.6f), 0.008f);
                edges.Box(new Vector3(side * (sideX - 0.076f), sideTop - 0.008f, -0.17f), new Vector3(0.005f, 0.008f, 1.56f), 0.001f);
                for (int i = 0; i < 13; i++) seats.Add((new Vector3(side * sideX, sideTop, -0.9f + i * 0.122f), row));
            }
            stands.Box(new Vector3(0f, (FloorY + frontTop) / 2f, frontZ), new Vector3(2.7f, frontTop - FloorY, 0.114f), 0.006f);
            for (int i = 0; i < 21; i++) seats.Add((new Vector3(-1.28f + i * 0.128f, frontTop, frontZ), row));
        }
        Transform seating = Group("Stands", audience);
        Part("StandLevels", seating, stands, Standard("Stands", new Color(0.09f, 0.1f, 0.14f), 0.1f, 0.35f));
        Part("StandLedEdges", seating, edges, Led("LedBlue", Blue, 1.6f), false);

        Material signMaterial = Clear("CrowdSigns", "Signs", Color.white, true);
        Mesh[] signMeshes = Enumerable.Range(0, 6).Select(i => new MeshMaker().At(new Vector3(0f, 0.235f, -0.03f))
            .Quad(0.15f, 0.075f, new Rect((i % 2) * 0.5f, 1f - (i / 2 + 1) / 3f, 0.5f, 1f / 3f)).Save("Sign" + i)).ToArray();

        var people = new List<Transform>();
        for (int i = 0; i < seats.Count; i++)
        {
            Vector3 position = seats[i].position + new Vector3(Random.Range(-0.012f, 0.012f), 0f, Random.Range(-0.014f, 0.014f));
            GameObject person = Part("Person" + i, rows[seats[i].row], bodies[Random.Range(0, bodies.Length)], shirtMaterials[Random.Range(0, shirts.Length)], false);
            person.layer = CrowdLayer;
            Vector3 look = new Vector3(0f, position.y, RingZ) - position;
            person.transform.localPosition = position;
            person.transform.localRotation = Quaternion.LookRotation(look);
            person.transform.localScale = new Vector3(1f, Random.Range(0.88f, 1.1f), 1f);
            people.Add(person.transform);

            // Every ninth person holds a sign. Signs always face outwards or towards the viewer.
            if (i % 9 != 4) continue;
            GameObject sign = Part("CrowdSign" + i, signs, signMeshes[people.Count / 9 % 6], signMaterial, false);
            sign.transform.localPosition = position;
            sign.transform.localRotation = Quaternion.Euler(12f, Mathf.Abs(position.x) > 0.9f && position.z > -1f ? Mathf.Sign(position.x) * 32f : 0f, 0f);
            people.Add(sign.transform);
        }

        CreateBarriers(Group("Barriers", audience));
        return people.ToArray();
    }

    // Six light body shapes: different arms, hair and skin. About 300 triangles each.
    private static Mesh[] CreatePeopleMeshes()
    {
        Color Vertex(float r, float g, float b, float a) { Color c = new Color(r, g, b).linear; c.a = a; return c; }
        Color[] skin = { Vertex(0.93f, 0.72f, 0.56f, 0f), Vertex(0.55f, 0.36f, 0.24f, 0f), Vertex(0.78f, 0.55f, 0.38f, 0f) };
        Color[] hair = { Vertex(0.09f, 0.06f, 0.05f, 0f), Vertex(0.35f, 0.2f, 0.1f, 0f), Vertex(0.75f, 0.58f, 0.3f, 0f) };
        Color trousers = Vertex(0.09f, 0.11f, 0.2f, 0f), shirt = new Color(1f, 1f, 1f, 1f);
        Mesh[] result = new Mesh[6];
        for (int i = 0; i < 6; i++)
        {
            MeshMaker m = new MeshMaker { Color = trousers };
            m.Box(new Vector3(-0.014f, 0.035f, 0f), new Vector3(0.022f, 0.07f, 0.026f), 0.005f);
            m.Box(new Vector3(0.014f, 0.035f, 0f), new Vector3(0.022f, 0.07f, 0.026f), 0.005f);
            m.Color = shirt;
            m.Matrix = Matrix4x4.Scale(new Vector3(1.2f, 1f, 0.8f));
            m.Lathe(9, new Vector2(0.022f, 0.066f), new Vector2(0.026f, 0.1f), new Vector2(0.029f, 0.13f), new Vector2(0.012f, 0.146f), new Vector2(0f, 0.148f));
            m.Color = skin[i % 3];
            m.At(new Vector3(0f, 0.166f, 0.002f)).Sphere(0.0185f, 9, 6);
            m.Color = hair[(i * 2 + i / 3) % 3];
            m.At(new Vector3(0f, 0.17f, -0.003f)).Sphere(0.0192f, 9, 5);
            for (int side = -1; side <= 1; side += 2)
            {
                // 0,3: both arms up. 1,4: one arm up. 2,5: clapping.
                bool up = i % 3 == 0 || (i % 3 == 1 && side == 1);
                Vector3 shoulder = new Vector3(side * 0.033f, 0.132f, 0f), elbow, hand;
                if (up) { elbow = new Vector3(side * 0.05f, 0.165f, 0.004f); hand = new Vector3(side * (0.036f + i * 0.004f), 0.212f, 0.008f); }
                else if (i % 3 == 2) { elbow = new Vector3(side * 0.044f, 0.106f, 0.018f); hand = new Vector3(side * 0.006f, 0.126f, 0.044f); }
                else { elbow = new Vector3(side * 0.043f, 0.102f, 0.004f); hand = new Vector3(side * 0.04f, 0.075f, 0.014f); }
                m.Matrix = Matrix4x4.identity;
                m.Color = shirt;
                m.Tube(0.0085f, 5, shoulder, elbow);
                m.Color = skin[i % 3];
                m.Tube(0.0065f, 5, elbow, hand);
                m.At(hand).Sphere(0.0085f, 6, 4);
            }
            result[i] = m.Save("Person" + i);
        }
        return result;
    }

    // Dark barriers with LED advertising boards between the crowd and the ring.
    private static void CreateBarriers(Transform barriers)
    {
        MeshMaker walls = new MeshMaker(), boards = new MeshMaker();
        const float Top = FloorY + 0.085f;
        foreach (int side in new[] { -1, 1 })
        {
            walls.At(Vector3.zero).Box(new Vector3(side * 0.888f, (FloorY + Top) / 2f, -0.17f), new Vector3(0.018f, Top - FloorY, 1.62f), 0.004f);
            boards.At(new Vector3(side * 0.8785f, FloorY + 0.043f, -0.17f), new Vector3(0f, side * 90f, 0f)).Quad(1.58f, 0.062f, new Rect(0f, 0f, 1.55f, 1f));
        }
        walls.At(Vector3.zero).Box(new Vector3(0f, (FloorY + Top) / 2f, -1.01f), new Vector3(1.78f, Top - FloorY, 0.018f), 0.004f);
        // The board that the viewer sees first: on the front edge of the arena.
        walls.Box(new Vector3(0f, 0.045f, -1.436f), new Vector3(2.84f, 0.09f, 0.016f), 0.004f);
        boards.At(new Vector3(0f, 0.045f, -1.4448f)).Quad(2.8f, 0.074f, new Rect(0f, 0f, 2.35f, 1f));
        Part("BarrierWalls", barriers, walls, DarkMetal);
        Part("LedAdBoards", barriers, boards, LedScreen("LedAdBoards", "LedStrip", new Color(0.01f, 0.02f, 0.1f), new Color(0.55f, 0.02f, 0.06f), new Vector4(260f, 10f), 0.03f, false), false);
    }

    private static Material LedScreen(string name, string mask, Color a, Color b, Vector4 dots, float scroll, bool reveal)
    {
        return Mat(name, "ARJohnCena/LedScreen", m =>
        {
            m.mainTexture = Tex(mask);
            m.SetColor("_ColorA", a);
            m.SetColor("_ColorB", b);
            m.SetColor("_TextColor", reveal ? new Color(1f, 0.82f, 0.32f) : Color.white);
            m.SetVector("_Dots", dots);
            m.SetFloat("_Scroll", scroll);
            m.SetFloat("_UseReveal", reveal ? 1f : 0f);
        });
    }

    // =====================================================================
    //  Entrance stage
    // =====================================================================

    private static void CreateStage(Transform stage)
    {
        const float StageTop = FloorY + 0.15f;
        Transform baseGroup = Group("StageBase", stage);
        Part("StageFloor", baseGroup, new MeshMaker()
            .Box(new Vector3(0f, (FloorY + StageTop) / 2f, 1.0f), new Vector3(2.5f, StageTop - FloorY, 0.4f), 0.012f)
            .Box(new Vector3(0f, StageTop + 0.19f, 1.165f), new Vector3(0.62f, 0.38f, 0.02f), 0.004f), NavyPaint);
        MeshMaker lines = new MeshMaker();
        lines.Box(new Vector3(-0.77f, StageTop - 0.012f, 0.7985f), new Vector3(0.94f, 0.009f, 0.005f), 0.001f);
        lines.Box(new Vector3(0.77f, StageTop - 0.012f, 0.7985f), new Vector3(0.94f, 0.009f, 0.005f), 0.001f);
        foreach (int side in new[] { -1, 1 }) lines.Box(new Vector3(side * 0.33f, StageTop + 0.18f, 1.145f), new Vector3(0.018f, 0.36f, 0.012f), 0.003f);
        Part("StageLedLines", baseGroup, lines, Led("LedRed", Red, 1.8f), false);

        // Main LED wall with a bevelled frame.
        Transform main = Group("MainLEDWall", stage);
        main.localPosition = new Vector3(0f, 0.86f, 1.13f);
        Part("MainWallFrame", main, new MeshMaker().Box(new Vector3(0f, 0f, 0.025f), new Vector3(1.6f, 0.56f, 0.05f), 0.014f), DarkMetal);
        Part("MainWallScreen", main, new MeshMaker().At(new Vector3(0f, 0f, -0.0015f)).Quad(1.545f, 0.505f, FullUV),
            LedScreen("LedMain", "LedMain", new Color(0.005f, 0.015f, 0.1f), new Color(0.02f, 0.16f, 0.85f), new Vector4(190f, 62f), 0f, true), false);

        foreach (int side in new[] { -1, 1 })
        {
            string name = side < 0 ? "LeftLEDPanel" : "RightLEDPanel";
            Transform panel = Group(name, stage);
            panel.localPosition = new Vector3(side * 1.04f, 0.6f, 1.06f);
            panel.localRotation = Quaternion.Euler(0f, side * 20f, 0f);
            Part(name + "Frame", panel, new MeshMaker().Box(new Vector3(0f, 0f, 0.02f), new Vector3(0.39f, 0.76f, 0.04f), 0.012f), DarkMetal);
            Part(name + "Screen", panel, new MeshMaker().At(new Vector3(0f, 0f, -0.0015f)).Quad(0.355f, 0.71f, FullUV),
                LedScreen(name, side < 0 ? "LedLeft" : "LedRight", new Color(0.04f, 0.005f, 0.02f), side < 0 ? new Color(0.75f, 0.02f, 0.08f) : new Color(0.03f, 0.2f, 0.9f), new Vector4(48f, 96f), 0f, false), false);
        }

        // Ramp from the stage down to the ring.
        Transform ramp = Group("EntranceRamp", stage);
        Vector3 L(float x, float y, float z) { return new Vector3(x, y, z); }
        MeshMaker surface = new MeshMaker();
        surface.Polygon(Vector3.up, L(-0.25f, StageTop, 0.8f), L(0.25f, StageTop, 0.8f), L(0.21f, FloorY + 0.012f, 0.53f), L(-0.21f, FloorY + 0.012f, 0.53f));
        foreach (int s in new[] { -1, 1 })
            surface.Polygon(Vector3.right * s, L(s * 0.25f, StageTop, 0.8f), L(s * 0.21f, FloorY + 0.012f, 0.53f), L(s * 0.21f, FloorY, 0.53f), L(s * 0.25f, FloorY, 0.8f));
        Part("RampSurface", ramp, surface, Standard("RampSteel", new Color(0.35f, 0.38f, 0.46f), 0.7f, 0.6f, "BrushedMetal"));
        MeshMaker rampLights = new MeshMaker();
        foreach (int s in new[] { -1, 1 }) rampLights.Tube(0.006f, 6, L(s * 0.245f, StageTop + 0.004f, 0.8f), L(s * 0.206f, FloorY + 0.016f, 0.53f));
        Part("RampLedEdges", ramp, rampLights, Led("LedGold", Gold, 1.8f), false);

        // Trusses: four towers and three beams. The front stays open so the ring is easy to see.
        Transform trusses = Group("StageTrusses", stage);
        MeshMaker t = new MeshMaker(), feet = new MeshMaker();
        const float X = 1.3f, Front = -0.97f, Back = 1.13f;
        foreach (int s in new[] { -1, 1 })
        {
            foreach (float z in new[] { Front, Back })
            {
                t.Truss(L(s * X, FloorY, z), L(s * X, TrussY, z), 0.04f, 0.0042f);
                feet.Box(L(s * X, FloorY + 0.01f, z), new Vector3(0.09f, 0.02f, 0.09f), 0.005f);
                feet.Box(L(s * X, TrussY, z), new Vector3(0.06f, 0.06f, 0.06f), 0.01f);
            }
            t.Truss(L(s * X, TrussY, Front), L(s * X, TrussY, Back), 0.04f, 0.0042f);
        }
        t.Truss(L(-X, TrussY, Back), L(X, TrussY, Back), 0.04f, 0.0042f);
        Part("Trusses", trusses, t, Steel);
        Part("TrussJoints", trusses, feet, DarkMetal);
    }

    // =====================================================================
    //  Lights and effects
    // =====================================================================

    private static void CreateLighting(Transform lights, Transform effects, ArenaLighting lighting, EntranceSequence entrance)
    {
        Transform red = Group("RedSpotlights", lights), blue = Group("BlueSpotlights", lights);
        Transform white = Group("WhiteSpotlights", lights), golden = Group("GoldenSpotlights", lights), ringLights = Group("RingLights", lights);
        Transform beams = Group("LightBeams", effects);

        // Moving heads hang from the trusses. Each one aims at a point near the ring.
        Mesh head = new MeshMaker().Lathe(14, new Vector2(0f, 0.012f), new Vector2(0.02f, 0.01f), new Vector2(0.024f, -0.012f), new Vector2(0.03f, -0.05f), new Vector2(0.025f, -0.052f)).Save("SpotlightHead");
        Mesh lens = new MeshMaker().Lathe(14, new Vector2(0.026f, -0.049f), new Vector2(0f, -0.047f)).Save("SpotlightLens");
        Mesh beam = new MeshMaker().At(Vector3.down * 0.05f).Beam(0.022f, 0.2f, 1.35f, 24).Save("SpotlightBeam");
        var heads = new List<Transform>();
        Transform Head(string name, Transform parent, Vector3 from, Vector3 aim, Material beamMaterial, Material lensMaterial)
        {
            Transform h = Group(name, parent);
            h.localPosition = from;
            h.localRotation = Quaternion.FromToRotation(Vector3.down, aim - from);
            Part(name + "Body", h, head, DarkMetal, false);
            Part(name + "Lens", h, lens, lensMaterial, false);
            Part(name + "Beam", h, beam, beamMaterial, false);
            return h;
        }
        Material BeamMat(string name, Color c, float power, float alpha)
        {
            return Mat(name, "ARJohnCena/Beam", m => { Color k = c * power; k.a = alpha; m.SetColor("_Color", k); });
        }
        Material redBeam = BeamMat("BeamRed", Red, 1.5f, 0.42f), blueBeam = BeamMat("BeamBlue", new Color(0.1f, 0.4f, 1f), 1.5f, 0.42f);
        Material whiteBeam = BeamMat("BeamWhite", new Color(1f, 0.96f, 0.88f), 1f, 0.17f), goldBeam = BeamMat("BeamGold", Gold, 1.2f, 0.24f);
        Material redLens = Led("LedRed", Red, 1.8f), blueLens = Led("LedBlue", Blue, 1.6f), whiteLens = Led("LedWhite", new Color(1f, 0.95f, 0.85f), 1.6f), goldLens = Led("LedGold", Gold, 1.8f);

        for (int i = 0; i < 3; i++)
        {
            float z = -0.72f + i * 0.55f;
            heads.Add(Head("RedHead" + i, red, new Vector3(-1.3f, TrussY - 0.035f, z), new Vector3(-0.35f, 0.2f, z * 0.6f), redBeam, redLens));
            heads.Add(Head("BlueHead" + i, blue, new Vector3(1.3f, TrussY - 0.035f, z), new Vector3(0.35f, 0.2f, z * 0.6f), blueBeam, blueLens));
        }
        for (int i = 0; i < 4; i++)
        {
            float x = -0.9f + i * 0.6f;
            bool isRed = i % 2 == 1;
            heads.Add(Head((isRed ? "RedStageHead" : "BlueStageHead") + i, isRed ? red : blue, new Vector3(x, TrussY - 0.035f, 1.1f), new Vector3(x * 0.8f, 0.2f, 0.1f), isRed ? redBeam : blueBeam, isRed ? redLens : blueLens));
        }

        // Fixed white and golden beams that point at the champion.
        Vector3 championPoint = new Vector3(0f, 0.55f, RingZ + 0.3f);
        var fixedBeams = new List<GameObject>();
        foreach (int s in new[] { -1, 1 })
        {
            Transform w = Head("WhiteHead" + (s < 0 ? "L" : "R"), white, new Vector3(s * 1.28f, TrussY - 0.035f, -0.45f), championPoint, whiteBeam, whiteLens);
            Transform g = Head("GoldenHead" + (s < 0 ? "L" : "R"), golden, new Vector3(s * 0.45f, TrussY - 0.035f, 1.1f), championPoint, goldBeam, goldLens);
            fixedBeams.Add(w.GetChild(2).gameObject);
            fixedBeams.Add(g.GetChild(2).gameObject);
        }

        // Light bars above the stands: glowing meshes, no extra real lights.
        MeshMaker bars = new MeshMaker();
        foreach (int s in new[] { -1, 1 })
            for (int i = 0; i < 4; i++) bars.Box(new Vector3(s * 1.3f, TrussY - 0.028f, -0.86f + i * 0.55f), new Vector3(0.02f, 0.01f, 0.16f), 0.003f);
        Part("RingLightBars", ringLights, bars, whiteLens, false);

        // The only three real spotlights.
        lighting.ringLight = Spot("RingSpotLight", white, new Vector3(0f, 1.75f, RingZ - 0.35f), new Vector3(0f, 0.25f, RingZ), new Color(1f, 0.95f, 0.86f), 70f, 2.2f);
        lighting.redLight = Spot("RedSpotLight", red, new Vector3(-1.25f, 1.45f, -0.5f), new Vector3(-0.15f, 0.2f, RingZ), Red, 62f, 2.5f);
        lighting.blueLight = Spot("BlueSpotLight", blue, new Vector3(1.25f, 1.45f, -0.5f), new Vector3(0.15f, 0.2f, RingZ), new Color(0.12f, 0.35f, 1f), 62f, 2.5f);
        lighting.movingHeads = heads.ToArray();

        // Glowing halo behind the champion and a floor pool on the stage.
        MeshMaker halo = new MeshMaker();
        halo.At(new Vector3(0f, 0.72f, RingZ + 0.39f)).Quad(1.0f, 1.15f, FullUV);
        fixedBeams.Add(Part("ChampionHalo", beams, halo, Glow("HaloBlue", "Glow", new Color(0.12f, 0.35f, 1f, 0.42f), true), false));
        MeshMaker pool = new MeshMaker().At(new Vector3(0f, FloorY + 0.156f, 1.0f), new Vector3(90f, 0f, 0f)).Quad(1.5f, 0.55f, FullUV);
        Part("StageLightPool", beams, pool, Glow("PoolGold", "Glow", new Color(1f, 0.55f, 0.15f, 0.55f), true), false);
        lighting.ringBeams = fixedBeams.ToArray();

        CreateParticles(effects, lighting, entrance);
    }

    private static Light Spot(string name, Transform parent, Vector3 from, Vector3 aim, Color color, float angle, float intensity)
    {
        Light light = Group(name, parent).gameObject.AddComponent<Light>();
        light.transform.localPosition = from;
        light.transform.localRotation = Quaternion.LookRotation(aim - from);
        light.type = LightType.Spot;
        light.color = color;
        light.spotAngle = angle;
        light.range = 0.34f;                    // meters, not arena units
        light.intensity = intensity;
        light.renderMode = LightRenderMode.ForcePixel;
        light.cullingMask = ~(1 << CrowdLayer);  // skipping the crowd saves many draw calls
        return light;
    }

    private static void CreateParticles(Transform effects, ArenaLighting lighting, EntranceSequence entrance)
    {
        Transform smokeGroup = Group("Smoke", effects), sparkGroup = Group("Sparks", effects), confettiGroup = Group("Confetti", effects), flashGroup = Group("CameraFlashes", effects);
        Material smokeMaterial = Clear("Smoke", "Smoke", Color.white, false);
        Material sparkMaterial = Glow("Sparks", "Glow", new Color(2.2f, 1.6f, 0.9f, 1f), false);
        Material flashMaterial = Glow("CameraFlash", "Flash", new Color(2f, 2f, 2.2f, 1f), false);

        var smoke = new List<ParticleSystem>();
        var sparks = new List<ParticleSystem>();
        foreach (int s in new[] { -1, 1 })
        {
            string side = s < 0 ? "Left" : "Right";
            ParticleSystem p = Particles("Smoke" + side, smokeGroup, new Vector3(s * 0.42f, FloorY + 0.17f, 1.0f), smokeMaterial, 40, true, 2.4f, 4f, 0.03f, 0.08f, 0.2f, 0.36f, 7f);
            var main = p.main;
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.55f, 0.65f, 0.95f, 0.2f), new Color(0.95f, 0.85f, 0.8f, 0.28f));
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            Box(p, new Vector3(0.6f, 0.02f, 0.2f));
            Drift(p, new Vector3(0f, 0.035f, -0.05f), 0.03f);
            Grow(p, 0.5f, 1.4f);
            Fade(p, 0.25f, 0.6f);
            smoke.Add(p);

            ParticleSystem f = Particles("Sparks" + side, sparkGroup, new Vector3(s * 0.62f, FloorY + 0.16f, 0.9f), sparkMaterial, 260, false, 0.5f, 1.05f, 0.75f, 1.25f, 0.012f, 0.026f, 110f);
            var fountain = f.main;
            fountain.duration = 2.2f;
            fountain.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.85f, 0.45f), new Color(1f, 0.55f, 0.15f));
            var shape = f.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 13f;
            shape.radius = 0.008f;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            Push(f, new Vector3(0f, -1.7f, 0f));
            Fade(f, 0.02f, 0.6f);
            var renderer = f.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.velocityScale = 0.05f;
            renderer.lengthScale = 1.6f;
            sparks.Add(f);
        }

        ParticleSystem confetti = Particles("ConfettiFall", confettiGroup, new Vector3(0f, 1.42f, RingZ), Clear("Confetti", null, Color.white, false), 300, false, 3.2f, 4.6f, 0f, 0.05f, 0.012f, 0.024f, 95f);
        var fall = confetti.main;
        fall.duration = 3f;
        fall.startRotation3D = true;
        fall.startRotationX = fall.startRotationY = fall.startRotationZ = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        Gradient mix = new Gradient { mode = GradientMode.Fixed };
        mix.SetKeys(new[] { new GradientColorKey(Gold, 0.55f), new GradientColorKey(new Color(1f, 0.9f, 0.55f), 0.7f), new GradientColorKey(Red, 0.82f), new GradientColorKey(new Color(0.2f, 0.45f, 1f), 0.92f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
        fall.startColor = new ParticleSystem.MinMaxGradient(mix) { mode = ParticleSystemGradientMode.RandomColor };
        Box(confetti, new Vector3(1.6f, 0.05f, 1.5f));
        Drift(confetti, new Vector3(0f, -0.3f, 0f), 0.07f);
        Fade(confetti, 0.02f, 0.85f);
        var spin = confetti.rotationOverLifetime;
        spin.enabled = true;
        spin.separateAxes = true;
        spin.x = spin.y = spin.z = new ParticleSystem.MinMaxCurve(-5f, 5f);
        var confettiRenderer = confetti.GetComponent<ParticleSystemRenderer>();
        confettiRenderer.renderMode = ParticleSystemRenderMode.Mesh;
        confettiRenderer.mesh = new MeshMaker().Quad(1f, 0.6f, FullUV).Save("ConfettiPiece");

        ParticleSystem dust = Particles("AtmosphericDust", smokeGroup, new Vector3(0f, 0.8f, 0f), Glow("Dust", "Glow", new Color(1f, 0.9f, 0.75f, 0.5f), true), 60, true, 4f, 7f, 0f, 0.02f, 0.006f, 0.014f, 9f);
        Box(dust, new Vector3(2.4f, 1.1f, 2f));
        Drift(dust, Vector3.zero, 0.03f);
        Fade(dust, 0.3f, 0.7f);

        // Flashes start in random places above the three stands (left, right and front).
        ParticleSystem flashes = Particles("CrowdFlashes", flashGroup, new Vector3(0f, 0.36f, -0.2f), flashMaterial, 40, true, 0.08f, 0.16f, 0f, 0f, 0.1f, 0.22f, 22f);
        var flashShape = flashes.shape;
        flashShape.enabled = true;
        flashShape.shapeType = ParticleSystemShapeType.BoxEdge;
        flashShape.scale = new Vector3(2.3f, 0.1f, 2.1f);

        entrance.smoke = smoke.ToArray();
        entrance.sparks = sparks.ToArray();
        entrance.confetti = confetti;
        entrance.dust = dust;
        lighting.cameraFlashes = flashes;
    }

    // Common particle settings. Local space keeps the particles attached to the printed card.
    private static ParticleSystem Particles(string name, Transform parent, Vector3 position, Material material, int max, bool loop, float lifeMin, float lifeMax, float speedMin, float speedMax, float sizeMin, float sizeMax, float rate)
    {
        ParticleSystem p = Group(name, parent).gameObject.AddComponent<ParticleSystem>();
        p.transform.localPosition = position;
        p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = p.main;
        main.playOnAwake = false;
        main.loop = loop;
        main.maxParticles = max;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;     // particles resize with the arena
        main.gravityModifier = 0f;                                  // we use a local force instead
        main.startLifetime = new ParticleSystem.MinMaxCurve(lifeMin, lifeMax);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speedMin, speedMax);
        main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
        var emission = p.emission;
        emission.rateOverTime = rate;
        var shape = p.shape;
        shape.enabled = false;
        var renderer = p.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.maxParticleSize = 2f;
        return p;
    }

    private static void Box(ParticleSystem p, Vector3 size)
    {
        var shape = p.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = size;
    }

    private static void Drift(ParticleSystem p, Vector3 speed, float random)
    {
        var v = p.velocityOverLifetime;
        v.enabled = true;
        v.space = ParticleSystemSimulationSpace.Local;
        v.x = new ParticleSystem.MinMaxCurve(speed.x - random, speed.x + random);
        v.y = new ParticleSystem.MinMaxCurve(speed.y - random * 0.5f, speed.y + random * 0.5f);
        v.z = new ParticleSystem.MinMaxCurve(speed.z - random, speed.z + random);
    }

    private static void Push(ParticleSystem p, Vector3 force)
    {
        var f = p.forceOverLifetime;
        f.enabled = true;
        f.space = ParticleSystemSimulationSpace.Local;
        f.x = force.x;
        f.y = force.y;
        f.z = force.z;
    }

    private static void Grow(ParticleSystem p, float from, float to)
    {
        var s = p.sizeOverLifetime;
        s.enabled = true;
        s.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, from, 1f, to));
    }

    private static void Fade(ParticleSystem p, float fullAt, float fadeAt)
    {
        Gradient g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, fullAt), new GradientAlphaKey(1f, fadeAt), new GradientAlphaKey(0f, 1f) });
        var c = p.colorOverLifetime;
        c.enabled = true;
        c.color = g;
    }

    // =====================================================================
    //  Audio
    // =====================================================================

    private static void CreateAudio(Transform audioGroup, GameObject target, ArenaAudioManager audio)
    {
        AudioSource Source(GameObject owner)
        {
            AudioSource source = owner.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;       // 2D sound: same volume everywhere in the classroom
            return source;
        }
        audio.crowdSource = Source(Group("CrowdAudio", audioGroup).gameObject);
        audio.bellSource = Source(Group("BellAudio", audioGroup).gameObject);
        audio.entranceSource = Source(Group("EntranceAudio", audioGroup).gameObject);
        audio.effectsSource = Source(Group("EffectsAudio", audioGroup).gameObject);
        audio.buttonSource = Source(target);

        AudioClip Clip(string name) { return Load<AudioClip>("Audio/" + name + ".wav"); }
        audio.crowdAmbience = Clip("CrowdAmbience");
        audio.crowdCheer = Clip("CrowdCheer");
        audio.applause = Clip("Applause");
        audio.ringBell = Clip("RingBell");
        audio.entranceWhoosh = Clip("EntranceWhoosh");
        audio.sparksFirework = Clip("SparksFirework");
        audio.buttonClick = Clip("UIClick");
        audio.entranceSting = Clip("EntranceAnthem");
    }

    // =====================================================================
    //  User interface
    // =====================================================================

    private static UIController CreateUI()
    {
        // LegacyRuntime.ttf is the built-in font of new Unity versions. Arial.ttf is the old name.
        try { font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); }
        catch (System.ArgumentException) { font = Resources.GetBuiltinResource<Font>("Arial.ttf"); }

        GameObject canvasObject = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObject.layer = 5;
        canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        UIController ui = canvasObject.AddComponent<UIController>();
        RectTransform canvas = (RectTransform)canvasObject.transform;
        Color gold = new Color(1f, 0.77f, 0.22f), grey = new Color(0.72f, 0.78f, 0.9f);

        // Header (top left).
        RectTransform header = Panel("Header", canvas, "UI_Panel", new Vector2(0f, 1f), new Vector2(28f, -24f), new Vector2(520f, 104f));
        Bar(header, "RedAccent", Red, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0f), new Vector2(10f, -26f));
        Label("Title", header, "JOHN CENA <color=#FFC438>AR</color>", 46, Color.white, TextAnchor.MiddleLeft, new Vector2(34f, 26f), new Vector2(-16f, -6f), true);
        Label("Subtitle", header, "CHAMPIONSHIP ARENA EXPERIENCE", 19, grey, TextAnchor.MiddleLeft, new Vector2(36f, 8f), new Vector2(-16f, -66f), true);

        // Tracking status (top right) and the scan frame (centre).
        RectTransform status = Panel("TrackingStatus", canvas, "UI_Panel", new Vector2(1f, 1f), new Vector2(-28f, -24f), new Vector2(720f, 72f));
        ui.statusDot = Picture("StatusDot", status, null, new Vector2(0f, 0.5f), new Vector2(38f, 0f), new Vector2(18f, 18f));
        ui.statusDot.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
        ui.statusText = Label("StatusText", status, "Point your camera at the John Cena target...", 27, Color.white, TextAnchor.MiddleLeft, new Vector2(66f, 4f), new Vector2(-18f, -4f), true);
        ui.statusText.resizeTextForBestFit = true;
        ui.statusText.resizeTextMaxSize = 27;

        RectTransform scan = Rect("ScanHint", canvas, new Vector2(0.5f, 0.5f), new Vector2(0f, 30f), new Vector2(640f, 480f));
        Picture("ScanFrame", scan, "UI_ScanFrame", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(640f, 480f));
        ui.scanHint = scan.gameObject;

        // Bottom control bar.
        RectTransform panel = Panel("ControlPanel", canvas, "UI_Panel", new Vector2(0.5f, 0f), new Vector2(0f, 24f), new Vector2(1840f, 156f));
        ui.controlPanel = panel.gameObject.AddComponent<CanvasGroup>();
        HorizontalLayoutGroup layout = panel.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.padding = new RectOffset(20, 20, 16, 16);
        layout.spacing = 12f;
        layout.childControlWidth = layout.childControlHeight = layout.childForceExpandWidth = layout.childForceExpandHeight = true;

        ui.replayButton = ActionButton(panel, "ReplayButton", "Icon_Replay", "REPLAY", gold, out _, out _);
        ui.bellButton = ActionButton(panel, "BellButton", "Icon_Bell", "RING BELL", Color.white, out _, out _);
        ui.cheerButton = ActionButton(panel, "CheerButton", "Icon_Cheer", "CHEER", Color.white, out _, out _);
        ui.lightsButton = ActionButton(panel, "LightsButton", "Icon_Lights", "LIGHTS: SHOW", Color.white, out ui.lightsLabel, out _);
        ui.soundButton = ActionButton(panel, "SoundButton", "Icon_Sound", "SOUND: ON", Color.white, out ui.soundLabel, out ui.soundIcon);
        ui.biggerButton = ActionButton(panel, "SizePlusButton", "Icon_Plus", "SIZE +", Color.white, out _, out _);
        ui.smallerButton = ActionButton(panel, "SizeMinusButton", "Icon_Minus", "SIZE -", Color.white, out _, out _);
        ui.resetButton = ActionButton(panel, "ResetButton", "Icon_Reset", "RESET VIEW", Color.white, out _, out _);
        ui.actionButton = ActionButton(panel, "ActionButton", "Icon_Action", "ACTION", gold, out _, out _);
        ui.infoButton = ActionButton(panel, "InfoButton", "Icon_Info", "INFO", gold, out _, out _);
        ui.soundOnSprite = Spr("Icon_Sound");
        ui.soundOffSprite = Spr("Icon_Mute");

        // Information card.
        RectTransform card = Panel("InformationCard", canvas, "UI_Card", new Vector2(0.5f, 0.5f), new Vector2(0f, 40f), new Vector2(1320f, 740f));
        ui.informationCard = card.gameObject;
        Label("CardTitle", card, "JOHN CENA", 58, gold, TextAnchor.UpperLeft, new Vector2(500f, 0f), new Vector2(-110f, -30f), true);
        Bar(card, "TitleLine", Red, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(500f, -108f), new Vector2(-44f, -103f));
        Image photo = Picture("Photograph", card, "ChampionPortrait", new Vector2(0f, 0.5f), new Vector2(252f, 14f), new Vector2(420f, 560f));
        photo.preserveAspect = true;
        Text credit = Label("PhotoCredit", card, "Photo: Miguel Discart, CC BY-SA 2.0 (cropped)", 17, grey, TextAnchor.LowerCenter, new Vector2(42f, 28f), new Vector2(-858f, 0f), false);
        credit.rectTransform.anchorMax = new Vector2(1f, 0f);
        credit.rectTransform.offsetMax = new Vector2(-858f, 70f);
        ui.factLabels = Label("FactLabels", card, "", 27, gold, TextAnchor.UpperLeft, new Vector2(500f, 0f), new Vector2(-560f, -128f), true);
        ui.factValues = Label("FactValues", card, "", 27, Color.white, TextAnchor.UpperLeft, new Vector2(760f, 0f), new Vector2(-40f, -128f), false);
        ui.factLabels.lineSpacing = ui.factValues.lineSpacing = 1.12f;
        ui.careerText = Label("CareerText", card, "", 23, grey, TextAnchor.UpperLeft, new Vector2(500f, 24f), new Vector2(-44f, -472f), false);
        ui.careerText.lineSpacing = 1.1f;

        RectTransform close = Panel("CloseButton", card, "UI_Button", new Vector2(1f, 1f), new Vector2(-22f, -20f), new Vector2(76f, 68f));
        ui.closeButton = close.gameObject.AddComponent<Button>();
        Label("CloseLabel", close, "X", 36, Color.white, TextAnchor.MiddleCenter, Vector2.zero, Vector2.zero, true);
        card.gameObject.SetActive(false);
        return ui;
    }

    private static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
    {
        RectTransform rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.gameObject.layer = 5;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return rect;
    }

    private static RectTransform Panel(string name, Transform parent, string sprite, Vector2 anchor, Vector2 position, Vector2 size)
    {
        RectTransform rect = Rect(name, parent, anchor, position, size);
        Image image = rect.gameObject.AddComponent<Image>();
        image.sprite = Spr(sprite);
        image.type = Image.Type.Sliced;
        return rect;
    }

    private static Image Picture(string name, Transform parent, string sprite, Vector2 anchor, Vector2 position, Vector2 size)
    {
        RectTransform rect = Rect(name, parent, anchor, position, size);
        rect.pivot = Vector2.one * 0.5f;
        Image image = rect.gameObject.AddComponent<Image>();
        if (sprite != null) image.sprite = Spr(sprite);
        image.raycastTarget = false;
        return image;
    }

    private static void Bar(Transform parent, string name, Color color, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
    {
        Image image = Picture(name, parent, null, Vector2.zero, Vector2.zero, Vector2.zero);
        image.color = color;
        image.rectTransform.anchorMin = anchorMin;
        image.rectTransform.anchorMax = anchorMax;
        image.rectTransform.offsetMin = offsetMin;
        image.rectTransform.offsetMax = offsetMax;
    }

    // Text that fills its parent, minus the given offsets.
    private static Text Label(string name, Transform parent, string content, int size, Color color, TextAnchor align, Vector2 offsetMin, Vector2 offsetMax, bool bold)
    {
        RectTransform rect = Rect(name, parent, Vector2.zero, Vector2.zero, Vector2.zero);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
        Text text = rect.gameObject.AddComponent<Text>();
        text.font = font;
        text.text = content;
        text.fontSize = size;
        text.color = color;
        text.alignment = align;
        text.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        text.raycastTarget = false;
        return text;
    }

    private static Button ActionButton(Transform parent, string name, string icon, string label, Color tint, out Text labelText, out Image iconImage)
    {
        RectTransform rect = Panel(name, parent, "UI_Button", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(190f, 124f));
        Button button = rect.gameObject.AddComponent<Button>();
        ColorBlock colors = button.colors;
        colors.highlightedColor = new Color(0.8f, 0.88f, 1f);
        colors.pressedColor = new Color(1f, 0.45f, 0.45f);
        colors.selectedColor = Color.white;
        colors.disabledColor = Color.white;     // the CanvasGroup already makes the bar transparent
        button.colors = colors;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        iconImage = Picture("Icon", rect, icon, new Vector2(0.5f, 1f), new Vector2(0f, -46f), new Vector2(58f, 58f));
        iconImage.color = tint;
        labelText = Label("Label", rect, label, 21, tint, TextAnchor.LowerCenter, new Vector2(4f, 13f), new Vector2(-4f, 0f), true);
        return button;
    }

    private static void CreateEventSystem()
    {
        GameObject existing = GameObject.Find("EventSystem");
        if (existing != null) Object.DestroyImmediate(existing);
        GameObject eventSystem = new GameObject("EventSystem", typeof(EventSystem));
        eventSystem.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
    }

    // =====================================================================
    //  Scene rendering settings
    // =====================================================================

    private static void ConfigureRendering()
    {
        RenderSettings.skybox = null;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.2f, 0.24f, 0.36f);
        RenderSettings.ambientEquatorColor = new Color(0.13f, 0.14f, 0.2f);
        RenderSettings.ambientGroundColor = new Color(0.05f, 0.05f, 0.08f);
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
        RenderSettings.customReflectionTexture = CreateReflections();
        RenderSettings.reflectionIntensity = 0.75f;
        SetPreviewGlow();
    }

    // A tiny studio picture for metal reflections: dark room with bright light bars.
    private static Cubemap CreateReflections()
    {
        string path = Root + "/Materials/ArenaReflections.cubemap";
        Cubemap cube = AssetDatabase.LoadAssetAtPath<Cubemap>(path);
        if (cube != null) return cube;
        const int Size = 64;
        cube = new Cubemap(Size, TextureFormat.RGBA32, true);
        for (int face = 0; face < 6; face++)
        {
            Color[] pixels = new Color[Size * Size];
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float u = (float)x / Size, v = 1f - (float)y / Size;
                    Color c = Color.Lerp(new Color(0.03f, 0.035f, 0.06f), new Color(0.22f, 0.27f, 0.42f), v);
                    if (face == 2) c = Mathf.Repeat(u * 3f, 1f) < 0.35f ? Color.white : new Color(0.25f, 0.3f, 0.42f);
                    else if (face == 3) c = new Color(0.04f, 0.04f, 0.06f);
                    else if (v > 0.62f && v < 0.74f) c = new Color(1f, 0.95f, 0.88f);
                    pixels[y * Size + x] = c;
                }
            cube.SetPixels(pixels, (CubemapFace)face);
        }
        cube.Apply(true);
        cube.SmoothEdges(2);
        AssetDatabase.CreateAsset(cube, path);
        return cube;
    }

    /// <summary>Shows the glowing parts in the Scene view while the game is not running.</summary>
    [InitializeOnLoadMethod]
    private static void SetPreviewGlow()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        Shader.SetGlobalFloat("_ArenaBeamGlow", 1f);
        Shader.SetGlobalFloat("_ArenaLedGlow", 1f);
        Shader.SetGlobalFloat("_ArenaNameReveal", 1f);
    }
}
