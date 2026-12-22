using UnityEngine;

public class TestTargetPositioner : MonoBehaviour
{
   [SerializeField] private Transform _handTarget;
   [SerializeField] private Transform _handHint;
   
   [SerializeField] private Transform _fromAimPoint;
   [SerializeField] private Transform _headTarget;
   [SerializeField] private bool _gizmo;
   [SerializeField] private float _handTargetMaxDistance = 1;
   [SerializeField, Range(0,1)] private float _handHintPlacement = 1;
   [SerializeField] private Vector3 _handTargetLocalOffset;
   [SerializeField] private Vector3 _handHintLocalOffset;
   [SerializeField] private LayerMask _wallMask;
   [SerializeField, Min(0)] private float _wallCheckDistanceAddition;
   private void OnDrawGizmos()
   {
      if (!_gizmo)
      {
         return;
      }

      if (_fromAimPoint == null || _headTarget == null)
      {
         return;
      }

      var origin = _fromAimPoint.position;
      var direction = _headTarget.position - _fromAimPoint.position;

      var targetPos = origin + direction.normalized * _handTargetMaxDistance;
      Gizmos.DrawLine(origin, targetPos);
      
      if (_handTarget != null)
      {
         targetPos += _handTargetLocalOffset;
         _handTarget.position = targetPos;
         _handTarget.forward = direction;
      }
      
      if (_handHint != null)
      {
         var hintPos = origin + direction.normalized * _handTargetMaxDistance * _handHintPlacement;
         hintPos += _handHintLocalOffset;
         _handHint.position = hintPos;
      }

      direction = _handTarget.position - origin;
      if(!Physics.BoxCast(origin, new Vector3(0.05f, 0.05f, 0.05f), direction, out var raycastHit, Quaternion.identity, _handTargetMaxDistance + _wallCheckDistanceAddition, _wallMask))
      {
         return;
      }
      
      Gizmos.DrawWireCube(raycastHit.point, new Vector3(0.1f, 0.1f, 0.1f));
   }
}
