using System;
using UnityEngine;

/// <summary>
/// اطلاعات بازیکن (نام و سن). وقتی برای اولین بار وارد بازی می‌شود از او پرسیده می‌شود
/// و بعد در فایل سیو ذخیره می‌گردد تا دفعات بعد دوباره پرسیده نشود.
/// </summary>
public class PlayerProfile : MonoBehaviour
{
    public static PlayerProfile Instance { get; private set; }

    public string PlayerName { get; private set; } = string.Empty;
    public int PlayerAge { get; private set; }
    public bool HasProfile { get; private set; }

    /// <summary>بعد از ثبت نام/سن یا بازیابی از سیو پخش می‌شود.</summary>
    public event Action OnProfileChanged;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    /// <summary>ثبت پروفایل جدید توسط پاپ‌آپ اولین ورود.</summary>
    public void SetProfile(string playerName, int playerAge)
    {
        PlayerName = (playerName ?? string.Empty).Trim();
        PlayerAge = Mathf.Max(0, playerAge);
        HasProfile = !string.IsNullOrWhiteSpace(PlayerName);

        OnProfileChanged?.Invoke();
    }

    /// <summary>بازیابی پروفایل از فایل سیو (توسط saveControler هنگام Load صدا زده می‌شود).</summary>
    public void RestoreProfile(string playerName, int playerAge, bool hasProfile)
    {
        PlayerName = playerName ?? string.Empty;
        PlayerAge = Mathf.Max(0, playerAge);
        HasProfile = hasProfile && !string.IsNullOrWhiteSpace(PlayerName);

        OnProfileChanged?.Invoke();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }
}