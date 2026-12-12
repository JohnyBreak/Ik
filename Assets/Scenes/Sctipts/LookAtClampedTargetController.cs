using UnityEngine;

[DisallowMultipleComponent]
public class LookAtClampedTargetController : MonoBehaviour
{
    [Header("Реальная цель")]
    [SerializeField] private Transform target;

    [Header("Суррогатная цель")]
    [Tooltip("Этот трансформ должен быть назначен в Source Objects каждого MultiAimConstraint " +
             "(вес 1). Скрипт двигает его каждый кадр — констрейнты смотрят сюда.")]
    [SerializeField] private Transform surrogateTarget;

    [Header("Референс для расчёта углов")]
    [Tooltip("Если null — используется сам контроллер. Ориентация задаёт «прямо перед», " +
             "позиция — точку отсчёта углов.")]
    [SerializeField] private Transform reference;

    [Header("Анатомические лимиты (half-angle, градусы)")]
    [SerializeField] private float maxYawLeft = 80f;
    [SerializeField] private float maxYawRight = 80f;
    [SerializeField] private float maxPitchUp = 50f;
    [SerializeField] private float maxPitchDown = 50f;

    [Header("Плавность")]
    [SerializeField] private float surrogateSharpness = 8f;
    [SerializeField] private float surrogateDistance = 10f;

    [Header("Гистерезис")]
    [Range(0f, 1f)] [SerializeField] private float yawSideHysteresis = 0.08f;
    [Range(0f, 1f)] [SerializeField] private float zSideHysteresis = 0.05f;

    private int yawSide = 1;
    private bool isBehindState;
    private float currentYaw;
    private float currentPitch;
    private bool isCrossingYaw;
    private bool initialized;

    private void Awake()
    {
        if (reference == null) reference = transform;
    }

    private void Update()
    {
        if (target == null || reference == null || surrogateTarget == null) return;

        Vector3 toTargetWorld = target.position - reference.position;
        if (toTargetWorld.sqrMagnitude < 1e-6f) return;

        Vector3 localDir = reference.InverseTransformDirection(toTargetWorld).normalized;

        float planar = new Vector2(localDir.x, localDir.z).magnitude;
        float rawPitch = Mathf.Atan2(localDir.y, Mathf.Max(planar, 1e-4f)) * Mathf.Rad2Deg;

        // Z-гистерезис
        float zBuffer = zSideHysteresis * Mathf.Max(planar, 1e-4f);
        if (localDir.z < -zBuffer) isBehindState = true;
        else if (localDir.z > zBuffer) isBehindState = false;

        // X-гистерезис
        float switchThreshold = yawSideHysteresis * Mathf.Max(planar, 1e-4f);
        if (localDir.x > switchThreshold) yawSide = 1;
        else if (localDir.x < -switchThreshold) yawSide = -1;

        // Целевой yaw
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

        if (!initialized)
        {
            currentYaw = targetYaw;
            currentPitch = targetPitch;
            isCrossingYaw = false;
            initialized = true;
        }

        // State machine: пересечение через (0,0) — только когда цель сзади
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

        if (isCrossingYaw)
        {
            bool reachedTarget = Mathf.Abs(currentYaw - targetYaw) < 2f;
            bool targetBackOnSameSide = Mathf.Abs(targetYaw) > 1f
                                        && Mathf.Abs(currentYaw) > 1f
                                        && Mathf.Sign(targetYaw) == Mathf.Sign(currentYaw);
            if (reachedTarget || targetBackOnSameSide)
                isCrossingYaw = false;
        }

        float effectivePitchTarget = isCrossingYaw ? 0f : targetPitch;

        float k = 1f - Mathf.Exp(-surrogateSharpness * Time.deltaTime);
        currentYaw   = Mathf.Lerp(currentYaw, targetYaw, k);
        currentPitch = Mathf.Lerp(currentPitch, effectivePitchTarget, k);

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
}