using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

// Elle yapılmış eski sahnelere (Tutorial, Level 1-3) çatlak taş ve diken yerleştirir. Dikenler Spikes tilemap'ine yazılır.
// Koordinatlar karo hücresidir (0.16 birim). Tekrar çalıştırmak güvenli: önce kendi koyduklarını siler.
public static class ClassicLevelMechanics
{
    const float Cell = 0.16f;

    class Plan
    {
        public string Scene;
        public readonly List<RectInt> Cracked = new List<RectInt>();   // x, y, genişlik, yükseklik
        public readonly List<Vector3Int> Spikes = new List<Vector3Int>(); // x0, x1, y (zemindeki sıra)
        public readonly List<(Vector2Int cell, string name, string text)> Hints = new List<(Vector2Int, string, string)>();

        public Plan(string scene) => Scene = scene;
        public Plan X(int x0, int x1, int y0, int y1) { Cracked.Add(new RectInt(x0, y0, x1 - x0 + 1, y1 - y0 + 1)); return this; }
        public Plan Spike(int x0, int x1, int y) { Spikes.Add(new Vector3Int(x0, x1, y)); return this; }
        public Plan Hint(int x, int y, string name, string text) { Hints.Add((new Vector2Int(x, y), name, text)); return this; }
    }

    static readonly Plan[] Plans =
    {
        // Merdivenden çıkınca sola: önce diken şeridi, sonra çatlak taş kafesteki ilk anahtar
        new Plan("Assets/Scenes/Tutorial.unity")
            .Spike(-3, 2, 2)
            .X(-12, -8, 5, 5).X(-8, -8, 2, 4)
            .Hint(0, 5, "Hint_Spikes", "Spikes hurt the knight\nbut not the box")
            .Hint(-5, 7, "Hint_Cracked", "Launch the box hard\nto smash cracked stone"),

        // Başlangıç çukurunda diken (Chort öbür yanda kalır); kapı iki yandan tavana kadar çatlak taşla kapalı
        new Plan("Assets/Scenes/Level1.unity")
            .Spike(-2, 3, -4)
            .X(21, 21, 14, 19).X(27, 27, 14, 19),

        // Sol orta kattaki anahtar çatlak taş kafeste; üst sağ platformda merdivenle kapı arasında diken
        new Plan("Assets/Scenes/Level2.unity")
            .X(-11, -5, 13, 13).X(-5, -5, 9, 12).X(-11, -9, 8, 8)
            .Spike(28, 32, 15),

        // Duvara dayalı anahtar çatlak taş cepte; alt koridorda ve kapının önünde diken
        new Plan("Assets/Scenes/Level3.unity")
            .X(25, 27, 5, 5).X(25, 25, 3, 4)
            .Spike(-5, -1, -4).Spike(37, 38, -3),
    };

    [MenuItem("Tools/Box Knight/Add Mechanics To Classic Levels")]
    static void ApplyAll()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;
        GameObject cracked = LevelBuilder.CrackedBlockPrefab();
        foreach (Plan plan in Plans)
            Apply(plan, cracked);
    }

    static void Apply(Plan plan, GameObject cracked)
    {
        Scene scene = EditorSceneManager.OpenScene(plan.Scene, OpenSceneMode.Single);
        GameObject map = null;
        foreach (GameObject root in scene.GetRootGameObjects())
            if (root.name == "Map")
                map = root;
        if (!map)
        {
            Debug.LogError($"ClassicLevelMechanics: {plan.Scene} içinde kökte Map yok.");
            return;
        }

        // Önceki çalıştırmadan kalanları sil
        string[] ours = { AssetDatabase.GetAssetPath(cracked) };
        List<GameObject> doomed = new List<GameObject>();
        foreach (Transform t in map.GetComponentsInChildren<Transform>(true))
        {
            GameObject go = t.gameObject;
            bool ourPrefab = PrefabUtility.IsOutermostPrefabInstanceRoot(go) &&
                             System.Array.IndexOf(ours, AssetDatabase.GetAssetPath(PrefabUtility.GetCorrespondingObjectFromSource(go))) >= 0;
            if (ourPrefab || go.name == "Hint_Spikes" || go.name == "Hint_Cracked")
                doomed.Add(go);
        }
        foreach (GameObject go in doomed)
            if (go)
                Object.DestroyImmediate(go);

        Tilemap spikes = LevelBuilder.SpikesTilemap(scene);
        if (spikes)
            spikes.ClearAllTiles();
        int blocks = 0, spikeCount = 0;
        foreach (RectInt r in plan.Cracked)
            for (int x = r.xMin; x < r.xMax; x++)
                for (int y = r.yMin; y < r.yMax; y++, blocks++)
                    LevelBuilder.Place(cracked, map.transform, Center(x, y));
        foreach (Vector3Int s in plan.Spikes)
            for (int x = s.x; x <= s.y && spikes; x++, spikeCount++)
                LevelBuilder.SetSpike(spikes, spikes.WorldToCell(Center(x, s.z)), false);
        foreach ((Vector2Int cell, string name, string text) in plan.Hints)
            LevelBuilder.CreateHint(map.transform, '_', text, Center(cell.x, cell.y)).name = name;

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"ClassicLevelMechanics: {plan.Scene} — {blocks} çatlak taş, {spikeCount} diken, {plan.Hints.Count} ipucu.");
    }

    static Vector3 Center(int x, int y) => new Vector3((x + 0.5f) * Cell, (y + 0.5f) * Cell, 0f);
}
