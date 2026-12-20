#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using TMPro;

public static class Level2HardBuilder
{
    private const string ScenePath = "Assets/Settings/Scenes 1/level2.unity";

    private static GameObject mapRoot;
    private static GameObject markerRoot;
    private static int markerIndex;
    private static int groundLayer;

    private static readonly Color NormalGround = new Color(0.74f, 0.83f, 1f);
    private static readonly Color LowerRoute = new Color(0.72f, 0.52f, 0.96f);
    private static readonly Color ShortcutRoute = new Color(1f, 0.82f, 0.38f);
    private static readonly Color FinalRoute = new Color(1f, 0.62f, 0.58f);

    [MenuItem("Tools/Level 2/Пересобрать сложный уровень")]
    public static void Rebuild()
    {
        try
        {
            Scene scene = EditorSceneManager.GetActiveScene();

            if (scene.path != ScenePath)
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            ClearOldLevel();

            mapRoot = new GameObject("LEVEL2_GENERATED_MAP");
            markerRoot = new GameObject("LEVEL2_ROUTE_MARKERS");
            markerIndex = 0;
            groundLayer = LayerMask.NameToLayer("Ground");

            GameObject player = GameObject.FindGameObjectWithTag("Player");

            if (player == null)
                player = Place("Player", new Vector3(0f, 0f, 0f), Vector3.one, "Player", null);

            player.transform.SetParent(null);
            player.transform.position = new Vector3(0f, 0f, 0f);

            ConfigureCameraAndLight();
            BindPlayerUI(player);
            BuildLevelGeometry();
            PlaceFinish();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            Debug.Log("LEVEL2 пересобран: сложный маршрут, развилки, 8 платформ, 7 патрульных врагов и 4 огненных куба.");
        }
        catch (System.Exception exception)
        {
            Debug.LogException(exception);
        }
    }

    private static void ClearOldLevel()
    {
        HashSet<string> keepRoots = new HashSet<string>
        {
            "Main Camera",
            "Global Light 2D",
            "EventSystem",
            "Player",
            "Canvas"
        };

        foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects().ToArray())
        {
            if (!keepRoots.Contains(root.name))
                Object.DestroyImmediate(root);
        }

        GameObject light = GameObject.Find("Global Light 2D");

