using UnityEngine;

/// <summary>White streak that follows the real sword tip while dashing or slashing.</summary>
public class SwordTrail : MonoBehaviour
{
    public TrailRenderer trail;
    public static SwordTrail I { get; private set; }
    float until;

    void Awake() { I = this; if (trail) trail.emitting = false; }

    public void Emit(float seconds) { until = Mathf.Max(until, Time.unscaledTime + seconds); }

    void LateUpdate()
    {
        if (trail) trail.emitting = Time.unscaledTime < until;
    }
}
