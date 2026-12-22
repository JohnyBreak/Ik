using UnityEngine;

public class TestLeftHolster : MonoBehaviour
{
    [SerializeField] private Transform _characterRoot;
    [SerializeField] private Transform _handTarget;
    [SerializeField] private Transform _handHint;
    [SerializeField] private Transform _originObject;
    [SerializeField] private bool _gizmo;
    [SerializeField] private Vector3 _handTargetLocalOffset;
    [SerializeField] private Vector3 _handHintLocalOffset;
    
    private void OnDrawGizmos()
    {
        if (!_gizmo)
        {
            return;
        }

        if (_originObject == null)
        {
            return;
        }
        Vector3 localPos = transform.InverseTransformPoint(_originObject.position);
        var origin = localPos;
        var targetPos = origin;
        Gizmos.DrawLine(origin, targetPos);
      
        if (_handTarget != null)
        {
            targetPos += _handTargetLocalOffset;
            _handTarget.localPosition = targetPos;
        }
      
        if (_handHint != null)
        {
            var hintPos = origin;
            hintPos += _handHintLocalOffset;
            _handHint.localPosition = hintPos;
        }
    }
}
