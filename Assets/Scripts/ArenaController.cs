using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Бой на арене: волны по 15 с, бюджет очков, квота, открытие двери.
/// Висит на комнате типа Arena, запускается через Begin().
/// </summary>
public class ArenaController : MonoBehaviour
{
    private enum State { Idle, Countdown, Fighting, Cleared }

    private const float StartDelay = 1f;
    private const float SpawnInterval = 0.35f;

    private Room room;
    private int arenaIndex;
    private GameObject enemyPrefab;
    private List<EnemyData> pool = new List<EnemyData>();
    private readonly Queue<EnemyData> queue = new Queue<EnemyData>();

    private State state = State.Idle;
    private int quota;
    private int collected;      // очки квоты за убитых врагов
    private int plannedQuota;   // сколько квоты "заложено" в уже созданные волны
    private int waveNumber;
    private float stateTimer;
    private float waveTimer;
    private float spawnTimer;
    private float statMultiplier = 1f;
    private bool lastWaveStarted;
    private bool subscribed;

    public bool IsCleared => state == State.Cleared;
    public string StatusText { get; private set; } = "";

    public void Begin(Room arenaRoom, int index, GameObject prefab, List<EnemyData> allTypes)
    {
        room = arenaRoom;
        arenaIndex = index;
        enemyPrefab = prefab;

        int poolSize = Mathf.Min(allTypes.Count, EnemyScaling.PoolSize(index));
        pool = allTypes.GetRange(0, poolSize);
        statMultiplier = EnemyScaling.StatMultiplier(index);

        quota = ArenaRules.Quota(index);
        collected = 0;
        plannedQuota = 0;
        waveNumber = 0;
        lastWaveStarted = false;
        queue.Clear();

        room.SetOpen(false);
        Subscribe();

        state = State.Countdown;
        stateTimer = StartDelay;
    }

    private void Update()
    {
        switch (state)
        {
            case State.Countdown:
                stateTimer -= Time.deltaTime;
                StatusText = $"Arena {arenaIndex}  -  starting...";
                if (stateTimer <= 0f)
                {
                    state = State.Fighting;
                    StartNextWave();
                }
                break;

            case State.Fighting:
                TickFighting();
                break;

            case State.Cleared:
                StatusText = $"Arena {arenaIndex} cleared!  +{collected} gold   ->  go LEFT through the open door";
                break;
        }
    }

    private void TickFighting()
    {
        // 1. Появление врагов из очереди (по одному, из случайных углов)
        if (queue.Count > 0)
        {
            spawnTimer -= Time.deltaTime;
            if (spawnTimer <= 0f)
            {
                spawnTimer = SpawnInterval;
                SpawnOne();
            }
        }

        // 2. Квота набрана -> оставшиеся враги последней волны появляются сразу
        if (collected >= quota)
        {
            while (queue.Count > 0) SpawnOne();
        }

        // 3. Следующая волна: по таймеру или раньше, если поле чистое
        if (!lastWaveStarted)
        {
            waveTimer -= Time.deltaTime;
            bool fieldClear = queue.Count == 0 && Enemy.AliveCount() == 0;
            bool minTimePassed = waveTimer < ArenaRules.WaveDuration - 1f;

            if (waveTimer <= 0f || (fieldClear && minTimePassed))
                StartNextWave();
        }
        else if (queue.Count == 0 && Enemy.AliveCount() == 0)
        {
            Finish();
            return;
        }

        string waveInfo = lastWaveStarted ? "FINAL WAVE" : $"Next wave {Mathf.Max(0f, waveTimer):0}s";
        StatusText = $"Arena {arenaIndex}  Wave {waveNumber}  Quota {collected}/{quota}  {waveInfo}  Enemies {Enemy.AliveCount() + queue.Count}";
    }

    private void StartNextWave()
    {
        waveNumber++;

        int budget = ArenaRules.WaveBudget(arenaIndex, waveNumber);
        List<EnemyData> wave = WaveBuilder.Build(budget, pool);

        foreach (EnemyData e in wave)
        {
            queue.Enqueue(e);
            plannedQuota += e.quotaReward;
        }

        waveTimer = ArenaRules.WaveDuration;
        spawnTimer = 0f;

        // Если с этой волной заложено достаточно квоты, она последняя
        if (plannedQuota >= quota) lastWaveStarted = true;
    }

    private void SpawnOne()
    {
        if (queue.Count == 0) return;

        EnemyData data = queue.Dequeue();
        Vector2[] corners = room.GetSpawnPoints();
        Vector2 pos = corners[Random.Range(0, corners.Length)] + Random.insideUnitCircle * 0.8f;

        Enemy.Spawn(enemyPrefab, data, pos, statMultiplier);
    }

    private void Finish()
    {
        state = State.Cleared;
        Unsubscribe();

        GameState.AddGold(collected);   // очки арены становятся валютой
        room.SetOpen(true);
    }

    private void OnEnemyDied(Enemy e)
    {
        collected += e.QuotaReward;
    }

    private void Subscribe()
    {
        if (subscribed) return;
        Enemy.OnAnyEnemyDied += OnEnemyDied;
        subscribed = true;
    }

    private void Unsubscribe()
    {
        if (!subscribed) return;
        Enemy.OnAnyEnemyDied -= OnEnemyDied;
        subscribed = false;
    }

    private void OnDisable() => Unsubscribe();
    private void OnDestroy() => Unsubscribe();
}
