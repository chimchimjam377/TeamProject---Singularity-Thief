
using System;
using System.IO;
using UnityEngine;

public class SaveManager : MonoBehaviour
{
    public static SaveManager Instance { get; private set; }

    public GameSaveData Data { get; private set; }


    public int deathCount;
    // 현재 누적 사망 횟수
    // 누적 사망 횟수
    public int DeathCount => Data.deathCount;

    [SerializeField]
    private string saveFileName = "gameSave.json";

    private string SavePath =>
        Path.Combine(Application.persistentDataPath, saveFileName);

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        Load();
    }

    // 저장 파일 불러오기
    public void Load()
    {
        try
        {
            // 기존 JSON 파일이 있다면 불러오기
            if (File.Exists(SavePath))
            {
                string json = File.ReadAllText(SavePath);
                Data = JsonUtility.FromJson<GameSaveData>(json);
            }
            else
            {
                Data = new GameSaveData();
            }

            if (Data == null)
                Data = new GameSaveData();

            if (Data.completedStoryIds == null)
                Data.completedStoryIds =
                    new System.Collections.Generic.List<string>();

            if (Data.npcDeathReactions == null)
                Data.npcDeathReactions =
                    new System.Collections.Generic.List<NPCDeathReactionRecord>();


            // ==================================
            // 기존 PlayerPrefs 데이터 마이그레이션
            // ==================================

            if (PlayerPrefs.HasKey("DeathCount"))
            {
                int oldDeathCount =
                    PlayerPrefs.GetInt("DeathCount", 0);

                // 기존 데이터와 JSON 데이터 중 큰 값 유지
                Data.deathCount = Mathf.Max(
                    Data.deathCount,
                    oldDeathCount
                );

                // JSON으로 저장
                Save();

                // 기존 PlayerPrefs 데이터 제거
                PlayerPrefs.DeleteKey("DeathCount");
                PlayerPrefs.Save();

                Debug.Log($"사망 횟수 데이터 이전 완료: {Data.deathCount}");
            }
            else if (!File.Exists(SavePath))
            {
                // 최초 실행 시 초기 저장 파일 생성
                Save();
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"저장 파일 불러오기 실패: {e.Message}");
            Data = new GameSaveData();
        }
    }

    // 특정 스토리를 완료했는지 확인
    public bool HasCompletedStory(string storyId)
    {
        if (Data == null)
            return false;

        return !string.IsNullOrEmpty(storyId)
            && Data.completedStoryIds.Contains(storyId);
    }

    // 스토리 완료 처리
    public void MarkStoryCompleted(string storyId)
    {
        if (string.IsNullOrWhiteSpace(storyId))
        {
            Debug.LogWarning("스토리 ID가 비어 있습니다.");
            return;
        }

        if (!Data.completedStoryIds.Contains(storyId))
        {
            Data.completedStoryIds.Add(storyId);
            Save();
        }
    }

    // 저장하기
    public void Save()
    {
        if (Data == null)
            Data = new GameSaveData();

        try
        {
            string json = JsonUtility.ToJson(Data, true);

            File.WriteAllText(SavePath, json);

            Debug.Log("저장 완료!");
        }
        catch (Exception e)
        {
            Debug.LogError($"저장 실패: {e.Message}");
        }
    }

    // 저장 데이터 전체 초기화
    public void DeleteSave()
    {
        Data = new GameSaveData();
        Save();

        Debug.Log("저장 데이터 초기화 완료!");
    }



   

    // 사망 횟수 증가
    public int RegisterDeath()
    {
        Data.deathCount++;
        Save();

        return Data.deathCount;
    }

    // 특정 NPC가 현재 사망 횟수에 반응했는가?
    public bool HasSeenNPCDeathReaction(
        string npcId,
        int deathCount)
    {
        var record = Data.npcDeathReactions.Find(
            x => x.npcId == npcId
        );

        return record != null &&
               record.lastReactedDeathCount >= deathCount;
    }

    // NPC 반응 기록
    public void MarkNPCDeathReactionSeen(
        string npcId,
        int deathCount)
    {
        var record = Data.npcDeathReactions.Find(
            x => x.npcId == npcId
        );

        if (record == null)
        {
            record = new NPCDeathReactionRecord();
            record.npcId = npcId;

            Data.npcDeathReactions.Add(record);
        }

        record.lastReactedDeathCount = deathCount;

        Save();
    }





}
