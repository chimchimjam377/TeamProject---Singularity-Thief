
using GameFramework.Services;
using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class DialogueUI : MonoBehaviour
{
    public static DialogueUI Instance { get; private set; }

    [Header("대화 UI")]
    [SerializeField] private GameObject dialoguePanel;

    [Header("텍스트")]
    [SerializeField] private TMP_Text speakerNameText;
    [SerializeField] private TMP_Text dialogueText;

    [Header("초상화")]
    [SerializeField] private Image portraitImage;

    private NPCProfile currentProfile;
    private string[] currentLines;
    private int currentLineIndex;

    private Action onCompleted;

    public bool IsOpen { get; private set; }

    private void Awake()
    {
        dialoguePanel.SetActive(false);
        IsOpen = false;

        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    // 기존 방식: 기본 대사 실행
    public void BeginDialogue(
        NPCProfile profile,
        Action completed)
    {
        if (profile == null)
            return;

        BeginDialogue(
            profile,
            profile.DialogueLines,
            completed
        );
    }

    // 새로운 방식: 선택된 대사 실행
    public void BeginDialogue(
        NPCProfile profile,
        string[] dialogueLines,
        Action completed)
    {
        if (profile == null)
            return;

        if (IsOpen)
            return;

        currentProfile = profile;
        currentLines = dialogueLines;
        onCompleted = completed;

        currentLineIndex = 0;

        if (currentLines == null ||
            currentLines.Length == 0)
        {
            Debug.LogWarning(
                $"{profile.NPCName}의 대사가 없습니다."
            );

            EndDialogue();
            return;
        }

        IsOpen = true;

        dialoguePanel.SetActive(true);

        speakerNameText.text = profile.NPCName;

        portraitImage.sprite = profile.PortraitSprite;

        portraitImage.enabled =
            profile.PortraitSprite != null;

        ShowCurrentLine();
    }

    public void Advance()
    {
        if (!IsOpen)
            return;

        currentLineIndex++;

        if (currentLineIndex >= currentLines.Length)
        {
            EndDialogue();
            return;
        }

        ShowCurrentLine();
    }

    private void ShowCurrentLine()
    {
        dialogueText.text = currentLines[currentLineIndex];
    }

    private void EndDialogue()
    {
        IsOpen = false;

        dialoguePanel.SetActive(false);

        currentProfile = null;
        currentLines = null;

        Action callback = onCompleted;
        onCompleted = null;

        callback?.Invoke();
    }
}
