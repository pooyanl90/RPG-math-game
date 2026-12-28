using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

public class saveControler : MonoBehaviour
{
    private string saveLocation;
    private inventoryControler inventoryControler;
    private HotbarController hotbarController;
    private QuestController questController;
    private CoinWallet coinWallet;
    private PlayerProfile playerProfile;
    private PlayerProfilePopup playerProfilePopup;
    private Stage1Controller stage1Controller;
    private Chest[] chests;

    void Start()
    {
        InitialiseComponents();
        LoadGame();
    }

    private void InitialiseComponents()
    {
        saveLocation = Path.Combine(Application.persistentDataPath, "saveData.json");
        inventoryControler = FindFirstObjectByType<inventoryControler>();
        hotbarController = FindFirstObjectByType<HotbarController>();
        questController = FindFirstObjectByType<QuestController>();
        coinWallet = FindFirstObjectByType<CoinWallet>();
        playerProfile = FindFirstObjectByType<PlayerProfile>();
        playerProfilePopup = FindFirstObjectByType<PlayerProfilePopup>();
        stage1Controller = FindFirstObjectByType<Stage1Controller>();
        chests = FindObjectsByType<Chest>(FindObjectsSortMode.None);
    }

    public void SaveGame()
    {
        if (inventoryControler == null || hotbarController == null)
        {
            InitialiseComponents();
        }

        saveData saveData = new saveData
        {
            playerPossition = GameObject.FindGameObjectsWithTag("Player")[0].transform.position,
            inventorySaveData = inventoryControler.GetInventoryItems(),
            hotBarSaveData = hotbarController.GetHotbarItems(),
            chestSaveData = GetChestsState(),
            playerCoins = coinWallet != null ? coinWallet.Coins : 0,
            questSaveData = questController != null
                ? questController.GetQuestSaveData()
                : new List<questSaveData>(),
            playerName = playerProfile != null ? playerProfile.PlayerName : string.Empty,
            playerAge = playerProfile != null ? playerProfile.PlayerAge : 0,
            hasPlayerProfile = playerProfile != null && playerProfile.HasProfile,
            stage1CrowProblemSolved = stage1Controller != null && stage1Controller.CrowProblemSolved,
            stage1CrowHintsUsed = stage1Controller != null ? stage1Controller.CrowHintsUsed : 0,
            stage1CrowRewardGranted = stage1Controller != null && stage1Controller.CrowRewardGranted,
            stage1BarrelProblemSolved = stage1Controller != null && stage1Controller.BarrelProblemSolved,
            stage1BarrelHintsUsed = stage1Controller != null ? stage1Controller.BarrelHintsUsed : 0,
            stage1BarrelRewardGranted = stage1Controller != null && stage1Controller.BarrelRewardGranted,
            stage1VolumeProblemSolved = stage1Controller != null && stage1Controller.CrowVolumeProblemSolved,
            stage1VolumeHintsUsed = stage1Controller != null ? stage1Controller.CrowVolumeHintsUsed : 0,
            stage1VolumeRewardGranted = stage1Controller != null && stage1Controller.CrowVolumeRewardGranted,
<<<<<<< HEAD
            stage1Completed = stage1Controller != null && stage1Controller.StageCompleted
=======
            stage1Completed = stage1Controller != null && stage1Controller.StageCompleted,
            playerHasBow = ShopController.Instance != null && ShopController.Instance.HasBow
>>>>>>> 70a996c (Add pixel-art sprites, shop tab (4000-coin bow), bow shooting, and crow hunting animations)
        };
        File.WriteAllText(saveLocation, JsonUtility.ToJson(saveData));
    }

