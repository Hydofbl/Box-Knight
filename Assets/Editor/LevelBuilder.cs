using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

// Assets/Levels/*.txt dosyalarından bölüm sahnesi kurar (Level4.txt -> Assets/Scenes/Level4.unity).
// Sahne yoksa Level3 kopyalanır; varsa harita, anahtar, düşman, çatlak taş ve ipuçları silinip
// metinden yeniden kurulur. Karakterlerin anlamı metin dosyasının başında yazar.
public static class LevelBuilder
{
    const string LevelsFolder = "Assets/Levels";
    const string TemplateScene = "Assets/Scenes/Level3.unity";
    const string CaveFolder = "Assets/ThirdParty/Cave Platformer Tileset/Individual PNG files/Tileset/cave_tileset";
    const string GeneratedTileFolder = "Assets/Tilemaps/Cave";
    const string LadderTilePath = "Assets/ThirdParty/Cave Platformer Tileset/Individual PNG files/Tileset/object_misc/objects_misc_12.asset";
    const string CrackedPrefabPath = "Assets/Prefabs/CrackedBlock.prefab";
    const string CrackedSpritePath = "Assets/2D Assets/spr_cracked_block.png";
    const string BreakSoundPath = "Assets/Audios/sfx_stone_break.wav";
    const string SpikesPrefabPath = "Assets/Prefabs/Spikes.prefab"; // eski tek tek diken nesneleri; yalnız dönüştürme için
    const string SpikeTilePath = "Assets/Tilemaps/Spike.asset";
    const string CaveSheetPath = "Assets/ThirdParty/Cave Platformer Tileset/Enviroment sprite sheets/cave_tileset.png";
    const string SpikesSpritePath = "Assets/ThirdParty/Cave Platformer Tileset/Individual PNG files/Tileset/object_misc/objects_misc_15.png";
    const string KeyPrefabPath = "Assets/Prefabs/Key.prefab";
    const string ChortPrefabPath = "Assets/Prefabs/Chort.prefab";
    const string SwampyPrefabPath = "Assets/Prefabs/Swampy.prefab";
    const string PlatformPrefabPath = "Assets/Prefabs/MovingPlatform.prefab";
    const string PlatformSpritePath = "Assets/2D Assets/spr_platform.png";
    const string RailDotSpritePath = "Assets/2D Assets/spr_platform_rail.png";
    const string RailAnchorSpritePath = "Assets/2D Assets/spr_platform_anchor.png";

    const float Cell = 0.16f;
    const int MarginX = 14, MarginY = 9; // harita dışı kaya dolgu; kamera boşluk görmesin

    // Yalnız metni sahnesinden yeni olanları (ya da sahnesi olmayanları) kurar; diğer sahneler dokunulmadan kalır
    [MenuItem("Tools/Box Knight/Build Levels From Text")]
    static void BuildChanged() => BuildLevels(false);

    [MenuItem("Tools/Box Knight/Rebuild All Levels From Text")]
    static void BuildAll() => BuildLevels(true);

