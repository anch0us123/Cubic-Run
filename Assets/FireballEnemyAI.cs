using UnityEngine;

/// <summary>
/// Неподвижный воздушный стрелок. Не летает и не меняет позицию:
/// анализирует движение игрока и выбирает точку упреждения для огненного снаряда.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
[RequireComponent(typeof(Collider2D))]
public class FireballEnemyAI : MonoBehaviour
{
    [Header("Обнаружение")]
    [SerializeField, Min(0f)] private float detectionRange = 14f;

    [Header("Стрельба")]
    [SerializeField, Min(0.1f)] private float fireInterval = 1.65f;
    [SerializeField, Min(0.1f)] private float projectileSpeed = 5.2f;
    [SerializeField, Min(0f)] private float damage = 50f;
    [SerializeField, Min(0.1f)] private float projectileLifetime = 5f;
    [SerializeField, Min(0.05f)] private float projectileSize = 0.48f;
    [SerializeField, Range(0f, 1.5f)] private float predictionMultiplier = 1f;
    [SerializeField, Min(0f)] private float maxLeadTime = 1.15f;
    [SerializeField, Min(0f)] private float habitInfluence = 0.35f;

    [Header("Здоровье и внешний вид")]
    [SerializeField, Min(1f)] private float maxHealth = 100f;
    [SerializeField] private float currentHealth = 100f;
    [SerializeField] private Color projectileColor = new Color(1f, 0.22f, 0.025f);
    [SerializeField] private Sprite projectileSprite;
    [SerializeField] private bool facePlayer = true;

    private Transform player;
    private Rigidbody2D playerBody;
    private PlayerBehaviorMemory memory;
    private SpriteRenderer body;
    private Vector3 fixedPosition;
    private float nextShot;
    private bool isDead;
    private string status = "ОЖИДАЕТ ИГРОКА";
    private static GUIStyle labelStyle;

    public float CurrentHealth => currentHealth;
    public float MaxHealth => maxHealth;

    private void Awake()
    {
        body = GetComponent<SpriteRenderer>();
        fixedPosition = transform.position;
        currentHealth = Mathf.Clamp(currentHealth, 0f, maxHealth);
        if (currentHealth <= 0f) currentHealth = maxHealth;
    }

    private void Start()
    {
        FindPlayer();
        nextShot = Time.time + 0.8f;
    }

    private void Update()
    {
        if (isDead) return;

        // Стрелок намеренно остаётся строго на исходной точке в воздухе.
        if (transform.position != fixedPosition) transform.position = fixedPosition;

        if (player == null) FindPlayer();
        if (player == null)
        {
            status = "ОЖИДАЕТ ИГРОКА";
            return;
        }

        Vector2 toPlayer = (Vector2)player.position - (Vector2)fixedPosition;
        float distance = toPlayer.magnitude;
        if (distance > detectionRange)
        {
            status = "ИГРОК ВНЕ ДАЛЬНОСТИ";
            return;
        }

        if (facePlayer && body != null && Mathf.Abs(toPlayer.x) > 0.03f)
            body.flipX = toPlayer.x < 0f;

        if (Time.time >= nextShot)
        {
            Vector2 aimPoint;
            bool usedPrediction = PredictAimPoint(out aimPoint);
            Vector2 direction = (aimPoint - (Vector2)fixedPosition).normalized;
            if (direction.sqrMagnitude < 0.001f) direction = toPlayer.normalized;

            Fire(direction);
            status = usedPrediction ? "УПРЕЖДЕНИЕ: ЦЕЛИТСЯ ВПЕРЁД" : "ВЫСТРЕЛ ПО ТЕКУЩЕЙ ПОЗИЦИИ";
            if (memory != null)
            {
                string pattern = memory.JumpRatio > 0.2f ? "Часто прыгает" :
                    (memory.RightRatio > 0.62f ? "Чаще движется вправо" :
                    (memory.LeftRatio > 0.62f ? "Чаще движется влево" : "Меняет направление"));
                string response = usedPrediction ? "Рассчитывает точку встречи и стреляет с упреждением" : "Стреляет по текущему положению";
                memory.RegisterReaction(pattern, response);
            }
            nextShot = Time.time + fireInterval;
        }
        else
        {
            status = "АНАЛИЗИРУЕТ ТРАЕКТОРИЮ";
        }
    }

