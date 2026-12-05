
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
    [SerializeField] private InputReader _reader;
    [Header("Ссылки")]
    public Transform cameraTransform;

    [Header("Скорости")]
    public float walkSpeed = 2f;
    public float runSpeed = 5f;
    public float aimWalkSpeed = 1.5f;      // в прицеле обычно медленнее

    [Header("Сглаживание")]
    public float speedSmoothTime = 0.15f;
    public float turnSmoothTime = 0.1f;    // поворот в обычном режиме
    public float aimTurnSmoothTime = 0.2f; // поворот в прицеле (плавнее)
    public float moveThreshold = 0.01f;

    [Header("Управление")]
    public KeyCode aimKey = KeyCode.Mouse1;
    public KeyCode runKey = KeyCode.LeftShift;

    // Наружу — пригодится оружию, HUD, IK рук и т.п.
    public MovementMode CurrentMode { get; private set; } = MovementMode.Normal;
    public bool IsAiming => CurrentMode == MovementMode.Aiming;

    private CharacterController controller;
    private Animator animator;
    private float currentSpeed;
    private float turnSmoothVelocity;
    private Vector3 lastDirection = Vector3.forward;
    private Vector2 currentLocalInput; // для 2D Blend Tree

    void Start()
    {
        controller = GetComponent<CharacterController>();
        animator = GetComponent<Animator>();
        if (cameraTransform == null && Camera.main != null)
            cameraTransform = Camera.main.transform;
    }

    void Update()
    {
        // 1. Режим
        CurrentMode = _reader._aimInputDetected ? MovementMode.Aiming : MovementMode.Normal;

        // 2. Ввод и направление движения относительно камеры
        float horizontal = _reader._moveComposite.x;
        float vertical = _reader._moveComposite.y;
        Vector3 input = new Vector3(horizontal, 0f, vertical);
        Vector3 moveDirection = Vector3.zero;
        if (input.sqrMagnitude > 0.01f)
        {
            Vector3 camForward = GetCameraForwardOnPlane();
            Vector3 camRight   = Vector3.Cross(Vector3.up, camForward);
            moveDirection = (camForward * input.z + camRight * input.x).normalized;
        }

        // 3. Обновление в зависимости от режима
        if (CurrentMode == MovementMode.Aiming)
            UpdateAiming(moveDirection);
        else
            UpdateNormal(moveDirection);

        // 4. Общее перемещение — с плавным торможением
        if (currentSpeed > moveThreshold)
            controller.Move(lastDirection * currentSpeed * Time.deltaTime);
    }

    // ─── Обычный режим: разворот к направлению движения, 1D Blend Tree ───
    void UpdateNormal(Vector3 moveDirection)
    {
        float targetSpeed = 0f;
        if (moveDirection != Vector3.zero)
        {
            targetSpeed = (_reader._sprintInputDetected) ? runSpeed : walkSpeed;

            float targetAngle = Mathf.Atan2(moveDirection.x, moveDirection.z) * Mathf.Rad2Deg;
            float angle = Mathf.SmoothDampAngle(
                transform.eulerAngles.y, targetAngle,
                ref turnSmoothVelocity, turnSmoothTime);
            transform.rotation = Quaternion.Euler(0f, angle, 0f);

            lastDirection = moveDirection;
        }

        currentSpeed = Mathf.Lerp(currentSpeed, targetSpeed, Time.deltaTime / speedSmoothTime);

        // Плавно уводим 2D-ввод в ноль, чтобы при входе в прицел не было рывка
        currentLocalInput = Vector2.Lerp(currentLocalInput, Vector2.zero, Time.deltaTime / speedSmoothTime);

        animator.SetFloat("Speed",  currentSpeed);
        animator.SetFloat("InputX", currentLocalInput.x);
        animator.SetFloat("InputY", currentLocalInput.y);
        animator.SetBool ("isAiming", false);
    }

    // ─── Режим прицеливания: корпус смотрит по камере, стрейф в 8 направлений ───
    void UpdateAiming(Vector3 moveDirection)
    {
        // 1. Поворот в сторону камеры (yaw)
        Vector3 camForward = GetCameraForwardOnPlane();
        float targetAngle = Mathf.Atan2(camForward.x, camForward.z) * Mathf.Rad2Deg;
        float angle = Mathf.SmoothDampAngle(
            transform.eulerAngles.y, targetAngle,
            ref turnSmoothVelocity, aimTurnSmoothTime);
        transform.rotation = Quaternion.Euler(0f, angle, 0f);

        // 2. Скорость — только aimWalkSpeed
        float targetSpeed = moveDirection != Vector3.zero ? aimWalkSpeed : 0f;
        currentSpeed = Mathf.Lerp(currentSpeed, targetSpeed, Time.deltaTime / speedSmoothTime);

        if (moveDirection != Vector3.zero)
            lastDirection = moveDirection;

        // 3. Направление в локальных координатах персонажа — для 2D Blend Tree
        Vector3 local = transform.InverseTransformDirection(moveDirection); // x — вправо, z — вперёд
        Vector2 targetLocal = new Vector2(local.x, local.z);
        currentLocalInput = Vector2.Lerp(currentLocalInput, targetLocal, Time.deltaTime / speedSmoothTime);

        animator.SetFloat("Speed",  currentSpeed);
        animator.SetFloat("InputX", currentLocalInput.x);
        animator.SetFloat("InputY", currentLocalInput.y);
        animator.SetBool ("isAiming", true);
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