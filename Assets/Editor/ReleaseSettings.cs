using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.U2D;
using UnityEngine.UI;

// Yayın ayarları ve Windows build. Ayarlar ProjectSettings'e Unity'nin kendi API'siyle yazılır
// (Unity açıkken dosyayı elle değiştirmek, editör kaydedince üstüne yazılır).
static class ReleaseSettings
{
    const string Company = "BuFu";
    const string Product = "Box Knight";
    const string Version = "1.0";
    const string IconFolder = "Assets/2D Assets/Icon";
    const string BuildPath = "Builds/Windows/Box Knight.exe"; // Builds/ git'e girmez
    const string WebGLPath = "Builds/WebGL";
    const string WebGLZip = "Builds/BoxKnight-WebGL.zip";

    [MenuItem("Tools/Box Knight/Apply Release Settings")]
    static void Apply()
    {
        PlayerSettings.companyName = Company;
        PlayerSettings.productName = Product;
        PlayerSettings.bundleVersion = Version;

        // Unity açılış ekranı yok; oyun doğrudan ana menüyle açılır
        PlayerSettings.SplashScreen.show = false;
        PlayerSettings.SplashScreen.showUnityLogo = false;

        PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
        PlayerSettings.defaultIsNativeResolution = true;
        PlayerSettings.resizableWindow = true;     // pencere modunda boyut değiştirilebilsin
        PlayerSettings.forceSingleInstance = true; // ikinci kez açılınca ayrı kopya başlamasın
        PlayerSettings.runInBackground = false;

        ApplyIcons();
        AssetDatabase.SaveAssets();
        Debug.Log($"ReleaseSettings: {Company} / {Product} {Version}, splash kapalı, ikonlar ayarlandı.");
    }

