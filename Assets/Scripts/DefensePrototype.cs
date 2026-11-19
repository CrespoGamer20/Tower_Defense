using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

public sealed class DefensePrototype : MonoBehaviour
{
    [Serializable]
    private struct Wave
    {
        [Min(1)] public int enemies;
        [Min(1)] public int health;
        [Min(0.1f)] public float interval;
        [Min(0.1f)] public float speed;
        [Min(0)] public int batEvery;
    }

    private enum Phase { Preparation, Wave, Defeat, Victory }
    private enum TowerRole { Rango, Ritmo }

    [Serializable]
    private struct StartingTower
    {
        public Vector3Int cell;
        public TowerRole role;
    }

    [SerializeField] private BatController batPrefab;
    [SerializeField] private Vector3[] route;
    [SerializeField] private Wave[] waves;
    [SerializeField] private StartingTower[] startingTowers = Array.Empty<StartingTower>();

    private const int TowerCost = 35;
    private const int MaximumLevel = 5;
    private const string SavePrefix = "TowerDefense.Prototype.";
    private static readonly string[] Roles = { "Rango", "Ritmo" };
    private static readonly Color[] TowerColors = { new(0.32f, 0.7f, 1f), new(1f, 0.68f, 0.3f) };

    private readonly List<DefenseTower> towers = new();
    private readonly List<RouteEnemy> enemies = new();
    private readonly int[] levels = { 1, 1 };
    private GridManager board;
    private Tile buildableTile;
    private Sprite marker;
    private Camera view;
    private Phase phase;
    private int waveIndex;
    private int spawned;
    private int gold;
    private int lives;
    private int renown;
    private int selected;
    private float spawnTimer;
    private Vector2Int screenSize;
    private bool automatic;

