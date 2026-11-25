using System.Collections;
using System.Collections.Generic;
using Sandspire.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using ETouch = UnityEngine.InputSystem.EnhancedTouch.Touch;

/// <summary>Reads swipes, drives the DashModel, moves the hero with sphere casts, and hits targets.</summary>
public class HeroController : MonoBehaviour
{
    public DashSettings settings;
    public HeroVisual visual;
    public Vector3 spawnPoint;

    public DashModel Model { get; private set; }
    public static HeroController Instance { get; private set; }

    // fixed-step simulation with render interpolation
    const float Step = 1f / 120f;
    const int MaxStepsPerFrame = 12;
    float accumulator;
    Vector3 simPrev, simCur;

    // latency: finger release -> sim reacts -> frame with first movement ends
    double pendingRelease = -1, pendingSimMs = -1;
    bool awaitingStep, measureThisFrame;

    Vector2 mouseStart;
    bool mouseDown;
    int facing = 1;
    const float Skin = 0.02f;
    float BodyCenter => settings.heroHeight * 0.5f;

    void Awake()
    {
        Instance = this;
        Model = new DashModel(settings ? settings.tuning : new DashTuning());
        if (spawnPoint == Vector3.zero) spawnPoint = transform.position;
        simPrev = simCur = transform.position;
    }

    void OnEnable() { EnhancedTouchSupport.Enable(); }

    public void ResetHero()
    {
        transform.position = spawnPoint;
        simPrev = simCur = spawnPoint;
        accumulator = 0;
        Model.ResetTo();
        Metrics.I?.OnReset();
        foreach (var t in Target.All) t.Revive();
        visual?.Play(HeroVisual.Pose.Idle);
        RoomState.Cleared = false;
    }

    void Update()
    {
        ReadInput();
        // Fixed 120 Hz simulation: same result on 60, 90 or 120 Hz phones; slow frames can't skip targets.
        accumulator += Time.deltaTime;
        int n = 0;
        while (accumulator >= Step && n < MaxStepsPerFrame)
        {
            simPrev = transform.position;
            Model.Tick(Step);
            Move(Step);
            CheckTargets(simPrev);
            simCur = transform.position;
            accumulator -= Step;
            n++;
            if (awaitingStep) { awaitingStep = false; measureThisFrame = true; }
        }
        if (n == MaxStepsPerFrame) accumulator = 0f;
        // draw the body between the last two sim states
        if (visual != null)
            visual.transform.position = Vector3.Lerp(simPrev, simCur, Mathf.Clamp01(accumulator / Step));
        UpdateVisual();
        if (measureThisFrame) { measureThisFrame = false; StartCoroutine(MeasureRender()); }
        if (transform.position.y < -8f) ResetHero();
    }

    // ---------------- input ----------------
    void ReadInput()
    {
        float minSwipe = Model.T.minSwipe * Mathf.Min(Screen.width, Screen.height);
        foreach (var t in ETouch.activeTouches)
        {
            // Use the touch's own start position so a quick flick that begins and ends
            // inside one frame is still read as a swipe.
            if (t.phase == UnityEngine.InputSystem.TouchPhase.Ended)
                Swipe(t.screenPosition - t.startScreenPosition, minSwipe, t.time);
        }

        var mouse = Mouse.current;
        if (mouse != null && Touchscreen.current == null)
        {
            if (mouse.leftButton.wasPressedThisFrame) { mouseDown = true; mouseStart = mouse.position.ReadValue(); }
            if (mouseDown && mouse.leftButton.wasReleasedThisFrame)
            {
                mouseDown = false;
                Swipe(mouse.position.ReadValue() - mouseStart, minSwipe, Time.realtimeSinceStartupAsDouble);
            }
        }
    }

    void Swipe(Vector2 delta, float minSwipe, double releaseTime)
    {
        var mt = Metrics.I;
        if (mt) mt.swipes++;
        if (delta.magnitude < minSwipe) { if (mt) mt.tooShort++; return; }
        if (Model.TryDash(delta))
        {
            if (Mathf.Abs(delta.x) > 0.01f) facing = delta.x > 0 ? 1 : -1;
            visual?.Play(HeroVisual.Pose.Dash);
            SwordTrail.I?.Emit(Model.T.dashDuration + 0.05f);
            Haptics.Pulse(12, 70);
            if (mt) mt.OnDash();
            pendingRelease = releaseTime;
            pendingSimMs = (Time.realtimeSinceStartupAsDouble - releaseTime) * 1000.0;
            awaitingStep = true;
        }
        else if (mt) mt.rejectedNoCharge++;
    }

    IEnumerator MeasureRender()
    {
        double release = pendingRelease, simMs = pendingSimMs;
        yield return new WaitForEndOfFrame();
        if (release < 0) yield break;
        double renderMs = (Time.realtimeSinceStartupAsDouble - release) * 1000.0;
        Metrics.I?.AddLatency((float)simMs, (float)renderMs);
    }

