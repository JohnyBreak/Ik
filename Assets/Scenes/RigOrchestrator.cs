using System.Collections.Generic;
using Scenes;
using UnityEngine;

public class RigOrchestrator : MonoBehaviour
{
    [SerializeField] private RigObjectsProvider _provider;
    [SerializeField] private RigProfile[] _profiles;
    [SerializeField] private string _testProfileKey;
    
    private Dictionary<string, RigProfile> _profilesMap = new Dictionary<string, RigProfile>();
    private RigProfile _currentProfile;
    
    private void Start()
    {
        foreach (var rigProfile in _profiles)
        {
            if (!_profilesMap.TryAdd(rigProfile.Key, rigProfile))
            {
                Debug.LogError($"объект с именем {rigProfile.Key} уже зарегистрирован.");
            }
        }
    }

    [ContextMenu("ActivateTestProfile")]
    public void ActivateTestProfile()
    {
        ActivateRig(_testProfileKey);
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
            
            constraint.weight = active ? 1 : 0;
        }
    }
}
