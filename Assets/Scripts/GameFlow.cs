using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// Главный менеджер забега: меню -> выбор героя -> комнаты (старт, арены, магазины, босс)
/// -> победа или поражение. Повесь на пустой объект "GameFlow".
/// </summary>
public class GameFlow : MonoBehaviour
{
    public static GameFlow Instance { get; private set; }

    private enum RunState { Menu, Playing, Victory, GameOver }

    [Header("Герои (4 ассета из Assets/Data/Heroes)")]
    [SerializeField] private List<CharacterData> heroes = new List<CharacterData>();

    [Header("Враги")]
    [Tooltip("Пусто = префаб врага создастся автоматически")]
    [SerializeField] private GameObject enemyPrefab;
    [Tooltip("По порядку 1-8: Обычный, Быстрый, Стреляющий, Танк, Стрелок маг, Маг Саммон, Аура смерти, Мистер Мог")]
    [SerializeField] private List<EnemyData> enemyTypes = new List<EnemyData>();

    [Header("Уровень")]
    [SerializeField] private int arenaCount = 6;
    [SerializeField] private float cameraSize = 9f;
    [SerializeField] private float roomSpacing = 60f;
    [Tooltip("Во сколько раз размер арены больше базового (28x16). Камера следует за игроками.")]
    [SerializeField] private float arenaScale = 8f;
    [Tooltip("Во сколько раз размер казино больше базового (20x11).")]
    [SerializeField] private float shopScale = 2f;

    private readonly List<Room> rooms = new List<Room>();
    private RunState state = RunState.Menu;
    private int currentIndex = -1;
    private bool transitioning;
    private Transform cameraAnchor;
    private CameraFollow cameraFollow;
    private ArenaController currentArena;
    private GameObject playerObject;
    private MenuController menu;
    private GUIStyle hudStyle;
    private GUIStyle bigStyle;

    private void Awake()
    {
        Instance = this;
        GameState.Reset();

        // Если списки пустые, в редакторе подхватываем ассеты из Assets/Data сами
        if (heroes.Count == 0) heroes = DataAutoLoad.LoadHeroes();
        if (enemyTypes.Count == 0) enemyTypes = DataAutoLoad.LoadEnemies();
    }

    private void Start()
    {
        Player player = FindFirstObjectByType<Player>();
        if (player == null)
        {
            Debug.LogError("GameFlow: в сцене нет игрока (компонент Player).");
            return;
        }
        if (enemyTypes.Count < 3)
        {
            Debug.LogError("GameFlow: в Enemy Types должно быть 8 ассетов врагов (Assets/Data/Enemies).");
            return;
        }
        if (heroes.Count == 0)
        {
            Debug.LogError("GameFlow: список Heroes пуст. Перетащи ассеты героев из Assets/Data/Heroes.");
            return;
        }

        for (int i = 0; i < heroes.Count; i++)
        {
            if (heroes[i] == null)
            {
                Debug.LogError($"GameFlow: в списке Heroes пустой слот (Element {i}). Перетащи туда ассет героя из Assets/Data/Heroes.", this);
                return;
            }
        }
        for (int i = 0; i < enemyTypes.Count; i++)
        {
            if (enemyTypes[i] == null)
            {
                Debug.LogError($"GameFlow: в списке Enemy Types пустой слот (Element {i}). Перетащи туда ассет врага из Assets/Data/Enemies.", this);
                return;
            }
        }

        if (player.GetComponent<Collider2D>() == null)
            Debug.LogError("GameFlow: у игрока нет Collider2D - проходы между комнатами не сработают.", player);

        // Пока идёт меню, игрока в мире нет
        playerObject = player.gameObject;
        playerObject.SetActive(false);

        if (enemyPrefab == null) enemyPrefab = CreateEnemyTemplate();

        SetupCamera();
        BuildLevel();

        menu = gameObject.AddComponent<MenuController>();
        menu.OnHeroConfirmed += StartRun;
        menu.Show(heroes);
        state = RunState.Menu;
    }

    // ---------- Старт забега ----------

    private void StartRun(CharacterData hero)
    {
        playerObject.SetActive(true);

        var stats = playerObject.GetComponent<PlayerStats>();
        stats.SetCharacter(hero);

        var combat = playerObject.GetComponent<PlayerCombat>();
        if (combat != null) combat.Setup();

        state = RunState.Playing;
        GoToRoom(0);
    }

