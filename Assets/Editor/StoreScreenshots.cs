using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Mağaza görüntüleri için her bölümün tamamını oyunun kendi piksel ölçeğinde PNG olarak kaydeder
// (Marketing/Screenshots/full_*.png). 320x180'lik kareler bu görsellerden kesilip 6 kat büyütülür.
// Arayüz (HUD) çizilmez.
static class StoreScreenshots
{
    const int Ppu = 100;
    const string OutDir = "Marketing/Screenshots";

    [MenuItem("Tools/Box Knight/Capture Store Screenshots")]
    static void Capture()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;
        string original = EditorSceneManager.GetActiveScene().path;
        Directory.CreateDirectory(OutDir);
        int count = 0;

        try
        {
            foreach (EditorBuildSettingsScene entry in EditorBuildSettings.scenes)
            {
                string name = Path.GetFileNameWithoutExtension(entry.path);
                if (!entry.enabled || !(name.StartsWith("Level") || name == "Tutorial"))
                    continue;
                EditorSceneManager.OpenScene(entry.path, OpenSceneMode.Single);
                Camera main = Camera.main;
                if (main == null)
                    continue;

                // Bölümün tamamı, oyunun kendi piksel ölçeğinde (1 piksel = 1/100 birim)
                Bounds b = new Bounds();
                bool any = false;
                foreach (Renderer r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                {
                    if (!(r is SpriteRenderer || r is UnityEngine.Tilemaps.TilemapRenderer) || !r.enabled || !r.gameObject.activeInHierarchy)
                        continue;
                    if (any) b.Encapsulate(r.bounds); else { b = r.bounds; any = true; }
                }
                if (!any)
                    continue;
                int w = Mathf.CeilToInt(b.size.x * Ppu) + 2, h = Mathf.CeilToInt(b.size.y * Ppu) + 2;
                w = Mathf.Min(w, 4096); h = Mathf.Min(h, 4096);
                Texture2D full = Render(main, b.center, w, h, 1);
                File.WriteAllBytes($"{OutDir}/full_{name}.png", full.EncodeToPNG());
                Object.DestroyImmediate(full);
                count++;
            }
        }
        finally
        {
            if (!string.IsNullOrEmpty(original))
                EditorSceneManager.OpenScene(original, OpenSceneMode.Single);
        }
        Debug.Log($"Store screenshots: {count} images in {Path.GetFullPath(OutDir)}");
        EditorUtility.RevealInFinder(OutDir);
    }

    static Texture2D Render(Camera main, Vector3 center, int Width, int Height, int Scale)
    {
        var go = new GameObject("StoreShotCamera") { hideFlags = HideFlags.HideAndDontSave };
        var cam = go.AddComponent<Camera>();
        cam.CopyFrom(main);
        cam.orthographic = true;
        cam.orthographicSize = Height / 2f / Ppu;
        cam.transform.position = new Vector3(Mathf.Round(center.x * Ppu) / Ppu, Mathf.Round(center.y * Ppu) / Ppu, main.transform.position.z);

        var rt = RenderTexture.GetTemporary(Width, Height, 24, RenderTextureFormat.ARGB32);
        rt.filterMode = FilterMode.Point;
        cam.targetTexture = rt;
        cam.ResetAspect();
        cam.Render();

        var small = new Texture2D(Width, Height, TextureFormat.RGB24, false);
        RenderTexture previous = RenderTexture.active;
        RenderTexture.active = rt;
        small.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
        small.Apply();
        RenderTexture.active = previous;
        cam.targetTexture = null;
        RenderTexture.ReleaseTemporary(rt);
        Object.DestroyImmediate(go);

        // En yakın komşu ile tam sayı büyütme
        Color32[] src = small.GetPixels32();
        var dst = new Color32[Width * Scale * Height * Scale];
        for (int y = 0; y < Height * Scale; y++)
        {
            int row = y / Scale * Width;
            for (int x = 0; x < Width * Scale; x++)
                dst[y * Width * Scale + x] = src[row + x / Scale];
        }
        Object.DestroyImmediate(small);
        var big = new Texture2D(Width * Scale, Height * Scale, TextureFormat.RGB24, false);
        big.SetPixels32(dst);
        big.Apply();
        return big;
    }
}
