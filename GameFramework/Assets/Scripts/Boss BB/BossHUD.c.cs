using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BossHUD : MonoBehaviour
{
    [Header("Scene references")]
    [SerializeField] private BossController boss;
    [SerializeField] private GameObject leftWall, rightWall;
    [Header("UI references")]
    [SerializeField] private Slider healthBar;
    [SerializeField] private TMP_Text titleText, healthText, hintText, progressText;
    [Header("Display")]
    [SerializeField] private string bossName = "거대 병기";
    [SerializeField] private Color normalColor = new Color(0.76f, 0.21f, 0.20f);
    [SerializeField] private Color exposedColor = new Color(1f, 0.62f, 0.19f);
    [SerializeField, Min(0f)] private float victoryDisplayTime = 3f;
    [Header("Timed gimmick hints")]
    [SerializeField, Min(0f)] private float hintDisplayTime = 5f;
    [Header("Nearby bomb key prompt (automatic)")]
    [SerializeField] private bool showBombPrompt = true;
    [SerializeField, Min(0f)] private float promptHeight = 0.85f;
    [SerializeField] private Vector2 promptSize = new Vector2(56f, 44f);
    [SerializeField, Min(1f)] private float promptFontSize = 29f;

    private Image fillImage;
    private enum HintStage { None, Walls, Chains, ChainsReady, Stunned, Platforms, CoreArmor, CoreOpen, Victory }
    private HintStage lastHintStage = HintStage.None;
    private string activeHint = "";
    private float hintUntil;
    private bool entryStarted;
    private float victoryStarted = -1f;
    private Canvas canvas;
    private RectTransform promptParent, promptRect;
    private TMP_Text promptText;
    private BossBombCarrier promptCarrier;
    private BossBomb promptBomb;
    private string promptKey;
    private float nextPromptCheck;

    private void Awake()
    {
        foreach (Graphic graphic in GetComponentsInChildren<Graphic>(true))
            graphic.raycastTarget = false;
        if (healthBar)
        {
            healthBar.interactable = false;
            healthBar.wholeNumbers = true;
            if (healthBar.fillRect) fillImage = healthBar.fillRect.GetComponent<Image>();
        }
        if (!boss || !healthBar || !hintText)
            Debug.LogWarning("[BossHUD] Assign Boss, Health Bar and Hint Text.", this);
        canvas = GetComponentInParent<Canvas>();
        promptParent = transform as RectTransform;
        if (showBombPrompt && canvas && promptParent) BuildPrompt();
        SetText(progressText, "");
        SetText(hintText, "");
    }

    private void LateUpdate()
    {
        if (!boss) { HidePrompt(); return; }
        var state = boss.State;
        bool phase2 = state == BossController.BossState.Transition ||
            state == BossController.BossState.Phase2 || state == BossController.BossState.Dead;
        int maxHP = phase2 ? boss.HudCoreMaxHP : boss.HudPhase1MaxHP;
        int hp = Mathf.Clamp(phase2 ? boss.HudCoreHP : boss.HudPhase1HP, 0, maxHP);
        if (healthBar)
        {
            healthBar.minValue = 0;
            healthBar.maxValue = maxHP;
            healthBar.SetValueWithoutNotify(hp);
        }
        if (fillImage) fillImage.color = boss.CoreOpen ? exposedColor : normalColor;
        SetText(titleText, bossName + (phase2 ? "  |  PHASE 2" : "  |  PHASE 1"));
        SetText(healthText, hp + " / " + maxHP);

        bool wallsAssigned = leftWall && rightWall;
        int brokenWalls = (leftWall && !leftWall.activeInHierarchy ? 1 : 0) +
            (rightWall && !rightWall.activeInHierarchy ? 1 : 0);
        int chains = boss.ChainCount;
        // Start the entry tutorial only when the actual player is available.
        if (!entryStarted && boss.ActivePlayer)
            entryStarted = true;

        HintStage stage = HintStage.None;
        string hint = "";
        if (entryStarted || state == BossController.BossState.Dead)
        {
            switch (state)
            {
                case BossController.BossState.Phase1:
                case BossController.BossState.ChargingLaser:
                    if (chains >= 2)
                    {
                        stage = HintStage.ChainsReady;
                        hint = "사슬 연결 완료!";
                    }
                    else if (wallsAssigned && brokenWalls == 2)
                    {
                        stage = HintStage.Chains;
                        hint = "[E] 사슬 장치를 작동하세요.";
                    }
                    else
                    {
                        stage = HintStage.Walls;
                        hint = "불발탄을 벽에 던져 사슬 장치를 여세요.";
                    }
                    break;
                case BossController.BossState.Stunned:
                    stage = HintStage.Stunned;
                    hint = "과부하! 지금 공격하세요.";
                    break;
                case BossController.BossState.Transition:
                    stage = HintStage.Platforms;
                    hint = "분리된 팔을 발판으로 이용하세요.";
                    break;
                case BossController.BossState.Phase2:
                    if (boss.CoreOpen)
                    {
                        stage = HintStage.CoreOpen;
                        hint = "코어 노출! 지금 공격하세요.";
                    }
                    else if (boss.HudPhase2DudsUnlocked)
                    {
                        stage = HintStage.CoreArmor;
                        hint = "불발탄을 코어에 던지세요.";
                    }
                    else
                    {
                        stage = HintStage.Platforms;
                        hint = "분리된 팔을 발판으로 이용하세요.";
                    }
                    break;
                case BossController.BossState.Dead:
                    stage = HintStage.Victory;
                    hint = "보스 격파!";
                    if (victoryStarted < 0f) victoryStarted = Time.unscaledTime;
                    break;
            }
        }

        // A new objective starts a timer once, never refreshed every frame.
        // Changes to counts (bomb hits, broken walls) do not restart the timer.
        if (stage != HintStage.None && stage != lastHintStage)
        {
            lastHintStage = stage;
            activeHint = hint;
            hintUntil = Time.time + hintDisplayTime;
        }
        SetText(hintText, stage == HintStage.Victory ? hint :
            (Time.time < hintUntil ? activeHint : ""));
        SetText(progressText, "");
        UpdateBombPrompt(state);
        if (victoryStarted >= 0f && Time.unscaledTime - victoryStarted >= victoryDisplayTime)
            gameObject.SetActive(false);
    }

    private void BuildPrompt()
    {
        var root = new GameObject("RuntimeBombKeyPrompt", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        root.transform.SetParent(promptParent, false);
        promptRect = (RectTransform)root.transform;
        promptRect.anchorMin = promptRect.anchorMax = new Vector2(0.5f, 0.5f);
        promptRect.pivot = new Vector2(0.5f, 0.5f);
        promptRect.sizeDelta = promptSize;
        var background = root.GetComponent<Image>();
        background.color = new Color(0.08f, 0.10f, 0.14f, 0.92f);
        background.raycastTarget = false;
        var textObject = new GameObject("Key", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        textObject.transform.SetParent(promptRect, false);
        var textRect = (RectTransform)textObject.transform;
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = textRect.offsetMax = Vector2.zero;
        promptText = textObject.GetComponent<TextMeshProUGUI>();
        if (hintText && hintText.font) promptText.font = hintText.font;
        promptText.fontSize = promptFontSize;
        promptText.fontStyle = FontStyles.Bold;
        promptText.alignment = TextAlignmentOptions.Center;
        promptText.color = Color.white;
        promptText.raycastTarget = false;
        root.SetActive(false);
    }

    private void UpdateBombPrompt(BossController.BossState state)
    {
        if (!showBombPrompt || !promptRect || state == BossController.BossState.Dead)
        { HidePrompt(); return; }
        var player = boss.ActivePlayer;
        var carrier = player ? player.GetComponent<BossBombCarrier>() : null;
        if (!carrier || !carrier.isActiveAndEnabled)
        { promptCarrier = null; promptBomb = null; HidePrompt(); return; }
        if (promptCarrier != carrier)
        {
            promptCarrier = carrier;
            promptBomb = null;
            nextPromptCheck = 0f;
        }
        if (Time.unscaledTime >= nextPromptCheck)
        {
            nextPromptCheck = Time.unscaledTime + 0.1f;
            carrier.TryGetBombPrompt(out promptBomb, out promptKey);
        }
        if (!carrier.IsBombPromptValid(promptBomb, promptKey))
        { HidePrompt(); return; }
        Camera cam = boss.ArenaCamera;
        if (!cam || !cam.isActiveAndEnabled) cam = Camera.main;
        if (!cam) { HidePrompt(); return; }
        Vector3 target = promptBomb.transform.position + Vector3.up * promptHeight;
        Vector3 viewport = cam.WorldToViewportPoint(target);
        if (viewport.z <= 0f || viewport.x < 0f || viewport.x > 1f || viewport.y < 0f || viewport.y > 1f)
        { HidePrompt(); return; }
        Camera uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(promptParent,
            cam.WorldToScreenPoint(target), uiCamera, out Vector2 local))
        { HidePrompt(); return; }
        promptRect.localPosition = new Vector3(local.x, local.y, 0f);
        SetText(promptText, promptKey);
        if (!promptRect.gameObject.activeSelf) promptRect.gameObject.SetActive(true);
    }

    private void HidePrompt()
    {
        if (promptRect && promptRect.gameObject.activeSelf) promptRect.gameObject.SetActive(false);
    }
    private void OnDisable() { HidePrompt(); }
    private static void SetText(TMP_Text label, string value)
    {
        if (label && label.text != value) label.text = value;
    }
}
