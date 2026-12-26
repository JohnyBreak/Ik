using UnityEngine;

public class WeaponHolder : MonoBehaviour
{   
    [SerializeField] private Transform _weapon;
    [SerializeField] private Vector3 _weaponOffset;
    //[SerializeField] private Transform _fromAimPoint;
    //[SerializeField] private Transform _headTarget;
    [SerializeField] private bool _gizmo;
    //[SerializeField] private SharedOffset _sharedOffset;
    
    private void OnDrawGizmos()
    {
        if (!_gizmo)
        {
            return;
        }

        //if (_fromAimPoint == null || _headTarget == null)
        //{
        //    return;
        //}
        
        //var worldOrigin    = _fromAimPoint.position;
        //
        //var worldDirection = (_headTarget.position - worldOrigin).normalized;
//
        //var localOrigin    = transform.InverseTransformPoint(worldOrigin);
        
        if (_weapon != null)
        {
            _weapon.localPosition = _weaponOffset;
            //_weapon.forward = worldDirection;
            //
            //var offset = _weaponOffset;
            //if (_sharedOffset != null)
            //{
            //    offset += _sharedOffset.Offset;
            //}
            //
            //_weapon.position += _weapon.rotation * offset;
        }
    }
}
