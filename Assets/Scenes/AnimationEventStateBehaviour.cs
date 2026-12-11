using UnityEngine;

namespace Scenes
{
    public class AnimationEventStateBehaviour : StateMachineBehaviour
    {
        [SerializeField] private string _eventName;
        [SerializeField] [Range(0f, 1f)] private float _triggerTime;
        private bool _triggered;

        public override void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
        {
            _triggered = false;
        }

        public override void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
        {
            float currentTime = stateInfo.normalizedTime % 1f;
            if (!_triggered && currentTime >= _triggerTime)
            {
                Notify(animator);
                _triggered = true;
            }
        }

        private void Notify(Animator animator)
        {
            var receiver = animator.GetComponent<AnimationEventReceiver>();
            if (receiver == null)
            {
                return;
            }
            receiver.OnAnimationEventTriggered(_eventName);
        }
    }
}