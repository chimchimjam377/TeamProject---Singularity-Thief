using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class CreditsRoll : MonoBehaviour
{
    [Header("이동할 콘텐츠")]
    [SerializeField] private RectTransform content;

    [Header("이동 설정")]
    [SerializeField] private float speed = 50f;
    [SerializeField] private float startDelay = 1f;
    [SerializeField] private float startOffset = 100f;
    [SerializeField] private float endOffset = 300f;

    private IEnumerator Start()
    {
        Canvas.ForceUpdateCanvases();

        // 크레딧을 화면 아래쪽에서 시작
        Vector2 position = content.anchoredPosition;
        position.y = -GetComponent<RectTransform>().rect.height - startOffset;
        content.anchoredPosition = position;

        yield return new WaitForSecondsRealtime(startDelay);

        while (content.anchoredPosition.y <
               content.rect.height + endOffset)
        {
            position = content.anchoredPosition;
            position.y += speed * Time.unscaledDeltaTime;
            content.anchoredPosition = position;

            yield return null;
        }
    }
}
