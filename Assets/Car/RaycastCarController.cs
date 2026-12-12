using UnityEngine;

[System.Serializable]
public class Wheel
{
    public Transform wheelModel;        // Визуальная модель колеса
    public Transform rayOrigin;         // Точка, из которой пускается луч (обычно центр колеса)
    public bool isFrontWheel;
    public bool isLeftWheel;

    [HideInInspector] public float compression;      // Текущее сжатие подвески
    [HideInInspector] public float springVelocity;   // Скорость сжатия/отбоя
    [HideInInspector] public float previousCompression;
    [HideInInspector] public bool isGrounded;
    [HideInInspector] public RaycastHit hit;
}

public class RaycastCarController : MonoBehaviour
{
    [Header("Wheels")]
    public Wheel[] wheels = new Wheel[4];
    public LayerMask groundMask;

    [Header("Suspension")]
    public float restLength = 0.5f;          // Длина подвески в свободном состоянии
    public float springTravel = 0.3f;         // Максимальный ход подвески
    public float springStiffness = 35000f;    // Жёсткость пружины
    public float damperStiffness = 4500f;     // Жёсткость демпфера
    public float wheelRadius = 0.35f;

    [Header("Engine & Speed")]
    public float maxSpeed = 50f;             // м/с (примерно 180 км/ч)
    public float maxReverseSpeed = 15f;
    public float accelerationForce = 25000f;
    public float brakeForce = 30000f;
    public float drag = 0.5f;
    public float rollingResistance = 5f;

    [Header("Steering")]
    public float maxSteerAngle = 30f;
    public float steerSpeed = 5f;

    [Header("Arcade Handling")]
    public float downforce = 500f;           // Прижимная сила (для стабильности на скорости)
    public float turnGrip = 1.2f;             // Боковое сцепление (аркадный параметр)

    // Внутренние переменные
    private float currentSpeed;
    private float steerInput;
    private float throttleInput;
    private float brakeInput;
    private Vector3 velocity;
    private Vector3 angularVelocity;
    private float currentSteerAngle;
    private Transform carTransform;

    void Start()
    {
        carTransform = transform;
        // Инициализация колёс
        foreach (var wheel in wheels)
        {
            if (wheel.rayOrigin == null)
                wheel.rayOrigin = wheel.wheelModel;
        }
    }

    void Update()
    {
        // Считывание ввода (старая система Input)
        steerInput = Input.GetAxis("Horizontal");
        throttleInput = Input.GetAxis("Vertical");
        brakeInput = Input.GetKey(KeyCode.Space) ? 1f : 0f;

        // Плавный поворот руля
        float targetSteer = steerInput * maxSteerAngle;
        currentSteerAngle = Mathf.Lerp(currentSteerAngle, targetSteer, steerSpeed * Time.deltaTime);

        // Визуальный поворот передних колёс
        foreach (var wheel in wheels)
        {
            if (wheel.isFrontWheel && wheel.wheelModel != null)
            {
                wheel.wheelModel.localRotation = Quaternion.Euler(0f, currentSteerAngle, 0f);
            }
        }
    }

