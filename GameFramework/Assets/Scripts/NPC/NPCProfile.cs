
using UnityEngine;

[System.Serializable]
public class NPCDeathDialogue
{
    [Header("발동 사망 횟수")]
    [Min(1)]
    public int deathCount = 1;

    [Header("해당 횟수의 대사")]
    [TextArea(2, 5)]
    public string[] dialogueLines;
}

[CreateAssetMenu(
    fileName = "NPCProfile",
    menuName = "Game/NPC/NPC Profile"
)]
public class NPCProfile : ScriptableObject
{
    [Header("NPC 정보")]
    [SerializeField] private string npcName;
    [SerializeField] private string factionName;

    [Header("이미지")]
    [SerializeField] private Sprite displaySprite;
    [SerializeField] private Sprite portraitSprite;

    [Header("기본 대사")]
    [TextArea(2, 5)]
    [SerializeField] private string[] dialogueLines;

    [Header("사망 횟수별 특별 대사")]
    [SerializeField] private NPCDeathDialogue[] deathDialogues;

    public string NPCName => npcName;
    public string FactionName => factionName;

    public Sprite DisplaySprite => displaySprite;
    public Sprite PortraitSprite => portraitSprite;

    public string[] DialogueLines => dialogueLines;

    // 사망 횟수에 맞는 대사 가져오기
    public string[] GetDialogueLines(int deathCount)
    {
        if (deathCount > 0 && deathDialogues != null)
        {
            foreach (NPCDeathDialogue deathDialogue in deathDialogues)
            {
                if (deathDialogue == null)
                    continue;

                if (deathDialogue.deathCount == deathCount &&
                    deathDialogue.dialogueLines != null &&
                    deathDialogue.dialogueLines.Length > 0)
                {
                    return deathDialogue.dialogueLines;
                }
            }
        }

        // 해당 사망 횟수의 대사가 없다면 기본 대사 반환
        return dialogueLines;
    }
}
