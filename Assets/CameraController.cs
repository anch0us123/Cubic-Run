using UnityEngine;

public class CameraController : MonoBehaviour
{
    [Header("За кем следить")]
    [SerializeField] private Transform target;

    [Header("Плавность движения (чем меньше, тем быстрее)")]
    [SerializeField] private float smoothSpeed = 0.125f;

    [Header("Смещение камеры относительно игрока")]
    [SerializeField] private Vector3 offset = new Vector3(0, 1.5f, -10f);

    private void LateUpdate()
    {
        if (target == null) return;

        // Желаемая позиция камеры
        Vector3 desiredPosition = target.position + offset;

        // Плавный переход от текущей позиции к желаемой
        Vector3 smoothedPosition = Vector3.Lerp(transform.position, desiredPosition, smoothSpeed);

        // Применяем позицию
        transform.position = smoothedPosition;
    }
}