    private void Start()
    {
        view = Camera.main;
        if (view == null || route == null || route.Length < 2 || waves == null || waves.Length == 0)
        {
            Debug.LogError("DefensePrototype needs a main camera, two route points and at least one wave.", this);
            enabled = false;
            return;
        }

        renown = Mathf.Max(0, PlayerPrefs.GetInt(SavePrefix + "Renown"));
        for (int i = 0; i < levels.Length; i++)
            levels[i] = Mathf.Clamp(PlayerPrefs.GetInt(SavePrefix + "Level." + i, 1), 1, MaximumLevel);

        marker = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1);
        CreateBoard();
        ResetRun();
    }

    private void CreateBoard()
    {
        GameObject gridObject = new("Cuadricula de prueba", typeof(Grid), typeof(GridManager));
        gridObject.transform.SetParent(transform);
        GameObject tileObject = new("Casillas disponibles", typeof(Tilemap));
        tileObject.transform.SetParent(gridObject.transform, false);
        Tilemap tiles = tileObject.GetComponent<Tilemap>();
        board = gridObject.GetComponent<GridManager>();
        board.Configure(gridObject.GetComponent<Grid>(), tiles);
        buildableTile = ScriptableObject.CreateInstance<Tile>();

        for (int i = 1; i < route.Length; i++)
        {
            Vector3 a = route[i - 1];
            Vector3 b = route[i];
            GameObject segment = DrawMarker("Ruta de prueba", (a + b) * 0.5f,
                new Vector2(Vector3.Distance(a, b) + 0.25f, 0.25f), new Color(0.4f, 0.48f, 0.55f), 0);
            segment.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg);
        }

        for (int y = -4; y < 4; y++)
        for (int x = -6; x < 6; x++)
        {
            Vector3Int cell = new(x, y, 0);
            Vector3 center = board.GetCellCenter(cell);
            if (IsOnRoute(center))
                continue;

            tiles.SetTile(cell, buildableTile);
            DrawMarker("Casilla", center, new Vector2(0.9f, 0.9f), new Color(0.19f, 0.24f, 0.31f), 0);
        }
    }

    private bool IsOnRoute(Vector3 position)
    {
        for (int i = 1; i < route.Length; i++)
        {
            Vector3 start = route[i - 1];
            Vector3 segment = route[i] - start;
            float fraction = segment.sqrMagnitude > 0
                ? Mathf.Clamp01(Vector3.Dot(position - start, segment) / segment.sqrMagnitude)
                : 0;
            if ((position - (start + segment * fraction)).sqrMagnitude < 0.36f)
                return true;
        }
        return false;
    }

    private GameObject DrawMarker(string label, Vector3 position, Vector2 size, Color color, int order)
    {
        GameObject item = new(label, typeof(SpriteRenderer));
        item.transform.SetParent(transform);
        item.transform.position = position;
        SpriteRenderer renderer = item.GetComponent<SpriteRenderer>();
        renderer.sprite = marker;
        item.transform.localScale = new Vector3(size.x, size.y, 1);
        renderer.color = color;
        renderer.sortingOrder = order;
        return item;
    }

    private void ResetRun()
    {
        foreach (DefenseTower tower in towers)
        {
            board.ReleaseCell(tower.Cell);
            Destroy(tower.gameObject);
        }
        foreach (RouteEnemy enemy in enemies)
            Destroy(enemy.gameObject);

        towers.Clear();
        enemies.Clear();
        phase = Phase.Preparation;
        waveIndex = 0;
        lives = 12;
        gold = 105;
        automatic = false;

        foreach (StartingTower tower in startingTowers)
            TryPlaceTower(board.GetCellCenter(tower.cell), (int)tower.role);
    }

    private void StartWave()
    {
        if (phase != Phase.Preparation)
            return;

        spawned = 0;
        spawnTimer = 0;
        phase = Phase.Wave;
    }

    private void FitBoardToScreen()
    {
        Vector2Int currentSize = new(Screen.width, Screen.height);
        if (screenSize == currentSize)
            return;

        screenSize = currentSize;
        float playableHeight = Mathf.Max(0.45f, 1f - 132f / Screen.height);
        view.rect = new Rect(0, 0, 1, playableHeight);
        view.orthographicSize = Mathf.Max(4.25f, 7f * Screen.height * playableHeight / Screen.width);
    }

    private void Update()
    {
        FitBoardToScreen();
        if (phase != Phase.Wave)
            return;

        Wave wave = waves[waveIndex];
        spawnTimer -= Time.deltaTime;
        if (spawned < wave.enemies && spawnTimer <= 0)
        {
            spawned++;
            SpawnEnemy(wave);
            spawnTimer = wave.interval;
        }

        foreach (DefenseTower tower in towers)
        {
            if (tower.Health.IsAlive)
                tower.Attack(FindEnemy(tower), levels[tower.Role]);
        }

        for (int i = enemies.Count - 1; i >= 0; i--)
        {
            RouteEnemy enemy = enemies[i];
            if (!enemy.Health.IsAlive)
            {
                gold += 7;
                renown++;
                SaveProgress();
            }
            else if (enemy.Advance(FindTower(enemy)))
            {
                lives--;
            }
            else
                continue;

            enemies.RemoveAt(i);
            Destroy(enemy.gameObject);
            if (lives == 0)
            {
                phase = Phase.Defeat;
                return;
            }
        }

        if (spawned < wave.enemies || enemies.Count > 0)
            return;

        gold += 22;
        renown += 3;
        SaveProgress();
        waveIndex++;
        phase = waveIndex >= waves.Length ? Phase.Victory : Phase.Preparation;
        if (automatic)
            StartWave();
    }

    private void SpawnEnemy(Wave wave)
    {
        BatController bat = null;
        if (batPrefab != null && wave.batEvery > 0 && spawned % wave.batEvery == 0)
        {
            bat = Instantiate(batPrefab, route[0], Quaternion.identity, transform);
            bat.UseRouteMovement();
            if (bat.TryGetComponent(out Rigidbody2D body))
                body.simulated = false;
        }

        GameObject item = bat != null ? bat.gameObject :
            DrawMarker("Enemigo", route[0], new Vector2(0.38f, 0.38f), new Color(0.9f, 0.32f, 0.43f), 2);
        RouteEnemy enemy = item.AddComponent<RouteEnemy>();
        enemy.Initialize(route, wave.health, wave.speed, bat);
        enemies.Add(enemy);
    }

    private RouteEnemy FindEnemy(DefenseTower tower)
    {
        RouteEnemy best = null;
        foreach (RouteEnemy enemy in enemies)
        {
            if (enemy.Health.IsAlive &&
                (enemy.transform.position - tower.transform.position).sqrMagnitude <= tower.Range * tower.Range &&
                (best == null || enemy.Progress > best.Progress))
                best = enemy;
        }
        return best;
    }

    private Collider2D FindTower(RouteEnemy enemy)
    {
        if (!enemy.TryGetComponent(out BatController bat))
            return null;

        DefenseTower nearest = null;
        float distance = float.PositiveInfinity;
        foreach (DefenseTower tower in towers)
        {
            float candidateDistance = (tower.transform.position - enemy.transform.position).sqrMagnitude;
            if (tower.Health.IsAlive && candidateDistance < distance && bat.CanDetect(tower.transform.position))
            {
                distance = candidateDistance;
                nearest = tower;
            }
        }
        return nearest != null ? nearest.TargetCollider : null;
    }

    private void InteractWithBoard(Vector3 world, bool sell)
    {
        if (phase != Phase.Preparation && phase != Phase.Wave)
            return;

        if (sell)
        {
            if (phase != Phase.Preparation)
                return;

            DefenseTower tower = towers.Find(item => item.Cell == Vector3Int.FloorToInt(world));
            if (tower != null)
            {
                gold += TowerCost / 2;
                RemoveTower(tower);
            }
            return;
        }

        TryPlaceTower(world, selected);
    }

    private void TryPlaceTower(Vector3 world, int role)
    {
        if (gold < TowerCost || !board.TryGetBuildableCell(world, out Vector3Int cell) || !board.TryOccupyCell(cell))
            return;

        gold -= TowerCost;
        GameObject item = DrawMarker("Torre " + Roles[role], board.GetCellCenter(cell),
            new Vector2(0.62f, 0.62f), TowerColors[role], 1);
        DefenseTower defender = item.AddComponent<DefenseTower>();
        bool longRange = role == (int)TowerRole.Rango;
        defender.Initialize(cell, role, 12, longRange ? 3.25f : 1.9f, longRange ? 4 : 2, longRange ? 0.95f : 0.4f);
        towers.Add(defender);
        defender.Health.Died += () => RemoveTower(defender);
    }

    private void RemoveTower(DefenseTower tower)
    {
        towers.Remove(tower);
        board.ReleaseCell(tower.Cell);
        Destroy(tower.gameObject);
    }

    private void SaveProgress()
    {
        PlayerPrefs.SetInt(SavePrefix + "Renown", renown);
        for (int i = 0; i < levels.Length; i++)
            PlayerPrefs.SetInt(SavePrefix + "Level." + i, levels[i]);
        PlayerPrefs.Save();
    }

    private void OnGUI()
    {
        if (board == null)
            return;

        Rect panel = new(8, 8, Mathf.Min(600, Screen.width - 16), 122);
        GUILayout.BeginArea(panel, GUI.skin.box);
        int waveNumber = Mathf.Min(waveIndex + 1, waves.Length);
        GUILayout.Label($"Oleada {waveNumber}/{waves.Length}   |   Base {lives}/12   |   Oro {gold}   |   Renombre {renown}");
        GUILayout.BeginHorizontal();
        for (int i = 0; i < Roles.Length; i++)
        {
            if (GUILayout.Toggle(selected == i, $"{Roles[i]} Nv. {levels[i]} ({TowerCost} oro)", GUI.skin.button))
                selected = i;
        }
        int cost = levels[selected] * 6;
        GUI.enabled = phase == Phase.Preparation && levels[selected] < MaximumLevel && renown >= cost;
        if (GUILayout.Button(levels[selected] < MaximumLevel ? $"Mejorar ({cost})" : "Nivel maximo"))
        {
            renown -= cost;
            levels[selected]++;
            SaveProgress();
        }
        GUI.enabled = true;
        GUILayout.EndHorizontal();

        GUILayout.BeginHorizontal();
        if (phase == Phase.Defeat || phase == Phase.Victory)
        {
            GUILayout.Label(phase == Phase.Defeat ? "Base perdida" : "Ruta defendida");
            if (GUILayout.Button("Volver a intentar"))
                ResetRun();
        }
        else
        {
            GUI.enabled = phase == Phase.Preparation;
            if (GUILayout.Button("Iniciar oleada"))
                StartWave();
            GUI.enabled = true;
            automatic = GUILayout.Toggle(automatic, "Encadenar oleadas");
        }
        GUILayout.EndHorizontal();
        GUILayout.Label("Clic izquierdo: colocar. Clic derecho: vender entre oleadas.");
        GUILayout.EndArea();

        Event input = Event.current;
        if (input.type != EventType.MouseDown || panel.Contains(input.mousePosition) || input.button > 1)
            return;

        Vector3 screen = new(input.mousePosition.x, Screen.height - input.mousePosition.y, -view.transform.position.z);
        InteractWithBoard(view.ScreenToWorldPoint(screen), input.button == 1);
        input.Use();
    }

    private void OnDestroy()
    {
        if (marker != null)
            Destroy(marker);
        if (buildableTile != null)
            Destroy(buildableTile);
    }
}