    // ---------- Построение уровня ----------

    private void BuildLevel()
    {
        AddRoom("Start room", RoomType.Start, 0, new Vector2(16f, 10f), new Color(0.15f, 0.2f, 0.3f));

        for (int a = 1; a <= arenaCount; a++)
        {
            AddRoom($"Arena {a}", RoomType.Arena, a, new Vector2(28f, 16f) * arenaScale, new Color(0.2f, 0.22f, 0.2f));
            if (a < arenaCount)
                AddRoom($"Shop {a}", RoomType.Shop, a, new Vector2(20f, 11f) * shopScale, new Color(0.28f, 0.18f, 0.32f));
        }

        AddRoom("Boss room", RoomType.Boss, 0, new Vector2(30f, 18f), new Color(0.3f, 0.12f, 0.12f));
    }

    private void AddRoom(string roomName, RoomType type, int arenaIndex, Vector2 size, Color floor)
    {
        var go = new GameObject(roomName);
        go.transform.SetParent(transform);
        go.transform.position = new Vector2(-rooms.Count * Mathf.Max(roomSpacing, 28f * arenaScale + 40f), 0f);

        var room = go.AddComponent<Room>();
        room.Build(type, arenaIndex, size, floor, type != RoomType.Boss);

        if (type == RoomType.Arena) go.AddComponent<ArenaController>();
        if (type == RoomType.Shop) go.AddComponent<ShopController>();
        if (type == RoomType.Boss) go.AddComponent<BossFight>();

        go.SetActive(false); // включится, когда команда придёт
        rooms.Add(room);
    }

    private GameObject CreateEnemyTemplate()
    {
        return Enemy.CreateTemplate(transform);
    }

    private void SetupCamera()
    {
        Camera cam = Camera.main;
        if (cam == null) return;

        cam.orthographic = true;
        cam.orthographicSize = cameraSize;

        cameraAnchor = new GameObject("CameraAnchor").transform;
        cameraFollow = cam.GetComponent<CameraFollow>();
        if (cameraFollow == null) cameraFollow = cam.gameObject.AddComponent<CameraFollow>();
        cameraFollow.SetTarget(cameraAnchor);
    }

    // ---------- Переходы ----------

    public void RequestNextRoom()
    {
        if (transitioning || state != RunState.Playing) return;
        if (currentIndex + 1 >= rooms.Count) return;

        transitioning = true;
        GoToRoom(currentIndex + 1);
    }

    private void GoToRoom(int index)
    {
        Room previous = currentIndex >= 0 ? rooms[currentIndex] : null;
        currentIndex = index;
        Room room = rooms[index];
        room.gameObject.SetActive(true);

        // Переносим живых игроков, раскладываем по вертикали. Погибшие остаются наблюдателями.
        var alive = new List<Player>();
        foreach (Player p in Player.All)
            if (p.Health != null && !p.Health.IsDead) alive.Add(p);

        for (int i = 0; i < alive.Count; i++)
        {
            float offsetY = (i - (alive.Count - 1) / 2f) * 1.4f;
            Vector2 pos = (Vector2)room.EntryPoint.position + new Vector2(0f, offsetY);

            var rb = alive[i].GetComponent<Rigidbody2D>();
            rb.position = pos;
            rb.linearVelocity = Vector2.zero;
            alive[i].transform.position = pos;
        }

        // Камера: сначала центр комнаты, потом сразу на игроков
        if (cameraAnchor != null)
        {
            cameraAnchor.position = room.transform.position;
            UpdateCameraAnchor();
            if (cameraFollow != null) cameraFollow.Snap();
        }

        // Чистим снаряды и закрываем прошлую комнату навсегда
        foreach (Projectile pr in FindObjectsByType<Projectile>(FindObjectsSortMode.None))
            Destroy(pr.gameObject);
        if (previous != null) previous.gameObject.SetActive(false);

        // Что происходит в комнате
        currentArena = null;
        switch (room.Type)
        {
            case RoomType.Arena:
                currentArena = room.GetComponent<ArenaController>();
                currentArena.Begin(room, room.ArenaIndex, enemyPrefab, enemyTypes);
                break;

            case RoomType.Start:
                room.SetOpen(true);
                break;

            case RoomType.Shop:
                room.GetComponent<ShopController>().Begin(room);
                room.SetOpen(true);
                break;

            case RoomType.Boss:
                EnemyData shooter = enemyTypes.Count > 2 ? enemyTypes[2] : enemyTypes[0];
                room.GetComponent<BossFight>().Begin(room, enemyPrefab, enemyTypes[0], shooter,
                    EnemyScaling.StatMultiplier(arenaCount));
                break;
        }

        transitioning = false;
    }

