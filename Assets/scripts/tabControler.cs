using UnityEngine;
using UnityEngine.UI;

public class tabControler : MonoBehaviour
{
    public Image[] tabsImages;
    public GameObject[] pages;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        activatetab(0);
    }

    public void activatetab(int tabNo)
    {
        for (int i = 0; i < pages.Length; i++) {
            pages[i].SetActive(false);
            tabsImages[i].color = Color.gray;
        }
        pages[tabNo].SetActive(true);
        tabsImages[tabNo].color = Color.white;
    }
}
