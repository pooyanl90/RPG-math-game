using System.Collections;
using UnityEngine;

/// <summary>
/// کلاغ زنده روی آنتن:
/// - در حالت زنده بین اسپرایت کلاغ ایستاده و در حال پرواز/حرکت انیمیشن دارد.
/// - پس از برخورد تیر، به اسپرایت کلاغ مرده تبدیل می‌شود، با انیمیشن به سمت زمین می‌افتد
///   و پس از رسیدن به زمین به آیتم قابل برداشت تبدیل می‌شود تا بازیکن آن را در کوله‌پشتی بردارد.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class CrowTarget : MonoBehaviour
{
    [Header("اسپرایت‌های کلاغ")]
    [Tooltip("اسپرایت کلاغ زنده (Assets/Sprites/Generated/crow_alive.png).")]
    public Sprite crowAliveSprite;

    [Tooltip("اسپرایت کلاغ در حال پرواز/حرکت (Assets/Sprites/Generated/crow_flying.png). فقط وقتی از این فیلد استفاده می‌شود که crowFlyFrames خالی باشد.")]
    public Sprite crowFlyingSprite;

    [Tooltip("فریم‌های انیمیشن پرواز کلاغ، به ترتیب چرخه بال‌زدن از بالا به پایین (ورژن ۶۴×۶۴ بدون پس‌زمینه). اگر تخصیص داده شود، کلاغ با این فریم‌ها بال می‌زند و crowFlyingSprite نادیده گرفته می‌شود.")]
    public Sprite[] crowFlyFrames;

    [Tooltip("مدت نمایش هر فریم پرواز (ثانیه). برای یک بال‌زدن نرم‌تر، مقدار کمتر یعنی فریم‌های سریع‌تر.")]
    public float flyFrameDuration = 0.08f;

    [Tooltip("اسپرایت کلاغ مرده (Assets/Sprites/Generated/crow_dead.png).")]
    public Sprite crowDeadSprite;

    [Header("تنظیمات انیمیشن")]
    public float flapInterval = 0.35f;
    public float bobAmplitude = 0.12f;
    public float bobSpeed = 2.4f;

    [Header("حرکت کلاغ در صحنه")]
    [Tooltip("اگر فعال باشد، کلاغ زنده به‌طور نرم در اطراف نقطهٔ اولیه‌اش پرواز می‌کند. اگر غیرفعال باشد، همان حرکت بالا-پایین (bob) را دارد.")]
    public bool patrols = true;

    [Tooltip("حداکثر مسافتی که کلاغ به چپ و راست از نقطهٔ اولیه‌اش فاصله می‌گیرد (واحد بازی). قابل تغییر.")]
    public float patrolRangeX = 1.5f;

    [Tooltip("حداکثر مسافتی که کلاغ به بالا و پایین از نقطهٔ اولیه‌اش فاصله می‌گیرد (واحد بازی). قابل تغییر.")]
    public float patrolRangeY = 0.7f;

    [Tooltip("سرعت پرواز؛ هرچه بزرگ‌تر باشد، کلاغ سریع‌تر در محیط می‌چرخد.")]
    public float patrolSpeed = 1f;

    [Tooltip("اگر فعال باشد، وقتی کلاغ به سمت چپ حرکت می‌کند اسپرایت خودکار برعکس (flip) می‌شود.")]
    public bool faceMovementDirection = true;

    [Header("تنظیمات افتادن روی زمین")]
    public float groundY = -0.2f;
    public float fallDuration = 0.65f;

    public bool IsDead { get; private set; }
    public bool IsOnGround { get; private set; }

    private SpriteRenderer spriteRenderer;
    private Collider2D pickupCollider;
    private Item pickupItem;
    private Vector3 initialPosition;
    private float flapTimer;
    private bool showingFlyFrame;
    private int flyFrameIndex;
    private float flyFrameTimer;
    private float patrolPhase; // فاز تصادفی اولیه تا کلاغ‌های مختلف با هم هماهنگ نباشند

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        pickupCollider = GetComponent<Collider2D>();
        pickupItem = GetComponent<Item>();
        initialPosition = transform.position;

        if (pickupCollider != null) pickupCollider.enabled = false;
        flyFrameIndex = 0;
        flyFrameTimer = 0f;
        patrolPhase = Random.Range(0f, Mathf.PI * 2f);
        if (spriteRenderer != null) spriteRenderer.flipX = false;

        if (crowFlyFrames != null && crowFlyFrames.Length > 0 && crowFlyFrames[0] != null)
        {
            spriteRenderer.sprite = crowFlyFrames[0];
        }
        else if (crowAliveSprite != null) spriteRenderer.sprite = crowAliveSprite;
    }

    private void Update()
    {
        if (IsDead) return;

        // حرکت کلاغ در صحنه (اگر فعال باشد، در اطراف نقطهٔ اولیه‌اش می‌چرخد)
        if (patrols)
        {
            float t = Time.time * Mathf.Max(0.01f, patrolSpeed);
            float x = Mathf.Sin(t * 0.9f + patrolPhase) * patrolRangeX;
            float y = Mathf.Sin(t * 1.35f + patrolPhase * 1.7f) * patrolRangeY;
            float bob = Mathf.Sin(Time.time * bobSpeed) * bobAmplitude;
            transform.position = initialPosition + new Vector3(x, y + bob, 0f);

            if (faceMovementDirection)
            {
                float velocityX = Mathf.Cos(t * 0.9f + patrolPhase) * patrolRangeX;
                spriteRenderer.flipX = velocityX < -0.001f;
            }
        }
        else
        {
            float yOffset = Mathf.Sin(Time.time * bobSpeed) * bobAmplitude;
            transform.position = initialPosition + new Vector3(0f, yOffset, 0f);
        }

        if (crowFlyFrames != null && crowFlyFrames.Length > 0)
        {
            // انیمیشن کامل بال‌زدن کلاغ: فریم‌ها را به‌ترتیب چرخه (۱ تا ۸) پشت‌سرهم تکرار می‌کنیم.
            flyFrameTimer += Time.deltaTime;
            float perFrame = flyFrameDuration > 0f ? flyFrameDuration : 0.08f;
            if (flyFrameTimer >= perFrame)
            {
                flyFrameTimer = 0f;
                flyFrameIndex = (flyFrameIndex + 1) % crowFlyFrames.Length;
                Sprite frame = crowFlyFrames[flyFrameIndex];
                if (frame != null) spriteRenderer.sprite = frame;
            }
        }
        else if (crowAliveSprite != null && crowFlyingSprite != null)
        {
            flapTimer += Time.deltaTime;
            if (flapTimer >= flapInterval)
            {
                flapTimer = 0f;
                showingFlyFrame = !showingFlyFrame;
                spriteRenderer.sprite = showingFlyFrame ? crowFlyingSprite : crowAliveSprite;
            }
        }
    }

    /// <summary>وقتی تیر به کلاغ می‌خورد صدا زده می‌شود.</summary>
    public void HitByArrow()
    {
        if (IsDead) return;
        IsDead = true;

        if (crowDeadSprite != null)
        {
            spriteRenderer.sprite = crowDeadSprite;
        }

        StartCoroutine(FallToGroundRoutine());
    }

    private IEnumerator FallToGroundRoutine()
    {
        Vector3 startPos = transform.position;
        Vector3 landPos = new Vector3(startPos.x, groundY, startPos.z);

        float elapsed = 0f;
        while (elapsed < fallDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / fallDuration);
            float eased = t * t; // شتاب جاذبه هنگام افتادن
            transform.position = Vector3.Lerp(startPos, landPos, eased);
            transform.localEulerAngles = new Vector3(0f, 0f, Mathf.Lerp(0f, 180f, eased));
            yield return null;
        }

        transform.position = landPos;
        transform.localEulerAngles = Vector3.zero;
        IsOnGround = true;

        // حالا کلاغ مرده قابل برداشت است و وارد کوله‌پشتی می‌شود
        if (!CompareTag("Item"))
        {
            gameObject.tag = "Item";
        }
        if (pickupCollider != null)
        {
            pickupCollider.enabled = true;
            pickupCollider.isTrigger = true;
        }

        BounceEffect bounce = GetComponent<BounceEffect>();
        if (bounce != null) bounce.StartBounce();

        Stage1Controller.Instance?.ShowStageMessage("کلاغ شکار شد! برو نزدیکش و آن را بردار");
    }

    public void ResetCrow()
    {
        StopAllCoroutines();
        IsDead = false;
        IsOnGround = false;
        transform.position = initialPosition;
        transform.localEulerAngles = Vector3.zero;
        if (spriteRenderer != null) spriteRenderer.flipX = false;

        flyFrameIndex = 0;
        flyFrameTimer = 0f;
        patrolPhase = Random.Range(0f, Mathf.PI * 2f);

        if (crowFlyFrames != null && crowFlyFrames.Length > 0 && crowFlyFrames[0] != null)
        {
            spriteRenderer.sprite = crowFlyFrames[0];
        }
        else if (crowAliveSprite != null) spriteRenderer.sprite = crowAliveSprite;
        if (pickupCollider != null) pickupCollider.enabled = false;
        gameObject.SetActive(true);
    }
}
