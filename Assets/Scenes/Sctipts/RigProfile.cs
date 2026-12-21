using System;
using UnityEngine;
using UnityEngine.Animations.Rigging;
//я не могу перетащить сюда объект со сцены или с префаба,
//поэтому надо будет сделать всё через имена объектов
//при этом надо повесить на игрока провайдер, в который будут прокинуты все объекты и констрейнты
// по их именам будет собран словарь и из провайдера мы сможем получать объекты и передавать в установщик позиций и ротаций
[CreateAssetMenu(menuName = "Rigs/RigProfile", fileName = "RigProfile")]
public class RigProfile : ScriptableObject
{
    [SerializeField] private float _aimYawOffset = 0;
    [SerializeField] private string _key;
    public/*[SerializeField] private*/ HelpObjectSettings[] _helpObjectSettings;

    public/*[SerializeField] private*/string[] _constraintNames;
    //[SerializeField] private HelpObjectSettings[] _helpObjectSettings;
    //[SerializeField] private MonoBehaviour[] _constraints;

    public string Key => _key;
    public float AimYawOffset => _aimYawOffset;
    
    public void Toggle(bool active)
    {
        //foreach (var setting in _helpObjectSettings)
        //{
        //    setting.Apply();
        //}
//
        //foreach (var constraint in _constraints)
        //{
        //    if (constraint is not IRigConstraint rig)
        //    {
        //        continue;
        //    }
//
        //    rig.weight = active ? 1 : 0;
        //}
        
    }
}

[Serializable]
public class HelpObjectSettings
{
    public string _objectName;
    
    public Vector3 _localPosition;
    public Vector3 _localEulerAngles;
//[SerializeField] private Transform obj;
    public void Apply()
    {
        //if (obj == null)
        //{
        //    return;
        //}
//
        //obj.localPosition = _localPosition;
        //obj.localEulerAngles = _localEulerAngles;
    }
}