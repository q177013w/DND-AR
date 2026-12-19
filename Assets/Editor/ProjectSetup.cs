// Assets/Editor/ProjectSetup.cs
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEditor.XR.ARSubsystems;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.InputSystem.XR;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using UnityEngine.XR.Management;
using Unity.XR.CoreUtils;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;

public static class ProjectSetup
{
    const string Root = "Assets/GeneratedGame";
    const string ScenePath = "Assets/Scenes/Game.unity";

    static readonly string[] Names =
    {
        "Воин", "Маг", "Плут", "Жрец",
        "Следопыт", "Паладин",
        "Скелет", "Культист", "Некромант"
    };

    static readonly string[] Skills =
    {
        "Мощный удар",
        "Огненная волна",
        "Удар из тени",
        "Исцеление",
        "Двойной выстрел",
        "Священный удар"
    };

    static readonly string[] Colors =
    {
        "#438AF5", "#A45BFF", "#26BDA3",
        "#EEEECC", "#65B944", "#F5BC42",
        "#A4ACB8", "#D04A48", "#8D174D"
    };

    static readonly int[] HP = { 26, 16, 19, 21, 20, 25 };
    static readonly int[] AC = { 16, 11, 14, 14, 13, 17 };
    static readonly int[] Dice = { 8, 6, 6, 6, 8, 8 };
    static readonly int[] Range = { 1, 6, 1, 4, 6, 1 };
    static readonly int[] Init = { 2, 1, 5, 1, 4, 0 };

    [MenuItem("Tools/Setup Game")]
    public static void Setup()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
        {
            SessionState.SetBool("ARGameContinue", true);

            if (!EditorUserBuildSettings.SwitchActiveBuildTarget(
                    BuildTargetGroup.Android, BuildTarget.Android))
            {
                SessionState.SetBool("ARGameContinue", false);
                Debug.LogError("[AR_DEBUG] Установите Android Build Support.");
            }

            return;
        }

