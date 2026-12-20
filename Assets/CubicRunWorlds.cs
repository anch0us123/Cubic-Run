using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Дополнительный противник для третьего уровня, не меняющий скопированную карту.</summary>
public class CubicRunWorlds : MonoBehaviour
{
    private static CubicRunWorlds instance;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (instance) Destroy(instance.gameObject);
        if (scene.name != "level3") return;

        var player = FindObjectOfType<PlayerController>();
        if (!player) return;

        var root = new GameObject("Level3_Fire_Cube_Enemy_Controller");
        instance = root.AddComponent<CubicRunWorlds>();
        instance.CreateShooter(player.transform);
    }

    private void CreateShooter(Transform player)
    {
        // Враг появляется впереди по маршруту; геометрия и оформление уровня остаются от level2.
        Vector3 position = player.position + new Vector3(8f, 1.8f, 0f);
        var enemy = new GameObject("Fire_Cube_Shooter");
        enemy.transform.position = position;
        enemy.transform.localScale = new Vector3(1.05f, 1.05f, 1f);
        var renderer = enemy.AddComponent<SpriteRenderer>();
        renderer.sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), new Vector2(.5f, .5f), 1f);
        renderer.color = new Color(.22f, .24f, .30f);
        renderer.sortingOrder = 28;
        enemy.AddComponent<FireballEnemyAI>();

        CreateFacePart(enemy.transform, "Eye_Left", new Vector3(-.23f, .12f, -.1f), new Vector3(.18f, .22f, 1f), new Color(1f, .82f, .18f));
        CreateFacePart(enemy.transform, "Eye_Right", new Vector3(.23f, .12f, -.1f), new Vector3(.18f, .22f, 1f), new Color(1f, .82f, .18f));
        CreateFacePart(enemy.transform, "Mouth", new Vector3(0f, -.22f, -.1f), new Vector3(.38f, .10f, 1f), new Color(1f, .30f, .08f));
    }

    private void CreateFacePart(Transform parent, string partName, Vector3 localPosition, Vector3 scale, Color color)
    {
        var part = new GameObject(partName);
        part.transform.SetParent(parent, false);
        part.transform.localPosition = localPosition;
        part.transform.localScale = scale;
        var renderer = part.AddComponent<SpriteRenderer>();
        renderer.sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), new Vector2(.5f, .5f), 1f);
        renderer.color = color;
        renderer.sortingOrder = 30;
    }
}
