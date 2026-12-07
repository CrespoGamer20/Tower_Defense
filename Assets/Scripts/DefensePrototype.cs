using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class DefensePrototype : MonoBehaviour
{
    [Serializable]
    private struct Wave
    {
        [Min(1)] public int enemies;
        [Min(1)] public int health;
        [Min(0.1f)] public float interval;
        [Min(0.1f)] public float speed;
        public bool batBoss;
    }

    [Serializable]
    private sealed class TowerSettings
    {
        [Min(1)] public int cost = 35;
        [Min(1)] public int health = 12;
        [InspectorName("Alcance de ataque"), Min(0.1f)] public float range;
        [Min(1)] public int damage;
        [Min(0.05f)] public float interval;
    }

    private enum Phase { Preparation, Wave, Defeat, Victory }

    [SerializeField] private BatController batPrefab;
    [SerializeField] private GridManager board;
    [Header("Torres")]
    [SerializeField] private TowerSettings fairy = new() { range = 3.6f, damage = 5, interval = 1.05f };
    [SerializeField] private TowerSettings elf = new() { range = 2.9f, damage = 3, interval = 1.15f };
    [SerializeField] private TowerSettings snake = new() { cost = 45, range = 2.75f, damage = 5, interval = 1.35f };
    [SerializeField] private Sprite[] slimeFrames;
    [SerializeField] private string nextScene;
    [SerializeField] private bool tutorial;
    [SerializeField] private int startingGold = 105;
    [Header("Tablero")]
    [Tooltip("Puntos del camino en coordenadas del mundo, desde la entrada hasta la salida.")]
    [SerializeField] private Vector3[] route;
    [SerializeField, Min(1)] private float boardHalfWidth = 7.75f;
    [SerializeField, Min(1)] private float boardHalfHeight = 4.15f;
    [SerializeField] private Wave[] waves;

    [Header("Panel de torres")]
    [SerializeField, Range(0.15f, 0.44f)] private float sidebarShare = 0.22f;
    [SerializeField, Min(146)] private float sidebarMaxWidth = 224;
    [SerializeField, Range(60, 150)] private float towerCardMaxHeight = 108;
    [SerializeField, Range(24, 60)] private float waveButtonHeight = 34;
    [SerializeField] private Color panelColor = new Color32(31, 40, 32, 255);
    [SerializeField] private Color cardColor = new Color32(48, 60, 47, 255);
    private static readonly Color GoldColor = new Color32(237, 202, 113, 255);
    private static readonly Color WarningColor = new Color32(255, 160, 140, 255);
    private const int MaximumLevel = 5;
    private const int EnemyGold = 7;
    private static readonly GUIContent EnemyRewardLabel = new($"+{EnemyGold} oro");
    private const float RewardDuration = 1.2f;
    private const float FundsWarningDuration = 2.4f;
    private static readonly string[] Roles = { "Hada", "Elfo", "Serpiente" };
    private static readonly string[] RoleDetails = { "Largo alcance", "Congela", "Fuego en área" };
    private static readonly Color[] TowerColors = { new(0.55f, 0.9f, 0.36f), new(0.43f, 0.8f, 1f), new(1f, 0.55f, 0.28f) };

    private readonly List<DefenseTower> towers = new();
    private readonly List<RouteEnemy> enemies = new();
    private readonly List<(Vector3 position, float startsAt)> goldRewards = new();
    private readonly List<Rect> rewardLabels = new();
    private readonly int[] levels = new int[Roles.Length];
    private Sprite marker;
    private Camera view;
    private Phase phase;
    private int waveIndex;
    private int spawned;
    private int gold;
    private int lives;
    private int upgradePoints;
    private int selected;
    private float spawnTimer;
    private Vector2Int screenSize;
    private float fittedSidebarWidth;
    private GUIStyle centeredLabel;
    private GUIStyle smallLabel;
    private GUIStyle towerNameStyle;
    private GUIStyle towerDetailStyle;
    private GUIStyle tutorialTextStyle;
    private GUIStyle goldFeedbackStyle;
    private Sprite[] jerryFrames;
    private float waveStartedAt;
    private float fundsWarningEnds;
    private GUIContent fundsWarning;

    private void Start()
    {
        view = Camera.main;
        if (view == null || board == null || slimeFrames == null || slimeFrames.Length == 0 ||
            route == null || route.Length < 2 || waves == null || waves.Length == 0 || (batPrefab == null && Array.Exists(waves, wave => wave.batBoss)))
        {
            Debug.LogError("Faltan referencias del tablero, los personajes o las oleadas.", this);
            enabled = false;
            return;
        }

        marker = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1);
        if (tutorial)
            jerryFrames = DefenseSprites.Load("Jerry");
        ResetRun();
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
        goldRewards.Clear();
        fundsWarningEnds = 0;
        phase = Phase.Preparation;
        waveIndex = 0;
        lives = 12;
        gold = startingGold;
        upgradePoints = 0;
        selected = 0;
        for (int i = 0; i < levels.Length; i++)
            levels[i] = 1;
    }

    private void StartWave()
    {
        if (phase != Phase.Preparation || (tutorial && towers.Count == 0))
            return;

        spawned = 0;
        spawnTimer = 0;
        waveStartedAt = Time.time;
        phase = Phase.Wave;
    }

    private float SidebarWidth => GetSidebarWidth(Screen.width);

    private float GetSidebarWidth(float viewportWidth) =>
        Mathf.Min(viewportWidth * 0.44f, Mathf.Clamp(viewportWidth * sidebarShare, 146, sidebarMaxWidth));

    private void FitBoardToScreen()
    {
        Vector2Int currentSize = new(Screen.width, Screen.height);
        float sidebarWidth = SidebarWidth;
        float boardWidth = Screen.width - sidebarWidth;
        if (screenSize != currentSize || fittedSidebarWidth != sidebarWidth)
        {
            screenSize = currentSize;
            fittedSidebarWidth = sidebarWidth;
            view.rect = new Rect(0, 0, boardWidth / Screen.width, 1);
            view.aspect = boardWidth / Screen.height;
        }
        float size = Mathf.Max(boardHalfHeight, boardHalfWidth / view.aspect);
        if (view.orthographicSize != size)
            view.orthographicSize = size;
    }

    private void Update()
    {
        FitBoardToScreen();
        float now = Time.unscaledTime;
        int expired = 0;
        while (expired < goldRewards.Count && now - goldRewards[expired].startsAt >= RewardDuration)
            expired++;
        if (expired > 0)
            goldRewards.RemoveRange(0, expired);
        if (phase != Phase.Wave)
            return;

        Wave wave = waves[waveIndex];
        spawnTimer -= Time.deltaTime;
        int enemyCount = wave.batBoss ? 1 : wave.enemies;
        if (spawned < enemyCount && spawnTimer <= 0)
        {
            spawned++;
            SpawnEnemy(wave);
            spawnTimer = wave.interval;
        }

        foreach (DefenseTower tower in towers)
        {
            if (tower.Health.IsAlive)
                tower.TickCombat(FindEnemy(tower), enemies, levels[(int)tower.Role]);
        }

        for (int i = enemies.Count - 1; i >= 0; i--)
        {
            RouteEnemy enemy = enemies[i];
            if (enemy.Health.IsAlive)
            {
                if (!enemy.Advance(FindTower(enemy)))
                    continue;
                lives = wave.batBoss ? 0 : lives - 1;
            }

            enemies.RemoveAt(i);
            Destroy(enemy.gameObject);
            if (lives == 0)
            {
                phase = Phase.Defeat;
                EndTowerCombat();
                return;
            }
        }

        if (spawned < enemyCount || enemies.Count > 0)
            return;

        gold += 22;
        upgradePoints += 3;
        waveIndex++;
        EndTowerCombat();
        phase = waveIndex >= waves.Length ? Phase.Victory : Phase.Preparation;
    }

    private void EndTowerCombat()
    {
        foreach (DefenseTower tower in towers)
            tower.EndWave();
    }

    private void SpawnEnemy(Wave wave)
    {
        BatController bat = null;
        if (wave.batBoss)
        {
            bat = Instantiate(batPrefab, route[0], Quaternion.identity, transform);
            bat.name = "Murciélago jefe";
            bat.transform.localScale *= 1.8f;
            bat.UseRouteMovement();
            foreach (SpriteRenderer sprite in bat.GetComponentsInChildren<SpriteRenderer>())
                sprite.sortingOrder += 4;
            if (bat.TryGetComponent(out Rigidbody2D body))
                body.simulated = false;
        }

        GameObject item = bat != null ? bat.gameObject : DrawMarker("Slime", route[0], Vector2.one, Color.white, 4);
        RouteEnemy enemy = item.AddComponent<RouteEnemy>();
        enemy.Initialize(route, wave.health, wave.speed, bat, slimeFrames);
        enemy.Health.Died += () =>
        {
            gold += EnemyGold;
            upgradePoints++;
            goldRewards.Add((enemy.transform.position, Time.unscaledTime));
        };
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
            if (tower.Health.IsAlive && candidateDistance < distance && bat.CanAttackFromRoute(tower.transform.position))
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

            Vector3Int cell = board.WorldToCell(world);
            DefenseTower tower = towers.Find(item => item.Cell == cell);
            if (tower != null)
            {
                gold += GetTowerSettings((int)tower.Role).cost / 2;
                RemoveTower(tower);
            }
            return;
        }

        TryPlaceTower(world, selected);
    }

    private void TryPlaceTower(Vector3 world, int role)
    {
        TowerSettings settings = GetTowerSettings(role);
        if (!board.TryGetBuildableCell(world, out Vector3Int cell))
            return;

        if (gold < settings.cost)
        {
            int missing = settings.cost - gold;
            string shortage = missing == 1 ? "falta 1 de oro" : $"faltan {missing} de oro";
            fundsWarning = new GUIContent($"Oro insuficiente · {shortage}");
            fundsWarningEnds = Time.unscaledTime + FundsWarningDuration;
            return;
        }

        if (!board.TryOccupyCell(cell))
            return;

        gold -= settings.cost;
        fundsWarningEnds = 0;
        GameObject item = DrawMarker(Roles[role], board.GetCellCenter(cell), Vector2.one, Color.white, 4);
        item.GetComponent<SpriteRenderer>().sprite = DefenseSprites.Idle((TowerRole)role)[0];
        GameObject baseMarker = DrawMarker("Base de la torre", item.transform.position + Vector3.down * 0.24f,
            new Vector2(0.52f, 0.09f), TowerColors[role], 3);
        baseMarker.transform.SetParent(item.transform, true);
        SpriteRenderer shot = DrawMarker("Proyectil", item.transform.position, Vector2.one,
            Color.white, 6).GetComponent<SpriteRenderer>();
        shot.transform.SetParent(item.transform, true);
        DefenseTower defender = item.AddComponent<DefenseTower>();
        defender.Initialize(cell, (TowerRole)role, settings.health, settings.range, settings.damage, settings.interval, shot);
        towers.Add(defender);
        defender.Health.Died += () => RemoveTower(defender);
    }

    private TowerSettings GetTowerSettings(int role) => (TowerRole)role switch
    {
        TowerRole.Fairy => fairy,
        TowerRole.Elf => elf,
        _ => snake
    };

    private void RemoveTower(DefenseTower tower)
    {
        towers.Remove(tower);
        board.ReleaseCell(tower.Cell);
        Destroy(tower.gameObject);
    }

    private void OnGUI()
    {
        if (!enabled || board == null || view == null || marker == null)
            return;

        float sidebarWidth = SidebarWidth;
        Rect sidebar = new(Screen.width - sidebarWidth, 0, sidebarWidth, Screen.height);
        if (Event.current.type == EventType.Repaint)
            DrawGoldFeedback(sidebar.x);
        DrawSidebar(sidebar, false);
        Rect dialogue = tutorial ? DrawTutorial(sidebar.x) : Rect.zero;

        Event input = Event.current;
        if (input.type != EventType.MouseDown || sidebar.Contains(input.mousePosition) ||
            dialogue.Contains(input.mousePosition) || input.button > 1)
            return;

        Vector3 screen = new(input.mousePosition.x, Screen.height - input.mousePosition.y, -view.transform.position.z);
        InteractWithBoard(view.ScreenToWorldPoint(screen), input.button == 1);
        input.Use();
    }

    private void DrawGoldFeedback(float boardWidth)
    {
        goldFeedbackStyle ??= new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontStyle = FontStyle.Bold,
            fontSize = 13
        };
        float now = Time.unscaledTime;
        Color previousColor = GUI.contentColor;
        rewardLabels.Clear();
        foreach (var reward in goldRewards)
        {
            float progress = Mathf.Clamp01((now - reward.startsAt) / RewardDuration);
            float opacity = Mathf.Clamp01((1f - progress) * 3f);
            Vector3 screen = view.WorldToScreenPoint(reward.position + Vector3.up * 0.45f);
            Rect label = new(Mathf.Clamp(screen.x - 31, 0, Mathf.Max(0, boardWidth - 62)),
                Mathf.Max(4, Screen.height - screen.y - 22f * progress), 62, 20);
            for (int i = 0; i < rewardLabels.Count; i++)
            {
                if (label.Overlaps(rewardLabels[i]))
                {
                    label.y = rewardLabels[i].y - label.height;
                    i = -1;
                }
            }
            rewardLabels.Add(label);
            Fill(label, new Color(panelColor.r, panelColor.g, panelColor.b, opacity * 0.9f));
            GUI.contentColor = new Color(GoldColor.r, GoldColor.g, GoldColor.b, opacity);
            GUI.Label(label, EnemyRewardLabel, goldFeedbackStyle);
        }

        if (now < fundsWarningEnds)
        {
            float width = Mathf.Min(boardWidth, goldFeedbackStyle.CalcSize(fundsWarning).x + 24f);
            Rect banner = new((boardWidth - width) * 0.5f, 10, width, 28);
            Fill(banner, panelColor);
            Fill(new Rect(banner.x, banner.yMax - 2, banner.width, 2), WarningColor);
            GUI.contentColor = WarningColor;
            GUI.Label(banner, fundsWarning, goldFeedbackStyle);
        }
        GUI.contentColor = previousColor;
    }

    private Rect DrawTutorial(float boardWidth)
    {
        tutorialTextStyle ??= new GUIStyle(GUI.skin.label) { fontSize = 14, wordWrap = true };
        string message = phase switch
        {
            Phase.Defeat => "La base cayó. Pulsa Reintentar y coloca tus torres cerca de las curvas.",
            Phase.Victory => "¡Base a salvo! Pulsa Siguiente nivel para seguir defendiendo el bosque.",
            Phase.Wave when Time.time - waveStartedAt < 8f =>
                "Las torres atacan solas cuando un enemigo entra en su alcance. Cada slime que llegue al final le quita una vida a la base.",
            Phase.Wave => "Los enemigos derrotados dan oro y puntos de mejora. Puedes construir más torres durante la oleada.",
            Phase.Preparation when towers.Count == 0 =>
                "Elige una torre en el panel y haz clic en una piedra junto al camino. El oro indica cuánto puedes gastar.",
            Phase.Preparation when waveIndex == 0 =>
                "El hada dispara de lejos, el elfo congela y la serpiente quema a grupos. Coloca otra torre o pulsa Iniciar oleada.",
            _ => "Elige un tipo de torre y usa +1 daño para mejorar todas las de ese tipo. Con clic derecho puedes vender una torre antes de la siguiente oleada."
        };

        float width = Mathf.Min(530, boardWidth - 20);
        float textWidth = width - 76;
        float height = Mathf.Max(72, tutorialTextStyle.CalcHeight(new GUIContent(message), textWidth) + 30);
        Rect area = new((boardWidth - width) * 0.5f, Screen.height - height - 10, width, height);
        Fill(area, panelColor);
        Fill(new Rect(area.x, area.y, area.width, 2), GoldColor);
        float cycle = Time.unscaledTime % 3f;
        int frame = cycle < 2.55f ? 0 : Mathf.Min(4, 1 + (int)((cycle - 2.55f) * 9f));
        if (phase == Phase.Victory)
            frame = 4;
        if (jerryFrames.Length > frame)
            DefenseSprites.Draw(new Rect(area.x + 5, area.y + 8, 56, 56), jerryFrames[frame]);
        GUI.Label(new Rect(area.x + 66, area.y + 4, textWidth, 20), "Jerry", towerNameStyle);
        GUI.Label(new Rect(area.x + 66, area.y + 24, textWidth, height - 26), message, tutorialTextStyle);
        return area;
    }

