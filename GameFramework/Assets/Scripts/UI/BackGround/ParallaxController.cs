
using UnityEngine;
using System.Collections.Generic;

[RequireComponent(typeof(SpriteRenderer))]
public class ParallaxController : MonoBehaviour
{
    [Header("카메라 설정")]
    [SerializeField] private Transform targetCamera;

    [Header("패럴랙스 설정")]
    [Range(0f, 1f)]
    [SerializeField] private float parallaxFactor = 0.3f;

    [Header("이동 방향")]
    [SerializeField] private bool horizontal = true;
    [SerializeField] private bool vertical = false;

    [Header("무한 반복 설정")]
    [SerializeField] private bool infiniteLoop = true;

    private Transform cam;
    private Vector3 previousCameraPosition;

    private SpriteRenderer sourceRenderer;
    private readonly List<SpriteRenderer> tiles = new List<SpriteRenderer>();

    private float tileWidth;

    // 카메라 컴포넌트 및 화면 크기 캐싱
    private Camera cachedCamera;
    private float cameraHalfWidth;

    //  반복 기능 사용 가능 여부
    private bool loopAvailable;

    private void Start()
    {
        sourceRenderer = GetComponent<SpriteRenderer>();

        //  카메라 초기화 및 캐싱
        if (targetCamera == null)
        {
            Camera mainCamera = Camera.main;

            if (mainCamera != null)
                targetCamera = mainCamera.transform;
            else
            {
                Debug.LogError("Main Camera를 찾을 수 없습니다!");
                enabled = false;
                return;
            }
        }

        cam = targetCamera;

        // 카메라 컴포넌트 한 번만 조회
        cachedCamera = cam.GetComponent<Camera>();

        previousCameraPosition = cam.position;

        tiles.Add(sourceRenderer);

        // 스프라이트 유효성 검사
        if (sourceRenderer.sprite == null)
        {
            Debug.LogError("배경 Sprite가 설정되지 않았습니다!",this);

            enabled = false;
            return;
        }

        // 무한 반복 초기화
        if (infiniteLoop && horizontal)
        {
            if (cachedCamera != null &&
                cachedCamera.orthographic)
            {
                cameraHalfWidth = cachedCamera.orthographicSize * cachedCamera.aspect;

                CreateTiles();

                loopAvailable = tiles.Count > 1;
            }
            else
            {
                Debug.LogWarning("무한 반복은 Orthographic 카메라에서만 지원됩니다.", this);
            }
        }
    }

    private void CreateTiles()
    {
        // 타일 너비 초기 계산
        tileWidth = sourceRenderer.bounds.size.x;

        if (tileWidth <= 0.0001f || float.IsNaN(tileWidth) || float.IsInfinity(tileWidth))
        {
            Debug.LogError("배경 타일 너비가 유효하지 않습니다!", this);
            return;
        }

        // 화면 너비를 기준으로 필요한 타일 개수 계산
        int count = Mathf.CeilToInt((cameraHalfWidth * 2f) / tileWidth) + 2;

        if (count % 2 == 0) count++;

        float originalCenter = sourceRenderer.bounds.center.x;

        // 초기 생성 시에만 정렬
        for (int i = 1; i <= count / 2; i++)
        {
            CreateTile(originalCenter - tileWidth * i);
            CreateTile(originalCenter + tileWidth * i);
        }

        tiles.Sort((a, b) => a.bounds.min.x.CompareTo(b.bounds.min.x));
    }

    private void CreateTile(float targetCenterX)
    {
        // 초기 생성 이후 재사용하는 구조 유지
        GameObject obj = new GameObject(gameObject.name + "_Loop");

        obj.transform.SetParent(transform.parent, true);

        obj.transform.SetPositionAndRotation(transform.position,transform.rotation);

        obj.transform.localScale = transform.localScale;

        SpriteRenderer renderer = obj.AddComponent<SpriteRenderer>();

        // 필요한 렌더러 정보 복사
        renderer.sprite = sourceRenderer.sprite;
        renderer.color = sourceRenderer.color;
        renderer.sharedMaterial = sourceRenderer.sharedMaterial;
        renderer.sortingLayerID = sourceRenderer.sortingLayerID;
        renderer.sortingOrder = sourceRenderer.sortingOrder;
        renderer.flipX = sourceRenderer.flipX;
        renderer.flipY = sourceRenderer.flipY;
        renderer.drawMode = sourceRenderer.drawMode;
        renderer.size = sourceRenderer.size;
        renderer.maskInteraction = sourceRenderer.maskInteraction;

        //타일 위치 정렬
        float offset = targetCenterX - renderer.bounds.center.x;

        obj.transform.position += Vector3.right * offset;

        tiles.Add(renderer);
    }

    private void LateUpdate()
    {
        if (cam == null) return;

        //카메라 이동량 계산
        Vector3 cameraDelta = cam.position - previousCameraPosition;

        Vector3 movement = new Vector3(horizontal ? cameraDelta.x : 0f,vertical ? cameraDelta.y : 0f,0f);

        //모든 타일에 동일한 이동량 적용
        Vector3 parallaxMovement = movement * parallaxFactor;

        for (int i = 0; i < tiles.Count; i++)
        {
            if (tiles[i] != null)
            {
                tiles[i].transform.position += parallaxMovement;
            }
        }

        //유효한 경우에만 반복 처리
        if (loopAvailable)
            CheckLoop();

        previousCameraPosition = cam.position;
    }

    private void CheckLoop()
    {
        if (tiles.Count <= 1 || tileWidth <= 0f)
            return;

        if (cachedCamera == null)
            return;

        float cameraLeft =
            cam.position.x - cameraHalfWidth;

        float cameraRight =
            cam.position.x + cameraHalfWidth;

        // 매 프레임 Sort 제거
        // 기존 순서가 유지되므로 양 끝 타일만 확인

        // 카메라가 오른쪽으로 이동한 경우
        while (tiles[0].bounds.max.x < cameraLeft)
        {
            SpriteRenderer left = tiles[0];
            SpriteRenderer right = tiles[tiles.Count - 1];

            float newCenter = right.bounds.max.x + tileWidth * 0.5f;

            left.transform.position += Vector3.right * (newCenter - left.bounds.center.x);

            // 리스트 순서 변경
            tiles.RemoveAt(0);
            tiles.Add(left);
        }

        // 카메라가 왼쪽으로 이동한 경우
        while (tiles[tiles.Count - 1].bounds.min.x > cameraRight)
        {
            SpriteRenderer right = tiles[tiles.Count - 1];
            SpriteRenderer left = tiles[0];

            float newCenter = left.bounds.min.x - tileWidth * 0.5f;

            right.transform.position += Vector3.right * (newCenter - right.bounds.center.x);

            // 리스트 순서 변경
            tiles.RemoveAt(tiles.Count - 1);
            tiles.Insert(0, right);
        }
    }
}
