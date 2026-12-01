using UnityEngine;

// Fixed-length IK calibrated from the authored scene pose, not a synthetic bend.
public class BossMechaArmRig : MonoBehaviour
{
    [SerializeField] private Transform shoulderPivot;
    [SerializeField] private Transform handTarget;
    [SerializeField] private SpriteRenderer upperArm;
    [SerializeField] private SpriteRenderer forearm;
    [SerializeField] private Transform elbowVisual;
    [SerializeField] private float elbowBend = 0.8f;
    [SerializeField] private float segmentOverlap = 0.12f;
    public Transform ShoulderPivot => shoulderPivot;
    public Transform HandTarget => handTarget;

    private SpriteRenderer[] shoulderVisuals;
    private bool calibrated;
    private float upperLength, foreLength, bendSign;
    private Vector2 upperOffset, foreOffset;
    private float upperAngleOffset, foreAngleOffset, handAngleOffset;
    // Sagittal (forward/back) arm motion projected onto the 2D screen.
    private Vector2 neutralUpper, neutralFore;
    private Vector3 upperScale, foreScale;
    private Quaternion neutralHandLocalRotation;
    private bool depthSlam;
    private float upperPitch, forePitch;
    private Vector2 depthElbow, depthWrist;

    private void Awake()
    {
        if (shoulderPivot)
            shoulderVisuals = shoulderPivot.GetComponentsInChildren<SpriteRenderer>(true);
        if (handTarget) Calibrate(handTarget.position);
    }

    private bool Ready => shoulderPivot && handTarget && upperArm && forearm;

    private static float Angle(Vector2 d) => Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
    private static Vector2 Rotate(Vector2 v, float degrees)
    {
        float a = degrees * Mathf.Deg2Rad;
        float c = Mathf.Cos(a), s = Mathf.Sin(a);
        return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
    }

    private bool Calibrate(Vector2 wrist)
    {
        if (calibrated) return true;
        if (!Ready) return false;
        Vector2 a = shoulderPivot.position;
        Vector2 d = wrist - a;
        if (d.sqrMagnitude < 0.00001f) return false;
        Vector2 dir = d.normalized;
        Vector2 normal = new Vector2(-dir.y, dir.x);
        Vector2 elbow = elbowVisual ? (Vector2)elbowVisual.position :
            (a + wrist) * 0.5f + normal * elbowBend;
        if (Vector2.Distance(a, elbow) < 0.001f || Vector2.Distance(elbow, wrist) < 0.001f)
            elbow = (a + wrist) * 0.5f + normal * elbowBend;
        upperLength = Vector2.Distance(a, elbow);
        foreLength = Vector2.Distance(elbow, wrist);
        if (upperLength < 0.001f || foreLength < 0.001f) return false;
        float signedHeight = Vector2.Dot(elbow - a, normal);
        bendSign = Mathf.Abs(signedHeight) > 0.0001f ? Mathf.Sign(signedHeight) : (elbowBend < 0f ? -1f : 1f);
        float upperAngle = Angle(elbow - a), foreAngle = Angle(wrist - elbow);
        // Store original artwork offsets and rotations in each bone's frame.
        // Never replace the manually authored sprite scales.
        upperOffset = Rotate((Vector2)upperArm.transform.position - (a + elbow) * 0.5f, -upperAngle);
        foreOffset = Rotate((Vector2)forearm.transform.position - (elbow + wrist) * 0.5f, -foreAngle);
        upperAngleOffset = Mathf.DeltaAngle(upperAngle, upperArm.transform.eulerAngles.z);
        foreAngleOffset = Mathf.DeltaAngle(foreAngle, forearm.transform.eulerAngles.z);
        handAngleOffset = Mathf.DeltaAngle(foreAngle, handTarget.eulerAngles.z);
        neutralUpper = elbow - a;
        neutralFore = wrist - elbow;
        upperScale = upperArm.transform.localScale;
        foreScale = forearm.transform.localScale;
        neutralHandLocalRotation = handTarget.localRotation;
        calibrated = true;
        return true;
    }

    private void LateUpdate()
    {
        if (!Ready) return;
        bool visible = handTarget.gameObject.activeInHierarchy;
        if (!visible && shoulderVisuals != null)
            foreach (var sr in shoulderVisuals) if (sr) sr.enabled = false;
        upperArm.enabled = visible;
        forearm.enabled = visible;
        if (elbowVisual && elbowVisual.gameObject.activeSelf != visible)
            elbowVisual.gameObject.SetActive(visible);
        if (!visible) { ClearSlamDepthPose(); return; }
        if (depthSlam)
        {
            RenderDepthSlam();
            return;
        }
        if (!TryGetPose(handTarget.position, out Vector2 a, out Vector2 elbow, out Vector2 wrist)) return;
        // V18: the rendered wrist and the hand target must share the same solved position.
        // Keep authored depth and sprite-child local offsets unchanged.
        handTarget.position = new Vector3(wrist.x, wrist.y, handTarget.position.z);
        SetPose(upperArm, a, elbow, upperOffset, upperAngleOffset);
        SetPose(forearm, elbow, wrist, foreOffset, foreAngleOffset);
        handTarget.rotation = Quaternion.Euler(0f, 0f, Angle(wrist - elbow) + handAngleOffset);
        if (elbowVisual)
            elbowVisual.position = new Vector3(elbow.x, elbow.y, elbowVisual.position.z);
    }

