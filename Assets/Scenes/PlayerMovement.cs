
//[SerializeField] private InputReader _reader;
//float horizontal = _reader._moveComposite.x;
//float vertical = _reader._moveComposite.y;
//targetSpeed = (_reader._sprintInputDetected)
//    ? runSpeed
//    : walkSpeed;

using Synty.AnimationBaseLocomotion.Samples.InputSystem;
using UnityEngine;

[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(Animator))]
public class PlayerMovement : MonoBehaviour
{
    public enum MovementMode { Normal, Aiming }

    // ─────────────────────────────────────────────
    // ИНСПЕКТОР
    // ─────────────────────────────────────────────

    [Header("Ссылки")]
    public Transform cameraTransform;           // Камера или Cinemachine. Если пусто — Camera.main
    [SerializeField] private InputReader _reader;
    [Header("Скорости")]
    public float walkSpeed     = 2f;
    public float runSpeed      = 5f;
    public float aimWalkSpeed  = 1.5f;

    [Header("Сглаживание")]
    public float speedSmoothTime    = 0.15f;
    public float turnSmoothTime     = 0.10f;
    public float aimTurnSmoothTime  = 0.20f;
    public float moveThreshold      = 0.01f;

    [Header("Turn In Place")]
    public float turnInPlaceEnter  = 50f;     // вход в поворот по большому углу
    public float turnInPlaceExit   = 15f;     // выход по малому (гистерезис)
    public float turnInPlaceSpeed  = 180f;    // °/с — синхронизация с анимацией
    public float turnLayerFadeSpeed = 6f;     // скорость нарастания/гашения веса слоя

    [Header("Имена слоёв в Animator")]
    public string aimingLayerName = "Aiming Layer";
    public string turnLayerName   = "Turn Layer";

    // ─────────────────────────────────────────────
    // ПУБЛИЧНЫЕ СВОЙСТВА (для HUD, оружия, IK и т.п.)
    // ─────────────────────────────────────────────

    public MovementMode CurrentMode { get; private set; } = MovementMode.Normal;
    public bool IsAiming  => CurrentMode == MovementMode.Aiming;
    public bool IsTurning => isTurning;

    // ─────────────────────────────────────────────
    // ПРИВАТНОЕ СОСТОЯНИЕ
    // ─────────────────────────────────────────────

    private CharacterController controller;
    private Animator            animator;

    private float   currentSpeed;
    private float   turnSmoothVelocity;
    private Vector3 lastDirection    = Vector3.forward;
    private Vector2 currentLocalInput;

    private bool  isTurning;
    private float turnLayerWeight;

    private int aimingLayerIndex = -1;
    private int turnLayerIndex   = -1;

    // ─────────────────────────────────────────────
    // START
    // ─────────────────────────────────────────────

    void Start()
    {
        controller = GetComponent<CharacterController>();
        animator   = GetComponent<Animator>();

        if (cameraTransform == null && Camera.main != null)
            cameraTransform = Camera.main.transform;

        aimingLayerIndex = animator.GetLayerIndex(aimingLayerName);
        turnLayerIndex   = animator.GetLayerIndex(turnLayerName);

        if (aimingLayerIndex < 0)
            Debug.LogWarning($"[PlayerMovement] Слой '{aimingLayerName}' не найден в Animator.");
        if (turnLayerIndex < 0)
            Debug.LogWarning($"[PlayerMovement] Слой '{turnLayerName}' не найден в Animator.");

        // На старте гасим вес служебных слоёв, чтобы контролировать их только из кода
        if (aimingLayerIndex >= 0) animator.SetLayerWeight(aimingLayerIndex, 0f);
        if (turnLayerIndex   >= 0) animator.SetLayerWeight(turnLayerIndex, 0f);
    }

    // ─────────────────────────────────────────────
    // UPDATE
    // ─────────────────────────────────────────────

