using System;

namespace Sandspire.Contracts
{
    /// <summary>A copied simulation input. Default is neutral walk.</summary>
    public readonly struct SimCommand
    {
        public SimCommandKind Kind { get; }
        public WalkIntent Walk { get; }

        // Signed displacement in units of 1/4096 safe-area widths. The adapter quantizes both axes.
        public short AimX { get; }
        public short AimY { get; }

        private SimCommand(SimCommandKind kind, WalkIntent walk = default, short aimX = 0, short aimY = 0)
        {
            Kind = kind;
            Walk = walk;
            AimX = aimX;
            AimY = aimY;
        }

        public static SimCommand SetWalk(WalkIntent intent)
        {
            if (intent is not (WalkIntent.Left or WalkIntent.Neutral or WalkIntent.Right))
                throw new ArgumentOutOfRangeException(nameof(intent));

            return new SimCommand(SimCommandKind.Walk, intent);
        }

        public static SimCommand AimStart(short x, short y) =>
            new SimCommand(SimCommandKind.AimStart, aimX: x, aimY: y);

        public static SimCommand AimUpdate(short x, short y) =>
            new SimCommand(SimCommandKind.AimUpdate, aimX: x, aimY: y);

        // Release carries its own sample. Cancel clears intent without synthesizing release.
        public static SimCommand AimRelease(short x, short y) =>
            new SimCommand(SimCommandKind.AimRelease, aimX: x, aimY: y);

        public static SimCommand AimCancel() => new SimCommand(SimCommandKind.AimCancel);
        public static SimCommand Pause() => new SimCommand(SimCommandKind.Pause);
        public static SimCommand Resume() => new SimCommand(SimCommandKind.Resume);
        public static SimCommand Recenter() => new SimCommand(SimCommandKind.Recenter);
    }
}
