using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class Reloader : MonoBehaviour
{
    [SerializeField] private AnimationClip _testClip;
    [SerializeField] private Animator _animator;
    //[SerializeField] private RigOrchestrator _orchestrator;
    
    private bool _busy;
    private int _layerIndex;
    private string _reloadStateName = "Reload";
    
    private AnimatorOverrideController _overrideController;

    private void Awake()
    {
        if (_animator == null) _animator = GetComponent<Animator>();
        
        _layerIndex = _animator.GetLayerIndex("ReloadLayer");
        
        _overrideController = new AnimatorOverrideController(_animator.runtimeAnimatorController);
        _animator.runtimeAnimatorController = _overrideController;

        _animator.SetLayerWeight(_layerIndex, 0f);
    }

    private void Update()
    {
        if (_busy)
        {
            return;
        }

        if (Keyboard.current[Key.R].wasPressedThisFrame)
        {
            StartReload();
        }

    }

    private void StartReload()
    {
        StartReload(_testClip);
        //_busy = true;
        //_animator.SetLayerWeight(_layerIndex, 1);
        //StartCoroutine(Routine(_testClip.length));
    }
    
    //private IEnumerator Routine(float time)
    //{
    //    _busy = true;
    //    _animator.SetLayerWeight(_layerIndex, 1);
    //    yield return new WaitForSeconds(time);
    //    _animator.SetLayerWeight(_layerIndex, 0);
    //    _busy = false;
    //}
    public void StartReload(AnimationClip reloadClip)
    {
        if (_busy)
        {
            return;
        }
        _busy = true;

        //_orchestrator.SaveState();
        
        AnimatorStateInfo[] layerInfo = new AnimatorStateInfo[_animator.layerCount];
        for (int i = 0; i < _animator.layerCount; i++)
        {
            layerInfo[i] = _animator.GetCurrentAnimatorStateInfo(i);
        }

        var overrides = new List<KeyValuePair<AnimationClip, AnimationClip>>();
        _overrideController.GetOverrides(overrides);
        
        bool overrideFound = false;
        for (int i = 0; i < overrides.Count; i++)
        {
            if (overrides[i].Key != null && overrides[i].Key.name == _reloadStateName)
            {
                overrides[i] = new KeyValuePair<AnimationClip, AnimationClip>(overrides[i].Key, reloadClip);
                overrideFound = true;
                break;
            }
        }

        if (!overrideFound)
        {
            Debug.LogError($"Состояние с именем '{_reloadStateName}' не найдено в контроллере!");
            _busy = false;
            return;
        }

        _overrideController.ApplyOverrides(overrides);

        _animator.Update(0.0f);
        
        for (int i = 0; i < _animator.layerCount; i++)
        {
            _animator.Play(layerInfo[i].fullPathHash, i, layerInfo[i].normalizedTime);
        }

        _animator.SetLayerWeight(_layerIndex, 1f);

        _animator.Play(_reloadStateName, _layerIndex, 0f);
        //_orchestrator.StartReloadRigTransition(1);
    }
    
    public void StopReload()
    {
        _animator.SetLayerWeight(_layerIndex, 0);
        _busy = false;
        //_orchestrator.StartReloadRigTransition(0);
    }
}
