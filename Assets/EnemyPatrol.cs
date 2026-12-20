using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Наземный противник с устойчивой конечной машиной состояний.
/// Не использует случайный выбор: сначала обнаруживает игрока, затем
/// преследует с упреждением, а на прыжок отвечает связкой «шаг назад -> засада».
/// </summary>
public class EnemyPatrol : MonoBehaviour
{
    [Header("Патруль")]
    [SerializeField] private Transform pointA;
    [SerializeField] private Transform pointB;
    [SerializeField] private float speed = 2.2f;
    [SerializeField] private float chaseSpeed = 3.2f;
    [SerializeField] private float detectionRange = 5.5f;

    [Header("Тактика против прыжков")]
    [SerializeField] private float dodgeDistance = 1.25f;
    [SerializeField] private float dodgeDuration = 0.48f;
    [SerializeField] private float interceptDuration = 1.35f;
    [SerializeField] private float tacticCooldown = 1.1f;
    [SerializeField] private float jumpReactDistance = 3.6f;
    [SerializeField] private float landingLead = 0.12f;

    [Header("Анализ поведения")]
    [SerializeField] private float stationaryTimeToReact = 1.35f;
    [SerializeField] private float predictionTime = 0.32f;
    [SerializeField] private float pressureDistance = 0.9f;

    private enum Mode { Patrol, Chase, Backstep, Ambush, Pressure, Return }
    private Mode mode = Mode.Patrol;

    private Transform player;
    private Rigidbody2D playerBody;
    private PlayerBehaviorMemory memory;
    private SpriteRenderer spriteRenderer;

    private float minX, maxX, homeY, difficulty = 1f;
    private float patrolTargetX;
    private float modeEndTime;
    private float nextJumpReactionTime;
    private float stationaryTimer;
    private float previousPlayerX;
    private float playerBaseY;
    private float backstepTargetX;
    private float ambushTargetX;
    private float distanceAtBackstepStart;
    private bool jumpHandled;
    private bool hasSeenPlayer;

    private string visibleTactic = "ПАТРУЛЬ";
    private string thought = "Патрулирует территорию";
    private static GUIStyle labelStyle;

    public string CurrentTactic => visibleTactic;

    // Этот метод вызывается Level2Builder. Сигнатура сохранена для совместимости.
    public void ConfigurePatrol(Transform a, Transform b, float patrolSpeed, float detectRange)
    {
        pointA = a;
        pointB = b;
        speed = patrolSpeed;
        detectionRange = detectRange;
    }

    private void Start()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        homeY = transform.position.y;
        if (pointA != null && pointB != null)
        {
            minX = Mathf.Min(pointA.position.x, pointB.position.x);
            maxX = Mathf.Max(pointA.position.x, pointB.position.x);
            patrolTargetX = pointB.position.x;
        }
        else
        {
            // Запасной диапазон нужен для врагов, у которых маркеры не назначены.
            minX = transform.position.x - 3.5f;
            maxX = transform.position.x + 3.5f;
            patrolTargetX = maxX;
        }

