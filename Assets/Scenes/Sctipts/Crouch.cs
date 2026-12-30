using Synty.AnimationBaseLocomotion.Samples;
using UnityEngine;
using UnityEngine.Animations.Rigging;
using UnityEngine.InputSystem;

public class Crouch : MonoBehaviour
{
    [SerializeField] private SampleCameraController _camera;
    [SerializeField] private Rig _headRig;
    [SerializeField] private MultiRotationConstraint _spineCrouchRotation;
    [SerializeField] private Animator _animator;
    private int _crouchHash = Animator.StringToHash("Crouching");
    private bool _crouching = false;

    void Update()
    {
        if (Keyboard.current[Key.C].wasPressedThisFrame)
        {
            _crouching = !_crouching;
            _camera.IsCrouching = _crouching;
            _spineCrouchRotation.weight = _crouching ? 1 : 0;
            //_headRig.weight = _crouching ? 0 : 1;
            _animator.SetBool(_crouchHash, _crouching);
        }
    }
}