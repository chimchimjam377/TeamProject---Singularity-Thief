
using System;
using UnityEngine;
using UnityEngine.SceneManagement;

public class StoryManager : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private StoryUI storyUI;

    [Header("스토리 데이터")]
    [SerializeField] private StoryData storyData;

    [Header("자동 재생")]
    [SerializeField] private bool playOnSceneStart = true;

    [Header("저장 데이터")]
    [SerializeField] private string storyId;

    private StoryData currentStory;

    private int currentStepIndex;

    private bool isPlaying;
    private bool waitingForInput;

    private int startedFrame;

    private Action onStoryFinished;

    public bool IsPlaying => isPlaying;

    private void Start()
    {
        if (playOnSceneStart)
        {
            PlayAssignedStory();
        }
    }

    private void Update()
    {
        if (!isPlaying || !waitingForInput)
            return;

        // 스토리 시작과 같은 프레임의 입력은 무시
        if (Time.frameCount == startedFrame)
            return;

        if (Input.GetKeyDown(KeyCode.Space) ||
            Input.GetKeyDown(KeyCode.Return))
        {
            AdvanceStory();
        }
    }

    // Inspector에 연결된 스토리 실행
    public void PlayAssignedStory()
    {
        if (storyData == null)
        {
            Debug.LogWarning("StoryData가 연결되지 않았습니다.");
            return;
        }

        // 이미 완료한 스토리인지 확인
        if (HasCompletedAssignedStory())
        {
            SkipCompletedStory();
            return;
        }

        PlayStory(storyData);
    }

    // 이미 완료한 스토리인지 확인
    private bool HasCompletedAssignedStory()
    {
        if (string.IsNullOrWhiteSpace(storyId))
        {
            Debug.LogWarning("스토리 ID가 설정되지 않았습니다.");
            return false;
        }

        if (SaveManager.Instance == null)
        {
            Debug.LogWarning("SaveManager를 찾을 수 없습니다.");
            return false;
        }

        return SaveManager.Instance.HasCompletedStory(storyId);
    }

    // 완료한 스토리 건너뛰기
    private void SkipCompletedStory()
    {
        Debug.Log($"이미 완료한 스토리입니다. 건너뜁니다: {storyId}");

        if (storyUI != null)
            storyUI.Close();

        string nextSceneName = GetNextSceneName();

        if (!string.IsNullOrEmpty(nextSceneName))
        {
            SceneManager.LoadScene(nextSceneName);
        }
        else
        {
            Debug.LogWarning(
                "완료된 스토리의 다음 씬이 지정되지 않았습니다."
            );
        }
    }

    // StoryData에서 다음 씬 이름 찾기
    private string GetNextSceneName()
    {
        if (storyData == null || storyData.Steps == null)
            return null;

        foreach (StoryStep step in storyData.Steps)
        {
            if (step.StepType == StoryStepType.EndStory)
            {
                return step.NextSceneName;
            }
        }

        return null;
    }

    // 스토리 시작
    public void PlayStory(
        StoryData story,
        Action onFinished = null)
    {
        if (story == null)
        {
            Debug.LogWarning("StoryData가 없습니다.");
            return;
        }

        if (isPlaying)
        {
            Debug.LogWarning("이미 스토리가 재생 중입니다.");
            return;
        }

        currentStory = story;

        currentStepIndex = 0;

        isPlaying = true;
        waitingForInput = false;

        startedFrame = Time.frameCount;

        onStoryFinished = onFinished;

        storyUI.Open();

        ExecuteNextStep();
    }

    // 다음 대사
    public void AdvanceStory()
    {
        if (!isPlaying || !waitingForInput)
            return;

        // 아직 타이핑 중이라면 글자를 전부 출력
        if (storyUI.IsTyping)
        {
            storyUI.CompleteTyping();
            return;
        }

        waitingForInput = false;

        ExecuteNextStep();
    }

    // 다음 명령 실행
    private void ExecuteNextStep()
    {
        while (currentStepIndex < currentStory.Steps.Count)
        {
            StoryStep step =
                currentStory.Steps[currentStepIndex];

            currentStepIndex++;

            switch (step.StepType)
            {
                case StoryStepType.ChangeBackground:

                    storyUI.SetBackground(
                        step.BackgroundSprite
                    );

                    break;

                case StoryStepType.ShowCharacter:

                    storyUI.ShowCharacter(
                        step.CharacterSlot,
                        step.CharacterPrefab,
                        step.CharacterAnimationStateName,
                        step.FlipHorizontal
                    );

                    break;

                case StoryStepType.HideCharacter:

                    storyUI.HideCharacter(
                        step.CharacterSlot
                    );

                    break;

                case StoryStepType.ShowCG:

                    storyUI.ShowCG(
                        step.CGPrefab,
                        step.CGAnimationStateName,
                        step.HideCharactersWhenShowingCG
                    );

                    break;

                case StoryStepType.HideCG:

                    storyUI.HideCG();

                    break;

                case StoryStepType.Dialogue:

                    storyUI.ShowDialogue(
                        step.SpeakerName,
                        step.DialogueText,
                        step.TypingSound,
                        step.HasSpeakerCharacter,
                        step.SpeakerSlot
                    );

                    waitingForInput = true;

                    return;

                case StoryStepType.EndStory:

                    EndStory(step.NextSceneName);

                    return;
            }
        }

        // 모든 명령 실행 완료
        FinishStory(true);
    }

    // 현재 스토리 완료 기록
    private void MarkCurrentStoryCompleted()
    {
        // Inspector에 지정된 스토리만 기록
        if (currentStory != storyData)
            return;

        if (SaveManager.Instance == null)
        {
            Debug.LogError("SaveManager가 없어 스토리를 저장하지 못했습니다.");
            return;
        }

        SaveManager.Instance.MarkStoryCompleted(storyId);

        Debug.Log($"스토리 완료 저장: {storyId}");
    }

    // 스토리 종료
    private void FinishStory(bool completed)
    {
        if (!isPlaying)
            return;

        // 정상 완료인 경우에만 저장
        if (completed)
        {
            MarkCurrentStoryCompleted();
        }

        isPlaying = false;
        waitingForInput = false;

        storyUI.Close();

        currentStory = null;

        Action callback = onStoryFinished;
        onStoryFinished = null;

        callback?.Invoke();
    }

    // 강제 종료
    public void StopStory()
    {
        // 강제 종료는 완료 기록을 남기지 않음
        FinishStory(false);
    }

    // 지정된 다음 씬으로 이동
    private void EndStory(string nextSceneName)
    {
        // 씬 이동 전에 완료 기록
        MarkCurrentStoryCompleted();

        isPlaying = false;
        waitingForInput = false;

        storyUI.Close();

        currentStory = null;
        onStoryFinished = null;

        if (!string.IsNullOrEmpty(nextSceneName))
        {
            SceneManager.LoadScene(nextSceneName);
        }
    }
}