#if UNITY_EDITOR
    public float SidebarPreviewWidth => GetSidebarWidth(1024);
    public void DrawSidebarPreview(Rect area) => DrawSidebar(area, true);
#endif

    private void DrawSidebar(Rect sidebar, bool preview)
    {
        centeredLabel ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter };
        smallLabel ??= new GUIStyle(centeredLabel) { fontSize = 11 };
        towerNameStyle ??= new GUIStyle(GUI.skin.label) { fontSize = 13, fontStyle = FontStyle.Bold };
        towerDetailStyle ??= new GUIStyle(GUI.skin.label) { fontSize = 11 };
        Fill(sidebar, panelColor);
        Fill(new Rect(sidebar.x, 0, 1, sidebar.height), cardColor);

        GUILayout.BeginArea(new Rect(sidebar.x + 10, 10, sidebar.width - 20, sidebar.height - 20));
        int waveCount = waves?.Length ?? 0;
        int visibleGold = preview ? startingGold : gold;
        int waveNumber = Mathf.Min(preview ? 1 : waveIndex + 1, waveCount);
        bool bossWave = waveNumber > 0 && waves[waveNumber - 1].batBoss;
        GUILayout.BeginHorizontal();
        GUILayout.Label($"Vida de la base {(preview ? 12 : lives)}", centeredLabel);
        Color previousColor = GUI.contentColor;
        GUI.contentColor = GoldColor;
        GUILayout.Label($"Oro {visibleGold}", centeredLabel);
        GUI.contentColor = previousColor;
        GUILayout.EndHorizontal();
        GUILayout.Label(bossWave ? $"Jefe · {waveNumber}/{waveCount}" : $"Oleada {waveNumber}/{waveCount}", centeredLabel);
        if (!preview && bossWave && phase == Phase.Wave && enemies.Count > 0)
        {
            HealthController bossHealth = enemies[0].Health;
            GUILayout.Label($"Vida del jefe {bossHealth.Current}/{bossHealth.Maximum}", smallLabel);
        }

        GUILayout.Space(8);
        GUILayout.Label("Torres", towerNameStyle);
        float rowHeight = Mathf.Min(towerCardMaxHeight, Mathf.Clamp((sidebar.height - 234) / 3f, 32, 72));
        for (int role = 0; role < Roles.Length; role++)
        {
            Rect row = GUILayoutUtility.GetRect(0, rowHeight, GUILayout.ExpandWidth(true));
            DrawTowerCard(row, role, preview, visibleGold);
            GUILayout.Space(4);
        }

        if (preview || phase == Phase.Preparation || phase == Phase.Wave)
        {
            GUILayout.Space(6);
            if (!tutorial && sidebar.height >= 400)
                GUILayout.Label("Clic en una piedra", smallLabel);
            if (sidebar.height >= 300)
            {
                TowerSettings settings = GetTowerSettings(selected);
                GUILayout.Label($"Alcance {settings.range:0.##}", smallLabel);
                int cost = levels[selected] * 6;
                GUI.enabled = !preview && phase == Phase.Preparation && levels[selected] < MaximumLevel && upgradePoints >= cost;
                if (GUILayout.Button(levels[selected] < MaximumLevel ? $"+1 daño · {cost}" : "Nivel máximo"))
                {
                    upgradePoints -= cost;
                    levels[selected]++;
                }
                GUI.enabled = true;
                GUILayout.Label($"Puntos de mejora {(preview ? 0 : upgradePoints)}", smallLabel);
                if (!tutorial && sidebar.height >= 430 && phase == Phase.Preparation)
                    GUILayout.Label("Clic der. para vender", smallLabel);
            }
        }

        GUILayout.FlexibleSpace();
        if (preview)
        {
            bool wasEnabled = GUI.enabled;
            GUI.enabled = false;
            GUILayout.Button("Iniciar oleada", GUILayout.Height(waveButtonHeight));
            if (CampaignMenu.CanReturnToMenu)
                GUILayout.Button("Menú");
            GUI.enabled = wasEnabled;
        }
        else
        {
            DrawWaveAction();
            if (CampaignMenu.CanReturnToMenu && GUILayout.Button("Menú"))
                CampaignMenu.ReturnToMenu();
        }
        GUILayout.EndArea();
    }

    private void DrawTowerCard(Rect row, int role, bool preview, int visibleGold)
    {
        if (!preview && GUI.Button(row, GUIContent.none, GUIStyle.none))
            selected = role;

        if (Event.current.type != EventType.Repaint)
            return;

        TowerSettings settings = GetTowerSettings(role);
        bool active = (preview ? 0 : selected) == role;
        Color accent = TowerColors[role];
        Fill(row, active ? Color.Lerp(cardColor, accent, 0.18f) : cardColor);
        if (active)
            Fill(new Rect(row.x, row.y, 3, row.height), accent);

        float portraitSize = Mathf.Min(row.height - 8, Mathf.Max(24, row.width * 0.29f));
        Rect portrait = new(row.x + 7, row.center.y - portraitSize * 0.5f, portraitSize, portraitSize);
        Fill(portrait, panelColor);
        Sprite[] frames = DefenseSprites.Idle((TowerRole)role);
        if (frames.Length > 0)
            DefenseSprites.Draw(portrait, frames[0]);

        float textLeft = portrait.xMax + 5;
        float textWidth = row.xMax - textLeft - 3;
        float top = row.center.y - (row.height >= 55 ? 24 : 16);
        GUI.Label(new Rect(textLeft, top, textWidth, 18), Roles[role], towerNameStyle);
        if (row.height >= 55 && textWidth >= 70)
        {
            GUI.Label(new Rect(textLeft, top + 16, textWidth, 16), RoleDetails[role], towerDetailStyle);
        }

        Color previousColor = GUI.contentColor;
        GUI.contentColor = visibleGold >= settings.cost ? GoldColor : new Color32(226, 147, 135, 255);
        GUI.Label(new Rect(textLeft, row.center.y + (row.height >= 55 ? 8 : 1), textWidth, 16),
            $"{settings.cost} oro", towerDetailStyle);
        GUI.contentColor = previousColor;
    }

    private void DrawWaveAction()
    {
        switch (phase)
        {
            case Phase.Preparation:
                bool wasEnabled = GUI.enabled;
                GUI.enabled = wasEnabled && (!tutorial || towers.Count > 0);
                if (GUILayout.Button(waves[waveIndex].batBoss ? "Iniciar jefe" : "Iniciar oleada", GUILayout.Height(waveButtonHeight)))
                    StartWave();
                GUI.enabled = wasEnabled;
                break;
            case Phase.Wave:
                GUILayout.Label("En curso", centeredLabel, GUILayout.Height(waveButtonHeight));
                break;
            case Phase.Defeat:
                GUILayout.Label("Base perdida", centeredLabel);
                if (GUILayout.Button("Reintentar", GUILayout.Height(waveButtonHeight)))
                    ResetRun();
                break;
            case Phase.Victory:
                bool lastLevel = string.IsNullOrEmpty(nextScene);
                GUILayout.Label(lastLevel ? "Campaña completada" : "Nivel superado", smallLabel);
                if (GUILayout.Button(lastLevel ? "Repetir nivel" : "Siguiente nivel", GUILayout.Height(waveButtonHeight)))
                {
                    if (lastLevel)
                        ResetRun();
                    else
                        SceneManager.LoadScene(nextScene);
                }
                break;
        }
    }

    private static void Fill(Rect area, Color color)
    {
        Color previousColor = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(area, Texture2D.whiteTexture);
        GUI.color = previousColor;
    }

    private void OnDrawGizmosSelected()
    {
        if (route == null)
            return;

        Gizmos.color = Color.yellow;
        for (int i = 0; i < route.Length; i++)
        {
            Gizmos.DrawWireSphere(route[i], 0.12f);
            if (i > 0)
                Gizmos.DrawLine(route[i - 1], route[i]);
        }
    }

    private void OnDestroy()
    {
        if (marker != null)
            Destroy(marker);
    }
}
