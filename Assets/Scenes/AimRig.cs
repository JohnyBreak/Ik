using System;
using Synty.AnimationBaseLocomotion.Samples.InputSystem;
using TMPro;
using UnityEngine;
using UnityEngine.Animations.Rigging;

namespace Scenes
{
    public class AimRig : MonoBehaviour
    {
        [SerializeField] private InputReader _reader;
        [SerializeField] private Rig _rightHandRig;
        [SerializeField] private float _fadeSpeed = 6;

        [SerializeField] private bool _test;
        [SerializeField] private bool _isTestAiming;
        private void Update()
        {
            var target = _reader._aimInputDetected ? 1 : 0;
            
            if (_test)
            {
                target = _isTestAiming ? 1 : 0;
            }
            
            float w = Mathf.MoveTowards(
                _rightHandRig.weight,
                target,
                _fadeSpeed * Time.deltaTime);
            _rightHandRig.weight = w;
        }
    }
}