    // Rotate the authored bones through depth around a horizontal axis.
    // X is unchanged: the elbow never flips to the opposite side of the body.
    // No actual physics Z movement, so 2D hit tests remain in the arena plane.
    public bool SetSlamDepthPose(float upperDegrees, float foreDegrees)
    {
        if (!Ready || !Calibrate(handTarget.position)) return false;
        depthSlam = true;
        upperPitch = upperDegrees;
        forePitch = foreDegrees;
        CalculateDepthSlam();
        return true;
    }

    private static Vector2 ProjectBone(Vector2 bone, float pitch)
    {
        return new Vector2(bone.x, bone.y * Mathf.Cos(pitch * Mathf.Deg2Rad));
    }

    private void CalculateDepthSlam()
    {
        Vector2 a = shoulderPivot.position;
        depthElbow = a + ProjectBone(neutralUpper, upperPitch);
        depthWrist = depthElbow + ProjectBone(neutralFore, forePitch);
        handTarget.position = new Vector3(depthWrist.x, depthWrist.y, handTarget.position.z);
    }

    private void RenderDepthSlam()
    {
        CalculateDepthSlam();
        Vector2 a = shoulderPivot.position;
        SetProjectedPart(upperArm, a, depthElbow, upperOffset, upperAngleOffset, upperScale, upperLength);
        SetProjectedPart(forearm, depthElbow, depthWrist, foreOffset, foreAngleOffset, foreScale, foreLength);
        // Keep fist facing the viewer instead of spinning with the forearm.
        handTarget.localRotation = neutralHandLocalRotation;
        if (elbowVisual)
            elbowVisual.position = new Vector3(depthElbow.x, depthElbow.y, elbowVisual.position.z);
    }

    private static void SetProjectedPart(SpriteRenderer part, Vector2 a, Vector2 b,
        Vector2 offset, float angleOffset, Vector3 scale, float fullLength)
    {
        float ratio = Mathf.Clamp((b - a).magnitude / Mathf.Max(0.001f, fullLength), 0.06f, 1f);
        // Authored upper/forearm artwork is longitudinally aligned with local Y.
        part.transform.localScale = new Vector3(scale.x, scale.y * ratio, scale.z);
        SetPose(part, a, b, offset * ratio, angleOffset);
    }

    public void ClearSlamDepthPose()
    {
        if (!depthSlam) return;
        depthSlam = false;
        if (upperArm) upperArm.transform.localScale = upperScale;
        if (forearm) forearm.transform.localScale = foreScale;
        if (handTarget) handTarget.localRotation = neutralHandLocalRotation;
    }

    // Kept compatible with BossController's sweep hit detection.
    public bool TryGetPose(Vector2 requestedHand, out Vector2 a, out Vector2 elbow, out Vector2 wrist)
    {
        a = elbow = wrist = Vector2.zero;
        if (!Ready || !Calibrate(handTarget.position)) return false;
        a = shoulderPivot.position;
        if (depthSlam)
        {
            elbow = a + ProjectBone(neutralUpper, upperPitch);
            wrist = elbow + ProjectBone(neutralFore, forePitch);
            return true;
        }
        Vector2 d = requestedHand - a;
        if (d.sqrMagnitude < 0.00001f) return false;
        Vector2 dir = d.normalized;
        Vector2 normal = new Vector2(-dir.y, dir.x);
        float distance = Mathf.Clamp(d.magnitude, Mathf.Abs(upperLength - foreLength) + 0.0001f, upperLength + foreLength);
        wrist = a + dir * distance;
        float along = (upperLength * upperLength - foreLength * foreLength + distance * distance) / (2f * distance);
        float height = Mathf.Sqrt(Mathf.Max(0f, upperLength * upperLength - along * along));
        elbow = a + dir * along + normal * height * bendSign;
        return true;
    }

    private void OnDisable() { ClearSlamDepthPose(); }

    private static void SetPose(SpriteRenderer part, Vector2 a, Vector2 b, Vector2 offset, float angleOffset)
    {
        float angle = Angle(b - a);
        Vector2 mid = (a + b) * 0.5f + Rotate(offset, angle);
        part.transform.position = new Vector3(mid.x, mid.y, part.transform.position.z);
        part.transform.rotation = Quaternion.Euler(0f, 0f, angle + angleOffset);
    }
}
