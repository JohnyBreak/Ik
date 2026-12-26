using UnityEngine;

public class TestTargetPositioner : MonoBehaviour
{
   [SerializeField] private Transform _handTarget;
   [SerializeField] private Transform _handHint;
   
   [SerializeField] private Transform _fromAimPoint;
   [SerializeField] private Transform _headTarget;
   //[SerializeField] private Transform _weaponTarget;
   
   [SerializeField] private bool _gizmo;
   [SerializeField] private float _handTargetMaxDistance = 1;
   [SerializeField, Range(0,1)] private float _handHintPlacement = 1;
   [SerializeField] private Vector3 _handTargetLocalOffset;
   [SerializeField] private Vector3 _handHintLocalOffset;
   [SerializeField] private LayerMask _wallMask;
   [SerializeField, Min(0)] private float _wallCheckDistanceAddition;
   [SerializeField] private SharedOffset _sharedOffset;

   public bool Active;
   
   private void Update()
   {
      if (!Active)
      {
         return;
      }

      if (_fromAimPoint == null || _headTarget == null)
      {
         return;
      }

      var worldOrigin    = _fromAimPoint.position;
      var worldDirection = (_headTarget.position - worldOrigin).normalized;

      var localOrigin    = transform.InverseTransformPoint(worldOrigin);
      var localDirection = transform.InverseTransformDirection(worldDirection);

      var targetPos = localOrigin + localDirection * _handTargetMaxDistance;
      
      //var worldTargetPos = worldOrigin + worldDirection * _handTargetMaxDistance;
      //Gizmos.DrawLine(worldOrigin, worldTargetPos);

      if (_handTarget != null)
      {
         _handTarget.localPosition = targetPos;
         
         //if (_useWeaponTargetRotation && _weaponTarget != null)
         //{
         //   _handTarget.localEulerAngles = _weaponTarget.localEulerAngles;
         //}
//
         //if (!_useWeaponTargetRotation)
         //{
            _handTarget.forward = worldDirection;
         //}

         var offset = _handTargetLocalOffset;
         if (_sharedOffset != null)
         {
            offset += _sharedOffset.Offset;
         }

         _handTarget.position += _handTarget.rotation * offset;
      }

      if (_handHint != null)
      {
         var hintPos = localOrigin + localDirection * _handTargetMaxDistance * _handHintPlacement;
         _handHint.localPosition = hintPos;
         _handHint.forward = worldDirection;

         _handHint.position += _handHint.rotation * _handHintLocalOffset;
      }

      var castDirection = _handTarget.position - worldOrigin;
      if (!Physics.BoxCast(worldOrigin, new Vector3(0.05f, 0.05f, 0.05f), castDirection.normalized, out var raycastHit, Quaternion.identity, _handTargetMaxDistance + _wallCheckDistanceAddition, _wallMask))
      {
         return;
      }

      //Gizmos.DrawWireCube(raycastHit.point, new Vector3(0.1f, 0.1f, 0.1f));
   }
}