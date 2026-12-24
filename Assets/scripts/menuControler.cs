using UnityEngine;

public class menuControler : MonoBehaviour
{
    public GameObject menuCanvas;
    void Start()
    {
        menuCanvas.SetActive(false);
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Tab))
        {
            if (!menuCanvas.activeSelf && PuaseController.isPaused)
            {
                return;
            }
            menuCanvas.SetActive(!menuCanvas.activeSelf);
            PuaseController.SetPuase(menuCanvas.activeSelf);
        }
    }
}