    // ---------------- movement ----------------
    void Move(float dt)
    {
        var m = Model;
        float r = m.T.heroRadius;
        Vector3 delta = (Vector3)(m.Velocity * dt);

        for (int i = 0; i < 3 && delta.sqrMagnitude > 1e-8f; i++)
        {
            Vector3 center = transform.position + Vector3.up * BodyCenter;
            float dist = delta.magnitude;
            Vector3 dir = delta / dist;
            if (Physics.SphereCast(center, r, dir, out var hit, dist + Skin, ~0, QueryTriggerInteraction.Ignore))
            {
                float move = Mathf.Max(0f, hit.distance - Skin);
                transform.position += dir * move;
                Vector3 n = hit.normal; n.z = 0; n.Normalize();
                if (n.y > 0.6f && m.Velocity.y <= 0.01f)
                {
                    bool wasAir = m.State != HeroState.Grounded;
                    m.Land();
                    if (wasAir) { visual?.Play(HeroVisual.Pose.Land); Metrics.I?.OnLand(); }
                    delta = Vector3.zero;
                    break;
                }
                // slide along wall / ceiling
                Vector3 rest = dir * (dist - move);
                rest -= Vector3.Dot(rest, n) * n;
                Vector2 v = m.Velocity;
                float vn = Vector2.Dot(v, n);
                if (vn < 0) m.Velocity = v - vn * (Vector2)n;
                delta = rest;
            }
            else
            {
                transform.position += delta;
                delta = Vector3.zero;
            }
        }

        // ground check
        if (m.State == HeroState.Grounded)
        {
            Vector3 c = transform.position + Vector3.up * BodyCenter;
            if (!Physics.SphereCast(c, r * 0.95f, Vector3.down, out _, BodyCenter - r + 0.12f, ~0, QueryTriggerInteraction.Ignore))
                m.LeaveGround();
        }
        var p = transform.position; p.z = 0; transform.position = p;
        // count any frame where the body ended up inside level geometry
        if (Physics.CheckSphere(p + Vector3.up * BodyCenter, r * 0.8f, ~0, QueryTriggerInteraction.Ignore))
            if (Metrics.I) Metrics.I.penetrations++;
    }

    void CheckTargets(Vector3 before)
    {
        if (Model.State == HeroState.Grounded) return;
        Vector3 up = Vector3.up * BodyCenter;
        Vector3 a = before + up, b = transform.position + up;
        for (int k = Target.All.Count - 1; k >= 0; k--)
        {
            var t = Target.All[k];
            if (!t.Alive) continue;
            float reach = Model.T.heroRadius + t.radius + Model.T.hitReach;
            if (DistToSegmentSq(t.transform.position, a, b) <= reach * reach)
            {
                Vector2 dir = Model.Velocity.sqrMagnitude > 0.01f ? Model.Velocity.normalized : Vector2.up;
                t.Kill(dir);
                Model.OnTargetHit();
                visual?.Slash();
                SwordTrail.I?.Emit(0.2f);
                Haptics.Pulse(30, 200);
                Metrics.I?.OnHit();
                HitStop.Do(Model.T.hitStop, Model.T.hitStopScale);
                if (Target.AllDead) { RoomState.Cleared = true; Metrics.I?.OnClear(); }
            }
        }
    }

    static float DistToSegmentSq(Vector3 p, Vector3 a, Vector3 b)
    {
        Vector3 ab = b - a;
        float len = ab.sqrMagnitude;
        float u = len < 1e-8f ? 0f : Mathf.Clamp01(Vector3.Dot(p - a, ab) / len);
        return (a + ab * u - p).sqrMagnitude;
    }

    void UpdateVisual()
    {
        if (visual == null) return;
        var m = Model;
        float tilt = 0f;
        if (m.State == HeroState.Dash)
        {
            var v = m.Velocity;
            tilt = Mathf.Atan2(v.y, Mathf.Abs(v.x)) * Mathf.Rad2Deg * settings.dashTiltFactor * facing;
        }
        visual.SetFacing(facing, tilt, settings.threeQuarterYaw);
        if (!m.IsSlashing)
        {
            if (m.State == HeroState.Air) visual.Play(m.Velocity.y > 2f ? HeroVisual.Pose.Rise : HeroVisual.Pose.Fall);
            else if (m.State == HeroState.Grounded) visual.Play(HeroVisual.Pose.Idle);
        }
    }
}

public static class RoomState { public static bool Cleared; }

public static class HitStop
{
    static HitStopRunner runner;
    public static void Do(float realSeconds, float scale)
    {
        if (realSeconds <= 0) return;
        if (runner == null) runner = new GameObject("HitStop").AddComponent<HitStopRunner>();
        runner.Run(realSeconds, scale);
    }
}

public class HitStopRunner : MonoBehaviour
{
    float until;
    public void Run(float secs, float scale)
    {
        until = Time.unscaledTime + secs;
        Time.timeScale = scale;
    }
    void Update()
    {
        if (Time.timeScale < 1f && Time.unscaledTime >= until) Time.timeScale = 1f;
    }
}