        BuildGame();
    }

    [InitializeOnLoadMethod]
    static void ContinueSetup()
    {
        if (!SessionState.GetBool("ARGameContinue", false))
            return;

        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            return;

        SessionState.SetBool("ARGameContinue", false);
        EditorApplication.delayCall += BuildGame;
    }

    static void BuildGame()
    {
        Directory.CreateDirectory(Root);
        Directory.CreateDirectory(Root + "/Materials");
        Directory.CreateDirectory(Root + "/Prefabs");
        Directory.CreateDirectory(Root + "/Heroes");
        Directory.CreateDirectory("Assets/Scenes");
        Directory.CreateDirectory("Assets/Markers");

        AssetDatabase.Refresh();

        ConfigurePlayer();
        ConfigureXR();
        ConfigureURP();

        var library = CreateLibrary();
        var heroes = new HeroData[6];
        var models = new GameObject[9];

        for (int i = 0; i < models.Length; i++)
        {
            models[i] = CreateModel(i);

            if (i < 6)
                heroes[i] = CreateHero(i);
        }

        var plane = CreatePlane();

        var scene = EditorSceneManager.NewScene(
            NewSceneSetup.EmptyScene,
            NewSceneMode.Single
        );

        var session = new GameObject("AR Session");
        session.AddComponent<ARSession>();
        session.AddComponent<ARInputManager>();

        var originObject = new GameObject("XR Origin (Mobile AR)");
        var origin = originObject.AddComponent<XROrigin>();

        var offset = new GameObject("Camera Offset");
        offset.transform.SetParent(originObject.transform, false);

        var cameraObject = new GameObject("Main Camera");
        cameraObject.tag = "MainCamera";
        cameraObject.transform.SetParent(offset.transform, false);

        var camera = cameraObject.AddComponent<Camera>();
        camera.nearClipPlane = 0.02f;
        camera.farClipPlane = 30f;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = Color.black;

        cameraObject.AddComponent<AudioListener>();
        cameraObject.AddComponent<UniversalAdditionalCameraData>();
        cameraObject.AddComponent<ARCameraManager>();
        cameraObject.AddComponent<ARCameraBackground>();

        var driver = cameraObject.AddComponent<TrackedPoseDriver>();

        var position = new InputAction(
            "Position", InputActionType.Value,
            "<HandheldARInputDevice>/devicePosition"
        );

        position.AddBinding("<XRHMD>/centerEyePosition");

        var rotation = new InputAction(
            "Rotation", InputActionType.Value,
            "<HandheldARInputDevice>/deviceRotation"
        );

        rotation.AddBinding("<XRHMD>/centerEyeRotation");

        driver.positionInput = new InputActionProperty(position);
        driver.rotationInput = new InputActionProperty(rotation);
        driver.ignoreTrackingState = true;

        origin.Camera = camera;
        origin.CameraFloorOffsetObject = offset;
        origin.CameraYOffset = 0f;
        origin.RequestedTrackingOriginMode =
            XROrigin.TrackingOriginMode.Device;

        var planes = originObject.AddComponent<ARPlaneManager>();
        planes.requestedDetectionMode = PlaneDetectionMode.Horizontal;
        planes.planePrefab = plane;

        var raycasts = originObject.AddComponent<ARRaycastManager>();

        originObject.AddComponent<ARAnchorManager>();

        var images = originObject.AddComponent<ARTrackedImageManager>();
        images.referenceLibrary = library;
        images.requestedMaxNumberOfMovingImages = 1;

        var boardRoot = new GameObject("BoardRoot");

        var board = originObject.AddComponent<ARBoard>();
        board.images = images;
        board.raycasts = raycasts;
        board.root = boardRoot.transform;
        board.arCamera = camera;
        board.models = models;

        board.tileA = MaterialAsset("TileA", "#263447");
        board.tileB = MaterialAsset("TileB", "#374965");
        board.selectedMaterial = MaterialAsset("Selected", "#FFC247");
        board.activeMaterial = MaterialAsset("Active", "#54FAC8");

        var lightObject = new GameObject("Sun");
        var light = lightObject.AddComponent<Light>();

        light.type = LightType.Directional;
        light.intensity = 1.25f;
        light.shadows = LightShadows.None;

        lightObject.transform.rotation = Quaternion.Euler(50, -30, 0);

        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.65f, 0.65f, 0.72f);

        var networkObject = new GameObject("NetworkManager");

        var transport = networkObject.AddComponent<UnityTransport>();
        var manager = networkObject.AddComponent<NetworkManager>();

        manager.NetworkConfig = new NetworkConfig
        {
            NetworkTransport = transport,
            EnableSceneManagement = true,
            ConnectionApproval = true,
            TickRate = 20
        };

        var lan = networkObject.AddComponent<LanNetwork>();
        lan.manager = manager;
        lan.transport = transport;

        var gameObject = new GameObject("GameServer");

        gameObject.AddComponent<NetworkObject>();

        var game = gameObject.AddComponent<GameServer>();
        game.heroes = heroes;
        game.lan = lan;

        lan.game = game;
        board.game = game;

        var canvasObject = new GameObject(
            "Canvas",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster)
        );

        var canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        var scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);
        scaler.matchWidthOrHeight = 0.5f;

        var ui = canvasObject.AddComponent<GameUI>();
        ui.game = game;
        ui.board = board;
        ui.lan = lan;

        board.ui = ui;

        var events = new GameObject("EventSystem");
        events.AddComponent<EventSystem>();

        var inputModule = events.AddComponent<InputSystemUIInputModule>();
        inputModule.AssignDefaultActions();

        EditorSceneManager.SaveScene(scene, ScenePath);

        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(ScenePath, true)
        };

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("[AR_DEBUG] Сцена и игровые ассеты созданы.");

        EditorUtility.DisplayDialog(
            "AR Game",
            "Game.unity создана.\n" +
            "Проверьте ARCore в XR Plug-in Management.\n" +
            "Распечатайте marker.png размером 18 × 18 см.\n" +
            "Перезапустите Unity.",
            "OK"
        );
    }

    static void ConfigurePlayer()
    {
        PlayerSettings.companyName = "BlackBell";
        PlayerSettings.productName = "ДНД";

        PlayerSettings.SetApplicationIdentifier(
            NamedBuildTarget.Android,
            "com.blackbell.artactics"
        );

        PlayerSettings.SetUseDefaultGraphicsAPIs(
            BuildTarget.Android, false
        );

        PlayerSettings.SetGraphicsAPIs(
            BuildTarget.Android,
            new[] { GraphicsDeviceType.OpenGLES3 }
        );

        PlayerSettings.Android.minSdkVersion =
            AndroidSdkVersions.AndroidApiLevel24;

        PlayerSettings.Android.targetSdkVersion =
            AndroidSdkVersions.AndroidApiLevelAuto;

        PlayerSettings.Android.targetArchitectures =
            AndroidArchitecture.ARM64;

        PlayerSettings.SetScriptingBackend(
            NamedBuildTarget.Android,
            ScriptingImplementation.IL2CPP
        );

        PlayerSettings.Android.forceInternetPermission = true;
        PlayerSettings.colorSpace = ColorSpace.Linear;
        PlayerSettings.defaultInterfaceOrientation =
            UIOrientation.Portrait;

        var settings = AssetDatabase.LoadAllAssetsAtPath(
            "ProjectSettings/ProjectSettings.asset"
        );

        if (settings.Length > 0)
        {
            var serialized = new SerializedObject(settings[0]);

            var input = serialized.FindProperty("activeInputHandler");

            if (input != null)
            {
                input.intValue = 1;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
            else
            {
                Debug.LogWarning(
                    "[AR_DEBUG] Выберите Input System Package (New) вручную."
                );
            }
        }
    }

    static void ConfigureXR()
    {
        var settings =
            XRGeneralSettingsPerBuildTarget
                .XRGeneralSettingsForBuildTarget(BuildTargetGroup.Android);

        if (settings == null || settings.Manager == null)
        {
            Debug.LogWarning(
                "[AR_DEBUG] Включите ARCore в XR Plug-in Management."
            );

            return;
        }

        settings.InitManagerOnStart = true;

        const string loader = "UnityEngine.XR.ARCore.ARCoreLoader";

        if (!settings.Manager.activeLoaders.Any(
                x => x != null && x.GetType().FullName == loader))
        {
            bool success = XRPackageMetadataStore.AssignLoader(
                settings.Manager,
                loader,
                BuildTargetGroup.Android
            );

            if (!success)
                Debug.LogWarning("[AR_DEBUG] Включите ARCore вручную.");
        }

        EditorUtility.SetDirty(settings);
        EditorUtility.SetDirty(settings.Manager);
    }

    static void ConfigureURP()
    {
        var pipeline = GraphicsSettings.currentRenderPipeline
            as UniversalRenderPipelineAsset;

        foreach (string guid in AssetDatabase.FindAssets(
                     "t:UniversalRenderPipelineAsset"))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);

            if (path.Contains("Mobile_RPAsset"))
            {
                pipeline = AssetDatabase.LoadAssetAtPath
                    <UniversalRenderPipelineAsset>(path);

                break;
            }
        }

        if (pipeline == null)
        {
            Debug.LogWarning(
                "[AR_DEBUG] Назначьте Mobile_RPAsset в Graphics и Quality."
            );

            return;
        }

        GraphicsSettings.defaultRenderPipeline = pipeline;
        QualitySettings.renderPipeline = pipeline;

        var serialized = new SerializedObject(pipeline);
        var list = serialized.FindProperty("m_RendererDataList");

        if (list == null)
            return;

        var featureType = TypeCache
            .GetTypesDerivedFrom<ScriptableRendererFeature>()
            .FirstOrDefault(t => t.Name == "ARBackgroundRendererFeature");

        if (featureType == null)
        {
            Debug.LogWarning(
                "[AR_DEBUG] Проверьте AR Background Renderer Feature."
            );

            return;
        }

        for (int i = 0; i < list.arraySize; i++)
        {
            var data = list.GetArrayElementAtIndex(i)
                .objectReferenceValue as ScriptableRendererData;

            if (data == null)
                continue;

            if (data.rendererFeatures.Any(
                    x => x != null && x.GetType() == featureType))
                continue;

            var feature = ScriptableObject.CreateInstance(featureType)
                as ScriptableRendererFeature;

            if (feature == null)
                continue;

            feature.name = "AR Background Renderer Feature";

            AssetDatabase.AddObjectToAsset(feature, data);
            data.rendererFeatures.Add(feature);

            feature.Create();

            EditorUtility.SetDirty(feature);
            EditorUtility.SetDirty(data);
        }

        EditorUtility.SetDirty(pipeline);
    }

    static XRReferenceImageLibrary CreateLibrary()
    {
        const string path = "Assets/Markers/marker.png";
        const string libPath = Root + "/MarkerLibrary.asset";

        var texture = MarkerGenerator.Generate();

        File.WriteAllBytes(path, texture.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(texture);

        AssetDatabase.ImportAsset(
            path,
            ImportAssetOptions.ForceSynchronousImport
        );

        var importer = AssetImporter.GetAtPath(path) as TextureImporter;

        importer.textureType = TextureImporterType.Default;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.isReadable = true;
        importer.maxTextureSize = 1024;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.SaveAndReimport();

        var image = AssetDatabase.LoadAssetAtPath<Texture2D>(path);

        var library = AssetDatabase.LoadAssetAtPath
            <XRReferenceImageLibrary>(libPath);

        if (library == null)
        {
            library = ScriptableObject.CreateInstance
                <XRReferenceImageLibrary>();

            AssetDatabase.CreateAsset(library, libPath);
        }

        while (library.count > 0)
            library.RemoveAt(0);

        library.Add();
        library.SetName(0, "BoardMarker");
        library.SetTexture(0, image, true);
        library.SetSpecifySize(0, true);
        library.SetSize(0, new Vector2(0.18f, 0.18f));

        EditorUtility.SetDirty(library);

        return library;
    }

    static HeroData CreateHero(int id)
    {
        string path = Root + "/Heroes/Hero" + id + ".asset";

        var hero = AssetDatabase.LoadAssetAtPath<HeroData>(path);

        if (hero == null)
        {
            hero = ScriptableObject.CreateInstance<HeroData>();
            AssetDatabase.CreateAsset(hero, path);
        }

        hero.id = id;
        hero.title = Names[id];
        hero.skill = Skills[id];
        hero.hp = HP[id];
        hero.ac = AC[id];
        hero.damageDie = Dice[id];
        hero.range = Range[id];
        hero.initiative = Init[id];

        EditorUtility.SetDirty(hero);

        return hero;
    }

    static Material MaterialAsset(string name, string hex)
    {
        string path = Root + "/Materials/" + name + ".mat";

        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);

        if (mat == null)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");

            if (shader == null)
                throw new Exception("URP Lit shader отсутствует.");

            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }

        ColorUtility.TryParseHtmlString(hex, out Color color);

        mat.color = color;
        mat.SetFloat("_Smoothness", 0.22f);

        EditorUtility.SetDirty(mat);

        return mat;
    }

    static void Part(
        Transform parent,
        PrimitiveType type,
        Vector3 position,
        Vector3 scale,
        Material material,
        Vector3 rotation = default)
    {
        var part = GameObject.CreatePrimitive(type);

        part.transform.SetParent(parent, false);
        part.transform.localPosition = position;
        part.transform.localScale = scale;
        part.transform.localEulerAngles = rotation;

        part.GetComponent<Renderer>().sharedMaterial = material;

        var collider = part.GetComponent<Collider>();

        if (collider != null)
            UnityEngine.Object.DestroyImmediate(collider);
    }

    static GameObject CreateModel(int id)
    {
        var root = new GameObject(Names[id]);
        var body = new GameObject("Body");

        body.transform.SetParent(root.transform, false);

        var color = MaterialAsset("Unit" + id, Colors[id]);
        var dark = MaterialAsset("Dark", "#242336");
        var gold = MaterialAsset("Gold", "#E6AE4A");
        var bone = MaterialAsset("Bone", "#EBDEC1");
        var eyes = MaterialAsset("Eyes", "#FF453A");

        Transform t = body.transform;

        Part(t, PrimitiveType.Cylinder,
            new Vector3(0, 0.05f, 0),
            new Vector3(0.8f, 0.05f, 0.8f), dark);

        Part(t, PrimitiveType.Capsule,
            new Vector3(0, 0.47f, 0),
            new Vector3(0.48f, 0.37f, 0.42f), color);

        Part(t, PrimitiveType.Sphere,
            new Vector3(0, 0.95f, 0),
            Vector3.one * 0.42f,
            id >= 6 ? bone : color);

        for (int side = -1; side <= 1; side += 2)
        {
            Part(t, PrimitiveType.Sphere,
                new Vector3(side * 0.085f, 0.98f, -0.19f),
                Vector3.one * 0.065f,
                id >= 6 ? eyes : dark);

            Part(t, PrimitiveType.Sphere,
                new Vector3(side * 0.255f, 0.65f, 0),
                Vector3.one * 0.23f,
                id == 5 ? gold : color);
        }

        if (id == 1 || id == 3 || id == 7)
        {
            Part(t, PrimitiveType.Cylinder,
                new Vector3(0, 1.16f, 0),
                new Vector3(0.62f, 0.035f, 0.62f), color);

            Part(t, PrimitiveType.Cylinder,
                new Vector3(0, 1.29f, 0),
                new Vector3(0.33f, 0.13f, 0.33f), color);

            Part(t, PrimitiveType.Sphere,
                new Vector3(0, 1.45f, 0),
                Vector3.one * 0.15f, gold);
        }

        if (id == 0 || id == 5)
        {
            Part(t, PrimitiveType.Cylinder,
                new Vector3(0, 1.105f, 0),
                new Vector3(0.49f, 0.085f, 0.49f), dark);

            Part(t, PrimitiveType.Cube,
                new Vector3(0, 1.25f, 0),
                new Vector3(0.09f, 0.22f, 0.35f), gold);
        }

        if (id == 2 || id == 4)
        {
            Part(t, PrimitiveType.Sphere,
                new Vector3(0, 1.055f, 0.05f),
                new Vector3(0.49f, 0.42f, 0.5f), dark);
        }

        if (id == 8)
        {
            for (int i = 0; i < 6; i++)
            {
                float angle = i * Mathf.PI / 3f;

                Part(t, PrimitiveType.Cube,
                    new Vector3(
                        Mathf.Sin(angle) * 0.19f,
                        1.22f,
                        Mathf.Cos(angle) * 0.19f
                    ),
                    new Vector3(0.085f, 0.29f, 0.085f),
                    gold);
            }

            body.transform.localScale = Vector3.one * 1.25f;
        }

        var animation = root.AddComponent<UnitVisual>();
        animation.body = body.transform;

        string path = Root + "/Prefabs/Unit" + id + ".prefab";

        var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);

        UnityEngine.Object.DestroyImmediate(root);

        return prefab;
    }

    static GameObject CreatePlane()
    {
        var plane = new GameObject("PlanePrefab");

        plane.AddComponent<ARPlane>();

        var prefab = PrefabUtility.SaveAsPrefabAsset(
            plane,
            Root + "/Prefabs/Plane.prefab"
        );

        UnityEngine.Object.DestroyImmediate(plane);

        return prefab;
    }
}

