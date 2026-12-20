using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Запоминает привычки игрока и результаты действий противников.
/// Это простая адаптивная модель с обновлением оценок по сигналу награды,
/// а не нейронная сеть и не Unity ML-Agents.
/// </summary>
public class PlayerBehaviorMemory : MonoBehaviour
{
    private const string KeyPrefix = "CubicRun_AI_";
    private float sampleTimer;
    private float saveTimer;
    private Vector3 previousPosition;
    private float horizontalVelocity;
    private float verticalVelocity;
    private bool showDebug = true;
    private int learningUpdates;
    private string lastLearnedTactic = "—";
    private float lastReward;
    private string lastObservedPattern = "Пока наблюдает";
    private string lastEnemyResponse = "Ожидает поведения игрока";
    private float lastReactionTime;

    public float LeftActions { get; private set; }
    public float RightActions { get; private set; }
    public float JumpActions { get; private set; }
    public float StillActions { get; private set; }
    public float TotalSamples { get; private set; }

    private float chaseValue;
    private float interceptValue;
    private float feintValue;
    private float retreatValue;
    private float aimValue;

    public float JumpRatio => JumpActions / Mathf.Max(1f, TotalSamples);
    public float LeftRatio => LeftActions / Mathf.Max(1f, LeftActions + RightActions);
    public float RightRatio => RightActions / Mathf.Max(1f, LeftActions + RightActions);
    public float MovementRatio => (LeftActions + RightActions) / Mathf.Max(1f, TotalSamples);
    public float StillRatio => StillActions / Mathf.Max(1f, TotalSamples);
    public float HorizontalVelocity => horizontalVelocity;
    public float VerticalVelocity => verticalVelocity;
    public int LearningUpdates => learningUpdates;
    public string LastLearnedTactic => lastLearnedTactic;
    public float LastReward => lastReward;
    public string LastObservedPattern => lastObservedPattern;
    public string LastEnemyResponse => lastEnemyResponse;