        if (SceneManager.GetActiveScene().name == "level3") difficulty = 1.12f;
        FindPlayer();
    }

    private void FindPlayer()
    {
        GameObject found = GameObject.FindGameObjectWithTag("Player");
        if (found == null)
        {
            PlayerController controller = FindObjectOfType<PlayerController>();
            if (controller != null) found = controller.gameObject;
        }
        if (found == null) return;

        player = found.transform;
        playerBody = found.GetComponent<Rigidbody2D>();
        if (playerBody == null) playerBody = found.GetComponentInParent<Rigidbody2D>();
        memory = PlayerBehaviorMemory.GetOrCreate(player);
        previousPlayerX = player.position.x;
        playerBaseY = player.position.y;
    }

    private void Update()
    {
        if (player == null) FindPlayer();
        if (player == null) { RunPatrol(); return; }

        float horizontalDistance = Mathf.Abs(player.position.x - transform.position.x);
        float verticalDistance = Mathf.Abs(player.position.y - homeY);
        bool detected = horizontalDistance <= detectionRange * difficulty && verticalDistance <= 5.0f;

        UpdatePlayerGroundReference();
        UpdateStationaryTimer();
        UpdateJumpCycle();

        if (!detected)
        {
            if (mode != Mode.Patrol && mode != Mode.Return)
            {
                SetMode(Mode.Return, "ВОЗВРАЩАЕТСЯ К ПАТРУЛЮ", 0f);
                thought = "Игрок вышел из радиуса обнаружения";
            }
            RunCurrentMode();
            return;
        }

        hasSeenPlayer = true;
        if (mode == Mode.Patrol || mode == Mode.Return)
        {
            SetMode(Mode.Chase, "ПОГОНЯ", 0f);
            thought = "Обнаружил игрока — преследует";
            if (memory != null) memory.RegisterReaction("Игрок вошёл в радиус", "Начинает преследование");
        }

        // Один прыжок вызывает ровно одну тактическую связку. Пока игрок не приземлился,
        // повторно запускать финт запрещено.
        if (IsPlayerAirborne() && !jumpHandled && horizontalDistance <= jumpReactDistance &&
            Time.time >= nextJumpReactionTime && mode != Mode.Backstep && mode != Mode.Ambush)
        {
            BeginJumpCounter();
        }

        // Если игрок долго стоит, бот не мечется: один раз подходит на заданную дистанцию.
        if (mode == Mode.Chase && stationaryTimer >= stationaryTimeToReact)
        {
            SetMode(Mode.Pressure, "ДАВЛЕНИЕ", 1.15f);
            thought = "Игрок стоит — сокращает дистанцию и блокирует проход";
            if (memory != null) memory.RegisterReaction("Игрок долго стоит", "Подходит и удерживает дистанцию");
            stationaryTimer = 0f;
        }

        RunCurrentMode();
    }

    private void UpdatePlayerGroundReference()
    {
        if (playerBody == null) return;
        // Когда игрок стабилен по вертикали, обновляем высоту пола/платформы.
        if (Mathf.Abs(playerBody.linearVelocity.y) < 0.12f &&
            Mathf.Abs(player.position.y - playerBaseY) < 0.65f)
            playerBaseY = Mathf.Lerp(playerBaseY, player.position.y, 0.12f);
    }

    private void UpdateStationaryTimer()
    {
        float dx = Mathf.Abs(player.position.x - previousPlayerX);
        if (dx < 0.018f) stationaryTimer += Time.deltaTime;
        else stationaryTimer = 0f;
        previousPlayerX = player.position.x;
    }

    private void UpdateJumpCycle()
    {
        if (!IsPlayerAirborne()) jumpHandled = false;
    }

    private bool IsPlayerAirborne()
    {
        if (playerBody != null)
            return player.position.y > playerBaseY + 0.42f && Mathf.Abs(playerBody.linearVelocity.y) > 0.45f;
        return player.position.y > playerBaseY + 0.55f;
    }

    private void BeginJumpCounter()
    {
        jumpHandled = true;
        nextJumpReactionTime = Time.time + tacticCooldown;

        float playerSide = Mathf.Sign(player.position.x - transform.position.x);
        if (Mathf.Approximately(playerSide, 0f)) playerSide = spriteRenderer != null && spriteRenderer.flipX ? -1f : 1f;
        float retreatSide = -playerSide;
        backstepTargetX = Mathf.Clamp(transform.position.x + retreatSide * dodgeDistance, minX, maxX);
        ambushTargetX = PredictLandingX();
        distanceAtBackstepStart = Mathf.Abs(player.position.x - transform.position.x);

        SetMode(Mode.Backstep, "ФИНТ: ШАГ НАЗАД", dodgeDuration);
        thought = "Заметил прыжок — уходит с прямой траектории";
        if (memory != null) memory.RegisterReaction("Игрок перепрыгивает", "Отходит назад и занимает точку приземления");
    }

    private float PredictLandingX()
    {
        float vx = playerBody != null ? playerBody.linearVelocity.x : 0f;
        float vy = playerBody != null ? playerBody.linearVelocity.y : 0f;
        float gravity = Mathf.Abs(Physics2D.gravity.y * (playerBody != null ? playerBody.gravityScale : 1f));
        float height = Mathf.Max(0f, player.position.y - playerBaseY);
        float timeToGround = 0.35f;
        if (gravity > 0.01f)
        {
            float discriminant = vy * vy + 2f * gravity * height;
            timeToGround = (vy + Mathf.Sqrt(discriminant)) / gravity;
        }
        timeToGround = Mathf.Clamp(timeToGround + landingLead, 0.12f, 0.85f);

        // Смешиваем текущую скорость и накопленную привычку движения.
        float habitBias = 0f;
        if (memory != null)
            habitBias = Mathf.Clamp(memory.RightRatio - memory.LeftRatio, -1f, 1f) * 0.45f;
        float predicted = player.position.x + vx * timeToGround + habitBias;
        return Mathf.Clamp(predicted, minX, maxX);
    }

    private void RunCurrentMode()
    {
        switch (mode)
        {
            case Mode.Patrol:
                MoveTo(patrolTargetX, speed * difficulty);
                if (Mathf.Abs(transform.position.x - patrolTargetX) < 0.09f)
                    patrolTargetX = Mathf.Abs(patrolTargetX - minX) < 0.1f ? maxX : minX;
                break;

            case Mode.Chase:
                RunPredictiveChase();
                break;

            case Mode.Backstep:
                MoveTo(backstepTargetX, chaseSpeed * 0.92f * difficulty);
                if (Time.time >= modeEndTime || Mathf.Abs(transform.position.x - backstepTargetX) < 0.1f)
                {
                    ambushTargetX = PredictLandingX();
                    SetMode(Mode.Ambush, "ПЕРЕХВАТ: ЖДЁТ ПРИЗЕМЛЕНИЯ", interceptDuration);
                    thought = "Предсказал точку приземления — занимает позицию";
                    if (memory != null)
                    {
                        float gainedDistance = Mathf.Abs(player.position.x - transform.position.x) - distanceAtBackstepStart;
                        memory.Learn("Feint", gainedDistance > 0.15f ? 0.75f : 0.25f);
                    }
                }
                break;

            case Mode.Ambush:
                // Пересчитываем цель, пока игрок ещё в воздухе, но не меняем сам режим.
                if (IsPlayerAirborne()) ambushTargetX = PredictLandingX();
                MoveTo(ambushTargetX, chaseSpeed * 1.08f * difficulty);
                bool reachedAmbush = Mathf.Abs(transform.position.x - ambushTargetX) < 0.18f;
                bool playerLanded = !IsPlayerAirborne();
                if (playerLanded || Time.time >= modeEndTime)
                {
                    if (memory != null) memory.Learn("Intercept", reachedAmbush ? 0.8f : 0.2f);
                    SetMode(Mode.Chase, "ПОГОНЯ", 0f);
                    thought = reachedAmbush ? "Занял расчётную точку — снова преследует" : "Игрок приземлился — продолжает погоню";
                }
                break;

            case Mode.Pressure:
                float side = Mathf.Sign(player.position.x - transform.position.x);
                if (Mathf.Approximately(side, 0f)) side = 1f;
                float pressureX = player.position.x - side * pressureDistance;
                MoveTo(pressureX, chaseSpeed * 0.8f * difficulty);
                if (Time.time >= modeEndTime)
                {
                    if (memory != null) memory.Learn("Retreat", 0.35f);
                    SetMode(Mode.Chase, "ПОГОНЯ", 0f);
                    thought = "Игрок снова движется — возобновляет преследование";
                }
                break;

            case Mode.Return:
                float returnX = Mathf.Clamp(transform.position.x, minX, maxX);
                if (Mathf.Abs(transform.position.x - returnX) < 0.06f)
                    returnX = Mathf.Abs(transform.position.x - minX) < Mathf.Abs(transform.position.x - maxX) ? minX : maxX;
                MoveTo(returnX, speed * 1.25f * difficulty);
                if (Mathf.Abs(transform.position.x - returnX) < 0.1f)
                {
                    patrolTargetX = Mathf.Abs(returnX - minX) < 0.1f ? maxX : minX;
                    SetMode(Mode.Patrol, "ПАТРУЛЬ", 0f);
                    thought = "Вернулся на маршрут";
                }
                break;
        }
    }

    private void RunPredictiveChase()
    {
        float vx = playerBody != null ? playerBody.linearVelocity.x : 0f;
        float habitBias = 0f;
        if (memory != null)
            habitBias = Mathf.Clamp(memory.RightRatio - memory.LeftRatio, -1f, 1f) * 0.3f;

        // Небольшое упреждение: бот целится не в прошлую позицию, а туда, куда движется игрок.
        float targetX = player.position.x + Mathf.Clamp(vx, -8f, 8f) * predictionTime + habitBias;
        MoveTo(targetX, chaseSpeed * difficulty);
    }

    private void MoveTo(float targetX, float moveSpeed)
    {
        Vector3 position = transform.position;
        float oldX = position.x;
        float clampedTarget = Mathf.Clamp(targetX, minX, maxX);
        position.x = Mathf.MoveTowards(position.x, clampedTarget, moveSpeed * Time.deltaTime);
        position.y = homeY;
        transform.position = position;

        if (spriteRenderer != null && Mathf.Abs(position.x - oldX) > 0.001f)
            spriteRenderer.flipX = position.x < oldX;
    }

    private void RunPatrol()
    {
        if (mode == Mode.Patrol) RunCurrentMode();
    }

    private void SetMode(Mode newMode, string label, float duration)
    {
        mode = newMode;
        visibleTactic = label;
        modeEndTime = duration > 0f ? Time.time + duration : 0f;
    }

    private void OnGUI()
    {
        if (!Application.isPlaying || Camera.main == null || mode == Mode.Patrol || mode == Mode.Return) return;
        Vector3 screen = Camera.main.WorldToScreenPoint(transform.position + Vector3.up * 0.95f);
        if (screen.z <= 0f) return;
        if (labelStyle == null)
        {
            labelStyle = new GUIStyle(GUI.skin.box)
            {
                fontSize = 10,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true
            };
            labelStyle.normal.textColor = Color.white;
        }
        GUI.Box(new Rect(screen.x - 115f, Screen.height - screen.y - 42f, 230f, 40f),
            visibleTactic + "\n" + thought, labelStyle);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionRange);
        if (pointA != null && pointB != null)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(pointA.position, pointB.position);
        }
    }
}
