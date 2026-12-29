using System;
using UnityEngine.InputSystem.EnhancedTouch;
using Phase = UnityEngine.InputSystem.TouchPhase;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using Sample = Sandspire.Gameplay.Unity.TouchInputAdapter.TouchSample;
using SamplePhase = Sandspire.Gameplay.Unity.TouchInputAdapter.Phase;

namespace Sandspire.Gameplay.Unity
{
    internal sealed class EnhancedTouchFeed
    {
        private readonly Action<Sample> _receive;

        internal EnhancedTouchFeed(Action<Sample> receive) => _receive = receive;

        internal void Start()
        {
            EnhancedTouchSupport.Enable();
            Touch.onFingerDown += Copy;
            Touch.onFingerMove += Copy;
            Touch.onFingerUp += Copy;
        }

        internal void Stop()
        {
            Touch.onFingerUp -= Copy;
            Touch.onFingerMove -= Copy;
            Touch.onFingerDown -= Copy;
            EnhancedTouchSupport.Disable();
        }

        private void Copy(Finger finger)
        {
            var touch = finger.currentTouch;
            var phase = touch.phase switch
            {
                Phase.Began => SamplePhase.Down,
                Phase.Moved => SamplePhase.Move,
                Phase.Ended => SamplePhase.End,
                Phase.Canceled => SamplePhase.Cancel,
                _ => (SamplePhase?)null
            };
            if (phase.HasValue)
                _receive(new Sample(phase.Value, touch.touchId, touch.screenPosition, 0));
        }
    }
}
