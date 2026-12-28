using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// کنترلر تیر و کمان بازیکن:
/// - فقط بعد از خریدن کمان از فروشگاه (ShopController.HasBow) اجازه شلیک می‌دهد.
/// - با زدن کلید F انیمیشن کشیدن کمان، رها شدن تیر، پرواز تیر به سمت کلاغ روی آنتن
///   و برخورد تیر با کلاغ اجرا می‌شود.
/// </summary>
public class BowShooter : MonoBehaviour
{
    [Header("اسپرایت‌ها")]
    [Tooltip("اسپرایت کمان (Assets/Sprites/Generated/bow.png).")]
    public Sprite bowSprite;

    [Tooltip("اسپرایت تیر (Assets/Sprites/Generated/arrow.png).")]
    public Sprite arrowSprite;

    [Header("تنظیمات تیراندازی")]
    public KeyCode shootKey = KeyCode.F;
    public float drawDuration = 0.25f;
    public float arrowSpeed = 12f;
    public Vector3 bowOffset = new Vector3(0.45f, 0.1f, 0f);
    public float bowScale = 1f;
    public float arrowScale = 1f;

    private bool isShooting;
    private GameObject bowVisual;
    private SpriteRenderer bowRenderer;

    private void Awake()
    {
        EnsureBowVisual();
    }

    private void Update()
    {
        if (PuaseController.isPaused || isShooting) return;

        bool pressedLegacy = Input.GetKeyDown(shootKey);
        bool pressedNewInput = Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame;

        if (pressedLegacy || pressedNewInput)
        {
            TryShootCrow();
        }
    }

    public void TryShootCrow()
    {
        if (isShooting) return;

        if (ShopController.Instance == null || !ShopController.Instance.HasBow)
        {
            Stage1Controller.Instance?.ShowStageMessage("اول کمان را به قیمت ۴۰۰۰ سکه از فروشگاه (منوی Tab) بخر");
            return;
        }

        CrowTarget target = FindNearestAliveCrow();
        if (target == null)
        {
            Stage1Controller.Instance?.ShowStageMessage("کلاغ زنده‌ای برای شکار پیدا نشد");
            return;
        }

        StartCoroutine(DrawAndShootRoutine(target));
    }

    private CrowTarget FindNearestAliveCrow()
    {
        CrowTarget[] crows = FindObjectsByType<CrowTarget>(FindObjectsSortMode.None);
        CrowTarget nearest = null;
        float bestDist = float.MaxValue;

        foreach (CrowTarget crow in crows)
        {
            if (crow == null || crow.IsDead) continue;
            float dist = Vector2.Distance(transform.position, crow.transform.position);
            if (dist < bestDist)
            {
                bestDist = dist;
                nearest = crow;
            }
        }
        return nearest;
    }

    private void EnsureBowVisual()
    {
        if (bowSprite == null && ShopController.Instance != null)
        {
            bowSprite = ShopController.Instance.bowSprite;
        }

        if (bowVisual != null)
        {
            if (bowRenderer != null && bowRenderer.sprite == null)
            {
                bowRenderer.sprite = bowSprite;
            }
            return;
        }

        bowVisual = new GameObject("PlayerBowVisual");
        bowVisual.transform.SetParent(transform, false);
        bowVisual.transform.localPosition = new Vector3(bowOffset.x, bowOffset.y, 0f);
        bowVisual.transform.localScale = Vector3.one * bowScale;

        bowRenderer = bowVisual.AddComponent<SpriteRenderer>();
        bowRenderer.sprite = bowSprite;
        bowRenderer.sortingOrder = 100;
        bowVisual.SetActive(false);
    }

    private IEnumerator DrawAndShootRoutine(CrowTarget target)
    {
        isShooting = true;
        EnsureBowVisual();

        Vector3 startPos = new Vector3(transform.position.x + bowOffset.x, transform.position.y + bowOffset.y, 0f);
        Vector3 dir = (target.transform.position - startPos).normalized;
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;

        bowVisual.SetActive(true);
        bowVisual.transform.localScale = Vector3.one * bowScale;
        bowVisual.transform.localEulerAngles = new Vector3(0f, 0f, angle);

        // انیمیشن کشیدن کمان
        float elapsed = 0f;
        Vector3 pulledOffset = bowOffset - dir * 0.22f;
        while (elapsed < drawDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / drawDuration);
            bowVisual.transform.localPosition = Vector3.Lerp(bowOffset, pulledOffset, t);
            yield return null;
        }

        // رها شدن تیر
        bowVisual.transform.localPosition = bowOffset;
        yield return StartCoroutine(SpawnAndFlyArrow(startPos, target, angle));

        yield return new WaitForSeconds(0.12f);
        bowVisual.SetActive(false);
        isShooting = false;
    }

    private IEnumerator SpawnAndFlyArrow(Vector3 startPos, CrowTarget target, float angle)
    {
        GameObject arrowGo = new GameObject("FlyingArrow");
        arrowGo.transform.position = new Vector3(startPos.x, startPos.y, 0f);
        arrowGo.transform.localScale = Vector3.one * arrowScale;
        arrowGo.transform.localEulerAngles = new Vector3(0f, 0f, angle);

        SpriteRenderer arrowRenderer = arrowGo.AddComponent<SpriteRenderer>();
        arrowRenderer.sprite = arrowSprite != null ? arrowSprite : bowSprite;
        arrowRenderer.sortingOrder = 101;

        while (target != null && !target.IsDead)
        {
            Vector3 targetPos = target.transform.position;
            arrowGo.transform.position = Vector3.MoveTowards(
                arrowGo.transform.position, targetPos, arrowSpeed * Time.deltaTime);

            if (Vector2.Distance(arrowGo.transform.position, targetPos) <= 0.25f)
            {
                target.HitByArrow();
                break;
            }
            yield return null;
        }

        Destroy(arrowGo);
    }
}
