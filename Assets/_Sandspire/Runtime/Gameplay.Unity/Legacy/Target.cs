using System.Collections.Generic;
using UnityEngine;

/// <summary>A crystal shard target. Splits in two when cut.</summary>
public class Target : MonoBehaviour
{
    public static readonly List<Target> All = new List<Target>();
    public static bool AllDead { get { foreach (var t in All) if (t.Alive) return false; return true; } }

    public float radius = 0.6f;
    public Renderer body;
    public ParticleSystem burst;
    public Material shardMat;
    public Material streakMat;
    public bool Alive { get; private set; } = true;

    Vector3 basePos;
    float phase;

    void OnEnable() { All.Add(this); basePos = transform.position; phase = Random.value * 6f; }
    void OnDisable() { All.Remove(this); }

    void Update()
    {
        if (!Alive) return;
        phase += Time.deltaTime;
        transform.position = basePos + Vector3.up * Mathf.Sin(phase * 2f) * 0.12f;
        body.transform.Rotate(0, 90f * Time.deltaTime, 0, Space.World);
    }

    public void Kill(Vector2 dir)
    {
        if (!Alive) return;
        Alive = false;
        body.gameObject.SetActive(false);
        if (burst) burst.Play();
        Vector3 cutNormal = new Vector3(-dir.y, dir.x, 0f).normalized;
        SpawnHalf(cutNormal, dir);
        SpawnHalf(-cutNormal, dir);
        SpawnStreak(dir);
    }

    public void Revive()
    {
        Alive = true;
        body.gameObject.SetActive(true);
        transform.position = basePos;
    }

    void SpawnHalf(Vector3 side, Vector2 dir)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Destroy(go.GetComponent<Collider>());
        go.GetComponent<Renderer>().sharedMaterial = shardMat ? shardMat : body.sharedMaterial;
        go.transform.position = transform.position + side * 0.2f;
        go.transform.rotation = Quaternion.LookRotation(Vector3.forward, side) * Quaternion.Euler(0, 0, 45);
        go.transform.localScale = new Vector3(radius * 1.1f, radius * 0.55f, radius * 1.1f);
        var f = go.AddComponent<FlyAway>();
        f.velocity = side * 6f + (Vector3)(dir * 4f) + Vector3.up * 2f;
        f.spin = new Vector3(Random.Range(-720, 720), Random.Range(-720, 720), Random.Range(-720, 720));
    }

    void SpawnStreak(Vector2 dir)
    {
        var go = new GameObject("Streak");
        var lr = go.AddComponent<LineRenderer>();
        lr.sharedMaterial = streakMat;
        lr.positionCount = 2;
        Vector3 d = new Vector3(dir.x, dir.y, 0) * 2.2f;
        lr.SetPosition(0, transform.position - d + Vector3.back * 0.5f);
        lr.SetPosition(1, transform.position + d + Vector3.back * 0.5f);
        lr.widthCurve = new AnimationCurve(new Keyframe(0, 0), new Keyframe(0.5f, 0.35f), new Keyframe(1, 0));
        lr.startColor = lr.endColor = Color.white;
        go.AddComponent<FadeLine>();
    }
}

public class FlyAway : MonoBehaviour
{
    public Vector3 velocity, spin;
    float t;
    Vector3 s0;
    void Start() { s0 = transform.localScale; }
    void Update()
    {
        t += Time.deltaTime;
        velocity += Vector3.down * 25f * Time.deltaTime;
        transform.position += velocity * Time.deltaTime;
        transform.Rotate(spin * Time.deltaTime);
        transform.localScale = s0 * Mathf.Clamp01(1f - (t - 0.4f) / 0.4f);
        if (t > 0.8f) Destroy(gameObject);
    }
}

public class FadeLine : MonoBehaviour
{
    LineRenderer lr; float t;
    void Start() { lr = GetComponent<LineRenderer>(); }
    void Update()
    {
        t += Time.unscaledDeltaTime;
        float k = 1f - t / 0.18f;
        lr.widthMultiplier = Mathf.Max(0f, k);
        if (k <= 0) Destroy(gameObject);
    }
}
