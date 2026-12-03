
using UnityEngine;

public class HubStartTrigger : MonoBehaviour
{
    private HubOperationUIController operationUI;

    private void Start()
    {
        // 영구 Canvas에 있는 UI Controller 검색
        operationUI = FindFirstObjectByType<HubOperationUIController>();

        if (operationUI == null)
        {
            Debug.LogError(
                "[HubStartTrigger] HubOperationUIController를 찾을 수 없습니다."
            );
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!HasPlayerTag(other.transform))
            return;

        if (operationUI == null)
        {
            operationUI = FindFirstObjectByType<HubOperationUIController>();
        }

        if (operationUI == null)
        {
            Debug.LogError("HubOperationUIController를 찾을 수 없습니다.");
            return;
        }

        Debug.Log("안전 구역 이탈! 작전 시작 확인 요청");

        operationUI.ShowConfirmPopup();
    }

    private bool HasPlayerTag(Transform target)
    {
        while (target != null)
        {
            if (target.CompareTag("Player"))
                return true;

            target = target.parent;
        }

        return false;
    }
}
