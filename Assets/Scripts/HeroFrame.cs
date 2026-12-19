using System.Collections;
using UnityEngine;

public partial class HeroController
{
    const float Step = 1f / 120f;
    float accumulator;
    Vector3 simPrev, simCur;
    double pendingRelease = -1, pendingSimMs = -1;
    bool awaitingStep, measureThisFrame;
    LegacyMovementTrace trace;

    internal void InitializeReplay(LegacyMovementTrace replay)
    {
        trace = replay;
        InitializeFrame();
    }

    double Realtime() => trace == null ? Time.realtimeSinceStartupAsDouble : trace.Realtime();

    bool Cast((Vector3 Origin, Vector3 Direction) ray, float radius, float distance, out RaycastHit hit) =>
        trace == null
            ? Physics.SphereCast(ray.Origin, radius, ray.Direction, out hit, distance, ~0,
                QueryTriggerInteraction.Ignore)
            : trace.Physics.SphereCast(ray.Origin, radius, ray.Direction, out hit, distance, ~0,
                QueryTriggerInteraction.Ignore);

    void PresentDash(Metrics metrics)
    {
        if (trace != null) return;
        visual?.Play(HeroVisual.Pose.Dash);
        SwordTrail.I?.Emit(Model.T.dashDuration + 0.05f);
        Haptics.Pulse(12, 70);
        if (metrics) metrics.OnDash();
    }

    void PresentLand(bool wasAir)
    {
        if (!wasAir || trace != null) return;
        visual?.Play(HeroVisual.Pose.Land);
        Metrics.I?.OnLand();
    }

    void HitTarget(Target target, int index)
    {
        Vector2 dir = Model.Velocity.sqrMagnitude > 0.01f ? Model.Velocity.normalized : Vector2.up;
        if (trace == null) target.Kill(dir);
        else trace.Kill(index, dir, Model.Charges);
        Model.OnTargetHit();
        if (trace == null) PresentHit();
        else trace.Hit(Model.T.hitStop, Model.T.hitStopScale);
    }

    void PresentFrame()
    {
        var rendered = Vector3.Lerp(simPrev, simCur, Mathf.Clamp01(accumulator / Step));
        if (trace == null)
        {
            if (visual != null) visual.transform.position = rendered;
            UpdateVisual();
        }
        else trace.Observe?.Invoke("present", rendered, accumulator);
        if (measureThisFrame)
        {
            measureThisFrame = false;
            if (trace == null) StartCoroutine(MeasureRender());
            else trace.Schedule(pendingRelease, pendingSimMs);
        }
    }

    IEnumerator MeasureRender()
    {
        double release = pendingRelease, simMs = pendingSimMs;
        yield return new WaitForEndOfFrame();
        if (release < 0) yield break;
        double renderMs = (Time.realtimeSinceStartupAsDouble - release) * 1000.0;
        Metrics.I?.AddLatency((float)simMs, (float)renderMs);
    }
}
