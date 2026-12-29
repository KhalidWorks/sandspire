using System;
using Sandspire.Contracts;
using Sandspire.Foundation;
using UnityEngine;
using Commands = System.ValueTuple<Sandspire.Contracts.SimCommand?, Sandspire.Contracts.SimCommand?,
    Sandspire.Contracts.SimCommand?>;

namespace Sandspire.Gameplay.Unity
{
    public sealed class TouchInputAdapter : IInputSource
    {
        public enum Phase { Down, Move, End, Cancel }

        public readonly struct TouchSample
        {
            public readonly Phase Kind;
            public readonly int Pointer;
            public readonly Vector2 Position;
            public readonly double Elapsed;
            public TouchSample(Phase kind, int pointer, Vector2 position, double elapsed) =>
                (Kind, Pointer, Position, Elapsed) = (kind, pointer, position, elapsed);
        }
        public readonly struct Settings
        {
            public readonly float WalkBand, Drag, Drift;
            public readonly double Hold;
            // Band is a fraction of safe height, drag of screen width, drift of safe width.
            // Band is a fraction of safe height, drag of screen width, drift of safe width.
            public Settings(float walkBand, double holdSeconds, float drag, float drift) =>
                (WalkBand, Hold, Drag, Drift) = (walkBand, holdSeconds, drag, drift);
        }

        private readonly FixedBuffer<(TouchSample Sample, bool OverUi)> _samples;
        private readonly TouchGesture _gesture;
        private readonly EnhancedTouchFeed _feed;
        private readonly (IPointerOverUi Ui, ISimCommandSink Sink, IMeasurementProbe Probe, Action Discard) _routes;
        private readonly Func<(Rect Area, int Width)> _screen;
        private (Rect Area, int Width) _layout;
        private (InputSampleId Id, SimCommand? Walk, SimCommand? Aim) _cleanup;
        private ulong _sequence;
        private bool _active, _focused, _overflow, _releaseMayBePending;
        public int CapacityFaults { get; private set; }

        public TouchInputAdapter(Settings settings,
            (IPointerOverUi Ui, ISimCommandSink Sink, IMeasurementProbe Probe) routes, Action discard)
            : this(settings, (routes.Ui, routes.Sink, routes.Probe, discard), 64, null) { }
        public TouchInputAdapter(Settings settings,
            (IPointerOverUi Ui, ISimCommandSink Sink, IMeasurementProbe Probe, Action Discard) routes, int capacity,
            Func<(Rect Area, int Width)> screen)
        {
            if (routes.Ui == null || routes.Sink == null || routes.Discard == null)
                throw new ArgumentException("Missing route.", nameof(routes));
            _routes = routes;
            _gesture = new TouchGesture(settings);
            _samples = new FixedBuffer<(TouchSample Sample, bool OverUi)>(capacity);
            _screen = screen ?? (() => (Screen.safeArea, Screen.width));
            if (screen == null) _feed = new EnhancedTouchFeed(Receive);
        }
        public void Activate()
        {
            if (_active) return;
            _layout = _screen();
            _active = true;
            if (_feed != null) Application.focusChanged += FocusChanged;
            FocusChanged(_feed == null || Application.isFocused);
        }
        // Composition calls this at host lifecycle boundaries, where the owners clear applied intent.
        public void Deactivate()
        {
            if (!_active) return;
            if (_feed != null) Application.focusChanged -= FocusChanged;
            if (_focused) _feed?.Stop();
            _active = _focused = false;
            ResetTraining(default);
        }
        public void ResetTraining(RoomAttemptId attempt)
        {
            _samples.Clear();
            _gesture.Cancel();
            _overflow = _releaseMayBePending = false;
            _cleanup = default;
        }
        public void FocusChanged(bool focused)
        {
            if (!_active || _focused == focused) return;
            _focused = focused;
            if (focused) _feed?.Start();
            else
            {
                _feed?.Stop();
                InvalidateLayout();
            }
        }
        public void InvalidateLayout()
        {
            _routes.Discard();
            _releaseMayBePending = false;
            _samples.Clear();
            Dispatch(_gesture.Cancel());
        }
        public void Receive(TouchSample sample)
        {
            if (!_focused || _overflow) return;
            if (_samples.TryEnqueue((sample, IsUiDown(sample)))) return;
            CapacityFaults++;
            _overflow = true;
            _samples.Clear();
            _gesture.Cancel();
        }
        public void Sample(double unscaledElapsedSeconds)
        {
            if (!_active) return;
            var layout = _screen();
            if (!layout.Equals(_layout)) InvalidateLayout();
            _layout = layout;
            if (_overflow)
            {
                // The sink may still hold an accepted release across hit-stop or a zero-step frame.
                if (_releaseMayBePending) InvalidateLayout();
                _overflow = false;
                if (!_cleanup.Id.IsValid) RequireCleanup(NewId());
            }
            if (!FlushCleanup() || !_focused)
            {
                _samples.Clear();
                return;
            }
            _gesture.BeginFrame();
            while (_samples.TryDequeue(out var record))
                if (!Dispatch(Translate(record.Sample, record.OverUi))) return;
            Dispatch(_gesture.AdvanceFrame(unscaledElapsedSeconds));
        }
        private bool IsUiDown(TouchSample sample) => sample.Kind == Phase.Down &&
            _routes.Ui.IsPointerOverUi(new Vec2(sample.Position.x, sample.Position.y));
        private Commands Translate(TouchSample sample, bool blocked)
        {
            if (sample.Kind != Phase.Down) return _gesture.Advance(sample, _layout.Area, _layout.Width);
            if (blocked || _gesture.Captured || !_layout.Area.Contains(sample.Position)) return default;
            return _gesture.Begin(sample, _layout.Area);
        }
        private InputSampleId NewId()
        {
            var id = new InputSampleId(checked(++_sequence));
            _routes.Probe?.MarkCaptured(id);
            return id;
        }
        private bool Dispatch(Commands commands)
        {
            if (!commands.Item1.HasValue && !commands.Item2.HasValue && !commands.Item3.HasValue) return true;
            var id = NewId();
            bool firstAccepted = Submit(commands.Item1, id);
            if (firstAccepted && Submit(commands.Item2, id) && Submit(commands.Item3, id)) return true;
            _samples.Clear();
            _gesture.Cancel();
            bool neutralAccepted = firstAccepted && commands.Item1?.Kind == SimCommandKind.Walk &&
                commands.Item1.Value.Walk == WalkIntent.Neutral;
            RequireCleanup(id, neutralAccepted);
            return false;
        }
        private void RequireCleanup(InputSampleId id, bool neutralAccepted = false) =>
            _cleanup = (id, neutralAccepted ? (SimCommand?)null : SimCommand.SetWalk(WalkIntent.Neutral),
                SimCommand.AimCancel());
        private bool FlushCleanup()
        {
            if (!Submit(_cleanup.Walk, _cleanup.Id)) return false;
            _cleanup.Walk = null;
            if (!Submit(_cleanup.Aim, _cleanup.Id)) return false;
            _cleanup = default;
            return true;
        }

        private bool Submit(SimCommand? command, InputSampleId id)
        {
            if (!command.HasValue) return true;
            if (!_routes.Sink.TrySubmit(command.Value.WithSampleId(id))) return false;
            _releaseMayBePending |= command.Value.Kind == SimCommandKind.AimRelease;
            return true;
        }
    }
}
