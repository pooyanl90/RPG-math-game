using UnityEngine;

public static class GlobalHelper
{
    public static string GenerateUniqueId(GameObject obg)
    {
        return $"{obg.scene.name}_{obg.transform.position.x}_{obg.transform.position.y}";
    }
}
