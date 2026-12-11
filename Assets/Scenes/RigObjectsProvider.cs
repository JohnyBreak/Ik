using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Animations.Rigging;

namespace Scenes
{
    public class RigObjectsProvider : MonoBehaviour
    {
        [SerializeField] private Transform[] _helpObjects;
        [SerializeField] private MonoBehaviour[] _constraints;

        private Dictionary<string, Transform> _objects = new Dictionary<string, Transform>();
        private Dictionary<string, IRigConstraint> _constraintsMap = new Dictionary<string, IRigConstraint>();
        public IReadOnlyDictionary<string, IRigConstraint> AllConstraints => _constraintsMap;
        public IReadOnlyDictionary<string, Transform> AllObjects => _objects;
        private void Start()
        {
            foreach (var t in _helpObjects)
            {
                if (!_objects.TryAdd(t.gameObject.name, t))
                {
                    Debug.LogError($"объект с именем {t.gameObject.name} уже зарегистрирован.");
                }
            }
            
            foreach (var behaviour in _constraints)
            {
                if (behaviour is not IRigConstraint constraint)
                {
                    Debug.LogError($"объект с именем {behaviour.gameObject.name} не является IRigConstraint.");
                    continue;
                }

                if (!_constraintsMap.TryAdd(behaviour.gameObject.name, constraint))
                {
                    Debug.LogError($"констрейнт с именем {behaviour.gameObject.name} уже зарегистрирован.");
                }
            }
        }

        public bool TryGetObject(string key, out Transform obj)
        {
            if(!_objects.TryGetValue(key, out var innerObj))
            {
                Debug.LogError($"объект с ключом {key} уже зарегистрирован.");
                obj = null;
                return false;
            }
            
            obj = innerObj;
            return true;
        }
        
        public bool TryGetRigConstraint(string key, out IRigConstraint constraint)
        {
            if(!_constraintsMap.TryGetValue(key, out var innerConstraint))
            {
                Debug.LogError($"констрейнт с ключом {key} уже зарегистрирован.");
                constraint = null;
                return false;
            }
            
            constraint = innerConstraint;
            return true;
        }
    }
}