    void Update()
    {
        // 1. Режим
        CurrentMode = _reader._aimInputDetected ? MovementMode.Aiming : MovementMode.Normal;

        // 2. Ввод и направление движения относительно камеры
        float horizontal = _reader._moveComposite.x;
        float vertical = _reader._moveComposite.y;
        Vector3 input = new Vector3(
            horizontal,
            0f,
            vertical);

        Vector3 moveDirection = Vector3.zero;
        if (input.sqrMagnitude > 0.01f)
        {
            Vector3 camForward = GetCameraForwardOnPlane();
            Vector3 camRight   = Vector3.Cross(Vector3.up, camForward);
            moveDirection      = (camForward * input.z + camRight * input.x).normalized;
        }

        // 3. Логика режима
        if (CurrentMode == MovementMode.Aiming)
        {
            UpdateAiming(moveDirection);
            FadeAimingLayer(1f);
        }
        else
        {
            UpdateNormal(moveDirection);
            FadeAimingLayer(0f);
        }

        // 4. Общее перемещение с плавным торможением
        if (currentSpeed > moveThreshold)
            controller.Move(lastDirection * currentSpeed * Time.deltaTime);
    }

    // ─────────────────────────────────────────────
    // ОБЫЧНЫЙ РЕЖИМ
    // ─────────────────────────────────────────────

    void UpdateNormal(Vector3 moveDirection)
    {
        // В обычном режиме Turn In Place выключен
        ResetTurning();

        float targetSpeed = 0f;
        if (moveDirection != Vector3.zero)
        {
            targetSpeed = _reader._sprintInputDetected ? runSpeed : walkSpeed;

            float targetAngle = Mathf.Atan2(moveDirection.x, moveDirection.z) * Mathf.Rad2Deg;
            float angle = Mathf.SmoothDampAngle(
                transform.eulerAngles.y, targetAngle,
                ref turnSmoothVelocity, turnSmoothTime);
            transform.rotation = Quaternion.Euler(0f, angle, 0f);

            lastDirection = moveDirection;
        }

        currentSpeed = Mathf.Lerp(currentSpeed, targetSpeed, Time.deltaTime / speedSmoothTime);

        // 2D-параметры плавно гасим, чтобы при переходе в прицел не было рывка
        currentLocalInput = Vector2.Lerp(currentLocalInput, Vector2.zero, Time.deltaTime / speedSmoothTime);

        animator.SetFloat("Speed",    currentSpeed);
        animator.SetFloat("InputX",   currentLocalInput.x);
        animator.SetFloat("InputY",   currentLocalInput.y);
        animator.SetBool ("isAiming", false);
        animator.SetBool ("isTurning", false);
        animator.SetFloat("TurnAngle", 0f);
    }

    // ─────────────────────────────────────────────
    // РЕЖИМ ПРИЦЕЛИВАНИЯ
    // ─────────────────────────────────────────────

