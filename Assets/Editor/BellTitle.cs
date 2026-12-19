using UnityEditor;
using UnityEditor.Build.Reporting;
using System;
using System.IO;

[InitializeOnLoad]
static class BellTitle
{
    static BellTitle()
    {
        EditorApplication.delayCall += Apply;
    }
    [MenuItem("Tools/ДНД/Название приложения")]
    static void Apply()
    {
        if (PlayerSettings.productName == "Чёрный колокол")
            PlayerSettings.productName = "ДНД";
    }

    [MenuItem("Tools/ДНД/Собрать APK")]
    static void Build()
    {
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
        {
            EditorUtility.DisplayDialog("ДНД", "Выбери Android в File → Build Profiles и нажми Switch Profile.", "OK");
            return;
        }
        const string scene = "Assets/Scenes/Game.unity";
        if (!File.Exists(scene))
        {
            EditorUtility.DisplayDialog("ДНД", "В проекте отсутствует сцена Game.unity.", "OK");
            return;
        }
        if (!UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        PlayerSettings.productName = "ДНД";
        string folder = Path.GetFullPath("Builds");
        Directory.CreateDirectory(folder);
        string file = Path.Combine(folder, "DND-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".apk");
        EditorUserBuildSettings.development = false;
        bool bundle = EditorUserBuildSettings.buildAppBundle;
        bool export = EditorUserBuildSettings.exportAsGoogleAndroidProject;
        try
        {
            EditorUserBuildSettings.buildAppBundle = false;
            EditorUserBuildSettings.exportAsGoogleAndroidProject = false;
            var report = BuildPipeline.BuildPlayer(new[] {scene}, file, BuildTarget.Android, BuildOptions.None);
            if (report != null && report.summary.result == BuildResult.Succeeded)
                EditorUtility.RevealInFinder(file);
            else
                EditorUtility.DisplayDialog("ДНД", "Сборка не завершена. Открой Window → General → Console.", "OK");
        }
        finally
        {
            EditorUserBuildSettings.exportAsGoogleAndroidProject = export;
            EditorUserBuildSettings.buildAppBundle = bundle;
        }
    }
}
