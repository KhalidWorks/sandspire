namespace Sandspire.Analyzer;

// Authored declarations for Roslyn's in-memory binding probe. No engine implementation.
internal static class UnityBindingSurface
{
    internal const string Surface = """
        using System;
        using System.Runtime.CompilerServices;
        using System.Threading;
        namespace UnityEngine
        {
            public class Object
            {
                public string name { get; set; }
                public static implicit operator bool(Object value) => throw null;
                public static bool operator ==(Object a, Object b) => throw null;
                public static bool operator !=(Object a, Object b) => throw null;
                public static void DontDestroyOnLoad(Object target) => throw null;
                public static void Destroy(Object obj) => throw null;
                public static void Destroy(Object obj, float t) => throw null;
            }
            public class Component : Object
            {
                public GameObject gameObject => throw null;
                public Transform transform => throw null;
            }
            public class Behaviour : Component { }
            public class MonoBehaviour : Behaviour { }
            public sealed class GameObject : Object
            {
                public GameObject(string name) => throw null;
                public int layer { get; set; }
                public bool activeInHierarchy => throw null;
                public SceneManagement.Scene scene => throw null;
                public T[] GetComponentsInChildren<T>() => throw null;
                public T AddComponent<T>() where T : Component => throw null;
            }
            public class Debug
            {
                public static void Log(object message) => throw null;
                public static void Log(object message, Object context) => throw null;
            }
            public class ScriptableObject : Object { }
            [AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
            public sealed class CreateAssetMenuAttribute : Attribute { }
            public struct Touch { private int storage; }
            public struct Mathf
            {
                public static float Abs(float f) => throw null;
                public static int Abs(int value) => throw null;
                public static float Clamp01(float value) => throw null;
                public static float Min(float a, float b) => throw null;
                public static float Max(float a, float b) => throw null;
                public static int Max(int a, int b) => throw null;
                public static bool Approximately(float a, float b) => throw null;
            }
            public static class Time
            {
                public static int frameCount => throw null;
                public static float deltaTime => throw null;
            }
            public static class Random
            {
                public static int Range(int minInclusive, int maxExclusive) => throw null;
                public static float Range(float minInclusive, float maxInclusive) => throw null;
            }
            public class Application
            {
                public static string streamingAssetsPath => throw null;
                public static bool isFocused => throw null;
                public static event Action<bool> focusChanged;
            }
                public sealed class Awaitable<T>
            {
                private Awaitable() { }
                public Awaiter GetAwaiter() => throw null;
                public struct Awaiter : INotifyCompletion
                {
                    private readonly Awaitable<T> state;
                    public bool IsCompleted => throw null;
                    public void OnCompleted(Action continuation) => throw null;
                    public T GetResult() => throw null;
                }
            }
        }
        """ + "\n" + Gameplay + "\n" + MissingUnity.AsyncSurface + "\n" + """
        namespace UnityEngine.InputSystem { public enum TouchPhase { None, Began, Moved, Ended, Canceled, Stationary } }
        namespace UnityEngine.InputSystem.EnhancedTouch
        {
            public static class EnhancedTouchSupport
            {
                public static void Enable() => throw null;
                public static void Disable() => throw null;
            }
            public class Finger
            {
                internal Finger() { }
                public int index => throw null;
                public Touch currentTouch => throw null;
            }
            public struct Touch
            {
                public static Utilities.ReadOnlyArray<Touch> activeTouches => throw null;
                public static event Action<Finger> onFingerDown, onFingerMove, onFingerUp;
                public int touchId => throw null;
                public TouchPhase phase => throw null;
                public Vector2 screenPosition => throw null;
                public Vector2 startScreenPosition => throw null;
            }
        }
        namespace UnityEngine.InputSystem.Utilities
        {
            using System.Collections;
            using System.Collections.Generic;
            public struct ReadOnlyArray<T> : IReadOnlyList<T>
            {
                public int Count => throw null;
                public T this[int index] => throw null;
                public Enumerator GetEnumerator() => throw null;
                IEnumerator<T> IEnumerable<T>.GetEnumerator() => throw null;
                IEnumerator IEnumerable.GetEnumerator() => throw null;
                public struct Enumerator : IEnumerator<T>
                {
                    public T Current => throw null;
                    object IEnumerator.Current => throw null;
                    public bool MoveNext() => throw null;
                    public void Reset() => throw null;
                    public void Dispose() => throw null;
                }
            }
        }
        namespace UnityEngine.Networking
        {
            public class UnityWebRequestAsyncOperation : AsyncOperation { }
            public class DownloadHandler : IDisposable
            {
                private DownloadHandler() { }
                public string text => throw null;
                public void Dispose() => throw null;
            }
            public class UnityWebRequest : IDisposable
            {
                public enum Result { InProgress, Success, ConnectionError, ProtocolError, DataProcessingError }
                public static UnityWebRequest Get(string uri) => throw null;
                public static UnityWebRequest Get(Uri uri) => throw null;
                public UnityWebRequestAsyncOperation SendWebRequest() => throw null;
                public Result result => throw null;
                public DownloadHandler downloadHandler => throw null;
                public long responseCode => throw null;
                public void Dispose() => throw null;
            }
        }
        """;

