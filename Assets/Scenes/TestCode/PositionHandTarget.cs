using UnityEngine;

public class PositionHandTarget : MonoBehaviour
{
    [SerializeField] private Transform _handTarget;
    [SerializeField] private Transform _weaponTarget;
    public bool Active;
    
    private void OnDrawGizmos()
    {
        if (!Active)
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
