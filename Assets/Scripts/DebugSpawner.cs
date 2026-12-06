using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Временный. Клавиши 1-8 выбирают тип врага, T создаёт его под курсором.
/// Работает и без GameFlow (для проверки атак). Пустые поля заполняет сам.
/// </summary>
public class DebugSpawner : MonoBehaviour
{
    [Tooltip("Пусто = шаблон врага создастся автоматически")]
    [SerializeField] private GameObject enemyPrefab;
    [Tooltip("Пусто = в редакторе подтянется из Assets/Data/Enemies")]
    [SerializeField] private List<EnemyData> enemyTypes = new List<EnemyData>();
    [Tooltip("Номер арены для проверки роста характеристик (+15% за арену)")]
    [SerializeField] private int arenaIndex = 1;

    private int selected;

    private void Awake()
    {
        if (enemyTypes.Count == 0) enemyTypes = DataAutoLoad.LoadEnemies();
        if (enemyPrefab == null) enemyPrefab = Enemy.CreateTemplate(transform);
    }

    private void Update()
    {
        if (Keyboard.current == null || GameInput.Instance == null) return;
        if (enemyTypes.Count == 0) return;

        for (int i = 0; i < 8 && i < enemyTypes.Count; i++)
        {
            Key key = (Key)((int)Key.Digit1 + i);
            if (Keyboard.current[key].wasPressedThisFrame) selected = i;
        }

        if (Keyboard.current.tKey.wasPressedThisFrame && enemyTypes[selected] != null)
        {
            Enemy.Spawn(enemyPrefab, enemyTypes[selected],
                GameInput.Instance.GetMouseWorldPosition(),
                EnemyScaling.StatMultiplier(arenaIndex));
        }
    }

    private void OnGUI()
    {
        if (enemyTypes.Count == 0 || enemyTypes[selected] == null) return;
        GUI.Label(new Rect(10, 54, 900, 24),
            $"Spawn [1-8]: {selected + 1}. {enemyTypes[selected].displayName}   (arena {arenaIndex}, x{EnemyScaling.StatMultiplier(arenaIndex):0.00})   [T] spawn   Alive: {Enemy.AliveCount()}");
    }
}
