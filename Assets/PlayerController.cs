using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

public class PlayerController : MonoBehaviour
{
    [Header("Настройки движения")]
    [SerializeField] private float moveSpeed = 8f;
    [SerializeField] private float jumpForce = 8f;
    [SerializeField] private int extraJumpsValue = 1;

    [Header("Здоровье игрока")]
    [SerializeField, Min(1f)] private float maxHealth = 100f;
    [SerializeField] private float currentHealth = 100f;

    [Header("Проверка земли")]
    [SerializeField] private Transform groundCheck;
    [SerializeField] private float checkRadius = 0.2f;
    [SerializeField] private LayerMask groundLayer;

    [Header("Граница пропасти")]
    [SerializeField] private float fallThreshold = -10f;

    [Header("Интерфейс (UI)")]
    [SerializeField] private TextMeshProUGUI coinText;

    [Header("Текст здоровья")]
    [SerializeField] private Vector2 healthTextPosition = new Vector2(22f, 22f);
    [SerializeField] private int healthTextFontSize = 24;
    [SerializeField] private Color healthTextColor = Color.white;

    [Header("Полоска здоровья")]
    [SerializeField] private Vector2 healthBarSize = new Vector2(200f, 20f);
    [SerializeField] private float healthBarOffsetX = 90f; // отступ вправо от текста HP
    [SerializeField] private Color healthBarBackColor = new Color(0f, 0f, 0f, 0.6f);
    [SerializeField] private Color healthBarFillColor = Color.green;
    [SerializeField] private Color healthBarLowColor = Color.red;

    [Header("Звуковые эффекты")]
    [SerializeField] private AudioClip jumpSound;
    [SerializeField] private AudioClip coinSound;
    [SerializeField] private AudioClip deathSound;

    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;
    private AudioSource audioSource;
    private float horizontalInput;
    private bool isGrounded;
    private int extraJumps;
    private int coinsCollected = 0;
    private Vector3 startPosition;
    private float nextDamageAllowedTime;
    private const float DamageInvulnerabilitySeconds = 0.6f;

    private void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        audioSource = GetComponent<AudioSource>();
        startPosition = transform.position;
        maxHealth = 100f;
        currentHealth = Mathf.Clamp(currentHealth, 1f, maxHealth);

        if (coinText == null)
        {
            coinText = FindFirstObjectByType<TextMeshProUGUI>();
        }

        UpdateCoinUI();
    }

    private void Update()
    {
        if (Keyboard.current == null) return;

        horizontalInput = 0f;
        if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) horizontalInput -= 1f;
        if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) horizontalInput += 1f;

        if (horizontalInput > 0) spriteRenderer.flipX = false;
        else if (horizontalInput < 0) spriteRenderer.flipX = true;

        bool groundHit = groundCheck != null && Physics2D.OverlapCircle(groundCheck.position, checkRadius, groundLayer);
        isGrounded = groundHit && rb.linearVelocity.y <= 0.1f;

        if (isGrounded)
        {
            extraJumps = extraJumpsValue;
        }

        if (Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            if (isGrounded)
            {
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
                PlaySound(jumpSound);
                isGrounded = false;
            }
            else if (extraJumps > 0)
            {
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
                PlaySound(jumpSound);
                extraJumps--;
            }
        }

        if (transform.position.y < fallThreshold)
        {
            Respawn();
        }
    }

    private void FixedUpdate()
    {
        rb.linearVelocity = new Vector2(horizontalInput * moveSpeed, rb.linearVelocity.y);
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Hazard"))
        {
            Respawn();
        }

        if (collision.CompareTag("Coin"))
        {
            coinsCollected++;
            UpdateCoinUI();
            PlaySound(coinSound);
            Destroy(collision.gameObject);
        }
    }

    public float CurrentHealth => currentHealth;
    public float MaxHealth => maxHealth;

    public void TakeDamage(float amount)
    {
        if (amount <= 0f || currentHealth <= 0f || Time.time < nextDamageAllowedTime)
            return;

        nextDamageAllowedTime = Time.time + DamageInvulnerabilitySeconds;
        currentHealth = Mathf.Max(0f, currentHealth - amount);

        if (currentHealth <= 0f)
        {
            Respawn();
            nextDamageAllowedTime = Time.time + 1f;
        }
    }

    private void OnGUI()
    {
        string sceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        if (sceneName != "level2" && sceneName != "level3")
            return;

        // === Текст HP ===
        GUIStyle healthTextStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = healthTextFontSize,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleLeft
        };
        healthTextStyle.normal.textColor = healthTextColor;

        GUI.Label(
            new Rect(healthTextPosition.x, healthTextPosition.y, 180f, 40f),
            Mathf.CeilToInt(currentHealth) + " HP",
            healthTextStyle
        );

        // === Полоска здоровья СПРАВА от текста HP ===
        float healthPercent = Mathf.Clamp01(currentHealth / maxHealth);

        // Вертикально выравниваем по центру строки текста
        float barY = healthTextPosition.y + (40f - healthBarSize.y) * 0.5f;

        Rect backRect = new Rect(
            healthTextPosition.x + healthBarOffsetX,
            barY,
            healthBarSize.x,
            healthBarSize.y
        );

        Texture2D backTex = Texture2D.whiteTexture;
        Color oldColor = GUI.color;

        // Фон полоски
        GUI.color = healthBarBackColor;
        GUI.DrawTexture(backRect, backTex);

        // Заполнение
        Color fillColor = Color.Lerp(healthBarLowColor, healthBarFillColor, healthPercent);
        Rect fillRect = new Rect(backRect.x, backRect.y, backRect.width * healthPercent, backRect.height);
        GUI.color = fillColor;
        GUI.DrawTexture(fillRect, backTex);

        GUI.color = oldColor;
    }

    public void Respawn()
    {
        currentHealth = maxHealth;
        PlaySound(deathSound);
        transform.SetParent(null);
        transform.position = startPosition;
        if (rb != null) rb.linearVelocity = Vector2.zero;
        extraJumps = extraJumpsValue;
    }

    private void PlaySound(AudioClip clip)
    {
        if (clip != null && audioSource != null)
        {
            audioSource.PlayOneShot(clip);
        }
    }

    private void UpdateCoinUI()
    {
        if (coinText != null)
        {
            coinText.text = "Монеты: " + coinsCollected;
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (groundCheck != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(groundCheck.position, checkRadius);
        }
    }
}