        if (light != null)
        {
            foreach (Transform child in light.transform.Cast<Transform>().ToArray())
                Object.DestroyImmediate(child.gameObject);
        }
    }

    private static void ConfigureCameraAndLight()
    {
        Camera camera = UnityEngine.Object.FindFirstObjectByType<Camera>();

        if (camera != null)
        {
            camera.backgroundColor = new Color(0.025f, 0.035f, 0.085f);
            camera.transform.position = new Vector3(0f, 1.5f, -10f);
        }

        CameraController cameraController = UnityEngine.Object.FindFirstObjectByType<CameraController>();
        GameObject player = GameObject.FindGameObjectWithTag("Player");

        if (cameraController != null && player != null)
        {
            SerializedObject so = new SerializedObject(cameraController);
            SerializedProperty target = so.FindProperty("target");
            if (target != null) target.objectReferenceValue = player.transform;
            so.ApplyModifiedProperties();
        }

        Light2D globalLight = UnityEngine.Object.FindFirstObjectByType<Light2D>();

        if (globalLight != null)
        {
            globalLight.color = new Color(0.58f, 0.70f, 1f);
            globalLight.intensity = 1.12f;
        }
    }

    private static void BindPlayerUI(GameObject player)
    {
        GameObject canvas = GameObject.Find("Canvas");

        if (canvas == null)
            return;

        GameObject coinTextObject = FindChildRecursive(canvas.transform, "CoinText");
        PlayerController playerController = player.GetComponent<PlayerController>();

        if (playerController != null && coinTextObject != null)
        {
            SerializedObject so = new SerializedObject(playerController);
            SerializedProperty coinText = so.FindProperty("coinText");

            if (coinText != null)
                coinText.objectReferenceValue = coinTextObject.GetComponent<TextMeshProUGUI>();

            so.ApplyModifiedProperties();
        }
    }

    private static void BuildLevelGeometry()
    {
        BuildStartAndSplit();
        BuildTower();
        BuildShortcut();
        BuildMainRoad();
        BuildFinalClimb();
    }

    private static void BuildStartAndSplit()
    {
        Ground("Start", 0f, -2f, 14f, 1f, NormalGround);

        // Верхний безопасный путь.
        Ground("Upper_01", 11f, -0.2f, 4f, 0.7f, NormalGround);
        Ground("Upper_02", 18f, 1f, 3.2f, 0.7f, NormalGround);
        Ground("Upper_03", 25f, 1.7f, 3.4f, 0.7f, NormalGround);
        MovingPlatform("Upper_Transfer", new Vector3(29f, 2.2f, 0f), new Vector3(33.5f, 2.8f, 0f), 2.6f, new Vector3(3.2f, 0.6f, 1f));

        // Рискованный нижний путь с монетами.
        Ground("Lower_01", 13f, -4.2f, 4f, 0.7f, LowerRoute);
        Ground("Lower_02", 21f, -4.8f, 3f, 0.7f, LowerRoute);
        Ground("Lower_03", 29f, -4f, 3f, 0.7f, LowerRoute);
        MovingPlatform("Lower_Lift", new Vector3(33f, -3.7f, 0f), new Vector3(36f, 1.6f, 0f), 2.2f, new Vector3(3f, 0.6f, 1f));

        // Точка слияния маршрутов.
        Ground("Hub", 39f, 3f, 7f, 0.8f, NormalGround);

        Coin(11f, 0.8f);
        Coin(18f, 2.2f);
        Coin(25f, 3f);
        Coin(31f, 3.7f);
        Coin(39f, 4.3f);

        Coin(13f, -3f);
        Coin(17f, -3.2f);
        Coin(21f, -3.5f);
        Coin(25f, -2.8f);
        Coin(29f, -2.8f);
        Coin(36f, -0.5f);

        Trap(18f, 2f);
        Trap(41f, 4f);
        Trap(21f, -3.7f);
        Trap(29f, -3f);

        Enemy("Enemy_Hub", 39f, 4.2f, 36f, 41.5f, 3.2f, 7.5f);
    }

    private static void BuildTower()
    {
        Ground("Tower_01", 48f, 4.5f, 3.2f, 0.7f, NormalGround);
        MovingPlatform("Tower_Lift_01", new Vector3(52f, 4.8f, 0f), new Vector3(56f, 7.7f, 0f), 2.35f, new Vector3(3f, 0.6f, 1f));

        Ground("Tower_02", 62f, 8.5f, 4.5f, 0.7f, NormalGround);
        Ground("Tower_03", 70f, 10f, 3.2f, 0.7f, NormalGround);
        MovingPlatform("Tower_Transfer", new Vector3(74f, 10.7f, 0f), new Vector3(80f, 11.3f, 0f), 2.8f, new Vector3(3f, 0.6f, 1f));

        Ground("Tower_Top", 86f, 12f, 6f, 0.8f, NormalGround);

        Coin(48f, 5.7f);
        Coin(55f, 7.2f);
        Coin(62f, 9.8f);
        Coin(70f, 11.4f);
        Coin(77f, 12f);
        Coin(86f, 13.4f);

        Trap(48.8f, 5.5f);
        Trap(63f, 9.6f);

        Enemy("Enemy_Tower", 62f, 9.6f, 60f, 64f, 3.3f, 7.2f);

        FireballEnemy("Fireball_Tower", 87.5f, 13.4f);
    }

    private static void BuildShortcut()
    {
        // Сложный верхний shortcut.
        Ground("Shortcut_01", 93f, 15f, 2.5f, 0.6f, ShortcutRoute);
        Ground("Shortcut_02", 100f, 16.3f, 2.5f, 0.6f, ShortcutRoute);
        MovingPlatform("Shortcut_Transfer", new Vector3(105f, 16.8f, 0f), new Vector3(112f, 17.8f, 0f), 3f, new Vector3(3f, 0.6f, 1f));
        Ground("Shortcut_03", 118f, 18f, 3f, 0.6f, ShortcutRoute);

        Coin(93f, 16.3f);
        Coin(100f, 17.5f);
        Coin(108f, 18.4f);
        Coin(118f, 19.3f);

        Trap(100.5f, 17.1f);

        FireballEnemy("Fireball_Shortcut", 118f, 19.3f);
    }

    private static void BuildMainRoad()
    {
        Ground("Road_01", 95f, 13.2f, 3f, 0.7f, NormalGround);
        Ground("Road_02", 102f, 14.2f, 3f, 0.7f, NormalGround);
        Ground("Road_03", 109f, 14.8f, 4f, 0.7f, NormalGround);
        MovingPlatform("Road_Lift", new Vector3(114f, 14.8f, 0f), new Vector3(118f, 18.3f, 0f), 2.55f, new Vector3(3f, 0.6f, 1f));

        Ground("Road_04", 123f, 18.5f, 4f, 0.7f, NormalGround);
        Ground("Road_05", 131f, 19.4f, 3f, 0.7f, NormalGround);
        Ground("Road_06", 139f, 20.2f, 5f, 0.8f, NormalGround);

        Coin(95f, 14.2f);
        Coin(102f, 15.3f);
        Coin(109f, 15.9f);
        Coin(116f, 17.3f);
        Coin(123f, 19.6f);
        Coin(131f, 20.5f);
        Coin(139f, 21.4f);

        Trap(102.5f, 15f);
        Trap(131.5f, 20.2f);

        Enemy("Enemy_Road_01", 109f, 15.7f, 107f, 111f, 3.5f, 7.5f);
        Enemy("Enemy_Road_02", 123f, 19.6f, 121f, 125f, 3.4f, 7.3f);
        Enemy("Enemy_Road_03", 139f, 21f, 136f, 141f, 3.6f, 7.8f);

        FireballEnemy("Fireball_Road", 140f, 21.1f);
    }

    private static void BuildFinalClimb()
    {
        Ground("Final_01", 147f, 21.3f, 3f, 0.7f, FinalRoute);
        MovingPlatform("Final_Transfer", new Vector3(151f, 21.8f, 0f), new Vector3(157f, 22.8f, 0f), 3f, new Vector3(3f, 0.6f, 1f));

        Ground("Final_02", 162f, 23.3f, 4f, 0.7f, FinalRoute);
        MovingPlatform("Final_Lift", new Vector3(169f, 23.2f, 0f), new Vector3(169f, 26f, 0f), 2.5f, new Vector3(3f, 0.6f, 1f));

        Ground("Final_Top", 178f, 26.8f, 12f, 0.9f, FinalRoute);

        Coin(147f, 22.3f);
        Coin(154f, 23f);
        Coin(162f, 24.3f);
        Coin(169f, 25.6f);
        Coin(178f, 28f);

        Trap(147.5f, 22.1f);
        Trap(163f, 24.2f);
        Trap(176f, 27.7f);
        Trap(180f, 27.7f);

        Enemy("Enemy_Final_01", 162f, 24.2f, 160f, 164f, 3.7f, 7.5f);
        Enemy("Enemy_Final_02", 177f, 27.9f, 174f, 180f, 3.8f, 7.8f);

        FireballEnemy("Fireball_Final", 181f, 27.8f);
    }

    private static void PlaceFinish()
    {
        GameObject finish = Place(
            "Finish",
            new Vector3(183f, 27.25f, 0f),
            new Vector3(1.8f, 2f, 1f),
            "Finish_Level2",
            mapRoot.transform
        );

        GameObject canvas = GameObject.Find("Canvas");

        if (canvas != null)
        {
            GameObject winText = FindChildRecursive(canvas.transform, "WinText");
            Finish finishPoint = finish.GetComponent<Finish>();

            if (finishPoint != null)
                finishPoint.winText = winText;
        }
    }

    private static GameObject Ground(string name, float x, float y, float scaleX, float scaleY, Color tint)
    {
        GameObject ground = Place(
            "Ground",
            new Vector3(x, y, 0f),
            new Vector3(scaleX, scaleY, 1f),
            name,
            mapRoot.transform
        );

        SpriteRenderer renderer = ground.GetComponent<SpriteRenderer>();

        if (renderer != null)
            renderer.color = tint;

        return ground;
    }

    private static void MovingPlatform(string name, Vector3 start, Vector3 end, float speed, Vector3 scale)
    {
        GameObject platform = Place(
            "Platform_Moving",
            start,
            scale,
            name,
            mapRoot.transform
        );

        Transform pointA = CreateMarker(name + "_A", start);
        Transform pointB = CreateMarker(name + "_B", end);

        MovingPlatform movingPlatform = platform.GetComponent<MovingPlatform>();

        if (movingPlatform == null)
            return;

        SerializedObject so = new SerializedObject(movingPlatform);
        SerializedProperty a = so.FindProperty("pointA");
        SerializedProperty b = so.FindProperty("pointB");
        SerializedProperty platformSpeed = so.FindProperty("speed");

        if (a != null) a.objectReferenceValue = pointA;
        if (b != null) b.objectReferenceValue = pointB;
        if (platformSpeed != null) platformSpeed.floatValue = speed;

        so.ApplyModifiedProperties();
    }

    private static void Enemy(string name, float x, float y, float minX, float maxX, float speed, float detectionRange)
    {
        GameObject enemy = Place(
            "Enemy",
            new Vector3(x, y, 0f),
            Vector3.one,
            name,
            mapRoot.transform
        );

        Transform pointA = CreateMarker(name + "_A", new Vector3(minX, y, 0f));
        Transform pointB = CreateMarker(name + "_B", new Vector3(maxX, y, 0f));

        EnemyPatrol patrol = enemy.GetComponent<EnemyPatrol>();

        if (patrol != null)
            patrol.ConfigurePatrol(pointA, pointB, speed, detectionRange);

        SetSerializedFloat(enemy, "chaseSpeed", 4.1f);
        SetSerializedFloat(enemy, "decisionInterval", 1.7f);
        SetSerializedFloat(enemy, "retreatDistance", 1.35f);
    }

    private static void FireballEnemy(string name, float x, float y)
    {
        GameObject enemy = Place(
            "FireballEnemy",
            new Vector3(x, y, 0f),
            Vector3.one,
            name,
            mapRoot.transform
        );

        FireballEnemyAI ai = enemy.GetComponent<FireballEnemyAI>();

        if (ai == null)
            return;

        SerializedObject so = new SerializedObject(ai);

        SetSerializedFloat(so, "detectionRange", 15f);
        SetSerializedFloat(so, "pursuitRadius", 5.5f);
        SetSerializedFloat(so, "movementSpeed", 2.4f);
        SetSerializedFloat(so, "stopDistance", 4f);
        SetSerializedFloat(so, "fireInterval", 1.35f);
        SetSerializedFloat(so, "projectileSpeed", 6.2f);
        SetSerializedFloat(so, "damage", 50f);
        SetSerializedFloat(so, "projectileLifetime", 4f);
        SetSerializedFloat(so, "projectileSize", 0.5f);
        SetSerializedFloat(so, "maxHealth", 80f);
        SetSerializedFloat(so, "currentHealth", 80f);

        SerializedProperty projectileColor = so.FindProperty("projectileColor");

        if (projectileColor != null)
            projectileColor.colorValue = new Color(1f, 0.18f, 0.03f);

        so.ApplyModifiedProperties();
    }

    private static void Coin(float x, float y)
    {
        Place(
            "Coin",
            new Vector3(x, y, 0f),
            Vector3.one,
            "Coin_" + markerIndex++.ToString("00"),
            mapRoot.transform
        );
    }

    private static void Trap(float x, float y)
    {
        Place(
            "Trap",
            new Vector3(x, y, 0f),
            Vector3.one,
            "Trap_" + markerIndex++.ToString("00"),
            mapRoot.transform
        );
    }

    private static GameObject Place(string prefabName, Vector3 position, Vector3 scale, string objectName, Transform parent)
    {
        string prefabPath = "Assets/Prefabs/" + prefabName + ".prefab";
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);

        if (prefab == null)
            throw new System.Exception("Не найден prefab: " + prefabPath);

        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);

        if (parent != null)
            instance.transform.SetParent(parent, false);

        instance.name = objectName;
        instance.transform.SetPositionAndRotation(position, Quaternion.identity);
        instance.transform.localScale = scale;

        if (prefabName == "Ground" || prefabName == "Platform_Moving")
            instance.layer = groundLayer >= 0 ? groundLayer : 6;

        return instance;
    }

    private static Transform CreateMarker(string name, Vector3 position)
    {
        GameObject marker = new GameObject(name + "_MARKER");
        marker.transform.SetParent(markerRoot.transform, false);
        marker.transform.position = position;
        return marker.transform;
    }

    private static void SetSerializedFloat(GameObject target, string propertyName, float value)
    {
        foreach (MonoBehaviour behaviour in target.GetComponents<MonoBehaviour>())
        {
            SerializedObject so = new SerializedObject(behaviour);
            SetSerializedFloat(so, propertyName, value);
            so.ApplyModifiedProperties();
        }
    }

    private static void SetSerializedFloat(SerializedObject so, string propertyName, float value)
    {
        SerializedProperty property = so.FindProperty(propertyName);

        if (property != null)
            property.floatValue = value;
    }

    private static GameObject FindChildRecursive(Transform parent, string name)
    {
        foreach (Transform child in parent)
        {
            if (child.name == name)
                return child.gameObject;

            GameObject result = FindChildRecursive(child, name);

            if (result != null)
                return result;
        }

        return null;
    }
}
#endif