    // Her Windows ikon boyutu için aynı boyda çizilmiş dosya: pikseller bulanıklaşmasın
    static void ApplyIcons()
    {
        NamedBuildTarget target = NamedBuildTarget.Standalone;
        int[] sizes = PlayerSettings.GetIconSizes(target, IconKind.Any);
        Texture2D[] icons = sizes.Select(Icon).ToArray();
        PlayerSettings.SetIcons(target, icons, IconKind.Any);
        PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { Icon(256) }, IconKind.Any); // varsayılan ikon
    }

    // İstenen boy yoksa ondan büyük en küçük dosya
    static Texture2D Icon(int size)
    {
        int[] available = Directory.GetFiles(IconFolder, "icon_*.png")
            .Select(f => int.Parse(Path.GetFileNameWithoutExtension(f).Substring(5))).OrderBy(s => s).ToArray();
        int pick = available.FirstOrDefault(s => s >= size);
        if (pick == 0)
            pick = available.Last();
        string path = $"{IconFolder}/icon_{pick}.png";

        TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
        if (importer && (importer.filterMode != FilterMode.Point || importer.textureCompression != TextureImporterCompression.Uncompressed))
        {
            importer.textureType = TextureImporterType.Default;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.alphaIsTransparency = true;
            importer.maxTextureSize = Mathf.Max(1024, pick);
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    // Her ekran oranına uydurur: Pixel Perfect Camera kırpmaz (16:9 dışındaki ekranda siyah bant
    // yerine biraz daha fazla dünya görünür, tam sayı büyütme korunur) ve sahnedeki tuvaller
    // 1920x1080'i en az o kadar gösterecek şekilde (Expand) ölçeklenir. Build Settings'teki bütün sahnelere.
    [MenuItem("Tools/Box Knight/Fit Scenes To Any Screen")]
    static void FitScenes()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;
        string active = SceneManager.GetActiveScene().path;
        foreach (EditorBuildSettingsScene entry in EditorBuildSettings.scenes)
        {
            if (!File.Exists(entry.path))
                continue;
            Scene scene = EditorSceneManager.OpenScene(entry.path, OpenSceneMode.Single);
            int cameras = 0, canvases = 0;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (PixelPerfectCamera ppc in root.GetComponentsInChildren<PixelPerfectCamera>(true))
                {
                    SerializedObject so = new SerializedObject(ppc);
                    so.FindProperty("m_CropFrameX").boolValue = false;
                    so.FindProperty("m_CropFrameY").boolValue = false;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    cameras++;
                }
                foreach (CanvasScaler scaler in root.GetComponentsInChildren<CanvasScaler>(true))
                {
                    if (scaler.uiScaleMode != CanvasScaler.ScaleMode.ScaleWithScreenSize)
                        continue;
                    scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
                    EditorUtility.SetDirty(scaler);
                    canvases++;
                }
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"ReleaseSettings: {entry.path}: {cameras} kamera, {canvases} tuval.");
        }
        if (!string.IsNullOrEmpty(active) && File.Exists(active))
            EditorSceneManager.OpenScene(active, OpenSceneMode.Single);
    }

    // Tarayıcı (itch.io) ayarları: oyuna özel yükleme ekranı (Assets/WebGLTemplates/BoxKnight),
    // gzip + açma yedeği (itch.io dosyaları Content-Encoding başlığı olmadan sunar), 320x180'in
    // tam 3 katı varsayılan tuval. Tuval sayfayı doldurur; boyutu itch.io'daki gömme ayarı belirler.
    static void ApplyWebGL()
    {
        PlayerSettings.WebGL.template = "PROJECT:BoxKnight";
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
        PlayerSettings.WebGL.decompressionFallback = true;
        PlayerSettings.WebGL.dataCaching = true;
        PlayerSettings.WebGL.nameFilesAsHashes = false;
        PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
        PlayerSettings.defaultWebScreenWidth = 960;
        PlayerSettings.defaultWebScreenHeight = 540;
        AssetDatabase.SaveAssets();
    }

    [MenuItem("Tools/Box Knight/Build WebGL")]
    static void BuildWebGL()
    {
        Apply();
        ApplyWebGL();
        string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = WebGLPath,
            target = BuildTarget.WebGL,
            targetGroup = BuildTargetGroup.WebGL,
            options = BuildOptions.None,
        });
        BuildSummary summary = report.summary;
        if (summary.result != BuildResult.Succeeded)
        {
            Debug.LogError($"ReleaseSettings: WebGL build başarısız ({summary.result}, {summary.totalErrors} hata). Console'a bak.");
            return;
        }
        // itch.io'ya yüklenecek zip: index.html kökte
        if (File.Exists(WebGLZip))
            File.Delete(WebGLZip);
        System.IO.Compression.ZipFile.CreateFromDirectory(WebGLPath, WebGLZip);
        Debug.Log($"ReleaseSettings: WebGL build hazır: {Path.GetFullPath(WebGLZip)} ({new FileInfo(WebGLZip).Length / (1024 * 1024)} MB, {summary.totalTime.TotalSeconds:0} sn)");
        EditorUtility.RevealInFinder(WebGLZip);
    }

    [MenuItem("Tools/Box Knight/Build Windows")]
    static void BuildWindows()
    {
        Apply();
        string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        BuildPlayerOptions options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = BuildPath,
            target = BuildTarget.StandaloneWindows64,
            targetGroup = BuildTargetGroup.Standalone,
            options = BuildOptions.None,
        };
        BuildReport report = BuildPipeline.BuildPlayer(options);
        BuildSummary summary = report.summary;
        if (summary.result == BuildResult.Succeeded)
        {
            Debug.Log($"ReleaseSettings: build hazır: {Path.GetFullPath(BuildPath)} ({summary.totalSize / (1024 * 1024)} MB, {summary.totalTime.TotalSeconds:0} sn)");
            EditorUtility.RevealInFinder(BuildPath);
        }
        else
        {
            Debug.LogError($"ReleaseSettings: build başarısız ({summary.result}, {summary.totalErrors} hata). Console'a bak.");
        }
    }
}
