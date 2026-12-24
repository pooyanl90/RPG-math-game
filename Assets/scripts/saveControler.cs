using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

public class saveControler : MonoBehaviour
{
    private string saveLocation;
    private inventoryControler inventoryControler;
    private HotbarController hotbarController;
    private Chest[] chests;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        InitialiseComponents();
        LoadGame();
    }

    private void InitialiseComponents()
    {
        saveLocation = Path.Combine(Application.persistentDataPath, "saveData.json");
        inventoryControler = FindObjectOfType<inventoryControler>();
        hotbarController = FindObjectOfType<HotbarController>();
        chests = FindObjectsOfType<Chest>();
    }
    
    public void SaveGame()
    {
        saveData saveData = new saveData
        {
            playerPossition = GameObject.FindGameObjectsWithTag("Player")[0].transform.position,
            inventorySaveData = inventoryControler.GetInventoryItems(),
            hotBarSaveData = hotbarController.GetHotbarItems(),
            chestSaveData  = GetChestsState()
        };
        File.WriteAllText(saveLocation, JsonUtility.ToJson(saveData));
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
            GameObject.FindGameObjectsWithTag("Player")[0].transform.position = saveData.playerPossition;
            inventoryControler.SetInventoryItems(saveData.inventorySaveData);
            hotbarController.SetHotbarItems(saveData.hotBarSaveData);

            LoadChestStates(saveData.chestSaveData);
        }
        else
        {
            SaveGame();
            inventoryControler.SetInventoryItems(new List<inventorySaveData>());
            hotbarController.SetHotbarItems(new List<inventorySaveData>());
        }
    }

    private void LoadChestStates(List<chestSaveData> chestStates) 
    {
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