    void UpdateAiming(Vector3 moveDirection)
    {
        bool hasMoveInput = moveDirection != Vector3.zero;

        Vector3 camForward = GetCameraForwardOnPlane();
        float targetAngle  = Mathf.Atan2(camForward.x, camForward.z) * Mathf.Rad2Deg;
        float currentAngle = transform.eulerAngles.y;
        float deltaYaw     = Mathf.DeltaAngle(currentAngle, targetAngle);

        // ─── 1. Приоритет: движение всегда отменяет Turn In Place ───
        if (hasMoveInput)
        {
            if (isTurning)
            {
                isTurning = false;
                animator.SetBool("isTurning", false);
                animator.SetFloat("TurnAngle", 0f);
            }

            FadeTurnLayer(0f);

            // Обычный стрейф: корпус по камере, ноги — по 8-направленному Blend Tree
            float angle = Mathf.SmoothDampAngle(
                currentAngle, targetAngle, ref turnSmoothVelocity, aimTurnSmoothTime);
            transform.rotation = Quaternion.Euler(0f, angle, 0f);

            currentSpeed  = Mathf.Lerp(currentSpeed, aimWalkSpeed, Time.deltaTime / speedSmoothTime);
            lastDirection = moveDirection;

            Vector3 local = transform.InverseTransformDirection(moveDirection);
            currentLocalInput = Vector2.Lerp(
                currentLocalInput,
                new Vector2(local.x, local.z),
                Time.deltaTime / speedSmoothTime);

            animator.SetFloat("Speed",    currentSpeed);
            animator.SetFloat("InputX",   currentLocalInput.x);
            animator.SetFloat("InputY",   currentLocalInput.y);
            animator.SetBool ("isAiming", true);
            animator.SetBool ("isTurning", false);
            return;
        }

        // ─── 2. Стоим. Гистерезис: вход по большому углу, выход по малому ───
        float absYaw = Mathf.Abs(deltaYaw);

        if (!isTurning && absYaw > turnInPlaceEnter)
            isTurning = true;
        else if (isTurning && absYaw < turnInPlaceExit)
            isTurning = false;

        if (isTurning)
        {
            FadeTurnLayer(1f);

            // Угол плавно передаём в Blend Tree
            animator.SetFloat("TurnAngle", deltaYaw, 0.1f, Time.deltaTime);
            animator.SetBool ("isTurning", true);

            // Синхронный поворот трансформа
            float step     = turnInPlaceSpeed * Time.deltaTime;
            float newAngle = Mathf.MoveTowardsAngle(currentAngle, targetAngle, step);
            transform.rotation = Quaternion.Euler(0f, newAngle, 0f);

            // Гасим стрейф-параметры, чтобы AimLocomotion под слоем не «дёргался»
            currentSpeed      = Mathf.Lerp(currentSpeed, 0f, Time.deltaTime / speedSmoothTime);
            currentLocalInput = Vector2.Lerp(currentLocalInput, Vector2.zero, Time.deltaTime / speedSmoothTime);

            animator.SetFloat("Speed",    currentSpeed);
            animator.SetFloat("InputX",   currentLocalInput.x);
            animator.SetFloat("InputY",   currentLocalInput.y);
            animator.SetBool ("isAiming", true);
            return;
        }

        // ─── 3. Стоим и не крутимся: AimIdle ───
        FadeTurnLayer(0f);

        // Медленно доворачиваем корпус к камере (без анимации ног)
        float smoothAngle = Mathf.SmoothDampAngle(
            currentAngle, targetAngle, ref turnSmoothVelocity, aimTurnSmoothTime);
        transform.rotation = Quaternion.Euler(0f, smoothAngle, 0f);

        currentSpeed      = Mathf.Lerp(currentSpeed, 0f, Time.deltaTime / speedSmoothTime);
        currentLocalInput = Vector2.Lerp(currentLocalInput, Vector2.zero, Time.deltaTime / speedSmoothTime);

        animator.SetFloat("TurnAngle", 0f);
        animator.SetBool ("isTurning", false);
        animator.SetFloat("Speed",    currentSpeed);
        animator.SetFloat("InputX",   currentLocalInput.x);
        animator.SetFloat("InputY",   currentLocalInput.y);
        animator.SetBool ("isAiming", true);
    }

    private void ResetTurning()
    {
        if (isTurning)
        {
            isTurning = false;
            animator.SetBool("isTurning", false);
            animator.SetFloat("TurnAngle", 0f);
        }
        FadeTurnLayer(0f);
    }

    private void FadeAimingLayer(float target)
    {
        if (aimingLayerIndex < 0) return;
        float w = Mathf.MoveTowards(
            animator.GetLayerWeight(aimingLayerIndex),
            target,
            turnLayerFadeSpeed * Time.deltaTime);
        animator.SetLayerWeight(aimingLayerIndex, w);
    }

    private void FadeTurnLayer(float target)
    {
        if (turnLayerIndex < 0) return;
        turnLayerWeight = Mathf.MoveTowards(
            turnLayerWeight, target, turnLayerFadeSpeed * Time.deltaTime);
        animator.SetLayerWeight(turnLayerIndex, turnLayerWeight);
    }

    private Vector3 GetCameraForwardOnPlane()
    {
        if (cameraTransform == null) return Vector3.forward;
        Vector3 f = cameraTransform.forward;
        f.y = 0f;
        if (f.sqrMagnitude < 0.0001f) return Vector3.forward;
        return f.normalized;
    }
}