    const string Gameplay = """
        namespace UnityEngine
        {
            public struct Rect : IEquatable<Rect>
            {
                public float yMin { get; set; }
                public float width { get; set; }
                public float height { get; set; }
                public Vector2 center { get; set; }
                public bool Contains(Vector2 point) => throw null;
                public bool Equals(Rect other) => throw null;
            }
            public static class Screen
            {
                public static Rect safeArea => throw null;
                public static int width => throw null;
            }
            public struct Vector2 : IEquatable<Vector2>
            {
                public float x, y;
                public float sqrMagnitude => throw null;
                public Vector2(float x, float y) => throw null;
                public static Vector2 operator -(Vector2 a, Vector2 b) => throw null;
                public bool Equals(Vector2 other) => throw null;
            }
            public struct Vector3 : IEquatable<Vector3>
            {
                public float x, y, z;
                public float magnitude => throw null;
                public float sqrMagnitude => throw null;
                public static Vector3 zero => throw null;
                public static Vector3 up => throw null;
                public Vector3(float x, float y, float z) => throw null;
                public static Vector3 operator +(Vector3 a, Vector3 b) => throw null;
                public static Vector3 operator -(Vector3 a, Vector3 b) => throw null;
                public static Vector3 operator -(Vector3 a) => throw null;
                public static Vector3 operator *(Vector3 a, float b) => throw null;
                public static Vector3 operator /(Vector3 a, float b) => throw null;
                public static bool operator ==(Vector3 a, Vector3 b) => throw null;
                public static bool operator !=(Vector3 a, Vector3 b) => throw null;
                public bool Equals(Vector3 other) => throw null;
            }
            public struct Quaternion
            {
                private float storage;
                public static float Dot(Quaternion a, Quaternion b) => throw null;
                public static Quaternion Inverse(Quaternion rotation) => throw null;
                public static Vector3 operator *(Quaternion rotation, Vector3 point) => throw null;
            }
            public struct Pose { public Vector3 position; public Quaternion rotation; }
            public struct LayerMask { public int value { get; set; } }
            public struct Bounds { public Vector3 size { get; set; } }
            public class Transform : Component
            {
                public Vector3 position { get; set; }
                public Quaternion rotation { get; set; }
                public Vector3 localScale { get; set; }
                public Vector3 lossyScale => throw null;
                public Vector3 TransformPoint(Vector3 position) => throw null;
                public void SetPositionAndRotation(Vector3 position, Quaternion rotation) => throw null;
            }
            public sealed class Mesh : Object { private Mesh() { } }
            public class Collider : Component
            {
                public bool enabled { get; set; }
                public bool isTrigger { get; set; }
                public Bounds bounds => throw null;
                public Vector3 ClosestPoint(Vector3 position) => throw null;
            }
            public class BoxCollider : Collider
            { public Vector3 center { get; set; } public Vector3 size { get; set; } }
            public class SphereCollider : Collider
            { public Vector3 center { get; set; } public float radius { get; set; } }
            public class CapsuleCollider : Collider
            {
                public Vector3 center { get; set; }
                public float radius { get; set; }
                public float height { get; set; }
                public int direction { get; set; }
            }
            public class MeshCollider : Collider
            { public bool convex { get; set; } public Mesh sharedMesh { get; set; } }
            public struct RaycastHit
            {
                public Collider collider => throw null;
                public Vector3 point { get; set; }
                public Vector3 normal { get; set; }
                public float distance { get; set; }
            }
            public enum QueryTriggerInteraction { UseGlobal, Ignore, Collide }
            public static class Physics
            {
                public static PhysicsScene defaultPhysicsScene => throw null;
                public static void SyncTransforms() => throw null;
            }
            public struct PhysicsScene
            {
                private int storage;
                public bool IsValid() => throw null;
                public static bool operator ==(PhysicsScene lhs, PhysicsScene rhs) => throw null;
                public static bool operator !=(PhysicsScene lhs, PhysicsScene rhs) => throw null;
                public int Raycast(Vector3 origin, Vector3 direction, RaycastHit[] raycastHits,
                    float maxDistance, int layerMask, QueryTriggerInteraction queryTriggerInteraction) => throw null;
                public int OverlapSphere(Vector3 position, float radius, Collider[] results, int layerMask,
                    QueryTriggerInteraction queryTriggerInteraction) => throw null;
                public int SphereCast(Vector3 origin, float radius, Vector3 direction, RaycastHit[] results,
                    float maxDistance, int layerMask, QueryTriggerInteraction queryTriggerInteraction) => throw null;
            }
        }
        namespace UnityEngine.SceneManagement
        {
            public struct Scene
            {
                private int storage;
                public bool IsValid() => throw null;
                public int rootCount => throw null;
                public bool isLoaded => throw null;
                public GameObject[] GetRootGameObjects() => throw null;
                public static bool operator ==(Scene a, Scene b) => throw null;
                public static bool operator !=(Scene a, Scene b) => throw null;
            }
            public static class SceneManager
            {
                public static void MoveGameObjectToScene(GameObject go, Scene scene) => throw null;
            }
            public static class PhysicsSceneExtensions
            {
                public static PhysicsScene GetPhysicsScene(this Scene scene) => throw null;
            }
        }
        """;
}
