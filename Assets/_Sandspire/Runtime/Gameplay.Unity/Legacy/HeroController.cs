using Sandspire.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using ETouch = UnityEngine.InputSystem.EnhancedTouch.Touch;

/// <summary>Reads swipes, drives the DashModel, moves the hero with sphere casts, and hits targets.</summary>
public partial class HeroController : MonoBehaviour
{
    public LegacyDashSettings settings;
    public HeroVisual visual;
    public Vector3 spawnPoint;

    public DashModel Model { get; private set; }
    public static HeroController Instance { get; private set; }

    Vector2 mouseStart;
    bool mouseDown;
    int facing = 1;
    const float Skin = 0.02f;
    float BodyCenter => settings.heroHeight * 0.5f;

    void Awake()
    {
        Instance = this;
        InitializeFrame();
    }

    void InitializeFrame()
    {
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
        if (trace != null) { trace.Reset(); return; }
        Metrics.I?.OnReset();
        foreach (var t in Target.All) t.Revive();
        visual?.Play(HeroVisual.Pose.Idle);
        RoomState.Cleared = false;
    }

    void Update() => RunFrame();

    void RunFrame()
    {
        if (trace == null) ReadInput();
        else trace.ReadInput(Swipe, Model.T.minSwipe);
        // Fixed 120 Hz simulation: same result on 60, 90 or 120 Hz phones; slow frames can't skip targets.
        accumulator += trace == null ? Time.deltaTime : trace.ScaledDelta();
        const int MaxStepsPerFrame = 12;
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
            trace?.Observe?.Invoke("step", simCur, Step);
        }
        if (n == MaxStepsPerFrame) accumulator = 0f;
        PresentFrame();
        if (transform.position.y < -8f) ResetHero();
        trace?.Observe?.Invoke("exit", transform.position, accumulator);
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
            if (mouse.leftButton.wasPressedThisFrame)
            {
                mouseDown = true; mouseStart = mouse.position.ReadValue();
            }
            if (mouseDown && mouse.leftButton.wasReleasedThisFrame)
            {
                mouseDown = false;
                Swipe(mouse.position.ReadValue() - mouseStart, minSwipe, Time.realtimeSinceStartupAsDouble);
            }
        }
    }

    void Swipe(Vector2 delta, float minSwipe, double releaseTime)
    {
        var mt = trace == null ? Metrics.I : null;
        if (mt) mt.swipes++;
        if (delta.magnitude < minSwipe) { if (mt) mt.tooShort++; return; }
        if (Model.TryDash(delta))
        {
            if (Mathf.Abs(delta.x) > 0.01f) facing = delta.x > 0 ? 1 : -1;
            PresentDash(mt);
            pendingRelease = releaseTime;
            pendingSimMs = (Realtime() - releaseTime) * 1000.0;
            awaitingStep = true;
        }
        else if (mt) mt.rejectedNoCharge++;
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
            if (Cast((center, dir), r, dist + Skin, out var hit))
            {
                float move = Mathf.Max(0f, hit.distance - Skin);
                transform.position += dir * move;
                Vector3 n = hit.normal; n.z = 0; n.Normalize();
                if (n.y > 0.6f && m.Velocity.y <= 0.01f)
                {
                    bool wasAir = m.State != HeroState.Grounded;
                    m.Land();
                    PresentLand(wasAir);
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

        FinishMove(r);
    }

    void FinishMove(float r)
    {
        // ground check
        if (Model.State == HeroState.Grounded)
        {
            Vector3 c = transform.position + Vector3.up * BodyCenter;
            if (!Cast((c, Vector3.down), r * 0.95f, BodyCenter - r + 0.12f, out _))
                Model.LeaveGround();
        }
        var p = transform.position; p.z = 0; transform.position = p;
        // count any frame where the body ended up inside level geometry
        if (trace == null &&
            Physics.CheckSphere(p + Vector3.up * BodyCenter, r * 0.8f, ~0, QueryTriggerInteraction.Ignore))
            if (Metrics.I) Metrics.I.penetrations++;
    }

    void CheckTargets(Vector3 before)
    {
        if (Model.State == HeroState.Grounded) return;
        Vector3 up = Vector3.up * BodyCenter;
        Vector3 a = before + up, b = transform.position + up;
        for (int k = (trace?.Targets.Length ?? Target.All.Count) - 1; k >= 0; k--)
        {
            var t = trace == null ? Target.All[k] : null;
            if (trace == null ? !t.Alive : trace.Dead.Contains(k)) continue;
            var (position, radius) = trace == null ? (t.transform.position, t.radius) : trace.Targets[k];
            float reach = Model.T.heroRadius + radius + Model.T.hitReach;
            if (DistToSegmentSq(position, a, b) <= reach * reach)
                HitTarget(t, k);
        }
    }

    void PresentHit()
    {
        visual?.Slash();
        SwordTrail.I?.Emit(0.2f);
        Haptics.Pulse(30, 200);
        Metrics.I?.OnHit();
        HitStop.Do(Model.T.hitStop, Model.T.hitStopScale);
        if (Target.AllDead) { RoomState.Cleared = true; Metrics.I?.OnClear(); }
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
