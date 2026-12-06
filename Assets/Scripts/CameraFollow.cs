using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [SerializeField] private Transform target;

    [Tooltip("0 = жёсткое следование без задержки. 0.03-0.08 = лёгкое сглаживание.")]
    [SerializeField] private float smoothTime = 0f;

    private Vector3 velocity;

    private void LateUpdate()
    {
        if (target == null) return;

        Vector3 goal = new Vector3(target.position.x, target.position.y, transform.position.z);

        if (smoothTime <= 0f)
            transform.position = goal;
        else
            transform.position = Vector3.SmoothDamp(transform.position, goal, ref velocity, smoothTime);
    }

    public void SetTarget(Transform t) => target = t;

    /// <summary> Мгновенно перенести камеру к цели (при смене комнаты). </summary>
    public void Snap()
    {
        if (target == null) return;
        velocity = Vector3.zero;
        transform.position = new Vector3(target.position.x, target.position.y, transform.position.z);
    }
}
