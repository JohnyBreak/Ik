using Synty.AnimationBaseLocomotion.Samples.InputSystem;
using UnityEngine;

[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(Animator))]
public class PlayerMovement : MonoBehaviour
{
    [SerializeField] private InputReader _reader;
    [Header("Ссылки")] public Transform cameraTransform; // Камера (или Cinemachine). Если пусто — Camera.main

    [Header("Скорости")] public float walkSpeed = 2f;
    public float runSpeed = 5f;

    [Header("Сглаживание")] public float speedSmoothTime = 0.15f; // Сглаживание скорости/анимации
    public float turnSmoothTime = 0.1f; // Сглаживание поворота персонажа
    public float moveThreshold = 0.01f; // Порог, ниже которого персонаж стоит

    private CharacterController controller;
    private Animator animator;
    private float currentSpeed;
    private float turnSmoothVelocity;
    private Vector3 lastDirection = Vector3.forward;

    void Start()
    {
        controller = GetComponent<CharacterController>();
        animator = GetComponent<Animator>();

        if (cameraTransform == null && Camera.main != null)
            cameraTransform = Camera.main.transform;
    }

    void Update()
    {
        // 1. Ввод (сырой, чтобы не было инерции у Input.GetAxis)
        float horizontal = _reader._moveComposite.x;
        float vertical = _reader._moveComposite.y;
        Vector3 input = new Vector3(horizontal, 0f, vertical);

        // 2. Направление движения относительно камеры
        Vector3 moveDirection = Vector3.zero;
        if (input.sqrMagnitude > 0.01f)
        {
            Vector3 camForward = GetCameraForwardOnPlane();
            Vector3 camRight = Vector3.Cross(Vector3.up, camForward); // правый вектор камеры

            // input.z — вперёд/назад относительно камеры, input.x — вправо/влево
            moveDirection = (camForward * input.z + camRight * input.x).normalized;
        }

        // 3. Целевая скорость и поворот персонажа к направлению движения
        float targetSpeed = 0f;
        if (moveDirection != Vector3.zero)
        {
            targetSpeed = (_reader._sprintInputDetected)
                ? runSpeed
                : walkSpeed;
            // Плавный поворот в сторону движения
            float targetAngle = Mathf.Atan2(moveDirection.x, moveDirection.z) * Mathf.Rad2Deg;
            float angle = Mathf.SmoothDampAngle(
                transform.eulerAngles.y, targetAngle,
                ref turnSmoothVelocity, turnSmoothTime);
            transform.rotation = Quaternion.Euler(0f, angle, 0f);

            lastDirection = moveDirection; // для плавного торможения
        }

        // 4. Плавно тянем скорость (это же сглаживает Blend Tree)
        currentSpeed = Mathf.Lerp(currentSpeed, targetSpeed, Time.deltaTime / speedSmoothTime);
        animator.SetFloat("Speed", currentSpeed);

        // 5. Движение: пока скорость выше порога — едем в последнем направлении
        if (currentSpeed > moveThreshold)
        {
            controller.Move(lastDirection * (currentSpeed * Time.deltaTime));
        }
    }

    // Возвращает forward камеры, спроецированный на горизонтальную плоскость
    private Vector3 GetCameraForwardOnPlane()
    {
        if (cameraTransform == null) return Vector3.forward;

        Vector3 f = cameraTransform.forward;
        f.y = 0f;

        // Камера смотрит строго вниз/вверх — фолбэк на мировую ось
        if (f.sqrMagnitude < 0.0001f) return Vector3.forward;
        return f.normalized;
    }
}