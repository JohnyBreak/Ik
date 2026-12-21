using System.Collections;
using System.Collections.Generic;
using Scenes;
using UnityEngine;
using UnityEngine.Animations.Rigging;

public class RigOrchestrator : MonoBehaviour
{
    [SerializeField] private PlayerMovement _playerMovement;
    [SerializeField] private RigObjectsProvider _provider;
    [SerializeField] private RigProfile[] _profiles;

    [Header("Плавное переключение веса")]
    [SerializeField, Min(0f)] private float _transitionDuration = 0.25f;

    [SerializeField] private Rig _reloadRig;
    
    private readonly Dictionary<string, RigProfile> _profilesMap = new Dictionary<string, RigProfile>();
    private readonly Dictionary<string, Coroutine> _constraintTransitions = new Dictionary<string, Coroutine>();
    
    private RigProfile _currentProfile;
    private Dictionary<string, float> _constraintsState = new Dictionary<string, float>();
    private Dictionary<string, Vector3> _statePositions = new Dictionary<string, Vector3>();
    private Dictionary<string, Vector3> _stateEulerAngles = new Dictionary<string, Vector3>();
    
    private void Start()
    {
        foreach (var rigProfile in _profiles)
        {
            if (!_profilesMap.TryAdd(rigProfile.Key, rigProfile))
            {
                Debug.LogError($"объект с именем {rigProfile.Key} не зарегистрирован.");
            }
        }
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        _constraintTransitions.Clear();
    }

    public void SaveState()
    {
        _constraintsState.Clear();
        foreach (var pair in _provider.AllConstraints)
        {
            _constraintsState[pair.Key] = pair.Value.weight;
        }
        
        _statePositions.Clear();
        _stateEulerAngles.Clear();
        foreach (var pair in _provider.AllObjects)
        {
            _statePositions[pair.Key] = pair.Value.localPosition;
            _stateEulerAngles[pair.Key] = pair.Value.localEulerAngles;
        }
    }

    public void ResetState()
    {
        Debug.Log("ResetState");
        
        Debug.Log("Positions");
        foreach (var pair in _statePositions)
        {
            if (!_provider.TryGetObject(pair.Key, out var tr))
            {
                continue;
            }

            tr.localPosition = pair.Value;
            Debug.Log($"{pair.Key} {tr.localPosition} = {pair.Value}");
        }
        
        Debug.Log("EulerAngles");
        foreach (var pair in _stateEulerAngles)
        {
            if (!_provider.TryGetObject(pair.Key, out var tr))
            {
                continue;
            }

            tr.localEulerAngles = pair.Value;
            Debug.Log($"{pair.Key} {tr.localEulerAngles} = {pair.Value}");
        }
        
        foreach (var pair in _constraintsState)
        {
            if (!_provider.TryGetRigConstraint(pair.Key, out var constraint))
            {
                Debug.LogError($"{pair.Key} no state");
                continue;
            }
            
            Debug.Log($"{pair.Key} {constraint.weight} = {pair.Value}");
            constraint.weight = pair.Value;
        }
    }
    
    public void ActivateRig(string key)
    {
        DeactivateCurrentRig();
        if (!_profilesMap.TryGetValue(key, out var profile))
        {
            Debug.LogError($"Профиль с ключом {key} не зарегистрирован.");
            return;
        }

        _currentProfile = profile;
        ToggleRig(key, true);
        SetAimOffset(key);
    }

    private void SetAimOffset(string key)
    {
        if (_playerMovement == null)
        {
            Debug.LogError("playerMovement == null");
            return;     
        }

        if (!_profilesMap.TryGetValue(key, out var profile))
        {
            Debug.LogError($"Профиль с ключом {key} не зарегистрирован.");
            return;
        }
        
        _playerMovement?.SetAimOffset(profile.AimYawOffset);
    }

    public void DeactivateReloadRig()
    {
        if (_reloadRig == null)
        {
            return;
        }

        _reloadRig.weight = 0;
    }

    private void DeactivateCurrentRig()
    {
        if (_currentProfile == null)
        {
            return;
        }

        ToggleRig(_currentProfile.Key, false);
    }

    private void ToggleRig(string key, bool active)
    {
        if (!_profilesMap.TryGetValue(key, out var profile))
        {
            Debug.LogError($"Профиль с ключом {key} не зарегистрирован.");
            return;
        }

        foreach (var setting in profile._helpObjectSettings)
        {
            if (string.IsNullOrEmpty(setting._objectName))
            {
                continue;
            }

            if (!_provider.TryGetObject(setting._objectName, out var transform))
            {
                continue;
            }

            transform.localPosition = setting._localPosition;
            transform.localEulerAngles = setting._localEulerAngles;
        }

        float targetWeight = active ? 1f : 0f;
        foreach (var constraintName in profile._constraintNames)
        {
            if (string.IsNullOrEmpty(constraintName))
            {
                continue;
            }

            if (!_provider.TryGetRigConstraint(constraintName, out var constraint))
            {
                continue;
            }

            StartConstraintTransition(constraintName, constraint, targetWeight);
        }
    }

    private void StartConstraintTransition(string name, IRigConstraint constraint, float targetWeight)
    {
        constraint.weight = targetWeight;
        return;
        
        if (_constraintTransitions.TryGetValue(name, out var existing) && existing != null)
        {
            StopCoroutine(existing);
        }

        //Debug.LogError($"{name} targetWeight {targetWeight}");
        _constraintTransitions[name] = StartCoroutine(LerpConstraintWeight(constraint, targetWeight));
    }

    private IEnumerator LerpConstraintWeight(IRigConstraint constraint, float targetWeight)
    {
        float startWeight = constraint.weight;

        if (_transitionDuration <= 0f || Mathf.Approximately(startWeight, targetWeight))
        {
            constraint.weight = targetWeight;
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < _transitionDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / _transitionDuration);
            constraint.weight = Mathf.Lerp(startWeight, targetWeight, t);
            yield return null;
        }

        constraint.weight = targetWeight;
    }
    
    public void StartReloadRigTransition(float targetWeight)
    {
        var name = "ReloadRig";
        if (_constraintTransitions.TryGetValue(name, out var existing) && existing != null)
        {
            StopCoroutine(existing);
        }

        _constraintTransitions[name] = StartCoroutine(LerpRigWeight(_reloadRig, targetWeight));
    }
    
    private IEnumerator LerpRigWeight(Rig rig, float targetWeight)
    {
        float startWeight = rig.weight;

        if (_transitionDuration <= 0f || Mathf.Approximately(startWeight, targetWeight))
        {
            rig.weight = targetWeight;
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < _transitionDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / _transitionDuration);
            rig.weight = Mathf.Lerp(startWeight, targetWeight, t);
            yield return null;
        }

        rig.weight = targetWeight;
    }
}