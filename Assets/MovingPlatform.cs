using UnityEngine;
using System.Collections;

public class MovingPlatform : MonoBehaviour
{
    [Header("Точки маршрута")]
    [SerializeField] private Transform pointA;
    [SerializeField] private Transform pointB;

    [Header("Скорость движения")]
    [SerializeField] private float speed = 2.5f;

    private Vector3 targetPosition;

    private void Start()
    {
        // На старте берём позицию точки B как первую цель
        if (pointB != null)
        {
            targetPosition = pointB.position;
        }
    }

    private void Update()
    {
        if (pointA == null || pointB == null) return;

        // Плавно двигаем платформу к целевой точке
        transform.position = Vector3.MoveTowards(transform.position, targetPosition, speed * Time.deltaTime);

        // Если доехали в упор до точки — меняем направление
        if (Vector3.Distance(transform.position, targetPosition) < 0.05f)
        {
            targetPosition = targetPosition == pointA.position ? pointB.position : pointA.position;
        }
    }

    // Когда игрок встаёт на платформу — привязываем его к ней
    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Player"))
        {
            // Проверяем, что игрок приземлился сверху, а не ударился головой снизу
            if (collision.transform.position.y > transform.position.y)
            {
                // Проверяем активность перед SetParent
                if (gameObject.activeInHierarchy && collision.gameObject.activeInHierarchy)
                {
                    collision.transform.SetParent(transform);
                }
            }
        }
    }

    // Когда спрыгивает — отвязываем (отложенно, чтобы не ловить ошибку при деактивации сцены)
    private void OnCollisionExit2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Player"))
        {
            StartCoroutine(DetachPlayerNextFrame(collision.transform));
        }
    }

    private IEnumerator DetachPlayerNextFrame(Transform playerTransform)
    {
        yield return null; // ждём один кадр

        if (playerTransform == null)
            yield break;

        if (!playerTransform.gameObject.activeInHierarchy)
            yield break;

        if (this == null || !this.gameObject.activeInHierarchy)
            yield break;

        playerTransform.SetParent(null);
    }
}