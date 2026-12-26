using System.Collections.Generic;
using UnityEngine;

/// <summary>Plays Khalid's Meshy clips (legacy Animation) and handles facing / tilt.</summary>
public class HeroVisual : MonoBehaviour
{
    public enum Pose { Idle, Dash, Rise, Fall, Land, Slash }

    public Transform model;          // the imported GLB instance
    public Animation anim;           // legacy animation component
    public Transform hips;           // root-motion bone to pin
    public float crossFade = 0.08f;

    static readonly Dictionary<Pose, string[]> Clips = new Dictionary<Pose, string[]>
    {
        { Pose.Idle,  new[] { "Combat_Stance", "Idle", "Alert" } },
        { Pose.Dash,  new[] { "Ninja_Dash_Cut", "Air_Dash", "Forward_Flight_Loop" } },
        { Pose.Rise,  new[] { "Forward_Flight_Loop", "Air_Hover_Loop", "Jump_Takeoff" } },
        { Pose.Fall,  new[] { "Air_Hover_Loop", "Forward_Flight_Loop" } },
        { Pose.Land,  new[] { "Landing_Recovery", "Combat_Stance" } },
    };
    static readonly string[] Slashes = { "Air_Slash", "Rising_Slash", "Plunging_Strike", "Ninja_Spin_Slash" };

    Pose current = (Pose)(-1);
    int slashIndex;
    Vector3 hipsBind;
    float landUntil;
    float slashUntil;
    Quaternion targetRot = Quaternion.identity;

    void Awake()
    {
        if (anim == null) anim = GetComponentInChildren<Animation>();
        if (hips == null) hips = FindBone(transform, "hips");
        if (hips != null) hipsBind = hips.localPosition;
        if (anim != null)
        {
            foreach (AnimationState s in anim)
            {
                s.wrapMode = s.name.Contains("Loop") || s.name.Contains("Stance") ? WrapMode.Loop : WrapMode.ClampForever;
            }
        }
        Play(Pose.Idle);
    }

    static Transform FindBone(Transform t, string key)
    {
        if (t.name.ToLowerInvariant().EndsWith(key)) return t;
        foreach (Transform c in t) { var r = FindBone(c, key); if (r) return r; }
        return null;
    }

    string Pick(string[] names)
    {
        if (anim == null) return null;
        foreach (var n in names) if (anim[n] != null) return n;
        return null;
    }

    public void Play(Pose p)
    {
        if (p == current) return;
        if (Time.time < slashUntil && p != Pose.Dash) return;
        if (Time.time < landUntil && p == Pose.Idle) return;
        if (p == Pose.Land) landUntil = Time.time + 0.25f;
        current = p;
        if (!Clips.TryGetValue(p, out var names)) return;
        var c = Pick(names);
        if (c == null) return;
        if (p == Pose.Dash || p == Pose.Land) anim[c].time = 0f;
        anim.CrossFade(c, crossFade);
    }

    public void Slash()
    {
        var c = Slashes[slashIndex++ % Slashes.Length];
        if (anim == null || anim[c] == null) c = Pick(Slashes);
        if (c == null) return;
        anim[c].time = 0.05f;
        anim[c].speed = 1.6f;
        anim.CrossFade(c, 0.03f);
        current = Pose.Slash;
        slashUntil = Time.time + 0.22f;
    }

    public void SetFacing(int facing, float tiltDeg, float threeQuarter)
    {
        float yaw = facing > 0 ? 90f + threeQuarter : -90f - threeQuarter;
        targetRot = Quaternion.Euler(0, 0, tiltDeg) * Quaternion.Euler(0, yaw, 0);
        transform.localRotation = Quaternion.Slerp(transform.localRotation, targetRot, 1f - Mathf.Exp(-25f * Time.unscaledDeltaTime));
    }

    void LateUpdate()
    {
        // strip horizontal root motion so the body stays on the controller
        if (hips != null)
        {
            var p = hips.localPosition;
            hips.localPosition = new Vector3(hipsBind.x, p.y, hipsBind.z);
        }
    }
}
