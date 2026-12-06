using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Главное меню: логотип + СТАРТ, затем выбор героя в стиле Castle Crashers.
/// F выбирает героя, второй раз F подтверждает готовность. ESC отменяет.
/// Вся логика держится на одном "слоте" игрока, чтобы позже расширить до 4 игроков по сети.
/// </summary>
public class MenuController : MonoBehaviour
{
    public event Action<CharacterData> OnHeroConfirmed;

    private enum Stage { Hidden, Title, Select }

    private Stage stage = Stage.Hidden;
    private List<CharacterData> heroes = new List<CharacterData>();
    private int cursor;
    private bool picked;

    private GUIStyle titleStyle, subtitleStyle, nameStyle, roleStyle, descStyle;
    private GUIStyle rowLabelStyle, rowValueStyle, hintStyle, buttonStyle, letterStyle;
    private float k = 1f; // масштаб интерфейса под размер экрана

    public void Show(List<CharacterData> heroList)
    {
        heroes = heroList.FindAll(h => h != null);
        cursor = 0;
        picked = false;
        stage = Stage.Title;
    }

    private void Update()
    {
        Keyboard kb = Keyboard.current;
        if (kb == null || stage == Stage.Hidden || heroes.Count == 0) return;

        if (stage == Stage.Title)
        {
            if (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame || kb.fKey.wasPressedThisFrame)
                stage = Stage.Select;
            return;
        }

        int n = heroes.Count;
        if (!picked)
        {
            if (kb.aKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame) cursor = (cursor - 1 + n) % n;
            if (kb.dKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame) cursor = (cursor + 1) % n;

            if (kb.fKey.wasPressedThisFrame) picked = true;
            else if (kb.escapeKey.wasPressedThisFrame) stage = Stage.Title;
        }
        else
        {
            if (kb.fKey.wasPressedThisFrame)
            {
                stage = Stage.Hidden;
                OnHeroConfirmed?.Invoke(heroes[cursor]);
            }
            else if (kb.escapeKey.wasPressedThisFrame) picked = false;
        }
    }

    // ---------- Отрисовка ----------

    private void OnGUI()
    {
        if (stage == Stage.Hidden) return;

        EnsureStyles();
        k = Mathf.Clamp(Screen.height / 1080f, 0.6f, 1.5f);
        ApplyScale();

        Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(0.05f, 0.05f, 0.09f));

