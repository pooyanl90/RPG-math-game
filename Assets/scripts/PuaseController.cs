using UnityEngine;

public class PuaseController : MonoBehaviour
{
    public static bool isPaused { get; private set; } = false;

    public static void SetPuase(bool pause)
    {
        isPaused = pause;
    }
}
