using UnityEngine;

/// <summary> Триггер в проходе: когда любой игрок входит, команда переносится в следующую комнату. </summary>
public class RoomExit : MonoBehaviour
{
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.GetComponentInParent<Player>() == null) return;
        if (GameFlow.Instance != null) GameFlow.Instance.RequestNextRoom();
    }
}
