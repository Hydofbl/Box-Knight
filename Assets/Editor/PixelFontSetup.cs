using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;

// Tek seferlik kurulum: Pixelify Sans'tan TMP font asset'i üretir,
// prefab ve sahnelerdeki tüm yazıları ona geçirir, TMP varsayılanı yapar.
public static class PixelFontSetup
{
    const string FontPath = "Assets/Fonts/PixelifySans.ttf";
    const string AssetPath = "Assets/Fonts/PixelifySans SDF.asset";
    const string Characters =
        " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~ÇçĞğİıÖöŞşÜü";
    static readonly string[] PrefabPaths = { "Assets/Prefabs/DoorText.prefab", "Assets/Prefabs/Text (TMP).prefab" };

    [MenuItem("Tools/Box Knight/Apply Pixel Font")]
    static void Apply()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        TMP_FontAsset fontAsset = GetOrCreateFontAsset();
        if (!fontAsset)
            return;

        int changed = 0;
        foreach (string path in PrefabPaths)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            int n = Retarget(root, fontAsset);
            if (n > 0)
                PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
            changed += n;
        }

        SceneSetup[] setup = EditorSceneManager.GetSceneManagerSetup();
        foreach (string guid in AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Scenes" }))
        {
            Scene scene = EditorSceneManager.OpenScene(AssetDatabase.GUIDToAssetPath(guid), OpenSceneMode.Single);
            int n = 0;
            foreach (GameObject root in scene.GetRootGameObjects())
                n += Retarget(root, fontAsset);
            if (n > 0)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            changed += n;
        }
        if (setup.Length > 0)
            EditorSceneManager.RestoreSceneManagerSetup(setup);

        SerializedObject settings = new SerializedObject(TMP_Settings.instance);
        settings.FindProperty("m_defaultFontAsset").objectReferenceValue = fontAsset;
        settings.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssets();

        Debug.Log($"Pixel font applied to {changed} text components.");
    }

    static TMP_FontAsset GetOrCreateFontAsset()
    {
        TMP_FontAsset fontAsset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetPath);
        if (fontAsset)
            return fontAsset;

        Font font = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
        if (!font)
        {
            Debug.LogError("Font not found: " + FontPath);
            return null;
        }

        fontAsset = TMP_FontAsset.CreateFontAsset(font, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
        fontAsset.name = "PixelifySans SDF";
        AssetDatabase.CreateAsset(fontAsset, AssetPath);

        fontAsset.atlasTextures[0].name = fontAsset.name + " Atlas";
        AssetDatabase.AddObjectToAsset(fontAsset.atlasTextures[0], fontAsset);

        // Sahne üstünde okunsun diye sert, hafif bir gölge
        Material mat = fontAsset.material;
        mat.name = fontAsset.name + " Material";
        mat.EnableKeyword("UNDERLAY_ON");
        mat.SetColor("_UnderlayColor", new Color(0f, 0f, 0f, 0.6f));
        mat.SetFloat("_UnderlayOffsetX", 0.6f);
        mat.SetFloat("_UnderlayOffsetY", -0.6f);
        mat.SetFloat("_UnderlaySoftness", 0f);
        AssetDatabase.AddObjectToAsset(mat, fontAsset);

        if (!fontAsset.TryAddCharacters(Characters, out string missing))
            Debug.LogWarning("Pixel font is missing glyphs: " + missing);

        EditorUtility.SetDirty(fontAsset);
        AssetDatabase.SaveAssets();
        return fontAsset;
    }

    static int Retarget(GameObject root, TMP_FontAsset fontAsset)
    {
        int n = 0;
        foreach (TMP_Text text in root.GetComponentsInChildren<TMP_Text>(true))
        {
            if (text.font == fontAsset)
                continue;
            text.font = fontAsset;
            text.fontSharedMaterial = fontAsset.material;
            EditorUtility.SetDirty(text);
            n++;
        }
        return n;
    }
}
