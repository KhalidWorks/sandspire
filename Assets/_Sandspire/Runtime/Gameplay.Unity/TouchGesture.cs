using System;
using Sandspire.Contracts;
using UnityEngine;
using Settings = Sandspire.Gameplay.Unity.TouchInputAdapter.Settings;
using Sample = Sandspire.Gameplay.Unity.TouchInputAdapter.TouchSample;
using Phase = Sandspire.Gameplay.Unity.TouchInputAdapter.Phase;
using Commands = System.ValueTuple<Sandspire.Contracts.SimCommand?, Sandspire.Contracts.SimCommand?,
    Sandspire.Contracts.SimCommand?>;

namespace Sandspire.Gameplay.Unity
{
    internal sealed class TouchGesture
    {
        private enum Mode { Idle, Hold, DragOnly, Walk, Aim }

        private readonly Settings _settings;
        private Mode _mode;
        private int _pointer;
        private Vector2 _origin;
        private WalkIntent _side;
        private double _held;
        private bool _stationary;
        private bool _continuous;

        internal bool Captured => _mode != Mode.Idle;
        internal TouchGesture(Settings settings) => _settings = settings;
        internal void BeginFrame() => _continuous = _stationary;

        internal Commands Begin(Sample sample, Rect area)
        {
            _pointer = sample.Pointer;
            _origin = sample.Position;
            _side = _origin.x < area.center.x ? WalkIntent.Left : WalkIntent.Right;
            _held = 0;
            _continuous = false;
            _stationary = true;
            _mode = _origin.y <= area.yMin + area.height * _settings.WalkBand ? Mode.Hold : Mode.DragOnly;
            return Hold(0);
        }

        internal Commands AdvanceFrame(double elapsed) => _continuous ? Hold(elapsed) : default;

        internal Commands Advance(Sample sample, Rect area, int screenWidth)
        {
            if (!Captured || sample.Pointer != _pointer) return default;
            if (sample.Kind == Phase.Cancel) return Cancel();

            Vector2 delta = sample.Position - _origin;
            float drag = _settings.Drag * screenWidth;
            bool release = sample.Kind == Phase.End;
            if (_mode == Mode.Aim)
            {
                if (release) _mode = Mode.Idle;
                return (Aim(delta, area.width, release), null, null);
            }

            if (delta.sqrMagnitude >= drag * drag)
                return Promote(delta, area.width, release);

            if (release) return Cancel();
            return TrackHold(delta, area.width, sample.Elapsed);
        }

        private Commands TrackHold(Vector2 delta, float width, double elapsed)
        {
            float drift = _settings.Drift * width;
            bool insideDrift = delta.sqrMagnitude <= drift * drift;
            double stationaryElapsed = _stationary && insideDrift ? elapsed : 0;
            _stationary = insideDrift;
            if (!insideDrift)
            {
                _held = 0;
                _continuous = false;
            }
            return Hold(stationaryElapsed);
        }

        internal Commands Cancel()
        {
            SimCommand? command = _mode switch
            {
                Mode.Walk => SimCommand.SetWalk(WalkIntent.Neutral),
                Mode.Aim => SimCommand.AimCancel(),
                _ => null
            };
            _mode = Mode.Idle;
            _stationary = false;
            _continuous = false;
            return (command, null, null);
        }

        private Commands Hold(double elapsed)
        {
            if (_mode != Mode.Hold || !_stationary) return default;
            _held += elapsed;
            if (_held < _settings.Hold) return default;
            _mode = Mode.Walk;
            return (SimCommand.SetWalk(_side), null, null);
        }

        private Commands Promote(Vector2 delta, float width, bool release)
        {
            var neutral = _mode == Mode.Walk ? SimCommand.SetWalk(WalkIntent.Neutral) : (SimCommand?)null;
            _mode = release ? Mode.Idle : Mode.Aim;
            var start = SimCommand.AimStart(Quantize(delta.x, width), Quantize(delta.y, width));
            return (neutral, start, release ? Aim(delta, width, true) : (SimCommand?)null);
        }

        private static SimCommand Aim(Vector2 delta, float width, bool release)
        {
            short x = Quantize(delta.x, width);
            short y = Quantize(delta.y, width);
            return release ? SimCommand.AimRelease(x, y) : SimCommand.AimUpdate(x, y);
        }

        private static short Quantize(float pixels, float width) =>
            (short)Math.Clamp(Math.Round(4096d * pixels / width, MidpointRounding.AwayFromZero),
                short.MinValue, short.MaxValue);
    }
}