    static void BuildLevels(bool force)
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;
        string[] files = Directory.GetFiles(LevelsFolder, "*.txt").OrderBy(f => f).ToArray();
        if (files.Length == 0)
        {
            Debug.LogWarning($"LevelBuilder: {LevelsFolder} içinde .txt yok.");
            return;
        }
        int built = 0;
        foreach (string file in files)
        {
            string txt = file.Replace('\\', '/');
            string scene = $"Assets/Scenes/{Path.GetFileNameWithoutExtension(txt)}.unity";
            if (force || !File.Exists(scene) || File.GetLastWriteTimeUtc(txt) > File.GetLastWriteTimeUtc(scene))
            {
                Build(txt);
                built++;
            }
        }
        if (built == 0)
            Debug.Log("LevelBuilder: değişen bölüm yok. Hepsini yeniden kurmak için Rebuild All Levels From Text.");
    }

    // ---------- metin ----------

    class LevelText
    {
        public readonly List<string> Rows = new List<string>();
        public readonly Dictionary<char, string> Hints = new Dictionary<char, string>();
        public int Width, Height;

        public char At(int c, int r) => r < 0 || r >= Height || c < 0 || c >= Width ? '#' : Rows[r][c];
        public bool Solid(int c, int r) => At(c, r) == '#';
    }

    static LevelText Parse(string path) => Parse(File.ReadAllLines(path));

    static LevelText Parse(IEnumerable<string> lines)
    {
        LevelText level = new LevelText();
        foreach (string raw in lines)
        {
            string line = raw.TrimEnd();
            if (line.Length == 0 || line.StartsWith("//"))
                continue;
            if (line.StartsWith("hint ") && line.Length > 6 && line[6] == ':')
            {
                level.Hints[line[5]] = line.Substring(7).Trim().Replace("\\n", "\n");
                continue;
            }
            level.Rows.Add(line);
        }
        level.Height = level.Rows.Count;
        level.Width = level.Rows.Count == 0 ? 0 : level.Rows.Max(r => r.Length);
        for (int i = 0; i < level.Rows.Count; i++)
            level.Rows[i] = level.Rows[i].PadRight(level.Width, '#');
        return level;
    }

    // ---------- kurulum ----------

    static void Build(string txtPath)
    {
        string name = Path.GetFileNameWithoutExtension(txtPath);
        string scenePath = $"Assets/Scenes/{name}.unity";
        LevelText level = Parse(txtPath);
        if (level.Height == 0)
        {
            Debug.LogError($"LevelBuilder: {txtPath} boş.");
            return;
        }

        if (!File.Exists(scenePath))
            AssetDatabase.CopyAsset(TemplateScene, scenePath);
        Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

        GameObject mapRoot = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "Map");
        Tilemap platforms = FindTilemap(scene, "Platforms");
        Tilemap ladders = FindTilemap(scene, "Ladders");
        PlayerManager player = Object.FindFirstObjectByType<PlayerManager>();
        GameManager gameManager = Object.FindFirstObjectByType<GameManager>();
        Transform door = mapRoot ? mapRoot.transform.Find("door") : null;
        if (!mapRoot || !platforms || !ladders || !player || !gameManager || !door)
        {
            Debug.LogError($"LevelBuilder: {scenePath} şablon yapısında değil (Map, Platforms, Ladders, door, Player, GameManager gerekli).");
            return;
        }

        ClearPlacedObjects(scene);
        BuildTiles(level, scene, platforms, ladders);
        BuildBackground(level, mapRoot.transform.Find("Background"));

        GameObject cracked = CrackedBlockPrefab();
        GameObject keyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(KeyPrefabPath);
        GameObject chortPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ChortPrefabPath);
        GameObject swampyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SwampyPrefabPath);
        int keys = 0, players = 0, doors = 0;
        BuildPlatforms(level, name, mapRoot.transform);

        for (int r = 0; r < level.Height; r++)
        {
            for (int c = 0; c < level.Width; c++)
            {
                char ch = level.At(c, r);
                Vector3 center = CellCenter(level, c, r);
                float bottom = center.y - Cell * 0.5f;
                switch (ch)
                {
                    case '#': case ' ': case '.': case 'H': case '=': case '~': case '^': case 'v':
                        break;
                    case 'X': case '%':
                        Place(cracked, mapRoot.transform, center);
                        break;
                    case 'P':
                        player.transform.position = new Vector3(center.x, bottom + 0.12f, 0f);
                        players++;
                        break;
                    case 'K':
                        Place(keyPrefab, mapRoot.transform, center);
                        keys++;
                        break;
                    case 'C':
                        Place(chortPrefab, mapRoot.transform, new Vector3(center.x, bottom + 0.14f, 0f));
                        break;
                    case 'S':
                        Place(swampyPrefab, mapRoot.transform, new Vector3(center.x, bottom + 0.1f, 0f));
                        break;
                    case 'D':
                        door.position = new Vector3(center.x, bottom + 0.16f, 0f); // kapı 32 piksel, tabanı zeminde
                        doors++;
                        break;
                    default:
                        if (level.Hints.TryGetValue(ch, out string hint))
                            CreateHint(mapRoot.transform, ch, hint, center);
                        else
                            Debug.LogWarning($"LevelBuilder: {name} satır {r + 1}, sütun {c + 1}: bilinmeyen '{ch}', boşluk sayıldı.");
                        break;
                }
            }
        }

        if (players != 1 || doors != 1 || keys == 0)
            Debug.LogWarning($"LevelBuilder: {name} haritasında 1 P, 1 D ve en az 1 K olmalı (P {players}, D {doors}, K {keys}).");

        SerializedObject gm = new SerializedObject(gameManager);
        gm.FindProperty("neededKey").intValue = keys;
        gm.ApplyModifiedPropertiesWithoutUndo();

        // Kamera oyuncudan başlasın, açılışta haritanın öbür ucundan kaymasın
        CameraFollow cam = Object.FindFirstObjectByType<CameraFollow>();
        if (cam)
            cam.transform.position = new Vector3(player.transform.position.x, player.transform.position.y, cam.transform.position.z);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AddToBuildSettings(scenePath);
        Debug.Log($"LevelBuilder: {scenePath} kuruldu ({level.Width}x{level.Height}, {keys} anahtar).");
    }

    static Vector3 CellCenter(LevelText level, int c, int r) =>
        new Vector3((c + 0.5f) * Cell, (level.Height - 1 - r + 0.5f) * Cell, 0f);

    static Vector3Int CellPos(LevelText level, int c, int r) => new Vector3Int(c, level.Height - 1 - r, 0);

    static Tilemap FindTilemap(Scene scene, string gridName)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
            foreach (Grid grid in root.GetComponentsInChildren<Grid>(true))
                if (grid.name == gridName)
                    return grid.GetComponentInChildren<Tilemap>(true);
        return null;
    }

    internal static GameObject Place(GameObject prefab, Transform parent, Vector3 position)
    {
        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        go.transform.position = position;
        return go;
    }

    // Önceki kurulumdan (ya da şablondan) kalan yerleştirilmiş nesneleri temizler
    static void ClearPlacedObjects(Scene scene)
    {
        string[] placed = { KeyPrefabPath, ChortPrefabPath, SwampyPrefabPath, CrackedPrefabPath, SpikesPrefabPath, PlatformPrefabPath };
        List<GameObject> doomed = new List<GameObject>();
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                GameObject go = t.gameObject;
                if (go.name.StartsWith("Hint_"))
                    doomed.Add(go);
                else if (PrefabUtility.IsOutermostPrefabInstanceRoot(go) &&
                         placed.Contains(AssetDatabase.GetAssetPath(PrefabUtility.GetCorrespondingObjectFromSource(go))))
                    doomed.Add(go);
            }
        }
        foreach (GameObject go in doomed)
            if (go)
                Object.DestroyImmediate(go);
    }

    // ---------- karolar ----------

    static void BuildTiles(LevelText level, Scene scene, Tilemap platforms, Tilemap ladders)
    {
        platforms.ClearAllTiles();
        ladders.ClearAllTiles();

        List<Vector3Int> positions = new List<Vector3Int>();
        List<TileBase> tiles = new List<TileBase>();
        for (int r = -MarginY; r < level.Height + MarginY; r++)
        {
            for (int c = -MarginX; c < level.Width + MarginX; c++)
            {
                if (!level.Solid(c, r))
                    continue;
                positions.Add(CellPos(level, c, r));
                tiles.Add(RockTile(level, c, r));
            }
        }
        platforms.SetTiles(positions.ToArray(), tiles.ToArray());
        platforms.CompressBounds();

        TileBase ladder = AssetDatabase.LoadAssetAtPath<TileBase>(LadderTilePath);
        positions.Clear();
        for (int r = 0; r < level.Height; r++)
            for (int c = 0; c < level.Width; c++)
                if (level.At(c, r) == 'H' || level.At(c, r) == '%')
                    positions.Add(CellPos(level, c, r));
        ladders.SetTiles(positions.ToArray(), Enumerable.Repeat(ladder, positions.Count).ToArray());
        ladders.CompressBounds();

        Tilemap spikes = SpikesTilemap(scene);
        if (!spikes)
            return;
        spikes.ClearAllTiles();
        for (int r = 0; r < level.Height; r++)
            for (int c = 0; c < level.Width; c++)
                if (level.At(c, r) == '^' || level.At(c, r) == 'v')
                    SetSpike(spikes, CellPos(level, c, r), level.At(c, r) == 'v');
        spikes.CompressBounds();
    }

    // ---------- dikenler ----------

    // Dikenler merdivenler gibi kendi ızgarasındaki tek bir tilemap'te durur. Sahnede yoksa
    // merdiven ızgarasıyla aynı ayarlarla kurulur: tetikleyici karo çarpıştırıcısı ve Spikes bileşeni.
    internal static Tilemap SpikesTilemap(Scene scene)
    {
        Tilemap existing = FindTilemap(scene, "Spikes");
        if (existing)
            return existing;
        Tilemap ladders = FindTilemap(scene, "Ladders");
        if (!ladders)
            return null;
        Grid ladderGrid = ladders.layoutGrid;

        GameObject gridGo = new GameObject("Spikes");
        gridGo.transform.SetParent(ladderGrid.transform.parent, false);
        gridGo.transform.SetSiblingIndex(ladderGrid.transform.GetSiblingIndex() + 1);
        gridGo.transform.localPosition = ladderGrid.transform.localPosition;
        gridGo.transform.localRotation = ladderGrid.transform.localRotation;
        gridGo.transform.localScale = ladderGrid.transform.localScale;
        Grid grid = gridGo.AddComponent<Grid>();
        grid.cellSize = ladderGrid.cellSize;
        grid.cellGap = ladderGrid.cellGap;
        grid.cellLayout = ladderGrid.cellLayout;
        grid.cellSwizzle = ladderGrid.cellSwizzle;

        GameObject mapGo = new GameObject("Tilemap");
        mapGo.transform.SetParent(gridGo.transform, false);
        mapGo.transform.localPosition = ladders.transform.localPosition;
        Tilemap map = mapGo.AddComponent<Tilemap>();
        map.tileAnchor = ladders.tileAnchor;
        map.orientation = ladders.orientation;
        TilemapRenderer renderer = mapGo.AddComponent<TilemapRenderer>();
        TilemapRenderer ladderRenderer = ladders.GetComponent<TilemapRenderer>();
        if (ladderRenderer)
        {
            renderer.sharedMaterial = ladderRenderer.sharedMaterial;
            renderer.sortingLayerID = ladderRenderer.sortingLayerID;
        }
        renderer.sortingOrder = 3; // merdivenin (2) üstünde, düşmanın (4) altında
        mapGo.AddComponent<TilemapCollider2D>().isTrigger = true;
        mapGo.AddComponent<Spikes>();
        return map;
    }

    internal static void SetSpike(Tilemap map, Vector3Int cell, bool ceiling)
    {
        Matrix4x4 matrix = ceiling ? Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(0f, 0f, 180f), Vector3.one) : Matrix4x4.identity;
        map.SetTile(new TileChangeData(cell, SpikeTile(), Color.white, matrix), true);
    }

    // Hücrenin tamamını kaplayan tetikleyici; asıl ölüm bölgesine Spikes bakar
    static TileBase SpikeTile()
    {
        Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(SpikeTilePath);
        if (tile)
            return tile;
        tile = ScriptableObject.CreateInstance<Tile>();
        tile.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpikesSpritePath);
        tile.colliderType = Tile.ColliderType.Grid;
        tile.flags = TileFlags.None; // tavan dikeni döndürülebilsin
        AssetDatabase.CreateAsset(tile, SpikeTilePath);
        return tile;
    }

    // Var olan sahneleri günceller: tek tek diken nesnelerini Spikes tilemap'ine taşır ve kayanın iç
    // köşelerine köşe karosu koyar. Build Settings'teki bütün sahnelere uygulanır; sonra eski diken
    // prefabı silinir.
    [MenuItem("Tools/Box Knight/Update Scenes (Spike Tilemap, Rock Corners)")]
    static void UpdateScenes()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;
        string active = SceneManager.GetActiveScene().path;
        int spikeCount = 0, cornerCount = 0, leftovers = 0;
        foreach (EditorBuildSettingsScene entry in EditorBuildSettings.scenes)
        {
            if (!File.Exists(entry.path))
                continue;
            Scene scene = EditorSceneManager.OpenScene(entry.path, OpenSceneMode.Single);
            int spikes = MoveSpikes(scene), corners = FixCorners(FindTilemap(scene, "Platforms"));
            leftovers += OldSpikes(scene).Count;
            if (spikes + corners == 0)
                continue;
            spikeCount += spikes;
            cornerCount += corners;
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"LevelBuilder: {entry.path}: {spikes} diken, {corners} köşe.");
        }
        // Eski prefab ancak hiçbir sahnede örneği kalmadıysa silinir; kalırsa Missing Prefab olurlar
        if (AssetDatabase.LoadAssetAtPath<GameObject>(SpikesPrefabPath) && leftovers == 0)
            AssetDatabase.DeleteAsset(SpikesPrefabPath);
        else if (leftovers > 0)
            Debug.LogError($"LevelBuilder: {leftovers} eski diken nesnesi taşınamadı; Spikes.prefab silinmedi.");
        AssetDatabase.SaveAssets();
        if (!string.IsNullOrEmpty(active) && File.Exists(active))
            EditorSceneManager.OpenScene(active, OpenSceneMode.Single);
        Debug.Log($"LevelBuilder: toplam {spikeCount} diken tilemap'e taşındı, {cornerCount} köşe karosu kondu.");
    }

    // Eski diken nesneleri: Spikes.prefab örnekleri ya da Spikes ızgarası dışında Spikes bileşeni taşıyanlar
    static List<GameObject> OldSpikes(Scene scene)
    {
        Tilemap current = FindTilemap(scene, "Spikes");
        List<GameObject> old = new List<GameObject>();
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                GameObject go = t.gameObject;
                if (current && t.IsChildOf(current.layoutGrid.transform))
                    continue;
                bool instance = PrefabUtility.IsOutermostPrefabInstanceRoot(go) &&
                                AssetDatabase.GetAssetPath(PrefabUtility.GetCorrespondingObjectFromSource(go)) == SpikesPrefabPath;
                bool loose = !PrefabUtility.IsPartOfPrefabInstance(go) && go.GetComponent<Spikes>();
                if (instance || loose)
                    old.Add(go);
            }
        }
        return old;
    }

    static int MoveSpikes(Scene scene)
    {
        List<GameObject> old = OldSpikes(scene);
        if (old.Count == 0)
            return 0;

        Tilemap map = SpikesTilemap(scene);
        if (!map)
        {
            Debug.LogError($"LevelBuilder: {scene.path} içinde Ladders ızgarası yok; dikenler taşınamadı.");
            return 0;
        }
        foreach (GameObject go in old)
        {
            Vector3Int cell = map.WorldToCell(go.transform.position);
            SetSpike(map, cell, Vector3.Dot(go.transform.up, Vector3.up) < 0f);
            Object.DestroyImmediate(go);
        }
        map.CompressBounds();
        return old.Count;
    }

    // Dört yanı kaya olan düz dolgu karosu, çaprazında boşluk varsa iç köşe karosuna döner
    static int FixCorners(Tilemap platforms)
    {
        if (!platforms)
            return 0;
        TileBase back = AssetDatabase.LoadAssetAtPath<TileBase>($"{CaveFolder}/main_tiles_16x16_back.asset");
        int count = 0;
        BoundsInt bounds = platforms.cellBounds;
        foreach (Vector3Int p in bounds.allPositionsWithin)
        {
            if (platforms.GetTile(p) != back)
                continue;
            bool Has(int dx, int dy) => platforms.HasTile(new Vector3Int(p.x + dx, p.y + dy, 0));
            int corner = InnerCorner(Has(0, 1), Has(0, -1), Has(-1, 0), Has(1, 0), Has(-1, 1), Has(1, 1), Has(-1, -1), Has(1, -1));
            if (corner < 0)
                continue;
            platforms.SetTile(p, CaveTile(corner));
            count++;
        }
        return count;
    }

    // Kaya karosunun dört yanı doluysa ve bir çaprazı boşsa, boşluğa bakan iç köşe karosu (yoksa -1).
    // Karo setinin kahverengi iç köşeleri yalnız sprite sheet'te var: 52 sol üst, 53 sağ üst, 60 sol alt, 61 sağ alt.
    static int InnerCorner(bool up, bool down, bool left, bool right, bool upLeft, bool upRight, bool downLeft, bool downRight)
    {
        if (!(up && down && left && right))
            return -1;
        if (!upLeft) return 52;
        if (!upRight) return 53;
        if (!downLeft) return 60;
        if (!downRight) return 61;
        return -1;
    }

    // Kayanın taş yüzü boşluğa bakar: üstü açıksa zemin, altı açıksa tavan, yanı açıksa duvar karosu
    static TileBase RockTile(LevelText level, int c, int r)
    {
        bool up = !level.Solid(c, r - 1), down = !level.Solid(c, r + 1);
        bool left = !level.Solid(c - 1, r), right = !level.Solid(c + 1, r);
        int variant = ((c * 73856093) ^ (r * 19349663)) & 3; // her seferinde aynı çeşitlilik

        if (up)
            return CaveTile(left && !right ? 37 : right && !left ? 36 : 32 + variant);
        if (down)
            return CaveTile(left && !right ? 45 : right && !left ? 44 : 40 + variant);
        if (right)
            return CaveTile((variant & 1) == 0 ? 38 : 46);
        if (left)
            return CaveTile((variant & 1) == 0 ? 39 : 47);
        int corner = InnerCorner(true, true, true, true,
            level.Solid(c - 1, r - 1), level.Solid(c + 1, r - 1), level.Solid(c - 1, r + 1), level.Solid(c + 1, r + 1));
        if (corner >= 0)
            return CaveTile(corner);
        return AssetDatabase.LoadAssetAtPath<TileBase>($"{CaveFolder}/main_tiles_16x16_back.asset");
    }

    static readonly Dictionary<int, TileBase> tileCache = new Dictionary<int, TileBase>();

    // Hazır karo varsa onu, yoksa PNG'den bir kez üretip Assets/Tilemaps/Cave altına kaydeder
    static TileBase CaveTile(int index)
    {
        if (tileCache.TryGetValue(index, out TileBase cached) && cached)
            return cached;
        TileBase tile = AssetDatabase.LoadAssetAtPath<TileBase>($"{CaveFolder}/main_tiles_16x16_{index}.asset");
        if (!tile)
        {
            string path = $"{GeneratedTileFolder}/cave_{index}.asset";
            tile = AssetDatabase.LoadAssetAtPath<TileBase>(path);
            if (!tile)
            {
                if (!AssetDatabase.IsValidFolder(GeneratedTileFolder))
                    AssetDatabase.CreateFolder("Assets/Tilemaps", "Cave");
                Tile created = ScriptableObject.CreateInstance<Tile>();
                // 0-47 tek tek PNG olarak var; iç köşeler gibi sonrakiler yalnız sprite sheet'te
                created.sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{CaveFolder}/main_tiles_16x16_{index}.png") ??
                                 AssetDatabase.LoadAllAssetsAtPath(CaveSheetPath).OfType<Sprite>().FirstOrDefault(sp => sp.name == $"tileset-cave_{index}");
                created.colliderType = Tile.ColliderType.Sprite;
                AssetDatabase.CreateAsset(created, path);
                tile = created;
            }
        }
        tileCache[index] = tile;
        return tile;
    }

    // ---------- arka plan, ipucu, prefab ----------

    // Tuğla arka planı boş alanın tamamını kaplayacak şekilde yeniden dizer
    static void BuildBackground(LevelText level, Transform background)
    {
        if (!background || background.childCount == 0)
            return;
        SpriteRenderer template = background.GetChild(0).GetComponent<SpriteRenderer>();
        Sprite sprite = template.sprite;
        int order = template.sortingOrder;
        int layer = template.gameObject.layer;
        for (int i = background.childCount - 1; i >= 0; i--)
            Object.DestroyImmediate(background.GetChild(i).gameObject);

        int minC = int.MaxValue, maxC = int.MinValue, minR = int.MaxValue, maxR = int.MinValue;
        for (int r = 0; r < level.Height; r++)
            for (int c = 0; c < level.Width; c++)
                if (!level.Solid(c, r))
                {
                    minC = Mathf.Min(minC, c); maxC = Mathf.Max(maxC, c);
                    minR = Mathf.Min(minR, r); maxR = Mathf.Max(maxR, r);
                }
        if (minC > maxC)
            return;

        Vector2 size = sprite.bounds.size;
        float left = minC * Cell, right = (maxC + 1) * Cell;
        float bottom = (level.Height - 1 - maxR) * Cell, top = (level.Height - minR) * Cell;
        int n = 0;
        for (float y = bottom + size.y * 0.5f; y - size.y * 0.5f < top; y += size.y)
        {
            for (float x = left + size.x * 0.5f; x - size.x * 0.5f < right; x += size.x)
            {
                GameObject go = new GameObject(n == 0 ? "BrickBackground" : $"BrickBackground ({n})");
                go.layer = layer;
                go.transform.SetParent(background, false);
                go.transform.position = new Vector3(x, y, 0f);
                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sprite;
                sr.sortingOrder = order;
                n++;
            }
        }
    }

    // Tutorial'daki ipucu yazılarıyla aynı ayarlar
    internal static GameObject CreateHint(Transform parent, char key, string text, Vector3 position)
    {
        GameObject go = new GameObject($"Hint_{key}");
        go.transform.SetParent(parent, false);
        go.transform.position = position;
        TextMeshPro tmp = go.AddComponent<TextMeshPro>();
        tmp.text = text;
        tmp.fontSize = 0.5f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = new Color(1f, 1f, 1f, 0.8f);
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.rectTransform.sizeDelta = new Vector2(2f, 0.4f);
        tmp.sortingOrder = 5;
        return go;
    }

    internal static GameObject CrackedBlockPrefab()
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CrackedPrefabPath);
        if (prefab)
            return prefab;

        GameObject go = new GameObject("CrackedBlock");
        go.layer = LayerMask.NameToLayer("Ground"); // zemin sayılsın: kutu üstünde durur, düşman döner
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(CrackedSpritePath);
        sr.sortingOrder = 3; // merdivenin (2) üstünde, düşmanın (4) altında
        go.AddComponent<BoxCollider2D>().size = new Vector2(Cell, Cell);
        BreakableBlock block = go.AddComponent<BreakableBlock>();
        SerializedObject so = new SerializedObject(block);
        so.FindProperty("breakSound").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(BreakSoundPath);
        so.ApplyModifiedPropertiesWithoutUndo();
        prefab = PrefabUtility.SaveAsPrefabAsset(go, CrackedPrefabPath);
        Object.DestroyImmediate(go);
        return prefab;
    }

    // ---------- hareketli platform ----------

    // '=' dizisi platformun başlangıcı, aynı uzunluktaki '~' dizisi yolun öbür ucu:
    // aynı satırdaysa yatay, aynı sütunlardaysa dikey gider. Platformun üstü hücrenin üstüyle hizalıdır.
    static void BuildPlatforms(LevelText level, string name, Transform parent)
    {
        List<RectInt> starts = Runs(level, '='), ends = Runs(level, '~');
        if (starts.Count == 0)
            return;
        GameObject prefab = PlatformPrefab();
        foreach (RectInt s in starts)
        {
            RectInt best = default;
            float bestDistance = float.MaxValue;
            foreach (RectInt e in ends)
            {
                if (e.width != s.width || (e.y != s.y && e.x != s.x) || !PathClear(level, s, e))
                    continue;
                float d = Vector2Int.Distance(e.position, s.position);
                if (d < bestDistance)
                {
                    bestDistance = d;
                    best = e;
                }
            }
            if (bestDistance == float.MaxValue)
            {
                Debug.LogWarning($"LevelBuilder: {name} satır {s.y + 1}: '=' platformunun aynı satırda ya da sütunda {s.width} uzunlukta '~' ucu yok.");
                continue;
            }
            ends.Remove(best);

            Vector2 from = PlatformCenter(level, s), to = PlatformCenter(level, best);
            GameObject go = Place(prefab, parent, from);
            Vector2 size = new Vector2(s.width * Cell, PlatformHeight);
            SerializedObject sr = new SerializedObject(go.GetComponent<SpriteRenderer>());
            sr.FindProperty("m_Size").vector2Value = size;
            sr.ApplyModifiedPropertiesWithoutUndo();
            SerializedObject box = new SerializedObject(go.GetComponent<BoxCollider2D>());
            box.FindProperty("m_Size").vector2Value = size;
            box.ApplyModifiedPropertiesWithoutUndo();
            SerializedObject mp = new SerializedObject(go.GetComponent<MovingPlatform>());
            mp.FindProperty("start").vector2Value = from;
            mp.FindProperty("end").vector2Value = to;
            mp.ApplyModifiedPropertiesWithoutUndo();
        }
        foreach (RectInt e in ends)
            Debug.LogWarning($"LevelBuilder: {name} satır {e.y + 1}: eşi olmayan '~' dizisi.");
    }

    // Platformun süpürdüğü hücrelerde kaya olmamalı; aynı satırdaki başka bir platformun ucuyla karışmaz
    static bool PathClear(LevelText level, RectInt a, RectInt b)
    {
        for (int r = Mathf.Min(a.y, b.y); r <= Mathf.Max(a.y, b.y); r++)
            for (int c = Mathf.Min(a.x, b.x); c < Mathf.Max(a.x, b.x) + a.width; c++)
                if (level.Solid(c, r))
                    return false;
        return true;
    }

    const float PlatformHeight = 0.08f; // 8 piksel; hücrenin üst yarısı

    static Vector2 PlatformCenter(LevelText level, RectInt run)
    {
        Vector3 first = CellCenter(level, run.x, run.y), last = CellCenter(level, run.x + run.width - 1, run.y);
        return new Vector2((first.x + last.x) * 0.5f, first.y + Cell * 0.5f - PlatformHeight * 0.5f);
    }

    // Satır satır yan yana aynı karakter dizileri: x sütun, y satır, width uzunluk
    static List<RectInt> Runs(LevelText level, char ch)
    {
        List<RectInt> runs = new List<RectInt>();
        for (int r = 0; r < level.Height; r++)
            for (int c = 0; c < level.Width; c++)
            {
                if (level.At(c, r) != ch)
                    continue;
                int c0 = c;
                while (level.At(c + 1, r) == ch)
                    c++;
                runs.Add(new RectInt(c0, r, c - c0 + 1, 1));
            }
        return runs;
    }

    internal static GameObject PlatformPrefab()
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlatformPrefabPath);
        if (prefab)
            return prefab;

        GameObject go = new GameObject("MovingPlatform");
        go.layer = LayerMask.NameToLayer("Ground"); // zemin sayılsın: üstünde yürünür, kutu iner, düşman döner
        Vector2 size = new Vector2(3 * Cell, PlatformHeight);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(PlatformSpritePath);
        sr.drawMode = SpriteDrawMode.Tiled; // uçlardaki demir bantlar sabit, tahta ortası döşenir
        sr.size = size;
        sr.sortingOrder = 3;
        Rigidbody2D rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        go.AddComponent<BoxCollider2D>().size = size;
        MovingPlatform platform = go.AddComponent<MovingPlatform>();
        SerializedObject so = new SerializedObject(platform);
        so.FindProperty("railDot").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(RailDotSpritePath);
        so.FindProperty("railAnchor").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(RailAnchorSpritePath);
        so.ApplyModifiedPropertiesWithoutUndo();
        prefab = PrefabUtility.SaveAsPrefabAsset(go, PlatformPrefabPath);
        Object.DestroyImmediate(go);
        return prefab;
    }

    // ---------- jenerik ----------

    const string CreditsScene = "Assets/Scenes/Credits.unity";
    const string SignSpritePath = "Assets/2D Assets/spr_sign.png";
    const string PixelFontPath = "Assets/Fonts/PixelifySans SDF.asset";

    // Tek ekranlık mağara odası (kamera 20x11 karo gösterir); D şövalyenin çıktığı kapı
    static readonly string[] CreditsRoom =
    {
        "####################",
        "#                  #",
        "#                  #",
        "#                  #",
        "#                  #",
        "#                  #",
        "#                  #",
        "#                  #",
        "#                  #",
        "# D                #",
        "####################",
    };

    // Eski 3D jenerik sahnesinin yerine bölüm şablonundan kurulur: aynı karolar, arka plan, kamera ve müzik.
    // Oyuncu, oyun yöneticisi ve HUD silinir; şövalyenin görüntüsü ve animasyonu CreditsSequence'e kalır.
    [MenuItem("Tools/Box Knight/Build Credits Scene")]
    static void BuildCredits()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;
        AssetDatabase.DeleteAsset(CreditsScene);
        if (AssetDatabase.IsValidFolder("Assets/Scenes/Credits")) // eski sahnenin ışık verisi
            AssetDatabase.DeleteAsset("Assets/Scenes/Credits");
        AssetDatabase.CopyAsset(TemplateScene, CreditsScene);
        Scene scene = EditorSceneManager.OpenScene(CreditsScene, OpenSceneMode.Single);

        LevelText level = Parse(CreditsRoom);
        GameObject mapRoot = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "Map");
        Tilemap platforms = FindTilemap(scene, "Platforms");
        Tilemap ladders = FindTilemap(scene, "Ladders");
        PlayerManager player = Object.FindFirstObjectByType<PlayerManager>();
        GameManager gameManager = Object.FindFirstObjectByType<GameManager>();
        CameraFollow cam = Object.FindFirstObjectByType<CameraFollow>();
        Transform door = mapRoot ? mapRoot.transform.Find("door") : null;
        if (!mapRoot || !platforms || !ladders || !player || !gameManager || !door || !cam)
        {
            Debug.LogError("LevelBuilder: şablon sahne beklenen yapıda değil (Map, Platforms, Ladders, door, Player, GameManager, kamera).");
            return;
        }

        ClearPlacedObjects(scene);
        BuildTiles(level, scene, platforms, ladders);
        BuildBackground(level, mapRoot.transform.Find("Background"));

        // Odanın iç sınırları
        int minC = int.MaxValue, maxC = int.MinValue, minR = int.MaxValue, maxR = int.MinValue;
        for (int r = 0; r < level.Height; r++)
            for (int c = 0; c < level.Width; c++)
            {
                if (level.Solid(c, r))
                    continue;
                minC = Mathf.Min(minC, c); maxC = Mathf.Max(maxC, c);
                minR = Mathf.Min(minR, r); maxR = Mathf.Max(maxR, r);
                if (level.At(c, r) == 'D')
                {
                    Vector3 center = CellCenter(level, c, r);
                    door.position = new Vector3(center.x, center.y - Cell * 0.5f + 0.16f, 0f);
                }
            }

        // Kapı açık dursun; kapı yazısı ve oyun yöneticisi gider
        SerializedObject gm = new SerializedObject(gameManager);
        GameObject openGate = gm.FindProperty("openGate").objectReferenceValue as GameObject;
        GameObject closeGate = gm.FindProperty("closeGate").objectReferenceValue as GameObject;
        GameObject doorText = gm.FindProperty("doorText").objectReferenceValue as GameObject;
        if (openGate) openGate.SetActive(true);
        if (closeGate) closeGate.SetActive(false);
        if (doorText) Object.DestroyImmediate(doorText);

        // Şövalye: oyuncunun gövdesinden yalnız görüntü ve animasyon
        SpriteRenderer bodySprite = player.Body.GetComponent<SpriteRenderer>();
        GameObject knight = new GameObject("Knight");
        SpriteRenderer knightSprite = knight.AddComponent<SpriteRenderer>();
        knightSprite.sprite = bodySprite.sprite;
        knightSprite.sharedMaterial = bodySprite.sharedMaterial;
        knightSprite.sortingOrder = 6;
        Animator knightAnimator = knight.AddComponent<Animator>();
        knightAnimator.runtimeAnimatorController = player.Body.GetComponent<Animator>().runtimeAnimatorController;

        Object.DestroyImmediate(player.gameObject);
        Object.DestroyImmediate(gameManager.gameObject);

        // HUD'dan yalnız müzik çalar kalır
        MusicPlayer music = Object.FindFirstObjectByType<MusicPlayer>();
        if (music)
            for (int i = music.transform.childCount - 1; i >= 0; i--)
                Object.DestroyImmediate(music.transform.GetChild(i).gameObject);

        // Kamera odanın ortasında sabit durur (takip edilen yok, yalnız sarsılır)
        SerializedObject follow = new SerializedObject(cam);
        follow.FindProperty("followTransform").objectReferenceValue = null;
        follow.ApplyModifiedPropertiesWithoutUndo();
        cam.transform.position = new Vector3(level.Width * Cell * 0.5f, level.Height * Cell * 0.5f, cam.transform.position.z);

        GameObject credits = new GameObject("Credits");
        SerializedObject seq = new SerializedObject(credits.AddComponent<CreditsSequence>());
        seq.FindProperty("knight").objectReferenceValue = knightAnimator;
        seq.FindProperty("door").objectReferenceValue = door;
        seq.FindProperty("signSprite").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(SignSpritePath);
        seq.FindProperty("font").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(PixelFontPath);
        seq.FindProperty("minX").floatValue = minC * Cell;
        seq.FindProperty("maxX").floatValue = (maxC + 1) * Cell;
        seq.FindProperty("floorY").floatValue = (level.Height - 1 - maxR) * Cell;
        seq.FindProperty("ceilingY").floatValue = (level.Height - minR) * Cell;
        seq.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        // Sahne yeniden oluştuğu için kimliği değişti; build listesindeki yeri aynı kalır
        List<EditorBuildSettingsScene> scenes = EditorBuildSettings.scenes.ToList();
        int index = scenes.FindIndex(s => s.path == CreditsScene);
        if (index >= 0)
            scenes[index] = new EditorBuildSettingsScene(CreditsScene, true);
        else
            scenes.Add(new EditorBuildSettingsScene(CreditsScene, true));
        EditorBuildSettings.scenes = scenes.ToArray();
        AssetDatabase.SaveAssets();
        Debug.Log("LevelBuilder: jenerik sahnesi kuruldu.");
    }

    static void AddToBuildSettings(string scenePath)
    {
        List<EditorBuildSettingsScene> scenes = EditorBuildSettings.scenes.ToList();
        if (scenes.Any(s => s.path == scenePath))
            return;
        int credits = scenes.FindIndex(s => s.path.EndsWith("/Credits.unity"));
        scenes.Insert(credits >= 0 ? credits : scenes.Count, new EditorBuildSettingsScene(scenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
