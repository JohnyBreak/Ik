using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations.Rigging;

[DisallowMultipleComponent]
public class LookAtClampedTargetController : MonoBehaviour
{
    [Header("Реальная цель")]
    public Transform target;

    [Header("Констрейнты (порядок не важен)")]
    public List<MultiAimConstraint> constraints = new List<MultiAimConstraint>();

    [Header("Автоназначение источника")]
    public bool autoAssignSources = true;
    public Transform manualSurrogateTarget;

    [Header("Референс для расчёта углов")]
    public Transform reference;

    [Header("Анатомические лимиты (half-angle, градусы)")]
    public float maxYawLeft = 80f;
    public float maxYawRight = 80f;
    public float maxPitchUp = 50f;
    public float maxPitchDown = 50f;

    [Header("Плавность")]
    public float surrogateSharpness = 8f;
    public float surrogateDistance = 10f;

    [Header("Гистерезис")]
    [Range(0f, 1f)] public float yawSideHysteresis = 0.08f;
    [Range(0f, 1f)] public float zSideHysteresis = 0.05f;

    private Transform surrogateTarget;
    private int yawSide = 1;
    private bool isBehindState;
    private float currentYaw;
    private float currentPitch;
    private bool isCrossingYaw;
    private bool initialized;

    private void Awake()
    {
        if (reference == null) reference = transform;

        if (autoAssignSources)
        {
            var go = new GameObject("__ClampedLookTarget");
            go.hideFlags = HideFlags.DontSave;
            surrogateTarget = go.transform;
        }
        else
        {
            surrogateTarget = manualSurrogateTarget;
        }
    }

    private void Start()
    {
        if (autoAssignSources && surrogateTarget != null)
            AssignSurrogateAsSource();
    }

    private void AssignSurrogateAsSource()
    {
        bool changed = false;
        foreach (var c in constraints)
        {
            if (c == null) continue;
            var sources = c.data.sourceObjects;
            sources.Clear();
            sources.Add(new WeightedTransform(surrogateTarget, 1f));
            c.data.sourceObjects = sources;
            changed = true;
        }

        if (changed)
        {
            var rigBuilder = GetComponent<RigBuilder>();
            if (rigBuilder == null) rigBuilder = GetComponentInParent<RigBuilder>();
            if (rigBuilder != null) rigBuilder.Build();
        }
    }

    private void Update()
    {
        if (target == null || reference == null || surrogateTarget == null) return;

        Vector3 toTargetWorld = target.position - reference.position;
        if (toTargetWorld.sqrMagnitude < 1e-6f) return;

        Vector3 localDir = reference.InverseTransformDirection(toTargetWorld).normalized;

        float planar = new Vector2(localDir.x, localDir.z).magnitude;
        float rawPitch = Mathf.Atan2(localDir.y, Mathf.Max(planar, 1e-4f)) * Mathf.Rad2Deg;

        // Z-гистерезис: фронт/тыл не дёргается на границе z≈0
        float zBuffer = zSideHysteresis * Mathf.Max(planar, 1e-4f);
        if (localDir.z < -zBuffer) isBehindState = true;
        else if (localDir.z > zBuffer) isBehindState = false;

        // X-гистерезис: сторона не переключается от шума
        float switchThreshold = yawSideHysteresis * Mathf.Max(planar, 1e-4f);
        if (localDir.x > switchThreshold) yawSide = 1;
        else if (localDir.x < -switchThreshold) yawSide = -1;

        // Целевой yaw (после клиппинга)
        float targetYaw;
        if (!isBehindState)
        {
            float yaw = Mathf.Atan2(localDir.x, localDir.z) * Mathf.Rad2Deg;
            targetYaw = Mathf.Clamp(yaw, -maxYawRight, maxYawLeft);
        }
        else
        {
            targetYaw = yawSide > 0 ? maxYawLeft : -maxYawRight;
        }

        float targetPitch = Mathf.Clamp(rawPitch, -maxPitchDown, maxPitchUp);

        // ─── Инициализация на первом кадре ───
        if (!initialized)
        {
            currentYaw = targetYaw;
            currentPitch = targetPitch;
            isCrossingYaw = false;
            initialized = true;
        }

        // ─── State machine: пересечение через (yaw=0, pitch=0) ───
        // Включается ТОЛЬКО когда цель сзади (isBehindState) и стороны разные.
        if (!isCrossingYaw)
        {
            if (isBehindState
                && Mathf.Abs(targetYaw) > 1f
                && Mathf.Abs(currentYaw) > 1f
                && Mathf.Sign(targetYaw) != Mathf.Sign(currentYaw))
            {
                isCrossingYaw = true;
            }
        }

        // Завершение: доехали до цели, или цель вернулась на ту же сторону
        if (isCrossingYaw)
        {
            bool reachedTarget = Mathf.Abs(currentYaw - targetYaw) < 2f;
            bool targetBackOnSameSide = Mathf.Abs(targetYaw) > 1f
                                        && Mathf.Abs(currentYaw) > 1f
                                        && Mathf.Sign(targetYaw) == Mathf.Sign(currentYaw);
            if (reachedTarget || targetBackOnSameSide)
                isCrossingYaw = false;
        }

        // ★ Только при пересечении цель по pitch принудительно 0 —
        //   голова проходит через (0,0), а не через верх/низ.
        float effectivePitchTarget = isCrossingYaw ? 0f : targetPitch;

        // Плавное сглаживание независимых скаляров yaw и pitch
        float k = 1f - Mathf.Exp(-surrogateSharpness * Time.deltaTime);
        currentYaw   = Mathf.Lerp(currentYaw, targetYaw, k);
        currentPitch = Mathf.Lerp(currentPitch, effectivePitchTarget, k);

        // Сборка направления из сферических координат
        float yawRad   = currentYaw   * Mathf.Deg2Rad;
        float pitchRad = currentPitch * Mathf.Deg2Rad;
        Vector3 dir;
        dir.x = Mathf.Sin(yawRad) * Mathf.Cos(pitchRad);
        dir.z = Mathf.Cos(yawRad) * Mathf.Cos(pitchRad);
        dir.y = Mathf.Sin(pitchRad);

        surrogateTarget.position = reference.position
            + reference.TransformDirection(dir) * surrogateDistance;
    }

    private void OnValidate()
    {
        if (maxYawLeft < 0f) maxYawLeft = 0f;
        if (maxYawRight < 0f) maxYawRight = 0f;
        if (maxPitchUp < 0f) maxPitchUp = 0f;
        if (maxPitchDown < 0f) maxPitchDown = 0f;
        if (maxYawLeft > 179f) maxYawLeft = 179f;
        if (maxYawRight > 179f) maxYawRight = 179f;
        if (maxPitchUp > 89f) maxPitchUp = 89f;
        if (maxPitchDown > 89f) maxPitchDown = 89f;
        if (surrogateSharpness < 0f) surrogateSharpness = 0f;
        if (surrogateDistance < 0.1f) surrogateDistance = 0.1f;
    }

    private void OnDestroy()
    {
        if (surrogateTarget != null && autoAssignSources)
            Destroy(surrogateTarget.gameObject);
    }
}