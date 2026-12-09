using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class BossBombCarrier : MonoBehaviour
{
    [SerializeField] private Transform holdPoint;
    [SerializeField] private float pickupRange = 2f;
    [SerializeField] private Behaviour[] disableWhileGrabbed;
    [Header("Bomb throw diagnostics")]
    [SerializeField] private Camera aimCamera;
    [SerializeField] private bool logBombInput = true;
    private BossBomb held;
    private Rigidbody2D rb;
    private Transform grabPoint;
    private bool grabbed;
    private RigidbodyType2D oldBodyType;
    private float oldGravity;
    private bool[] oldEnabled;
    private void Awake() { rb = GetComponent<Rigidbody2D>(); }
    private void Update()
    {
        bool pickupPressed = Input.GetKeyDown(KeyCode.F);
        bool throwPressed = Input.GetKeyDown(KeyCode.G);
        if (grabbed)
        {
            if (!grabPoint) { EndGrab(); return; }
            rb.position = grabPoint.position;
            if (pickupPressed || throwPressed) Log("Blocked: player is grabbed.");
            return;
        }
        if (pickupPressed)
        {
            if (held) Log("F: already holding a bomb.");
            else if (!holdPoint) Debug.LogWarning("[BombCarrier] F: Hold Point not assigned.", this);
            else
            {
                BossBomb closest = FindClosestDud();
                if (closest && closest.PickUp(holdPoint))
                {
                    held = closest;
                    Log("F: picked up dud.");
                }
                else Log("F: no ready dud within Pickup Range.");
            }
        }
        if (throwPressed)
        {
            if (!held) { Log("G: no held bomb."); return; }
            if (!holdPoint) { Debug.LogWarning("[BombCarrier] G: Hold Point missing.", this); return; }
            Camera cam = aimCamera && aimCamera.isActiveAndEnabled ? aimCamera : Camera.main;
            if (!cam)
            {
                Camera[] cameras = Camera.allCameras;
                if (cameras.Length == 1) cam = cameras[0];
            }
            if (!cam)
            {
                Debug.LogWarning("[BombCarrier] G: no unambiguous aim camera. Assign Aim Camera or set MainCamera tag.", this);
                return;
            }
            Ray ray = cam.ScreenPointToRay(Input.mousePosition);
            Plane plane = new Plane(Vector3.forward, holdPoint.position);
            if (!plane.Raycast(ray, out float distance))
            {
                Debug.LogWarning("[BombCarrier] G: camera ray does not intersect gameplay plane.", this);
                return;
            }
            Vector2 direction = (Vector2)(ray.GetPoint(distance) - holdPoint.position);
            if (direction.sqrMagnitude < 0.001f) { Log("G: aim away from Hold Point."); return; }
            held.Throw(direction);
            held = null;
            Log("G: thrown toward " + direction.normalized);
        }
    }
    // The UI and actual F input share the exact same selection and range.
    private BossBomb FindClosestDud()
    {
        BossBomb closest = null;
        float best = pickupRange;
        foreach (BossBomb bomb in FindObjectsByType<BossBomb>(FindObjectsSortMode.None))
        {
            if (!bomb.CanPickUp) continue;
            float distance = Vector2.Distance(transform.position, bomb.transform.position);
            if (distance <= best) { closest = bomb; best = distance; }
        }
        return closest;
    }

    public bool TryGetBombPrompt(out BossBomb bomb, out string key)
    {
        bomb = null;
        key = "";
        if (!isActiveAndEnabled || grabbed || !holdPoint) return false;
        if (held) { bomb = held; key = "G"; return true; }
        bomb = FindClosestDud();
        if (!bomb) return false;
        key = "F";
        return true;
    }

    // Validate cached UI selections every frame, without another scene-wide search.
    public bool IsBombPromptValid(BossBomb bomb, string key)
    {
        if (!isActiveAndEnabled || grabbed || !holdPoint || !bomb || !bomb.isActiveAndEnabled) return false;
        if (key == "G") return held == bomb;
        return key == "F" && !held && bomb.CanPickUp &&
            Vector2.Distance(transform.position, bomb.transform.position) <= pickupRange;
    }

    private void Log(string message)
    {
        if (logBombInput) Debug.Log("[BombCarrier] " + message, this);
    }
    public bool BeginGrab(Transform point)
    {
        if (grabbed || !point) return false;
        PlayerDodge dodge = GetComponent<PlayerDodge>();
        if (dodge && dodge.IsInvincible) return false;
        PlayerState state = GetComponent<PlayerState>();
        if (state && (state.Is(PlayerStateType.Dodge) || state.Is(PlayerStateType.Attack) || state.Is(PlayerStateType.Dead))) return false;
        grabbed = true; grabPoint = point;
        oldBodyType = rb.bodyType; oldGravity = rb.gravityScale;
        oldEnabled = new bool[disableWhileGrabbed == null ? 0 : disableWhileGrabbed.Length];
        for (int i = 0; i < oldEnabled.Length; i++)
        {
            var b = disableWhileGrabbed[i];
            if (!b || b == this) continue;
            oldEnabled[i] = b.enabled; b.enabled = false;
        }
        rb.linearVelocity = Vector2.zero;
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.gravityScale = 0f;
        rb.position = point.position;
        return true;
    }
    public void EndGrab()
    {
        if (!grabbed) return;
        grabbed = false; grabPoint = null;
        if (rb) { rb.bodyType = oldBodyType; rb.gravityScale = oldGravity; rb.linearVelocity = Vector2.zero; }
        for (int i = 0; i < oldEnabled.Length; i++) if (disableWhileGrabbed[i] && disableWhileGrabbed[i] != this) disableWhileGrabbed[i].enabled = oldEnabled[i];
    }
    private void OnDisable() { EndGrab(); }
}
