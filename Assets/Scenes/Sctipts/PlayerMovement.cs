//[SerializeField] private InputReader _reader;
//float horizontal = _reader._moveComposite.x;
//float vertical = _reader._moveComposite.y;
//targetSpeed = (_reader._sprintInputDetected)
//    ? runSpeed
//    : walkSpeed;

using Synty.AnimationBaseLocomotion.Samples.InputSystem;
using UnityEngine;

namespace Scenes
{
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(Animator))]
    public class PlayerMovement : MonoBehaviour
    {
        private static readonly int InputY = Animator.StringToHash("InputY");
        private static readonly int Aiming = Animator.StringToHash("isAiming");
        private static readonly int Turning = Animator.StringToHash("isTurning");
        private static readonly int TurnAngle = Animator.StringToHash("TurnAngle");
        private static readonly int Speed = Animator.StringToHash("Speed");
        private static readonly int InputX = Animator.StringToHash("InputX");

        public enum MovementMode
        {
            Normal,
            Aiming
        }

        // ─────────────────────────────────────────────
        // ИНСПЕКТОР
        // ─────────────────────────────────────────────

        [Header("Ссылки")] [SerializeField]
        private Transform cameraTransform; // Камера или Cinemachine. Если пусто — Camera.main

        [SerializeField] private InputReader _reader;
        [Header("Скорости")] [SerializeField] private float walkSpeed = 2f;
        [SerializeField] private float runSpeed = 5f;
        [SerializeField] private float aimWalkSpeed = 1.5f;

        [Header("Сглаживание")] [SerializeField]
        private float speedSmoothTime = 0.15f;

        [SerializeField] private float turnSmoothTime = 0.10f;
        [SerializeField] private float aimTurnSmoothTime = 0.20f;
        [SerializeField] private float moveThreshold = 0.01f;

        [Header("Turn In Place")]
        [SerializeField] private bool _useTurnAnimation;
        [SerializeField] private bool _ignoreSmoothTurn;
        [SerializeField] private bool _ignoreTurnTreshold;
        
        [SerializeField] private float turnInPlaceEnter = 50f; // вход в поворот по большому углу
        [SerializeField] private float turnInPlaceExit = 15f; // выход по малому (гистерезис)
        [SerializeField] private float turnInPlaceSpeed = 180f; // °/с — синхронизация с анимацией
        [SerializeField] private float turnLayerFadeSpeed = 6f; // скорость нарастания/гашения веса слоя

        [Header("Имена слоёв в Animator")] [SerializeField]
        private string aimingLayerName = "Aiming Layer";

        [SerializeField] private string turnLayerName = "Turn Layer";

        [SerializeField, Range(-180f, 180f)] private float aimYawOffset = 0f;
        [SerializeField] private float fastRotationThreshold = 200f;

        [SerializeField] private bool _test;
        [SerializeField] private bool _isTestAiming;
        
        // ─────────────────────────────────────────────
        // ПУБЛИЧНЫЕ СВОЙСТВА (для HUD, оружия, IK и т.п.)
        // ─────────────────────────────────────────────

        public MovementMode CurrentMode { get; private set; } = MovementMode.Normal;
        public bool IsAiming => CurrentMode == MovementMode.Aiming;
        public bool IsTurning => isTurning;

        // ─────────────────────────────────────────────
        // ПРИВАТНОЕ СОСТОЯНИЕ
        // ─────────────────────────────────────────────

        private CharacterController controller;
        private Animator animator;

        private float currentSpeed;
        private float turnSmoothVelocity;
        private Vector3 lastDirection = Vector3.forward;
        private Vector2 currentLocalInput;

        private bool isTurning;
        private float turnLayerWeight;

        private int aimingLayerIndex = -1;
        private int turnLayerIndex = -1;

        private float previousCamYaw;
        private bool hasPreviousCamYaw;
        private float cameraYawSpeed;

        // ─────────────────────────────────────────────
        // START
        // ─────────────────────────────────────────────

        public void SetAimOffset(float offset)
        {
            aimYawOffset = Mathf.Clamp(offset, -180, 180);
        }

        void Start()
        {
            controller = GetComponent<CharacterController>();
            animator = GetComponent<Animator>();

            if (cameraTransform == null && Camera.main != null)
                cameraTransform = Camera.main.transform;

            aimingLayerIndex = animator.GetLayerIndex(aimingLayerName);
            turnLayerIndex = animator.GetLayerIndex(turnLayerName);

            if (aimingLayerIndex < 0)
                Debug.LogWarning($"[PlayerMovement] Слой '{aimingLayerName}' не найден в Animator.");
            if (turnLayerIndex < 0)
                Debug.LogWarning($"[PlayerMovement] Слой '{turnLayerName}' не найден в Animator.");

            // На старте гасим вес служебных слоёв, чтобы контролировать их только из кода
            if (aimingLayerIndex >= 0) animator.SetLayerWeight(aimingLayerIndex, 0f);
            if (turnLayerIndex >= 0) animator.SetLayerWeight(turnLayerIndex, 0f);
        }

        // ─────────────────────────────────────────────
        // UPDATE
        // ─────────────────────────────────────────────

        void Update()
        {
            // ← НОВОЕ: отслеживаем угловую скорость камеры каждый кадр.
            // Нужно, чтобы при быстром вращении мыши корпус не отставал.
            Vector3 camFwd = GetCameraForwardOnPlane();
            float camYawNow = Mathf.Atan2(camFwd.x, camFwd.z) * Mathf.Rad2Deg;
            cameraYawSpeed = hasPreviousCamYaw
                ? Mathf.Abs(Mathf.DeltaAngle(previousCamYaw, camYawNow)) / Mathf.Max(Time.deltaTime, 1e-4f)
                : 0f;
            previousCamYaw = camYawNow;
            hasPreviousCamYaw = true;
            //Debug.Log(cameraYawSpeed);

            // 1. Режим
            CurrentMode = _reader._aimInputDetected ? MovementMode.Aiming : MovementMode.Normal;

            if (_test)
            {
                CurrentMode = _isTestAiming ? MovementMode.Aiming : MovementMode.Normal;
            }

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
                Vector3 camRight = Vector3.Cross(Vector3.up, camForward);
                moveDirection = (camForward * input.z + camRight * input.x).normalized;
            }

            // 3. Логика режима
            if (CurrentMode == MovementMode.Aiming)
            {
                UpdateAiming(moveDirection);
                //FadeAimingLayer(1f);
            }
            else
            {
                UpdateNormal(moveDirection);
                //FadeAimingLayer(0f);
            }

            // 4. Общее перемещение с плавным торможением
            if (currentSpeed <= moveThreshold)
            {
                return;
            }

            var motion = lastDirection * (currentSpeed * Time.deltaTime);
            //transform.position += motion;
            controller.Move(motion);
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

            animator.SetFloat(Speed, currentSpeed);
            animator.SetFloat(InputX, currentLocalInput.x);
            animator.SetFloat(InputY, currentLocalInput.y);
            animator.SetBool(Aiming, false);
            animator.SetBool(Turning, false);
            animator.SetFloat(TurnAngle, 0f);
        }

        // ─────────────────────────────────────────────
        // РЕЖИМ ПРИЦЕЛИВАНИЯ
        // ─────────────────────────────────────────────

        void UpdateAiming(Vector3 moveDirection)
        {
            bool hasMoveInput = moveDirection != Vector3.zero;

            Vector3 camForward = GetCameraForwardOnPlane();
            float camYaw = Mathf.Atan2(camForward.x, camForward.z) * Mathf.Rad2Deg;

            float aimOffset = aimYawOffset;//hasMoveInput ? 0f : aimYawOffset;
            float targetAngle = camYaw + aimOffset;

            float currentAngle = transform.eulerAngles.y;
            float deltaYaw = Mathf.DeltaAngle(currentAngle, targetAngle);

            // ─── 1. Движение: тело следует за камерой без оффсета ───
            if (hasMoveInput)
            {
                if (isTurning)
                {
                    isTurning = false;
                    animator.SetBool("isTurning", false);
                    animator.SetFloat("TurnAngle", 0f);
                }

                FadeTurnLayer(0f);

                float angle = RotateBodyTowards(currentAngle, targetAngle);
                transform.rotation = Quaternion.Euler(0f, angle, 0f);

                currentSpeed = Mathf.Lerp(currentSpeed, aimWalkSpeed, Time.deltaTime / speedSmoothTime);
                lastDirection = moveDirection;

                Vector3 local = transform.InverseTransformDirection(moveDirection);
                currentLocalInput = Vector2.Lerp(
                    currentLocalInput,
                    new Vector2(local.x, local.z),
                    Time.deltaTime / speedSmoothTime);

                animator.SetFloat("Speed", currentSpeed);
                animator.SetFloat("InputX", currentLocalInput.x);
                animator.SetFloat("InputY", currentLocalInput.y);
                animator.SetBool("isAiming", true);
                animator.SetBool("isTurning", false);
                return;
            }


            // ─── 2. Гистерезис входа/выхода из Turn In Place ───
            float absYaw = Mathf.Abs(deltaYaw);
            if (!isTurning && absYaw > turnInPlaceEnter)
                isTurning = true;
            else if (isTurning && absYaw < turnInPlaceExit)
                isTurning = false;

            if (_ignoreTurnTreshold)
            {
                isTurning = false;
                float angle = RotateBodyTowards(currentAngle, targetAngle);
                transform.rotation = Quaternion.Euler(0f, angle, 0f);
            }

            // ─── 3. Turn In Place: тело догоняет камеру ───
            if (isTurning)
            {
                FadeTurnLayer(1f);
                if (_useTurnAnimation)
                {
                    animator.SetFloat("TurnAngle", deltaYaw, 0.1f, Time.deltaTime);
                    animator.SetBool("isTurning", true);
                }
                
                // ← ИЗМЕНЕНО: скорость вращения зависит от скорости камеры.
                // Быстрая камера — тело крутится с её скоростью (без отставания).
                // Медленная — с темпом анимации turnInPlaceSpeed.
                float rotSpeed;
                if (_useTurnAnimation)
                {
                    if (cameraYawSpeed > fastRotationThreshold)
                    {
                        rotSpeed = cameraYawSpeed;
                        turnSmoothVelocity = 0f; // сброс, чтобы при выходе не было рывка
                    }
                    else
                    {
                        rotSpeed = turnInPlaceSpeed;
                    }
                }
                else
                {
                    rotSpeed = cameraYawSpeed;
                    turnSmoothVelocity = 0f;
                }
                
                float step = rotSpeed * Time.deltaTime;
                float newAngle = Mathf.MoveTowardsAngle(currentAngle, targetAngle, step);
                transform.rotation = Quaternion.Euler(0f, newAngle, 0f);

                currentSpeed = Mathf.Lerp(currentSpeed, 0f, Time.deltaTime / speedSmoothTime);
                currentLocalInput = Vector2.Lerp(currentLocalInput, Vector2.zero, Time.deltaTime / speedSmoothTime);

                animator.SetFloat("Speed", currentSpeed);
                animator.SetFloat("InputX", currentLocalInput.x);
                animator.SetFloat("InputY", currentLocalInput.y);
                animator.SetBool("isAiming", true);
                return;
            }

            // ─── 4. AimIdle: тело НЕ поворачивается ───
            FadeTurnLayer(0f);

            // ← КЛЮЧЕВОЕ: здесь больше НЕТ SmoothDampAngle / MoveTowardsAngle.
            // transform.rotation остаётся неизменным, пока камера не уйдёт
            // за turnInPlaceEnter. Внутри порога — мёртвая зона без реакции.

            currentSpeed = Mathf.Lerp(currentSpeed, 0f, Time.deltaTime / speedSmoothTime);
            currentLocalInput = Vector2.Lerp(currentLocalInput, Vector2.zero, Time.deltaTime / speedSmoothTime);

            animator.SetFloat("TurnAngle", 0f);
            animator.SetBool("isTurning", false);
            animator.SetFloat("Speed", currentSpeed);
            animator.SetFloat("InputX", currentLocalInput.x);
            animator.SetFloat("InputY", currentLocalInput.y);
            animator.SetBool("isAiming", true);
        }

        private void ResetTurning()
        {
            if (isTurning)
            {
                isTurning = false;
                animator.SetBool(Turning, false);
                animator.SetFloat(TurnAngle, 0f);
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

        // Возвращает новый yaw корпуса. При быстром вращении камеры —
// без отставания, при медленном — с плавным SmoothDampAngle.
        private float RotateBodyTowards(float currentAngle, float targetAngle)
        {
            if (_ignoreSmoothTurn)
            {
                return targetAngle;
            }

            if (cameraYawSpeed > fastRotationThreshold)
            {
                // Сбрасываем накопленную скорость SmoothDamp, иначе при выходе
                // из быстрого поворота будет рывок/перелёт.
                turnSmoothVelocity = 0f;
                float step = cameraYawSpeed * Time.deltaTime;
                return Mathf.MoveTowardsAngle(currentAngle, targetAngle, step);
            }

            return Mathf.SmoothDampAngle(currentAngle, targetAngle, ref turnSmoothVelocity, aimTurnSmoothTime);
        }
    }
}