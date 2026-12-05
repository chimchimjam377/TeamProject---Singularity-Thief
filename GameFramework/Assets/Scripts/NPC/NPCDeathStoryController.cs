
using UnityEngine;
using System;

public class NPCDeathStoryController : MonoBehaviour
{
    [Header("NPC 식별 정보")]
    [SerializeField] private string npcId;

    [Header("스토리 시스템")]
    [SerializeField] private StoryManager storyManager;

    [Header("카메라")]
    [SerializeField] private DialogueCameraController cameraController;

    [Header("사망 횟수별 스토리")]
    [SerializeField] private StoryData[] deathStories;

    // 사망 반응 스토리 재생 시도
    public bool TryPlayDeathStory(
    Transform player,
    Transform npcFocus,
    Action onFinished = null)
    {
        if (player == null ||
            storyManager == null ||
            SaveManager.Instance == null ||
            string.IsNullOrWhiteSpace(npcId))
        {
            return false;
        }

        if (storyManager.IsPlaying)
            return false;

        int deathCount = SaveManager.Instance.DeathCount;

        if (deathCount <= 0)
            return false;

        if (deathStories == null ||
            deathCount > deathStories.Length)
            return false;

        int index = deathCount - 1;

        StoryData selectedStory = deathStories[index];

        if (selectedStory == null)
            return false;

        if (SaveManager.Instance.HasSeenNPCDeathReaction(
            npcId, deathCount))
            return false;

        // 카메라 집중
        if (cameraController != null)
        {
            cameraController.BeginDialogue(
                player,
                npcFocus != null ? npcFocus : transform
            );
        }

        // 스토리 재생
        storyManager.PlayStory(
            selectedStory,
            () =>
            {
                // 정상 종료 시에만 기록
                SaveManager.Instance.MarkNPCDeathReactionSeen(
                    npcId,
                    deathCount
                );

                // 카메라 복구 후 플레이어 조작 복구
                if (cameraController != null)
                {
                    cameraController.EndDialogue(onFinished);
                }
                else
                {
                    onFinished?.Invoke();
                }
            }
        );

        return true;
    }
}
