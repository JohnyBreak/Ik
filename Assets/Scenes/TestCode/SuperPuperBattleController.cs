using Synty.AnimationBaseLocomotion.Samples.InputSystem;
using UnityEngine;
using UnityEngine.Animations.Rigging;
using UnityEngine.InputSystem;

public class SuperPuperBattleController : MonoBehaviour
{
    [SerializeField] private InputReader _inputReader;
    [SerializeField] private Rig _battleRig;
    [SerializeField] private Rig _rightHandRig;
    [SerializeField] private Rig _leftHandRig;
    [SerializeField] private TestTargetPositioner _rightAimPositioner;
    
    [SerializeField] private bool _hasLongWeapon;
    [SerializeField] private TestLeftHolster _leftHolster;
    [SerializeField] private MultiRotationConstraint _leftHandRotation;
    
    void Update()
    {
        if (Keyboard.current[Key.Digit1].wasPressedThisFrame)
        {
            ToggleBattleRig(false);
        }

        if (Keyboard.current[Key.Digit2].wasPressedThisFrame)
        {
            ActivateRightPistol();
        }

        if (Keyboard.current[Key.Digit3].wasPressedThisFrame)
        {
            ActivateTwoHandWeapon();
        }

        if (Keyboard.current[Key.Digit4].wasPressedThisFrame)
        {
            ActivateBothPistols();
        }

        _rightAimPositioner.Active = _inputReader._aimInputDetected;
    }

    private void ToggleBattleRig(bool active)
    {
        _battleRig.weight = active ? 1 : 0;
    }

    private void ActivateRightPistol()
    {
        _battleRig.weight = 1;
        _rightHandRig.weight = 1;
        _leftHandRig.weight = _hasLongWeapon ? 1 : 0;

        if (_hasLongWeapon)
        {
            _leftHolster.SetPositions();
            
            _leftHandRotation.weight = 1;
        }
    }

    private void ActivateTwoHandWeapon()
    {
        _battleRig.weight = 1;
        _rightHandRig.weight = 1;
        _leftHandRig.weight = 1;
        _leftHandRotation.weight = 0;
    }

    private void ActivateBothPistols()
    {
        _battleRig.weight = 1;
        _rightHandRig.weight = 1;
        _leftHandRig.weight = 1;
        
        _leftHandRotation.weight = 1;
    }

    private void ToggleLeftHandLongWeaponRotation()
    {
        var sources = _leftHandRotation.data.sourceObjects;
        sources.SetWeight(0, 0);
        sources.SetWeight(1, 1);
        _leftHandRotation.data.sourceObjects = sources;
    }
}