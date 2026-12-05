using Sandspire.Core;
using UnityEngine;
internal enum TraceKind
{
    Swipe, TooShort, Dash, Rejected, SimulationLatency, Contact, Landing, Slide, Penetration,
    Kill, Hit, StopStarted, Clear, Step, Interpolated, Reset, Exit, StopExpired, RenderScheduled
}
internal readonly struct LegacyMovementTrace
{
    internal readonly TraceKind Kind;
    internal readonly int Index;
    internal readonly Vector3 Vector, Velocity;
    internal readonly (Vector3 Normal, Vector3 Point, float Distance) Contact;
    internal readonly double SimulationMs, ReleaseTime;
    internal readonly (Vector3 Prev, Vector3 Cur, Vector3 Position, float Accumulator) Positions;
    internal readonly (HeroState State, int Charges, int Dashes, float DashLeft, float SlashLeft) Model;
    internal LegacyMovementTrace(TraceKind kind, int index = -1, Vector3 vector = default, Vector3 velocity = default)
    { this = default; Kind = kind; Index = index; Vector = vector; Velocity = velocity; }
    internal LegacyMovementTrace(RaycastHit hit) : this(TraceKind.Contact)
    { Contact = (hit.normal, hit.point, hit.distance); }
    internal LegacyMovementTrace(double ms, TraceKind kind = TraceKind.SimulationLatency, double release = -1)
        : this(kind) { SimulationMs = ms; ReleaseTime = release; }
    internal LegacyMovementTrace(TraceKind kind, int step, (Vector3, Vector3, Vector3, float) pos, DashModel model)
        : this(kind, step, velocity: model.Velocity)
    { Positions = pos; Model = (model.State, model.Charges, model.DashCount, model.DashTimeLeft, model.SlashTimeLeft); }
}
internal readonly struct LegacyTarget
{
    readonly HeroFrame frame;
    readonly int index;
    internal LegacyTarget(HeroFrame frame, int index) { this.frame = frame; this.index = index; }
    internal static int Count(HeroFrame frame) => frame?.Targets.Length ?? Target.All.Count;
    internal bool Alive => frame?.Targets[index].Alive ?? Target.All[index].Alive;
    internal float radius => frame?.Targets[index].Radius ?? Target.All[index].radius;
    internal Vector3 Position => frame?.Targets[index].Position ?? Target.All[index].transform.position;
    internal void Kill(Vector2 dir)
    {
        if (frame == null) Target.All[index].Kill(dir);
        else { frame.Targets[index].Alive = false; frame.Note(TraceKind.Kill, index, dir); }
    }
    internal sealed class ReplayTarget
    {
        readonly Vector3 spawn;
        internal readonly float Radius;
        internal Vector3 Position;
        internal bool Alive { get; set; } = true;
        internal ReplayTarget(Vector3 position, float radius) { spawn = Position = position; Radius = radius; }
        internal void Revive() { Alive = true; Position = spawn; }
    }
}
