using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace Scenes
{
    public class AnimationEventReceiver : MonoBehaviour
    {
        [SerializeField] private List<NamedAnimationEvent> _events = new List<NamedAnimationEvent>();

        public void OnAnimationEventTriggered(string eventName)
        {
            NamedAnimationEvent matchingEvent = _events.Find(x => x.EventName == eventName);
            matchingEvent?.Event?.Invoke();
        }
    }

    [Serializable]
    public class NamedAnimationEvent
    {
        public string EventName;
        public UnityEvent Event;
    }
}