    private void Awake()
    {
        previousPosition = transform.position;
        Load();
    }

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.f3Key.wasPressedThisFrame)
            showDebug = !showDebug;

        sampleTimer += Time.deltaTime;
        saveTimer += Time.deltaTime;
        if (sampleTimer >= 0.25f)
        {
            SamplePlayer();
            sampleTimer = 0f;
        }

        if (saveTimer >= 5f)
        {
            Save();
            saveTimer = 0f;
        }
    }

    private void SamplePlayer()
    {
        Vector3 current = transform.position;
        float dx = current.x - previousPosition.x;
        float dy = current.y - previousPosition.y;
        float sampleDelta = Mathf.Max(0.01f, sampleTimer);
        float measuredX = dx / sampleDelta;
        float measuredY = dy / sampleDelta;
        horizontalVelocity = Mathf.Lerp(horizontalVelocity, measuredX, 0.65f);
        verticalVelocity = Mathf.Lerp(verticalVelocity, measuredY, 0.65f);

        if (dx < -0.035f) LeftActions++;
        else if (dx > 0.035f) RightActions++;
        else StillActions++;

        // Подъём по вертикали фиксируется как признак прыжка.
        if (dy > 0.12f) JumpActions++;
        TotalSamples++;

        // Плавно забываем очень старые наблюдения, чтобы новые привычки влияли сильнее.
        if (TotalSamples > 4000f)
        {
            LeftActions *= 0.5f;
            RightActions *= 0.5f;
            JumpActions *= 0.5f;
            StillActions *= 0.5f;
            TotalSamples *= 0.5f;
        }

        previousPosition = current;
    }

    public float GetTacticValue(string tactic)
    {
        switch (tactic)
        {
            case "Chase": return chaseValue;
            case "Intercept": return interceptValue;
            case "Feint": return feintValue;
            case "Retreat": return retreatValue;
            case "Aim": return aimValue;
            default: return 0f;
        }
    }

    /// <summary>Фиксирует понятную игроку связь: замеченная привычка -> реакция противника.</summary>
    public void RegisterReaction(string pattern, string response)
    {
        if (Time.time - lastReactionTime < 0.8f) return;
        lastObservedPattern = pattern;
        lastEnemyResponse = response;
        lastReactionTime = Time.time;
        Save();
    }

    /// <summary>Обновляет оценку тактики: успешные действия получают положительную награду.</summary>
    public void Learn(string tactic, float reward)
    {
        const float learningRate = 0.22f;
        reward = Mathf.Clamp(reward, -1f, 1f);

        switch (tactic)
        {
            case "Chase": chaseValue += learningRate * (reward - chaseValue); break;
            case "Intercept": interceptValue += learningRate * (reward - interceptValue); break;
            case "Feint": feintValue += learningRate * (reward - feintValue); break;
            case "Retreat": retreatValue += learningRate * (reward - retreatValue); break;
            case "Aim": aimValue += learningRate * (reward - aimValue); break;
            default: return;
        }

        learningUpdates++;
        lastLearnedTactic = tactic;
        lastReward = reward;
        Save();
    }

    private void Load()
    {
        LeftActions = PlayerPrefs.GetFloat(KeyPrefix + "Left", 0f);
        RightActions = PlayerPrefs.GetFloat(KeyPrefix + "Right", 0f);
        JumpActions = PlayerPrefs.GetFloat(KeyPrefix + "Jump", 0f);
        StillActions = PlayerPrefs.GetFloat(KeyPrefix + "Still", 0f);
        TotalSamples = PlayerPrefs.GetFloat(KeyPrefix + "Total", 0f);
        chaseValue = PlayerPrefs.GetFloat(KeyPrefix + "Q_Chase", 0f);
        interceptValue = PlayerPrefs.GetFloat(KeyPrefix + "Q_Intercept", 0f);
        feintValue = PlayerPrefs.GetFloat(KeyPrefix + "Q_Feint", 0f);
        retreatValue = PlayerPrefs.GetFloat(KeyPrefix + "Q_Retreat", 0f);
        aimValue = PlayerPrefs.GetFloat(KeyPrefix + "Q_Aim", 0f);
        learningUpdates = PlayerPrefs.GetInt(KeyPrefix + "Updates", 0);
        lastLearnedTactic = PlayerPrefs.GetString(KeyPrefix + "LastTactic", "—");
        lastReward = PlayerPrefs.GetFloat(KeyPrefix + "LastReward", 0f);
        lastObservedPattern = PlayerPrefs.GetString(KeyPrefix + "LastPattern", "Пока наблюдает");
        lastEnemyResponse = PlayerPrefs.GetString(KeyPrefix + "LastResponse", "Ожидает поведения игрока");
    }

    public void Save()
    {
        PlayerPrefs.SetFloat(KeyPrefix + "Left", LeftActions);
        PlayerPrefs.SetFloat(KeyPrefix + "Right", RightActions);
        PlayerPrefs.SetFloat(KeyPrefix + "Jump", JumpActions);
        PlayerPrefs.SetFloat(KeyPrefix + "Still", StillActions);
        PlayerPrefs.SetFloat(KeyPrefix + "Total", TotalSamples);
        PlayerPrefs.SetFloat(KeyPrefix + "Q_Chase", chaseValue);
        PlayerPrefs.SetFloat(KeyPrefix + "Q_Intercept", interceptValue);
        PlayerPrefs.SetFloat(KeyPrefix + "Q_Feint", feintValue);
        PlayerPrefs.SetFloat(KeyPrefix + "Q_Retreat", retreatValue);
        PlayerPrefs.SetFloat(KeyPrefix + "Q_Aim", aimValue);
        PlayerPrefs.SetInt(KeyPrefix + "Updates", learningUpdates);
        PlayerPrefs.SetString(KeyPrefix + "LastTactic", lastLearnedTactic);
        PlayerPrefs.SetFloat(KeyPrefix + "LastReward", lastReward);
        PlayerPrefs.SetString(KeyPrefix + "LastPattern", lastObservedPattern);
        PlayerPrefs.SetString(KeyPrefix + "LastResponse", lastEnemyResponse);
        PlayerPrefs.Save();
    }

    private void OnApplicationQuit() { Save(); }

    private void OnGUI()
    {
        if (!showDebug) return;

        const float width = 270f;
        const float height = 235f;
        GUI.Box(new Rect(Screen.width - width - 12f, 12f, width, height), "АДАПТИВНЫЙ ИИ  |  F3 — скрыть");
        GUILayout.BeginArea(new Rect(Screen.width - width, 42f, width - 24f, height - 38f));
        GUILayout.Label("Наблюдений: " + Mathf.RoundToInt(TotalSamples));
        GUILayout.Label("Движение: влево " + LeftRatio.ToString("P0") + " / вправо " + RightRatio.ToString("P0"));
        GUILayout.Label("Прыжки: " + JumpRatio.ToString("P0") + " / неподвижность: " + StillRatio.ToString("P0"));
        GUILayout.Space(4f);
        GUILayout.Label("Оценки тактик (Q):");
        GUILayout.Label("Погоня " + chaseValue.ToString("+0.00;-0.00;0.00") + " | Перехват " + interceptValue.ToString("+0.00;-0.00;0.00"));
        GUILayout.Label("Финт " + feintValue.ToString("+0.00;-0.00;0.00") + " | Отступление " + retreatValue.ToString("+0.00;-0.00;0.00"));
        GUILayout.Label("Прицеливание летающего: " + aimValue.ToString("+0.00;-0.00;0.00"));
        GUILayout.Space(4f);
        GUILayout.Label("Обновлений обучения: " + learningUpdates);
        GUILayout.Label("Последняя тактика: " + lastLearnedTactic + " (награда " + lastReward.ToString("+0.00;-0.00;0.00") + ")");
        GUILayout.Space(5f);
        GUILayout.Label("ЧТО ЗАПОМНИЛ БОТ:");
        GUILayout.Label(lastObservedPattern);
        GUILayout.Label("Реакция: " + lastEnemyResponse);
        GUILayout.EndArea();
    }

    public static PlayerBehaviorMemory GetOrCreate(Transform player)
    {
        if (player == null) return null;
        PlayerBehaviorMemory memory = player.GetComponent<PlayerBehaviorMemory>();
        if (memory == null) memory = player.gameObject.AddComponent<PlayerBehaviorMemory>();
        return memory;
    }
}