    /// <summary>
    /// شروع دوباره بازی از اول (دکمه «شروع دوباره» در صفحه تنظیمات):
    /// ۱) فایل سیو (saveData.json) را حذف می‌کند — یعنی نام/سن، سکه، پیشرفت کوئست،
    ///    اینونتوری، هات‌بار، وضعیت صندوق‌ها و موقعیت بازیکن همه پاک می‌شوند.
    /// ۲) صحنه را از اول لود می‌کند تا حالت داخل حافظه هم کامل ریست شود.
    /// بعد از لود مجدد، LoadGame چون فایلی پیدا نمی‌کند مثل بازی جدید رفتار می‌کند
    /// و پاپ‌آپ نام و سن دوباره از بازیکن پرسیده می‌شود.
    /// </summary>
    public void RestartGame()
    {
        if (string.IsNullOrEmpty(saveLocation))
        {
            InitialiseComponents();
        }

        if (File.Exists(saveLocation))
        {
            File.Delete(saveLocation);
        }

        // اگر دکمه از داخل منوی باز (Pause) زده شده، قبل از لود مجدد Pause را بردار
        // تا بعد از شروع بازی جدید، کنترل منو و بازیکن در حالت درست باشند.
        // (پاپ‌آپ اولین ورود خودش دوباره Pause را فعال می‌کند.)
        PuaseController.SetPuase(false);

        Debug.Log("RestartGame: save file deleted, reloading scene from the beginning.");
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private List<chestSaveData> GetChestsState()
    {
        List<chestSaveData> chestStates = new List<chestSaveData>();
        foreach (Chest chest in chests)
        {
            chestSaveData chestSaveData = new chestSaveData
            {
                chestId = chest.ChestId,
                isOpened = chest.IsOpened
            };
            chestStates.Add(chestSaveData);
        }
        return chestStates;
    }

    public void LoadGame()
    {
        if (File.Exists(saveLocation))
        {
            saveData saveData = JsonUtility.FromJson<saveData>(File.ReadAllText(saveLocation));

            // سکه و پیشرفت کوئست‌ها اول بازیابی می‌شوند تا وقتی اینونتوری لود می‌شود
            // و ایونت تغییر اینونتوری پخش می‌شود، کوئست تکمیل‌شده دوباره جایزه نگیرد
            // و موجودی سکه هم دقیقاً همان مقدار ذخیره‌شده نمایش داده شود.
            if (coinWallet != null)
            {
                coinWallet.SetCoins(saveData.playerCoins);
            }
            questController?.RestoreQuestSaveData(saveData.questSaveData);
            playerProfile?.RestoreProfile(saveData.playerName, saveData.playerAge, saveData.hasPlayerProfile);

            GameObject.FindGameObjectsWithTag("Player")[0].transform.position = saveData.playerPossition;
            inventoryControler.SetInventoryItems(saveData.inventorySaveData);
            hotbarController.SetHotbarItems(saveData.hotBarSaveData);

            stage1Controller?.RestoreStage1(
                saveData.stage1CrowProblemSolved,
                saveData.stage1CrowHintsUsed,
                saveData.stage1CrowRewardGranted,
                saveData.stage1BarrelProblemSolved,
                saveData.stage1BarrelHintsUsed,
                saveData.stage1BarrelRewardGranted,
                saveData.stage1Completed,
                saveData.stage1VolumeProblemSolved,
                saveData.stage1VolumeHintsUsed,
                saveData.stage1VolumeRewardGranted);

            ShopController.Instance?.RestoreShopState(saveData.playerHasBow);

            LoadChestStates(saveData.chestSaveData);

            // اگر پروفایلی در سیو نبود (اولین ورود یا سیو قدیمی)، نام و سن پرسیده می‌شود.
            if (playerProfile == null || !playerProfile.HasProfile)
            {
                playerProfilePopup?.ShowFirstTimePopup();
            }
        }
        else
        {
            // بازی جدید: کیف پول با startingCoins و startingQuest در Start کنترلرها آماده می‌شود؛
            // فایل سیو را همان لحظه نمی‌سازیم تا با دکمه‌ی Save بازیکن ذخیره شود.
            inventoryControler.SetInventoryItems(new List<inventorySaveData>());
            hotbarController.SetHotbarItems(new List<inventorySaveData>());

            // اولین ورود به بازی: پرسیدن نام و سن بازیکن
            playerProfilePopup?.ShowFirstTimePopup();
        }
    }

    private void LoadChestStates(List<chestSaveData> chestStates)
    {
        if (chestStates == null) return;

        foreach (Chest chest in chests)
        {
            chestSaveData chestSaveData = chestStates.FirstOrDefault(c => c.chestId == chest.ChestId);
            if (chestSaveData != null)
            {
                chest.SetOpened(chestSaveData.isOpened);
            }
        }
    }
}
