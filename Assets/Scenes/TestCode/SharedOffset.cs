using UnityEngine;

public class SharedOffset : MonoBehaviour
{
    [SerializeField] private Vector3 _offset;

    public Vector3 Offset => _offset;
}
