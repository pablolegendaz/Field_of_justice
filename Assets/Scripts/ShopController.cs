using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Казино в комнате-магазине. Раскладка по эскизу:
/// сверху гоблин (слева) и автомат лечения-звезда (справа), ниже шесть шестиугольных автоматов.
/// Использование - клавиша E рядом. Цены не сбрасываются между казино (см. GameState).
/// Висит на комнате типа Shop, запускается через Begin().
/// </summary>
public class ShopController : MonoBehaviour
{
    private enum Kind { Machine, Goblin, Heal }

    private class Item
    {
        public Kind kind;
        public Transform t;
        public CasinoStat stat;
    }

    private class LogEntry
    {
        public string text;
        public float time;
    }

    private const float InteractRadius = 2.8f;
    private const float LogLifetime = 10f;

    // Положение предметов в комнате: (u, v) от 0 до 1, где (0,0) - левый верхний угол (из эскиза)
    private static readonly Vector2 GoblinUV = new Vector2(0.24f, 0.085f);
    private static readonly Vector2 HealUV = new Vector2(0.72f, 0.085f);
    private static readonly Vector2[] MachineUV =
    {
        new Vector2(0.24f, 0.555f), new Vector2(0.455f, 0.555f), new Vector2(0.68f, 0.555f),
        new Vector2(0.235f, 0.83f), new Vector2(0.45f, 0.83f),  new Vector2(0.69f, 0.83f)
    };

    private static readonly CasinoStat[] MachineOrder =
    {
        CasinoStat.Health, CasinoStat.Damage, CasinoStat.Speed,
        CasinoStat.AttackSpeed, CasinoStat.PhysicalDefense, CasinoStat.MagicalDefense
    };

    private readonly List<Item> items = new List<Item>();
    private readonly List<LogEntry> log = new List<LogEntry>();

    private Room room;
    private Item nearest;
    private bool built;
    private GUIStyle labelStyle;
    private GUIStyle promptStyle;
    private GUIStyle logStyle;

    // ---------- Запуск ----------

    public void Begin(Room shopRoom)
    {
        room = shopRoom;
        ClearItems();
        log.Clear();

        // Все шесть автоматов всегда на месте
        for (int i = 0; i < MachineOrder.Length; i++)
            CreateMachine(ToLocal(MachineUV[i]), MachineOrder[i]);

        CreateHeal(ToLocal(HealUV));
        CreateGoblin(ToLocal(GoblinUV));

        built = true;
        Log("Welcome to the casino! Stand near a machine and press E.");
    }

    private Vector2 ToLocal(Vector2 uv)
    {
        return new Vector2((uv.x - 0.5f) * room.Size.x, (0.5f - uv.y) * room.Size.y);
    }

    private void ClearItems()
    {
        foreach (Item it in items)
            if (it.t != null) Destroy(it.t.gameObject);
        items.Clear();
        built = false;
    }

