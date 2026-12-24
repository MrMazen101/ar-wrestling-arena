using System.IO;
using UnityEditor;
using UnityEditor.Media;
using UnityEditor.SceneManagement;
using Unity.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Builds the no-camera demo scene and records it as a video.</summary>
public static class DemoBuilder
{
    public const string DemoScene = "Assets/_Project/Scenes/ARJohnCenaDemo.unity";
    private const string Root = "Assets/_Project/";
    private const int Width = 1920, Height = 1080, Rate = 30, AudioRate = 48000;

    [MenuItem("Tools/AR John Cena/Build Demo Scene (no camera)")]
    public static void BuildDemoScene()
    {
        AssetDatabase.CopyAsset(ARJohnCenaBuilder.ScenePath, DemoScene);
        var scene = EditorSceneManager.OpenScene(DemoScene);
        GameObject arCamera = GameObject.Find("ARCamera"), target = GameObject.Find("ImageTarget"), canvas = GameObject.Find("Canvas");
        // Remove every Vuforia part, so this scene never opens the webcam.
        Object.DestroyImmediate(arCamera);
        foreach (MonoBehaviour part in target.GetComponents<MonoBehaviour>())
            if (part.GetType().Namespace == "Vuforia") Object.DestroyImmediate(part);

        Camera camera = new GameObject("DemoCamera", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
        camera.tag = "MainCamera";
        camera.fieldOfView = 42f;
        camera.nearClipPlane = 0.02f;
        camera.farClipPlane = 10f;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.03f, 0.025f, 0.025f);
        camera.allowHDR = false;
        target.GetComponent<ChampionInfo>().arCamera = camera;

        Flat("DemoTable", null, 2.2f, 2.2f, -0.002f, "DemoTable", new Color(0.5f, 0.47f, 0.45f), 2000, 2f);
        Flat("PrintedCard", target.transform, 0.3f, 0.225f, 0.0006f, "AR_JohnCena_Target", new Color(0.86f, 0.86f, 0.86f), 2001, 1f);
        Transform arena = target.transform.Find("ArenaRoot");
        GameObject shadow = Flat("DemoShadow", arena, 3.7f, 3.5f, 0.012f, "ContactShadow", new Color(1f, 1f, 1f, 0.8f), 2950, 1f);
        shadow.transform.localPosition += new Vector3(0f, 0f, -0.1f);

        RectTransform box = new GameObject("DemoCaption", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
        box.gameObject.layer = 5;
        box.SetParent(canvas.transform, false);
        box.anchorMin = box.anchorMax = box.pivot = new Vector2(0.5f, 0f);
        box.anchoredPosition = new Vector2(0f, 192f);
        box.sizeDelta = new Vector2(1180f, 62f);
        Image image = box.GetComponent<Image>();
        image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Root + "Art/UI_Panel.png");
        image.type = Image.Type.Sliced;
        image.raycastTarget = false;
        Text text = new GameObject("Text", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
        text.gameObject.layer = 5;
        text.rectTransform.SetParent(box, false);
        text.rectTransform.anchorMin = Vector2.zero;
        text.rectTransform.anchorMax = Vector2.one;
        text.rectTransform.offsetMin = text.rectTransform.offsetMax = Vector2.zero;
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = 29;
        text.fontStyle = FontStyle.Bold;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = new Color(1f, 0.8f, 0.3f);
        text.raycastTarget = false;

        DemoMode demo = new GameObject("DemoMode").AddComponent<DemoMode>();
        demo.tracking = target.GetComponent<ARTrackingController>();
        demo.ui = canvas.GetComponent<UIController>();
        demo.imageTarget = target.transform;
        demo.demoCamera = camera;
        demo.caption = text;
        demo.captionBox = box.gameObject;
        demo.interaction = target.GetComponent<ArenaInteraction>();
        demo.arenaRoot = arena;
        Image marker = new GameObject("TapMarker", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        marker.gameObject.layer = 5;
        marker.rectTransform.SetParent(canvas.transform, false);
        marker.rectTransform.sizeDelta = Vector2.one * 90f;
        marker.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Root + "Art/UI_TapMarker.png");
        marker.raycastTarget = false;
        marker.gameObject.SetActive(false);
        demo.tapMarker = marker.rectTransform;
        EditorSceneManager.SaveScene(scene);
        Debug.Log("AR John Cena: demo scene built.");
    }

    // A flat picture that lies on the table.
    private static GameObject Flat(string name, Transform parent, float width, float height, float y, string texture, Color color, int queue, float tiling)
    {
        string path = Root + "Materials/" + name + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null) { material = new Material(Shader.Find("ARJohnCena/Transparent")); AssetDatabase.CreateAsset(material, path); }
        material.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "Art/" + texture + ".png");
        material.mainTextureScale = Vector2.one * tiling;
        material.color = color;
        material.SetFloat("_ZWrite", queue < 2500 ? 1f : 0f);
        material.renderQueue = queue;
        EditorUtility.SetDirty(material);
        Mesh mesh = new MeshMaker().At(Vector3.zero, new Vector3(90f, 0f, 0f)).Quad(width, height, new Rect(0f, 0f, 1f, 1f)).Save(name);
        GameObject flat = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        flat.transform.SetParent(parent, false);
        flat.transform.localPosition = new Vector3(0f, y, 0f);
        flat.GetComponent<MeshFilter>().sharedMesh = mesh;
        flat.GetComponent<MeshRenderer>().sharedMaterial = material;
        return flat;
    }

    // ------------------------------------------------------------------ play without the webcam

    /// <summary>Opens the demo scene and plays it with the webcam switched off.</summary>
    [MenuItem("Tools/AR John Cena/Play Demo (webcam off)")]
    public static void PlayDemo()
    {
        EditorSceneManager.OpenScene(DemoScene);
        HoldVuforia(true);
        EditorApplication.EnterPlaymode();
    }

    /// <summary>true: Vuforia does not start by itself in Play Mode, so it cannot open the webcam.</summary>
    public static void HoldVuforia(bool hold)
    {
        var config = new SerializedObject(AssetDatabase.LoadMainAssetAtPath("Assets/Resources/VuforiaConfiguration.asset"));
        config.FindProperty("vuforia.delayedInitialization").boolValue = hold;
        config.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssetIfDirty(config.targetObject);
    }

    // ------------------------------------------------------------------ video

    /// <summary>mode: "timeline" only writes caption times, "video" renders the MP4.</summary>
    public static void Arm(string mode, string folder)
    {
        SessionState.SetString("DemoRecord", mode);
        SessionState.SetString("DemoFolder", folder);
        EditorSceneManager.OpenScene(DemoScene);
    }

    [InitializeOnLoadMethod]
    private static void Hook()
    {
        EditorApplication.playModeStateChanged += state =>
        {
            if (state == PlayModeStateChange.EnteredEditMode) HoldVuforia(false);   // the real app needs Vuforia
            string mode = SessionState.GetString("DemoRecord", "");
            if (state != PlayModeStateChange.EnteredPlayMode || mode == "") return;
            SessionState.EraseString("DemoRecord");
            Begin(mode, SessionState.GetString("DemoFolder", ""));
        };
    }

    private static void Begin(string mode, string folder)
    {
        Time.captureFramerate = Rate;
        DemoMode demo = Object.FindAnyObjectByType<DemoMode>();
        string last = "", times = "";
        if (mode == "timeline")
        {
            demo.demoCamera.cullingMask = 0;
            void Tick()
            {
                float t = Time.timeSinceLevelLoad;
                if (demo.caption.text != last) { last = demo.caption.text; times += t.ToString("0.0000", System.Globalization.CultureInfo.InvariantCulture) + "\t" + last + "\n"; }
                if (t < DemoMode.Length) return;
                Canvas.willRenderCanvases -= Tick;
                File.WriteAllText(folder + "/timeline.txt", times);
                EditorApplication.isPlaying = false;
            }
            Canvas.willRenderCanvases += Tick;
            return;
        }

        byte[] raw = File.ReadAllBytes(folder + "/mix.f32");         // stereo float samples
        float[] sound = new float[raw.Length / 4];
        System.Buffer.BlockCopy(raw, 0, sound, 0, raw.Length);

        RenderTexture msaa = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 8 };
        RenderTexture flat = new RenderTexture(Width, Height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        Texture2D frame = new Texture2D(Width, Height, TextureFormat.RGBA32, false);

        // The interface gets its own camera, so it is always drawn on top of the arena.
        demo.demoCamera.targetTexture = msaa;
        demo.demoCamera.cullingMask &= ~(1 << 5);
        demo.demoCamera.depth = 0;
        Camera uiCamera = new GameObject("RecorderUICamera").AddComponent<Camera>();
        uiCamera.clearFlags = CameraClearFlags.Depth;
        uiCamera.cullingMask = 1 << 5;
        uiCamera.depth = 1;
        uiCamera.targetTexture = msaa;
        uiCamera.allowHDR = false;
        uiCamera.transform.position = new Vector3(0f, 500f, 0f);
        Canvas canvas = demo.ui.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = uiCamera;
        canvas.planeDistance = 5f;

        var video = new VideoTrackEncoderAttributes(new H264EncoderAttributes { gopSize = 60, numConsecutiveBFrames = 2, profile = VideoEncodingProfile.H264High })
        { frameRate = new MediaRational(Rate), width = Width, height = Height, targetBitRate = 9000000 };
        var audio = new AudioTrackAttributes { sampleRate = new MediaRational(AudioRate), channelCount = 2, language = "en" };
        MediaEncoder encoder = new MediaEncoder(folder + "/demo.mp4", video, audio);
        int perFrame = AudioRate / Rate, count = 0;
        var samples = new NativeArray<float>(perFrame * 2, Allocator.Persistent);

        void AfterRender(Camera rendered)
        {
            if (rendered != uiCamera) return;
            float t = Time.timeSinceLevelLoad;
            Graphics.Blit(msaa, flat);
            RenderTexture.active = flat;
            frame.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            RenderTexture.active = null;
            encoder.AddFrame(frame);
            int start = Mathf.RoundToInt(t * AudioRate) * 2;
            for (int i = 0; i < samples.Length; i++) samples[i] = start + i < sound.Length ? sound[start + i] : 0f;
            encoder.AddSamples(samples);
            count++;
            if (count % 60 == 0) File.WriteAllText(folder + "/progress.txt", count + " frames, t=" + t);
            if (t < DemoMode.Length) return;
            Camera.onPostRender -= AfterRender;
            encoder.Dispose();
            samples.Dispose();
            File.WriteAllText(folder + "/progress.txt", "DONE " + count + " frames");
            EditorApplication.isPlaying = false;
        }
        Camera.onPostRender += AfterRender;
    }
}