    // ---------- Победа и поражение ----------

    public void OnBossDefeated()
    {
        if (state == RunState.Playing) state = RunState.Victory;
    }

    private void Update()
    {
        if (state == RunState.Playing && Player.All.Count > 0 && AllPlayersDead())
            state = RunState.GameOver;

        if (state == RunState.Playing) UpdateCameraAnchor();

        bool finished = state == RunState.Victory || state == RunState.GameOver;
        if (finished && Keyboard.current != null && Keyboard.current.enterKey.wasPressedThisFrame)
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); // заново: снова меню
    }

    /// <summary>
    /// Якорь камеры: центр живых игроков, но не дальше стен комнаты.
    /// Если комната помещается на экране, камера просто стоит в её центре.
    /// </summary>
    private void UpdateCameraAnchor()
    {
        if (cameraAnchor == null || currentIndex < 0) return;
        Camera cam = Camera.main;
        if (cam == null) return;

        Room room = rooms[currentIndex];
        Vector2 center = room.transform.position;

        Vector2 sum = Vector2.zero;
        int count = 0;
        foreach (Player p in Player.All)
        {
            if (p.Health == null || p.Health.IsDead) continue;
            sum += (Vector2)p.transform.position;
            count++;
        }
        if (count == 0) return; // все мертвы: камера остаётся где была
        Vector2 focus = sum / count;

        float halfH = cam.orthographicSize;
        float halfW = halfH * cam.aspect;
        Vector2 roomHalf = room.Size / 2f + Vector2.one; // вместе с толщиной стен

        float x = roomHalf.x > halfW
            ? Mathf.Clamp(focus.x, center.x - roomHalf.x + halfW, center.x + roomHalf.x - halfW)
            : center.x;
        float y = roomHalf.y > halfH
            ? Mathf.Clamp(focus.y, center.y - roomHalf.y + halfH, center.y + roomHalf.y - halfH)
            : center.y;

        cameraAnchor.position = new Vector3(x, y, 0f);
    }

    private bool AllPlayersDead()
    {
        foreach (Player p in Player.All)
            if (p.Health != null && !p.Health.IsDead) return false;
        return true;
    }

    // ---------- Простой HUD (потом заменим нормальным интерфейсом) ----------

    private void OnGUI()
    {
        if (state == RunState.Menu || rooms.Count == 0 || currentIndex < 0) return;

        if (hudStyle == null)
        {
            hudStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.UpperCenter,
                fontSize = 18,
                fontStyle = FontStyle.Bold
            };
            hudStyle.normal.textColor = Color.white;

            bigStyle = new GUIStyle(hudStyle) { fontSize = 36 };
        }

        Room room = rooms[currentIndex];
        string line = currentArena != null ? currentArena.StatusText : room.name;

        GUI.Label(new Rect(0, 8, Screen.width, 30), line, hudStyle);
        GUI.Label(new Rect(0, 34, Screen.width, 30), $"Gold: {GameState.Gold}", hudStyle);

        if (state == RunState.Playing && Player.All.Count > 0 && Player.All[0].Health.IsDead)
            GUI.Label(new Rect(0, Screen.height - 80, Screen.width, 40), "YOU DIED  -  spectating your team", hudStyle);

        if (state == RunState.GameOver)
        {
            GUI.Label(new Rect(0, Screen.height / 2f - 50, Screen.width, 60), "ALL HEROES ARE DEAD", bigStyle);
            GUI.Label(new Rect(0, Screen.height / 2f + 5, Screen.width, 40), "press ENTER to play again", hudStyle);
        }
        else if (state == RunState.Victory)
        {
            GUI.Label(new Rect(0, Screen.height / 2f - 50, Screen.width, 60), "VICTORY! The treasury is returned!", bigStyle);
            GUI.Label(new Rect(0, Screen.height / 2f + 5, Screen.width, 40), "press ENTER to play again", hudStyle);
        }
    }
}