    void FixedUpdate()
    {
        // 1. Обновление подвески для каждого колеса
        UpdateSuspension();

        // 2. Расчёт сил, действующих на кузов
        Vector3 totalForce = Vector3.zero;
        Vector3 totalTorque = Vector3.zero;

        foreach (var wheel in wheels)
        {
            if (!wheel.isGrounded) continue;

            // Сила подвески направлена вверх относительно кузова
            Vector3 suspensionForce = carTransform.up * (wheel.compression * springStiffness + wheel.springVelocity * damperStiffness);

            // Точка приложения силы — позиция колеса в мире
            Vector3 forcePoint = wheel.rayOrigin.position;

            // Добавляем силу подвески
            totalForce += suspensionForce;

            // Крутящий момент от силы подвески (для крена и тангажа)
            Vector3 leverArm = forcePoint - carTransform.position;
            totalTorque += Vector3.Cross(leverArm, suspensionForce);
        }

        // 3. Прижимная сила (downforce) для стабильности на скорости
        totalForce += -carTransform.up * downforce * Mathf.Abs(currentSpeed);

        // 4. Сила тяги и торможения (упрощённо)
        Vector3 forwardForce = carTransform.forward * (throttleInput * accelerationForce);
        Vector3 brakeForceVec = carTransform.forward * (brakeInput * brakeForce * Mathf.Sign(currentSpeed));

        // Применяем тягу/торможение только если есть контакт с землёй
        bool anyGrounded = false;
        foreach (var wheel in wheels) if (wheel.isGrounded) anyGrounded = true;

        if (anyGrounded)
        {
            totalForce += forwardForce - brakeForceVec;

            // Сопротивление качению (rolling resistance)
            totalForce -= velocity.normalized * rollingResistance * velocity.magnitude;
        }

        // 5. Аэродинамическое сопротивление
        totalForce -= velocity.normalized * drag * velocity.magnitude * velocity.magnitude;

        // 6. Интеграция скорости и положения
        // Масса кузова (можно вынести в инспектор)
        float mass = 1500f; // кг
        Vector3 acceleration = totalForce / mass;
        velocity += acceleration * Time.fixedDeltaTime;

        // 7. Ограничение максимальной скорости
        if (currentSpeed > maxSpeed && Vector3.Dot(velocity, carTransform.forward) > 0)
        {
            velocity = carTransform.forward * maxSpeed + Vector3.ProjectOnPlane(velocity, carTransform.forward);
        }
        else if (currentSpeed < -maxReverseSpeed && Vector3.Dot(velocity, carTransform.forward) < 0)
        {
            velocity = -carTransform.forward * maxReverseSpeed + Vector3.ProjectOnPlane(velocity, carTransform.forward);
        }

        // Перемещение кузова
        carTransform.position += velocity * Time.fixedDeltaTime;

        // 8. Угловая динамика (повороты)
        // Упрощённая аркадная модель: поворот вокруг Y пропорционален скорости и вводу
        float speedFactor = Mathf.Clamp01(currentSpeed / 5f); // На малой скорости руль слабее
        float turnRate = currentSteerAngle * turnGrip * speedFactor * Time.fixedDeltaTime;
        carTransform.Rotate(0f, turnRate, 0f);

        // 9. Стабилизация крена и тангажа (простое демпфирование угловой скорости)
        // В реальной игре здесь можно добавить более сложную логику
        Vector3 torque = totalTorque;
        angularVelocity += torque / mass * Time.fixedDeltaTime; // Упрощённо
        angularVelocity *= 0.9f; // Демпфирование
        carTransform.Rotate(angularVelocity * Mathf.Rad2Deg * Time.fixedDeltaTime, Space.World);

        // 10. Обновление визуального положения колёс по вертикали (относительно кузова)
        foreach (var wheel in wheels)
        {
            if (wheel.isGrounded && wheel.wheelModel != null)
            {
                // Позиция колеса по Y относительно кузова
                Vector3 localPos = wheel.wheelModel.localPosition;
                localPos.y = -restLength + wheel.compression;
                wheel.wheelModel.localPosition = localPos;
            }
        }

        // Обновляем текущую скорость для следующего кадра
        currentSpeed = Vector3.Dot(velocity, carTransform.forward);
    }

    void UpdateSuspension()
    {
        foreach (var wheel in wheels)
        {
            Vector3 rayDir = -carTransform.up; // Луч вниз относительно кузова
            float maxRayLength = restLength + springTravel + wheelRadius;

            if (Physics.Raycast(wheel.rayOrigin.position, rayDir, out RaycastHit hit, maxRayLength, groundMask))
            {
                wheel.isGrounded = true;
                wheel.hit = hit;

                // Дистанция от точки крепления до земли минус радиус колеса
                float distanceToGround = hit.distance - wheelRadius;
                // Сжатие = restLength - расстояние до земли (чем ближе земля, тем больше сжатие)
                float targetCompression = restLength - distanceToGround;
                targetCompression = Mathf.Clamp(targetCompression, 0f, springTravel);

                wheel.previousCompression = wheel.compression;
                wheel.compression = Mathf.Lerp(wheel.compression, targetCompression, Time.fixedDeltaTime * 20f); // Сглаживание

                // Скорость сжатия (для демпфера)
                wheel.springVelocity = (wheel.compression - wheel.previousCompression) / Time.fixedDeltaTime;
            }
            else
            {
                wheel.isGrounded = false;
                wheel.compression = 0f;
                wheel.springVelocity = 0f;
            }
        }
    }

    // Визуализация лучей в редакторе
    void OnDrawGizmosSelected()
    {
        if (wheels == null) return;
        if (carTransform == null) return;
        
        foreach (var wheel in wheels)
        {
            if (wheel.rayOrigin == null) continue;
            Gizmos.color = wheel.isGrounded ? Color.green : Color.red;
            Vector3 start = wheel.rayOrigin.position;
            Vector3 end = start + -carTransform.up * (restLength + springTravel + wheelRadius);
            Gizmos.DrawLine(start, end);
        }
    }
}
