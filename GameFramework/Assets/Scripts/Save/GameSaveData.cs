
using System;
using System.Collections.Generic;

[Serializable]
public class GameSaveData
{
    // 저장 데이터 버전
    public int saveVersion = 1;

    // 완료한 스토리 ID 목록
    public List<string> completedStoryIds = new List<string>();

    // 튜토리얼 완료 여부
    public bool tutorialCompleted;
}