    private GameObject MakeBody(string objName, Vector2 localPos, Sprite sprite, Color color, float size)
    {
        var go = new GameObject(objName);
        go.transform.SetParent(room.transform, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = Vector3.one * size;

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingOrder = 0;

        go.AddComponent<CircleCollider2D>(); // радиус 0.5 при масштабе size - твёрдый предмет
        return go;
    }

    private void AddInnerShape(GameObject parent, Sprite sprite, Color color, float scale)
    {
        var inner = new GameObject("Inner");
        inner.transform.SetParent(parent.transform, false);
        inner.transform.localScale = Vector3.one * scale;
        var sr = inner.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingOrder = 1;
    }

    private void CreateMachine(Vector2 localPos, CasinoStat stat)
    {
        Color c = CasinoRules.StatColor(stat);
        GameObject go = MakeBody("Machine_" + stat, localPos, AttackVFX.HexagonSprite, c, 2.2f);
        AddInnerShape(go, AttackVFX.HexagonSprite, c * 0.35f, 0.55f);
        items.Add(new Item { kind = Kind.Machine, t = go.transform, stat = stat });
    }

    private void CreateHeal(Vector2 localPos)
    {
        Color c = new Color(0.4f, 1f, 0.6f);
        GameObject go = MakeBody("HealMachine", localPos, AttackVFX.StarSprite, c, 2.6f);
        items.Add(new Item { kind = Kind.Heal, t = go.transform });
    }

    private void CreateGoblin(Vector2 localPos)
    {
        GameObject go = MakeBody("GoblinMerchant", localPos, AttackVFX.CircleSprite, new Color(0.3f, 0.7f, 0.25f), 2f);
        AddInnerShape(go, AttackVFX.CircleSprite, new Color(0.15f, 0.4f, 0.12f), 0.5f);
        items.Add(new Item { kind = Kind.Goblin, t = go.transform });
    }

    // ---------- Взаимодействие ----------

    private void Update()
    {
        nearest = null;
        if (!built || Player.All.Count == 0 || GameInput.Instance == null) return;

        // Пока один локальный ввод: действует первый игрок. Сеть - в части 7.
        Player p = Player.All[0];
        if (p.Health.IsDead) return;

        float best = InteractRadius;
        foreach (Item it in items)
        {
            float d = Vector2.Distance(p.transform.position, it.t.position);
            if (d < best) { best = d; nearest = it; }
        }

        if (nearest != null && GameInput.Instance.IsInteractPressed())
            Use(nearest, p.Stats);
    }

    private int CostOf(Item it)
    {
        switch (it.kind)
        {
            case Kind.Goblin: return CasinoRules.WheelCost();
            case Kind.Heal: return CasinoRules.HealCost();
            default: return CasinoRules.MachineCost(it.stat);
        }
    }

    private void Use(Item it, PlayerStats stats)
    {
        string who = stats.Data != null ? stats.Data.displayName : "Hero";

        switch (it.kind)
        {
            case Kind.Heal: UseHeal(stats, who); break;
            case Kind.Goblin: UseGoblin(stats, who); break;
            default: UseMachine(it, stats, who); break;
        }
    }

    private void UseHeal(PlayerStats stats, string who)
    {
        Health h = stats.Health;
        if (h.Current >= h.Max - 0.01f)
        {
            Log($"{who}: already at full health.");
            return;
        }

        int cost = CasinoRules.HealCost();
        if (cost <= 0 || !GameState.TrySpend(cost))
        {
            Log(cost <= 0 ? "No gold to pay for healing." : $"Not enough gold! Need {cost}, you have {GameState.Gold}.");
            return;
        }

        h.Heal(h.Max);
        Log($"{who}: fully healed for {cost}g!  HP {h.Current:0}/{h.Max:0}");
    }

    private void UseMachine(Item it, PlayerStats stats, string who)
    {
        int cost = CasinoRules.MachineCost(it.stat);
        if (!GameState.TrySpend(cost))
        {
            Log($"Not enough gold! Need {cost}, you have {GameState.Gold}.");
            return;
        }
        GameState.AddMachineUse(it.stat);

        string statName = CasinoRules.StatName(it.stat);
        switch (CasinoRules.Roll(stats.Luck))
        {
            case CasinoOutcome.Win:
                Log($"{who}: {statName} UP!  {CasinoRules.Apply(stats, it.stat, +1)}");
                break;

            case CasinoOutcome.Lose:
                Log($"{who}: {statName} DOWN...  {CasinoRules.Apply(stats, it.stat, -1)}");
                break;

            case CasinoOutcome.Cancer:
                stats.AddCancer();
                if (stats.Health.IsDead)
                    Log($"{who} got CANCER level {PlayerStats.MaxCancerLevel} and DIED.");
                else
                    Log($"{who} got CANCER! Level {stats.CancerLevel}/{PlayerStats.MaxCancerLevel}");
                break;
        }
    }

    private void UseGoblin(PlayerStats stats, string who)
    {
        int cost = CasinoRules.WheelCost();
        if (!GameState.TrySpend(cost))
        {
            Log($"Not enough gold! Need {cost}, you have {GameState.Gold}.");
            return;
        }
        GameState.AddWheelUse(); // цена удваивается после каждого оборота

        if (Random.value < CasinoRules.WheelWinChance)
        {
            int before = stats.Luck;
            stats.Luck += CasinoRules.WheelLuckReward;
            Log($"{who}: WHEEL WIN! Luck {before} -> {stats.Luck}");
        }
        else
        {
            CasinoStat s = MachineOrder[Random.Range(0, MachineOrder.Length)];
            Log($"{who}: the goblin takes HALF of {CasinoRules.StatName(s)}!  {CasinoRules.Halve(stats, s)}");
        }
    }

    private void Log(string text)
    {
        log.Add(new LogEntry { text = text, time = Time.time });
        if (log.Count > 8) log.RemoveAt(0);
    }

    // ---------- Простой интерфейс (OnGUI) ----------

    private void OnGUI()
    {
        if (!built || Camera.main == null) return;
        EnsureStyles();

        // Подписи над объектами
        foreach (Item it in items)
        {
            Vector3 sp = Camera.main.WorldToScreenPoint(it.t.position + Vector3.up * 1.7f);
            if (sp.z < 0f) continue;

            string text;
            switch (it.kind)
            {
                case Kind.Goblin: text = $"GOBLIN WHEEL\n{CostOf(it)}g"; break;
                case Kind.Heal: text = $"FULL HEAL\n{(CostOf(it) > 0 ? CostOf(it) + "g (25% of gold)" : "25% of your gold")}"; break;
                default: text = $"{CasinoRules.StatLabel(it.stat)}\n{CostOf(it)}g"; break;
            }

            Rect r = new Rect(sp.x - 120f, Screen.height - sp.y - 20f, 240f, 44f);
            DrawShadowed(r, text, labelStyle);
        }

        // Подсказка рядом с ближайшим
        if (nearest != null && Player.All.Count > 0)
        {
            PlayerStats ps = Player.All[0].Stats;
            string prompt;

            switch (nearest.kind)
            {
                case Kind.Goblin:
                    prompt = $"[E] Spin the wheel ({CostOf(nearest)}g):  {CasinoRules.WheelWinChance * 100f:0}% Luck +{CasinoRules.WheelLuckReward}   /   {(1f - CasinoRules.WheelWinChance) * 100f:0}% the goblin takes HALF of a random stat";
                    break;
                case Kind.Heal:
                    prompt = $"[E] Heal to full HP ({CostOf(nearest)}g = 25% of your gold)";
                    break;
                default:
                    float w = CasinoRules.WinChance(ps.Luck);
                    float c = CasinoRules.CancerChance(ps.Luck);
                    prompt = $"[E] {CasinoRules.StatName(nearest.stat)} machine ({CostOf(nearest)}g):  Win {w:0}%   Cancer {c:0}%   Lose {100f - w - c:0}%   (Luck {ps.Luck})";
                    break;
            }
            DrawShadowed(new Rect(0, Screen.height - 90f, Screen.width, 30f), prompt, promptStyle);
        }

        // Журнал
        float y = Screen.height * 0.35f;
        foreach (LogEntry e in log)
        {
            if (Time.time - e.time > LogLifetime) continue;
            DrawShadowed(new Rect(10f, y, 1000f, 24f), e.text, logStyle);
            y += 24f;
        }
    }

    private void EnsureStyles()
    {
        if (labelStyle != null) return;

        labelStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperCenter, fontSize = 14, fontStyle = FontStyle.Bold };
        promptStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperCenter, fontSize = 16, fontStyle = FontStyle.Bold };
        logStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperLeft, fontSize = 15 };
    }

    private static void DrawShadowed(Rect r, string text, GUIStyle style)
    {
        Color old = style.normal.textColor;
        style.normal.textColor = Color.black;
        GUI.Label(new Rect(r.x + 1.5f, r.y + 1.5f, r.width, r.height), text, style);
        style.normal.textColor = Color.white;
        GUI.Label(r, text, style);
        style.normal.textColor = old;
    }
}
