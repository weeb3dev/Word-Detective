#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public static class WordDetectiveSceneSetup
{
    private static readonly Color DarkGray = new Color(0.15f, 0.15f, 0.18f, 1f);
    private static readonly Color PanelBorder = new Color(0.3f, 0.3f, 0.35f, 1f);
    private static readonly Color BarBackground = new Color(0.08f, 0.08f, 0.1f, 0.9f);

    [MenuItem("Tools/Word Detective/Create Scene")]
    public static void CreateScene()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        CreateCamera();
        CreateEventSystem();

        var canvas = CreateCanvas();
        var canvasRT = canvas.GetComponent<RectTransform>();

        CreateStoryText(canvasRT);
        CreateZonePanels(canvasRT);
        CreateBottomBar(canvasRT);
        CreateHintPanel(canvasRT);

        var gameController = new GameObject("GameController");
        var zoneDetectorGO = new GameObject("ZoneDetector");
        zoneDetectorGO.AddComponent<ZoneDetector>();

        WireGameController(gameController, canvasRT, zoneDetectorGO);

        EditorSceneManager.SaveScene(scene, "Assets/Scenes/WordDetective.unity");
        Debug.Log("WordDetective scene created at Assets/Scenes/WordDetective.unity");
    }

    private static void CreateCamera()
    {
        var camGO = new GameObject("Main Camera");
        var cam = camGO.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.05f, 0.05f, 0.08f, 1f);
        cam.orthographic = true;
        camGO.AddComponent<AudioListener>();
        camGO.tag = "MainCamera";
    }

    private static void CreateEventSystem()
    {
        var esGO = new GameObject("EventSystem");
        esGO.AddComponent<EventSystem>();
        esGO.AddComponent<InputSystemUIInputModule>();
    }

    private static GameObject CreateCanvas()
    {
        var canvasGO = new GameObject("Canvas");
        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 0;

        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        canvasGO.AddComponent<GraphicRaycaster>();
        return canvasGO;
    }

    private static void CreateStoryText(RectTransform parent)
    {
        var go = new GameObject("StoryText");
        go.transform.SetParent(parent, false);

        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, 540f);
        rt.sizeDelta = new Vector2(1600f, 500f);

        go.AddComponent<CanvasGroup>();

        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = "Story text will appear here...";
        tmp.fontSize = 48;
        tmp.color = Color.white;
        tmp.alignment = TextAlignmentOptions.Top;
        tmp.textWrappingMode = TextWrappingModes.Normal;
    }

    private static void CreateZonePanels(RectTransform parent)
    {
        var zonesContainer = new GameObject("ZonesContainer");
        zonesContainer.transform.SetParent(parent, false);

        var containerRT = zonesContainer.AddComponent<RectTransform>();
        containerRT.anchorMin = Vector2.zero;
        containerRT.anchorMax = new Vector2(1f, 0.5f);
        containerRT.offsetMin = new Vector2(0f, 80f);
        containerRT.offsetMax = Vector2.zero;

        string[] names = { "ZoneA", "ZoneB", "ZoneC" };
        float[] xPositions = { -480f, 0f, 480f };

        for (int i = 0; i < 3; i++)
        {
            var panel = new GameObject(names[i]);
            panel.transform.SetParent(containerRT, false);

            var panelRT = panel.AddComponent<RectTransform>();
            panelRT.anchorMin = new Vector2(0.5f, 0.5f);
            panelRT.anchorMax = new Vector2(0.5f, 0.5f);
            panelRT.pivot = new Vector2(0.5f, 0.5f);
            panelRT.anchoredPosition = new Vector2(xPositions[i], 0f);
            panelRT.sizeDelta = new Vector2(500f, 350f);

            var panelImage = panel.AddComponent<Image>();
            panelImage.color = DarkGray;

            var outline = panel.AddComponent<Outline>();
            outline.effectColor = PanelBorder;
            outline.effectDistance = new Vector2(2f, 2f);

            var label = new GameObject("WordLabel");
            label.transform.SetParent(panelRT, false);

            var labelRT = label.AddComponent<RectTransform>();
            labelRT.anchorMin = Vector2.zero;
            labelRT.anchorMax = Vector2.one;
            labelRT.offsetMin = Vector2.zero;
            labelRT.offsetMax = Vector2.zero;

            var labelTMP = label.AddComponent<TextMeshProUGUI>();
            labelTMP.text = $"Word {i + 1}";
            labelTMP.fontSize = 56;
            labelTMP.fontStyle = FontStyles.Bold;
            labelTMP.color = Color.white;
            labelTMP.alignment = TextAlignmentOptions.Center;
        }
    }

    private static void CreateBottomBar(RectTransform parent)
    {
        var bar = new GameObject("BottomBar");
        bar.transform.SetParent(parent, false);

        var barRT = bar.AddComponent<RectTransform>();
        barRT.anchorMin = Vector2.zero;
        barRT.anchorMax = new Vector2(1f, 0f);
        barRT.pivot = new Vector2(0.5f, 0f);
        barRT.offsetMin = Vector2.zero;
        barRT.offsetMax = new Vector2(0f, 80f);

        var barImage = bar.AddComponent<Image>();
        barImage.color = BarBackground;

        CreateBarText(barRT, "HintCounter", "Hints: \u25cf\u25cf\u25cf", TextAlignmentOptions.Left, new Vector2(0f, 0f), new Vector2(0.33f, 1f), new Vector2(20f, 0f), Vector2.zero);
        CreateBarText(barRT, "SceneCounter", "Scene 1/7", TextAlignmentOptions.Center, new Vector2(0.33f, 0f), new Vector2(0.66f, 1f), Vector2.zero, Vector2.zero);
        CreateBarText(barRT, "ScoreDisplay", "Score: 0", TextAlignmentOptions.Right, new Vector2(0.66f, 0f), new Vector2(1f, 1f), Vector2.zero, new Vector2(-20f, 0f));
    }

    private static void CreateBarText(RectTransform parent, string name, string defaultText, TextAlignmentOptions alignment, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);

        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = offsetMin;
        rt.offsetMax = offsetMax;

        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = defaultText;
        tmp.fontSize = 32;
        tmp.color = new Color(0.8f, 0.8f, 0.8f, 1f);
        tmp.alignment = alignment;
        tmp.verticalAlignment = VerticalAlignmentOptions.Middle;
    }

    private static void WireGameController(GameObject gameController, RectTransform canvasRT, GameObject zoneDetectorGO)
    {
        var pieceHandler = gameController.AddComponent<PieceHandler>();
        var zoneHighlighter = gameController.AddComponent<ZoneHighlighter>();
        var storyEngine = gameController.AddComponent<StoryEngine>();
        var uiController = gameController.AddComponent<UIController>();
        var agreementChecker = gameController.AddComponent<AgreementChecker>();
        var wandHandler = gameController.AddComponent<WandHandler>();
        var scoreManager = gameController.AddComponent<ScoreManager>();
        var interactionLogger = gameController.AddComponent<InteractionLogger>();
        gameController.AddComponent<AudioSource>();
        var sfxManager = gameController.AddComponent<SFXManager>();
        var gameManager = gameController.AddComponent<GameManager>();

        var storyAsset = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Data/Stories/brave_explorer.json");
        if (storyAsset != null)
        {
            var seSO = new SerializedObject(storyEngine);
            seSO.FindProperty("storyFile").objectReferenceValue = storyAsset;
            seSO.ApplyModifiedPropertiesWithoutUndo();
        }
        else
        {
            Debug.LogWarning("[SceneSetup] brave_explorer.json not found at Assets/Data/Stories/. Assign storyFile manually.");
        }

        var zd = zoneDetectorGO.GetComponent<ZoneDetector>();
        var phSO = new SerializedObject(pieceHandler);
        phSO.FindProperty("zoneDetector").objectReferenceValue = zd;
        phSO.ApplyModifiedPropertiesWithoutUndo();

        var zhSO = new SerializedObject(zoneHighlighter);
        zhSO.FindProperty("pieceHandler").objectReferenceValue = pieceHandler;
        zhSO.FindProperty("storyEngine").objectReferenceValue = storyEngine;

        var zonePanelsProperty = zhSO.FindProperty("zonePanels");
        string[] zoneNames = { "ZoneA", "ZoneB", "ZoneC" };
        var zonesContainer = canvasRT.Find("ZonesContainer");
        if (zonesContainer != null)
        {
            zonePanelsProperty.arraySize = 3;
            for (int i = 0; i < 3; i++)
            {
                var zone = zonesContainer.Find(zoneNames[i]);
                if (zone != null)
                    zonePanelsProperty.GetArrayElementAtIndex(i).objectReferenceValue = zone.GetComponent<Image>();
            }
        }
        zhSO.ApplyModifiedPropertiesWithoutUndo();

        var ucSO = new SerializedObject(uiController);

        var storyTextObj = canvasRT.Find("StoryText");
        if (storyTextObj != null)
        {
            ucSO.FindProperty("storyText").objectReferenceValue = storyTextObj.GetComponent<TextMeshProUGUI>();
            ucSO.FindProperty("storyTextCanvasGroup").objectReferenceValue = storyTextObj.GetComponent<CanvasGroup>();
        }

        var wordLabelsProperty = ucSO.FindProperty("wordLabels");
        wordLabelsProperty.arraySize = 3;
        if (zonesContainer != null)
        {
            for (int i = 0; i < 3; i++)
            {
                var zone = zonesContainer.Find(zoneNames[i]);
                if (zone != null)
                {
                    var wordLabel = zone.Find("WordLabel");
                    if (wordLabel != null)
                        wordLabelsProperty.GetArrayElementAtIndex(i).objectReferenceValue = wordLabel.GetComponent<TextMeshProUGUI>();
                }
            }
        }

        var bottomBar = canvasRT.Find("BottomBar");
        if (bottomBar != null)
        {
            var hc = bottomBar.Find("HintCounter");
            if (hc != null)
                ucSO.FindProperty("hintCounter").objectReferenceValue = hc.GetComponent<TextMeshProUGUI>();

            var sc = bottomBar.Find("SceneCounter");
            if (sc != null)
                ucSO.FindProperty("sceneCounter").objectReferenceValue = sc.GetComponent<TextMeshProUGUI>();

            var sd = bottomBar.Find("ScoreDisplay");
            if (sd != null)
                ucSO.FindProperty("scoreDisplay").objectReferenceValue = sd.GetComponent<TextMeshProUGUI>();
        }

        var hintPanelObj = canvasRT.Find("HintPanel");
        if (hintPanelObj != null)
        {
            ucSO.FindProperty("hintPanel").objectReferenceValue = hintPanelObj.gameObject;
            var ht = hintPanelObj.Find("HintText");
            if (ht != null)
                ucSO.FindProperty("hintText").objectReferenceValue = ht.GetComponent<TextMeshProUGUI>();
        }

        ucSO.ApplyModifiedPropertiesWithoutUndo();

        // Wire WandHandler
        var whSO = new SerializedObject(wandHandler);
        whSO.FindProperty("uiController").objectReferenceValue = uiController;
        whSO.FindProperty("storyEngine").objectReferenceValue = storyEngine;
        whSO.ApplyModifiedPropertiesWithoutUndo();

        // Wire ScoreManager
        var smSO = new SerializedObject(scoreManager);
        smSO.FindProperty("uiController").objectReferenceValue = uiController;
        smSO.ApplyModifiedPropertiesWithoutUndo();

        // Wire GameManager
        var gmSO = new SerializedObject(gameManager);
        gmSO.FindProperty("storyEngine").objectReferenceValue = storyEngine;
        gmSO.FindProperty("pieceHandler").objectReferenceValue = pieceHandler;
        gmSO.FindProperty("agreementChecker").objectReferenceValue = agreementChecker;
        gmSO.FindProperty("zoneHighlighter").objectReferenceValue = zoneHighlighter;
        gmSO.FindProperty("uiController").objectReferenceValue = uiController;
        gmSO.FindProperty("wandHandler").objectReferenceValue = wandHandler;
        gmSO.FindProperty("scoreManager").objectReferenceValue = scoreManager;
        gmSO.FindProperty("logger").objectReferenceValue = interactionLogger;
        gmSO.FindProperty("sfxManager").objectReferenceValue = sfxManager;
        gmSO.ApplyModifiedPropertiesWithoutUndo();

        WireSFXClips(sfxManager);

        Debug.Log("[SceneSetup] GameController wired: PieceHandler, ZoneHighlighter, StoryEngine, UIController, AgreementChecker, WandHandler, ScoreManager, InteractionLogger, SFXManager, GameManager");
    }

    [MenuItem("Tools/Word Detective/Wire Audio Clips")]
    public static void WireAudioClipsMenuItem()
    {
        var sfx = Object.FindFirstObjectByType<SFXManager>();
        if (sfx == null)
        {
            Debug.LogError("[SceneSetup] No SFXManager found in scene. Run Create Scene first or add one manually.");
            return;
        }
        WireSFXClips(sfx);
        EditorUtility.SetDirty(sfx);
        Debug.Log("[SceneSetup] Audio clips wired on SFXManager.");
    }

    private static void WireSFXClips(SFXManager sfx)
    {
        var so = new SerializedObject(sfx);

        var clipMap = new (string property, string filePrefix)[]
        {
            ("piecePlaced",   "Soft_wooden_tap"),
            ("hintRevealed",  "Short_magical_sparkl"),
            ("agreement",     "a_ding_sound_like_wh"),
            ("disagreement",  "Gentle_low-pitched_b"),
            ("correctAnswer", "Short_cheerful_fanfa"),
            ("closeAnswer",   "Uncertain_contemplat"),
            ("wrongAnswer",   "Comical_cartoon_boin"),
            ("sceneAdvance",  "flipping_from_one_pa"),
        };

        var guids = AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Audio" });
        int wired = 0;

        foreach (var (property, prefix) in clipMap)
        {
            foreach (var guid in guids)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var fileName = System.IO.Path.GetFileNameWithoutExtension(path);
                if (fileName.StartsWith(prefix))
                {
                    var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                    if (clip != null)
                    {
                        so.FindProperty(property).objectReferenceValue = clip;
                        wired++;
                    }
                    break;
                }
            }
        }

        so.ApplyModifiedPropertiesWithoutUndo();
        Debug.Log($"[SceneSetup] Wired {wired}/8 audio clips on SFXManager.");
    }

    private static void CreateHintPanel(RectTransform parent)
    {
        var panel = new GameObject("HintPanel");
        panel.transform.SetParent(parent, false);

        var panelRT = panel.AddComponent<RectTransform>();
        panelRT.anchorMin = new Vector2(0.5f, 0.5f);
        panelRT.anchorMax = new Vector2(0.5f, 0.5f);
        panelRT.pivot = new Vector2(0.5f, 0.5f);
        panelRT.anchoredPosition = new Vector2(0f, 100f);
        panelRT.sizeDelta = new Vector2(800f, 200f);

        var panelImage = panel.AddComponent<Image>();
        panelImage.color = new Color(0.1f, 0.1f, 0.15f, 0.95f);

        var outline = panel.AddComponent<Outline>();
        outline.effectColor = new Color(1f, 0.84f, 0f, 0.6f);
        outline.effectDistance = new Vector2(2f, 2f);

        var textGO = new GameObject("HintText");
        textGO.transform.SetParent(panelRT, false);

        var textRT = textGO.AddComponent<RectTransform>();
        textRT.anchorMin = Vector2.zero;
        textRT.anchorMax = Vector2.one;
        textRT.offsetMin = new Vector2(20f, 20f);
        textRT.offsetMax = new Vector2(-20f, -20f);

        var tmp = textGO.AddComponent<TextMeshProUGUI>();
        tmp.text = "Hint text appears here...";
        tmp.fontSize = 36;
        tmp.color = new Color(1f, 0.92f, 0.7f, 1f);
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.textWrappingMode = TextWrappingModes.Normal;

        panel.SetActive(false);
    }
}
#endif
