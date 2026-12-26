using UnityEngine;

public class PositionHandTarget : MonoBehaviour
{
    [SerializeField] private Transform _handTarget;
    [SerializeField] private Transform _weaponTarget;
    [SerializeField] private bool _gizmo;
    
    private void OnDrawGizmos()
    {
        if (!_gizmo)
        {
            return;
        }
        if ( _weaponTarget != null)
        {
           _handTarget.position = _weaponTarget.position;
           _handTarget.rotation = _weaponTarget.rotation;
        }
    }
}
