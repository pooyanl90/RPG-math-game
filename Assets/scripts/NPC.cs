using System;
using System.Collections;
using TMPro;
using RTLTMPro;
using UnityEngine;
using UnityEngine.UI;

public class NPC : MonoBehaviour, IIntractable
{
    public NPCDialogue dialogueData;
    public GameObject dialoguePanel;
    public RTLTextMeshPro dialogueText;
    public RTLTextMeshPro nameText;
    public Image portraitImage;

    private int dialogueIndex;
    private bool isTyping, isDialogueActive;

    /// <summary>وقتی گفت‌وگو کاملاً تمام شد پخش می‌شود (مثلاً برای باز کردن مرحله بعد از حرف زدن با معلم).</summary>
    public event Action OnDialogueEnded;

    public bool CanIntract()
    {
        return !isDialogueActive;
    }

    public void Intract()
    {
        if (dialogueData == null || (PuaseController.isPaused && !isDialogueActive))
            return;
        if (isDialogueActive)
        {
            NextLine();
        }
        else
        {
            StartDialogue();
        }
    }

    void StartDialogue()
    {
        isDialogueActive = true;
        dialogueIndex = 0;

        nameText.text = (dialogueData.npcName); // Fix: Use the string value of npcName

        portraitImage.sprite = dialogueData.npcPortrait;

        dialoguePanel.SetActive(true);
        PuaseController.SetPuase(true);

        StartCoroutine(TypeLine());
    }

    void NextLine()
    {
        if (isTyping)
        {
            StopAllCoroutines();
            dialogueText.text = dialogueData.dialogueLines[dialogueIndex]; // Fix: Use the string value of dialogueLines
            isTyping = false;
        }
        else if (++dialogueIndex < dialogueData.dialogueLines.Length)
        {
            StartCoroutine(TypeLine());
        }
        else
        {
            EndDialogue();
        }
    }

    IEnumerator TypeLine()
    {
        isTyping = true;
        dialogueText.SetText("");
        //dialogueText.text = dialogueData.dialogueLines[dialogueIndex];
        //foreach (char letter in dialogueData.dialogueLines[dialogueIndex]) // Fix: Use the string value of dialogueLines
        //{
        //    dialogueText.text += letter;
        //    yield return new WaitForSeconds(dialogueData.typingSpeed);
        //}
        for (int i = 0; i < dialogueData.dialogueLines[dialogueIndex].Length; i++)
        {
            //dialogueText.ForceFix = false;
            dialogueText.text = (dialogueData.dialogueLines[dialogueIndex].Substring(0, i + 1));
            yield return new WaitForSeconds(dialogueData.typingSpeed);
        }
        //dialogueText.ForceFix = true;
        //dialogueText.UpdateText();
        isTyping = false;
        if (dialogueData.autoProgresslines.Length > dialogueIndex && dialogueData.autoProgresslines[dialogueIndex])
        {
            yield return new WaitForSeconds(dialogueData.autoProgressDelay);
            NextLine();
        }
    }

    public void EndDialogue()
    {
        StopAllCoroutines();
        isDialogueActive = false;
        dialogueText.SetText("");
        dialoguePanel.SetActive(false);
        PuaseController.SetPuase(false);

        OnDialogueEnded?.Invoke();
    }
}