    private bool PredictAimPoint(out Vector2 target)
    {
        target = player.position;
        if (playerBody == null) return false;

        Vector2 velocity = playerBody.linearVelocity;
        float distance = Vector2.Distance(fixedPosition, player.position);
        float flightTime = projectileSpeed > 0.05f ? distance / projectileSpeed : 0f;
        flightTime = Mathf.Clamp(flightTime * predictionMultiplier, 0f, maxLeadTime);

        // Фактическая скорость важнее старых привычек. Привычка используется как небольшая поправка,
        // чтобы стрелок продолжал предугадывать направление, даже если игрок на миг замедлился.
        float horizontalHabit = 0f;
        if (memory != null)
            horizontalHabit = Mathf.Clamp(memory.RightRatio - memory.LeftRatio, -1f, 1f);
        float habitVelocity = horizontalHabit * 2.4f;
        float predictedVX = Mathf.Lerp(velocity.x, habitVelocity, habitInfluence);

        target.x += predictedVX * flightTime;
        target.y += velocity.y * flightTime;

        // При частых прыжках немного усиливаем вертикальное упреждение,
        // но не пытаемся стрелять бесконечно высоко или низко.
        if (memory != null && memory.JumpRatio > 0.12f)
            target.y += Mathf.Clamp(velocity.y * flightTime * 0.2f, -0.5f, 0.5f);

        return Mathf.Abs(predictedVX) > 0.25f || Mathf.Abs(velocity.y) > 0.45f ||
               (memory != null && memory.JumpRatio > 0.18f);
    }

    private void FindPlayer()
    {
        GameObject found = GameObject.FindGameObjectWithTag("Player");
        if (found == null)
        {
            PlayerController pc = FindObjectOfType<PlayerController>();
            if (pc != null) found = pc.gameObject;
        }
        if (found == null) return;

        player = found.transform;
        playerBody = found.GetComponent<Rigidbody2D>();
        if (playerBody == null) playerBody = found.GetComponentInParent<Rigidbody2D>();
        memory = PlayerBehaviorMemory.GetOrCreate(player);
    }

    private void Fire(Vector2 direction)
    {
        GameObject orb = new GameObject("Enemy_Fireball");
        orb.transform.position = fixedPosition + (Vector3)(direction.normalized * 0.8f);
        orb.transform.localScale = Vector3.one * projectileSize;
        SpriteRenderer renderer = orb.AddComponent<SpriteRenderer>();
        renderer.sprite = projectileSprite != null ? projectileSprite : CreateSquareSprite();
        renderer.color = projectileColor;
        renderer.sortingOrder = 45;
        CircleCollider2D hitbox = orb.AddComponent<CircleCollider2D>();
        hitbox.isTrigger = true;
        FireballProjectile projectile = orb.AddComponent<FireballProjectile>();
        projectile.Launch(direction.normalized * projectileSpeed, damage, projectileLifetime, memory);
    }

    public void TakeDamage(float amount)
    {
        if (isDead || amount <= 0f) return;
        currentHealth = Mathf.Max(0f, currentHealth - amount);
        if (currentHealth <= 0f)
        {
            isDead = true;
            Destroy(gameObject);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (isDead || !other.CompareTag("Player")) return;
        PlayerController pc = other.GetComponent<PlayerController>();
        if (pc == null) pc = other.GetComponentInParent<PlayerController>();
        if (pc != null) pc.TakeDamage(damage);
    }

    private static Sprite cachedSquare;
    private static Sprite CreateSquareSprite()
    {
        if (cachedSquare == null)
            cachedSquare = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
        return cachedSquare;
    }

    private void OnGUI()
    {
        if (!Application.isPlaying || isDead || Camera.main == null) return;
        Vector3 screen = Camera.main.WorldToScreenPoint(fixedPosition + Vector3.up * 0.95f);
        if (screen.z <= 0f) return;
        if (labelStyle == null)
        {
            labelStyle = new GUIStyle(GUI.skin.box) { fontSize = 10, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            labelStyle.normal.textColor = Color.white;
        }
        GUI.Box(new Rect(screen.x - 95f, Screen.height - screen.y - 25f, 190f, 25f), status, labelStyle);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(Application.isPlaying ? fixedPosition : transform.position, detectionRange);
    }
}

public class FireballProjectile : MonoBehaviour
{
    private Vector2 velocity;
    private float damage;
    private float lifetime;
    private PlayerBehaviorMemory memory;
    private bool evaluated;

    public void Launch(Vector2 initialVelocity, float hitDamage, float lifeSeconds, PlayerBehaviorMemory playerMemory)
    {
        velocity = initialVelocity;
        damage = hitDamage;
        lifetime = lifeSeconds;
        memory = playerMemory;
    }

    private void Update()
    {
        transform.position += (Vector3)(velocity * Time.deltaTime);
        lifetime -= Time.deltaTime;
        if (lifetime <= 0f)
        {
            if (!evaluated && memory != null) memory.Learn("Aim", -0.12f);
            evaluated = true;
            Destroy(gameObject);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        PlayerController pc = other.GetComponent<PlayerController>();
        if (pc == null) pc = other.GetComponentInParent<PlayerController>();
        if (pc != null) pc.TakeDamage(damage);
        if (!evaluated && memory != null) memory.Learn("Aim", 0.8f);
        evaluated = true;
        Destroy(gameObject);
    }
}
