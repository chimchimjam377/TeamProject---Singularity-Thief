
using System;
using System.IO;
using UnityEngine;

public class SaveManager : MonoBehaviour
{
    public static SaveManager Instance { get; private set; }

    public GameSaveData Data { get; private set; }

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
            if (!File.Exists(SavePath))
            {
                Data = new GameSaveData();
                Save();
                return;
            }

            string json = File.ReadAllText(SavePath);

            Data = JsonUtility.FromJson<GameSaveData>(json);

            if (Data == null)
                Data = new GameSaveData();

            if (Data.completedStoryIds == null)
                Data.completedStoryIds = new System.Collections.Generic.List<string>();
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
}
