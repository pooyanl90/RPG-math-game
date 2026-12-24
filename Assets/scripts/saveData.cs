using System.Collections.Generic;
using UnityEngine;
[System.Serializable]
public class saveData
{
    public Vector3 playerPossition;
    public List<inventorySaveData> inventorySaveData;
    public List<inventorySaveData> hotBarSaveData;
    public List<chestSaveData> chestSaveData;
}

[System.Serializable]
public class chestSaveData 
{ 
    public string chestId;
    public bool isOpened;
}
