using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class saveData
{
    public Vector3 playerPossition;
    public List<inventorySaveData> inventorySaveData;
    public List<inventorySaveData> hotBarSaveData;
    public List<chestSaveData> chestSaveData;

    // سیستم سکه و پیشرفت کوئست‌ها (در سیوهای قدیمی وجود نداشتند و null/0 برمی‌گردند)
    public int playerCoins;
    public List<questSaveData> questSaveData;

    // پروفایل بازیکن (نام و سن؛ در سیوهای قدیمی hasPlayerProfile=false برمی‌گردد)
    public string playerName;
    public int playerAge;
    public bool hasPlayerProfile;

    // مرحله ۱: مسئله کلاغ‌ها و حجم بشکه (در سیوهای قدیمی false/0 برمی‌گردند)
    public bool stage1CrowProblemSolved;
    public int stage1CrowHintsUsed;
    public bool stage1CrowRewardGranted;
    public bool stage1BarrelProblemSolved;
    public int stage1BarrelHintsUsed;
    public bool stage1BarrelRewardGranted;
    public bool stage1VolumeProblemSolved;
    public int stage1VolumeHintsUsed;
    public bool stage1VolumeRewardGranted;
    public bool stage1Completed;

    // فروشگاه: آیا بازیکن کمان را خریده است؟
    public bool playerHasBow;
}

[System.Serializable]
public class chestSaveData
{
    public string chestId;
    public bool isOpened;
}

[System.Serializable]
public class questSaveData
{
    public string questId;
    public List<questObjectiveSaveData> objectives;
    public bool isCompleted;
    public bool rewardGranted;
}

[System.Serializable]
public class questObjectiveSaveData
{
    public string objectiveId;
    public int currentAmount;
}