using System;
using UnityEngine;

/// <summary>
/// کیف پول سکه‌ی بازیکن. مقدار سکه با ایونت‌ها به UI گزارش می‌شود
/// و از طریق saveControler در فایل سیو ذخیره/بازیابی می‌گردد.
/// </summary>
public class CoinWallet : MonoBehaviour
{
    public static CoinWallet Instance { get; private set; }

    [Tooltip("سکه‌ی شروع بازیکن در بازی جدید")]
    public int startingCoins = 0;

    public int Coins { get; private set; }

    /// <summary>موجودی جدید سکه (بعد از هر تغییر و بعد از Load).</summary>
    public event Action<int> OnCoinsChanged;

    /// <summary>مقدار سکه‌ی اضافه‌شده (فقط هنگام جایزه/دریافت، نه هنگام Load).</summary>
    public event Action<int> OnCoinsAdded;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        Coins = Mathf.Max(0, startingCoins);
    }

    private void Start()
    {
        // اعضای شنونده (مثل CoinUi) ممکن است قبل از Awake این کامپوننت ساخته شده باشند؛
        // پس موجودی اولیه را یک بار در Start هم اعلام می‌کنیم.
        OnCoinsChanged?.Invoke(Coins);
    }

    public void AddCoins(int amount)
    {
        if (amount <= 0) return;

        Coins += amount;
        OnCoinsAdded?.Invoke(amount);
        OnCoinsChanged?.Invoke(Coins);
    }

    /// <summary>فقط برای بازیابی از فایل سیو؛ ایونت اضافه‌شدن سکه تولید نمی‌کند.</summary>
    public void SetCoins(int amount)
    {
        Coins = Mathf.Max(0, amount);
        OnCoinsChanged?.Invoke(Coins);
    }

    public bool TrySpendCoins(int amount)
    {
        if (amount <= 0 || Coins < amount) return false;

        Coins -= amount;
        OnCoinsChanged?.Invoke(Coins);
        return true;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }
}