using System;

namespace Sandspire.Editor
{
    // The replay reads and writes its own scale at the original Time.timeScale boundaries.
    public sealed class BuiltInHitStopOracle
    {
        private BuiltInHitStopRunner _runner;

        public float TimeScale { get; set; } = 1f;

        internal void Do(float realSeconds, float scale, Func<float> unscaledTime)
        {
            if (realSeconds <= 0) return;
            if (_runner == null) _runner = new BuiltInHitStopRunner();
            _runner.Run(realSeconds, scale, unscaledTime, this);
        }

        // Drive this independently of the hero update, in the recorded execution order.
        public void Update(Func<float> unscaledTime)
        {
            _runner?.Update(unscaledTime, this);
        }
    }

    internal sealed class BuiltInHitStopRunner
    {
        private float _until;

        internal void Run(float secs, float scale, Func<float> unscaledTime, BuiltInHitStopOracle clock)
        {
            _until = unscaledTime() + secs;
            clock.TimeScale = scale;
        }

        internal void Update(Func<float> unscaledTime, BuiltInHitStopOracle clock)
        {
            if (clock.TimeScale < 1f && unscaledTime() >= _until) clock.TimeScale = 1f;
        }
    }
}
