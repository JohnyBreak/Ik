using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations.Rigging;

public enum LookAtAxis { Both, Horizontal, Vertical }

[System.Serializable]
public class LookAtRigSettings
{
    [Tooltip("Констрейнт, весом которого управляем")]
    public MultiAimConstraint constraint;

    [Tooltip("Опциональный override. Если null — используется синтетический трансформ: " +
             "позиция = кость констрейнта, ориентация = трансформ персонажа. " +
             "Задавайте явно только если нужна своя ориентация (например, rest-поворот кости).")]
    public Transform referenceTransform;

    [Tooltip("Для X-констрейнта (pitch) — Vertical, для Y-констрейнта (yaw) — Horizontal")]
    public LookAtAxis axis = LookAtAxis.Both;

    [Header("Горизонталь: до этих углов вес = 1")]
    public float maxAngleLeft  = 70f;
    public float maxAngleRight = 70f;

    [Header("Горизонталь: после этих углов вес = 0")]
    public float zeroAngleLeft  = 120f;
    public float zeroAngleRight = 120f;

    [Header("Вертикаль: до этих углов вес = 1")]
    public float maxAngleUp   = 40f;
    public float maxAngleDown = 40f;

    [Header("Вертикаль: после этих углов вес = 0")]
    public float zeroAngleUp   = 70f;
    public float zeroAngleDown = 70f;

    [Header("Плавность")]
    [Tooltip("Скорость изменения веса. Больше = резче")]
    public float weightSharpness = 5f;

    [Range(0f, 1f)]
    [Tooltip("Максимальный вес этого констрейнта при полном попадании в цель")]
    public float weightMultiplier = 1f;

    // Внутреннее состояние
    [System.NonSerialized] public float currentWeight;
    [System.NonSerialized] public Transform cachedBone;
}

public class LookAtWeightController : MonoBehaviour
{
    [Header("Цель")]
    public Transform target;

    public string _testName;
    
    [Header("Список констрейнтов (порядок не важен)")]
    public List<LookAtRigSettings> rigs = new List<LookAtRigSettings>();

    // Один синтетический трансформ на всех — дочерний к контроллеру,
    // поэтому его мировой rotation всегда = повороту персонажа.
    private Transform sharedReference;

    private void Awake()
    {
        Validate();
        var go = new GameObject("__LookAtReference");
        go.hideFlags = HideFlags.DontSave; // не сохраняется в сцену, виден в иерархии для дебага
        go.transform.SetParent(transform, worldPositionStays: false);
        // localPosition = 0, localRotation = identity → world rotation = transform.rotation
        sharedReference = go.transform;
    }

    private void Update()
    {
        if (target == null) return;

        foreach (var s in rigs)
        {
            if (s == null || s.constraint == null) continue;

            // Ленивая инициализация — RigBuilder успевает проставить constrainedObject
            // до первого Update, а в Awake порядок не гарантирован
            if (s.cachedBone == null)
            {
                s.cachedBone = s.constraint.data.constrainedObject;
                if (s.cachedBone == null) continue;
                s.currentWeight = s.constraint.weight;
            }

            Transform reference;
            if (s.referenceTransform != null)
            {
                reference = s.referenceTransform;
            }
            else
            {
                // Позиция = кость, ориентация = персонаж (наследуется через парент)
                sharedReference.position = s.cachedBone.position;
                reference = sharedReference;
            }

            Vector3 toTarget = target.position - reference.position;
            if (toTarget.sqrMagnitude < 1e-6f) continue;

            Vector3 localDir = reference.InverseTransformDirection(toTarget);

            // Знаковые углы: >0 — слева/сверху, <0 — справа/снизу
            float hSigned = Mathf.Atan2(localDir.x, localDir.z) * Mathf.Rad2Deg;
            float planarDist = new Vector2(localDir.x, localDir.z).magnitude;
            float vSigned = Mathf.Atan2(localDir.y, planarDist) * Mathf.Rad2Deg;

            float angle, maxA, zeroA;

            switch (s.axis)
            {
                case LookAtAxis.Horizontal:
                    angle = Mathf.Abs(hSigned);
                    maxA  = hSigned >= 0f ? s.maxAngleLeft  : s.maxAngleRight;
                    zeroA = hSigned >= 0f ? s.zeroAngleLeft : s.zeroAngleRight;
                    break;

                case LookAtAxis.Vertical:
                    angle = Mathf.Abs(vSigned);
                    maxA  = vSigned >= 0f ? s.maxAngleUp   : s.maxAngleDown;
                    zeroA = vSigned >= 0f ? s.zeroAngleUp  : s.zeroAngleDown;
                    break;

                default: // Both
                    angle = Vector3.Angle(reference.forward, toTarget);
                    maxA  = s.maxAngleLeft;
                    zeroA = s.zeroAngleLeft;
                    break;
            }

            if (zeroA <= maxA) zeroA = maxA + 0.01f;

            if (s.constraint.name == _testName)
            {
                Debug.Log($"angle {angle} hSigned {hSigned} vSigned {vSigned} maxA {maxA} zeroA {zeroA}");
            }
            
            float t = Mathf.InverseLerp(maxA, zeroA, angle);
            float targetWeight = Mathf.Clamp01(1f - t) * s.weightMultiplier;

            float k = 1f - Mathf.Exp(-s.weightSharpness * Time.deltaTime);
            s.currentWeight = Mathf.Lerp(s.currentWeight, targetWeight, k);

            s.constraint.weight = s.currentWeight;
        }
    }

    private void Validate()
    {
        foreach (var s in rigs)
        {
            if (s == null) continue;
            if (s.zeroAngleLeft  < s.maxAngleLeft)  s.zeroAngleLeft  = s.maxAngleLeft;
            if (s.zeroAngleRight < s.maxAngleRight) s.zeroAngleRight = s.maxAngleRight;
            if (s.zeroAngleUp    < s.maxAngleUp)    s.zeroAngleUp    = s.maxAngleUp;
            if (s.zeroAngleDown  < s.maxAngleDown)  s.zeroAngleDown  = s.maxAngleDown;
        }
    }
}