        if (stage == Stage.Title) DrawTitle();
        else DrawSelect();
    }

    private void DrawTitle()
    {
        GUI.Label(new Rect(0, Screen.height * 0.18f, Screen.width, 110f * k), "FIELD OF JUSTICE", titleStyle);
        GUI.Label(new Rect(0, Screen.height * 0.18f + 100f * k, Screen.width, 40f * k),
            "Верни казну государству. И постарайся не умереть.", subtitleStyle);

        Rect btn = new Rect(Screen.width / 2f - 150f * k, Screen.height * 0.55f, 300f * k, 70f * k);
        if (GUI.Button(btn, "СТАРТ", buttonStyle)) stage = Stage.Select;

        GUI.Label(new Rect(0, btn.yMax + 15f * k, Screen.width, 30f * k), "или нажми ENTER", hintStyle);
    }

    private void DrawSelect()
    {
        GUI.Label(new Rect(0, 24f * k, Screen.width, 70f * k), "ВЫБЕРИ ГЕРОЯ", titleStyle);

        int n = heroes.Count;
        float gap = 22f * k;
        float cardW = Mathf.Min(320f * k, (Screen.width - 80f * k - gap * (n - 1)) / n);
        float cardH = Screen.height * 0.70f;
        float totalW = n * cardW + (n - 1) * gap;
        float startX = (Screen.width - totalW) / 2f;
        float y = Screen.height * 0.15f;

        for (int i = 0; i < n; i++)
        {
            Rect card = new Rect(startX + i * (cardW + gap), y, cardW, cardH);
            DrawCard(card, heroes[i], i == cursor);
        }

        string hint = picked
            ? "ГОТОВ?     F — подтвердить     Esc — сменить героя"
            : "A / D — выбор героя     F — выбрать     Esc — назад";
        GUI.Label(new Rect(0, y + cardH + 18f * k, Screen.width, 36f * k), hint, hintStyle);
    }

    private void DrawCard(Rect card, CharacterData hero, bool selected)
    {
        Color accent = hero.AccentColor;
        Color border = selected
            ? (picked ? new Color(0.3f, 1f, 0.4f) : new Color(1f, 0.85f, 0.2f))
            : new Color(0.28f, 0.28f, 0.34f);

        Fill(new Rect(card.x - 3f, card.y - 3f, card.width + 6f, card.height + 6f), border);
        Fill(card, selected ? new Color(0.16f, 0.16f, 0.22f) : new Color(0.1f, 0.1f, 0.14f));
        Fill(new Rect(card.x, card.y, card.width, 8f * k), accent); // цветная полоса сверху

        float pad = 16f * k;
        float y = card.y + 8f * k + pad;

        // Портрет (или цветной блок с буквой, если портрета нет)
        Rect pic = new Rect(card.x + pad, y, card.width - pad * 2f, card.height * 0.20f);
        if (hero.portrait != null)
        {
            Texture tex = hero.portrait.texture;
            Rect tr = hero.portrait.textureRect;
            var uv = new Rect(tr.x / tex.width, tr.y / tex.height, tr.width / tex.width, tr.height / tex.height);
            GUI.DrawTextureWithTexCoords(pic, tex, uv);
        }
        else
        {
            Fill(pic, accent * 0.55f);
            string letter = hero.NameForCard.Substring(0, 1).ToUpperInvariant();
            GUI.Label(pic, letter, letterStyle);
        }
        y = pic.yMax + 12f * k;

        // Имя и роль
        nameStyle.normal.textColor = Color.Lerp(accent, Color.white, 0.35f);
        GUI.Label(new Rect(card.x + pad, y, card.width - pad * 2f, 32f * k), hero.NameForCard.ToUpperInvariant(), nameStyle);
        y += 34f * k;

        GUI.Label(new Rect(card.x + pad, y, card.width - pad * 2f, 40f * k), hero.RoleForCard, roleStyle);
        y += 42f * k;

        Fill(new Rect(card.x + pad, y, card.width - pad * 2f, 2f), new Color(1f, 1f, 1f, 0.12f));
        y += 8f * k;

        // Характеристики внизу карточки
        var rows = new List<KeyValuePair<string, string>>
        {
            new KeyValuePair<string, string>("Здоровье", $"{hero.maxHealth:0}"),
            new KeyValuePair<string, string>("Урон", $"{hero.damage:0.#}"),
            new KeyValuePair<string, string>("Перезарядка", $"{hero.attackCooldown:0.#} с"),
            new KeyValuePair<string, string>("Скорость", $"{hero.moveSpeed:0.#}"),
            new KeyValuePair<string, string>("Защита от физ.", $"{hero.physicalResist * 100f:0}%"),
            new KeyValuePair<string, string>("Защита от маг.", $"{hero.magicalResist * 100f:0}%")
        };
        float radius = 0f;
        if (hero.attackType == AttackType.PhysicalMageArc) radius = MageArcAttack.Radius;
        else if (hero.attackType == AttackType.CactusAura || hero.attackType == AttackType.Bomber) radius = PlayerAttack.BigAreaRadius;
        if (radius > 0f)
            rows.Add(new KeyValuePair<string, string>("Радиус", $"{radius:0.#}"));

        float rowH = 24f * k;
        float rowsTop = card.yMax - pad - rows.Count * rowH;

        // Описание занимает всё свободное место между ролью и характеристиками
        GUI.Label(new Rect(card.x + pad, y, card.width - pad * 2f, Mathf.Max(20f, rowsTop - 8f * k - y)),
            hero.DescriptionForCard, descStyle);

        Fill(new Rect(card.x + pad, rowsTop - 6f * k, card.width - pad * 2f, 2f), new Color(1f, 1f, 1f, 0.12f));

        for (int i = 0; i < rows.Count; i++)
        {
            Rect r = new Rect(card.x + pad, rowsTop + i * rowH, card.width - pad * 2f, rowH);
            GUI.Label(r, rows[i].Key, rowLabelStyle);
            GUI.Label(r, rows[i].Value, rowValueStyle);
        }
    }

    private static void Fill(Rect r, Color c)
    {
        Color old = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = old;
    }

    // ---------- Стили ----------

    private void EnsureStyles()
    {
        if (titleStyle != null) return;

        titleStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
        titleStyle.normal.textColor = new Color(1f, 0.85f, 0.25f);

        subtitleStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter };
        subtitleStyle.normal.textColor = Color.white;

        nameStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };

        roleStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperCenter, fontStyle = FontStyle.Italic, wordWrap = true };
        roleStyle.normal.textColor = new Color(0.7f, 0.72f, 0.8f);

        descStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperLeft, wordWrap = true };
        descStyle.normal.textColor = new Color(0.9f, 0.9f, 0.95f);

        rowLabelStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft };
        rowLabelStyle.normal.textColor = new Color(0.65f, 0.67f, 0.75f);

        rowValueStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleRight, fontStyle = FontStyle.Bold };
        rowValueStyle.normal.textColor = Color.white;

        hintStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter };
        hintStyle.normal.textColor = new Color(0.85f, 0.85f, 0.9f);

        buttonStyle = new GUIStyle(GUI.skin.button) { fontStyle = FontStyle.Bold };

        letterStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
        letterStyle.normal.textColor = new Color(1f, 1f, 1f, 0.85f);
    }

    private void ApplyScale()
    {
        titleStyle.fontSize = Mathf.RoundToInt(64 * k);
        subtitleStyle.fontSize = Mathf.RoundToInt(22 * k);
        nameStyle.fontSize = Mathf.RoundToInt(22 * k);
        roleStyle.fontSize = Mathf.RoundToInt(14 * k);
        descStyle.fontSize = Mathf.RoundToInt(15 * k);
        rowLabelStyle.fontSize = Mathf.RoundToInt(14 * k);
        rowValueStyle.fontSize = Mathf.RoundToInt(15 * k);
        hintStyle.fontSize = Mathf.RoundToInt(20 * k);
        buttonStyle.fontSize = Mathf.RoundToInt(30 * k);
        letterStyle.fontSize = Mathf.RoundToInt(72 * k);
    }
}
