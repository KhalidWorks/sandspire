using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace Sandspire.Editor
{
    public static class BuiltInTraceCapture
    {
        public static void Capture()
        {
            try
            {
                var args = Environment.GetCommandLineArgs();
                string path = Argument(args, "-tracePath");
                if (path == null)
                    throw new ArgumentException("Supply -tracePath with an output file outside the checkout.");
                string sha = Argument(args, "-traceCommit") ?? Environment.GetEnvironmentVariable("SANDSPIRE_SHA");
                CaptureTo(path, sha);
            }
            catch (Exception failure)
            {
                UnityEngine.Debug.LogError(failure.ToString());
                EditorApplication.Exit(1);
            }
        }
        private static string Argument(string[] args, string name)
        {
            int index = Array.IndexOf(args, name);
            if (index < 0) return null;
            if (index + 1 == args.Length || args[index + 1].StartsWith("-", StringComparison.Ordinal))
                throw new ArgumentException($"Supply a value for {name}.");
            return args[index + 1];
        }
        public static void Capture(string tracePath) =>
            CaptureTo(tracePath, Environment.GetEnvironmentVariable("SANDSPIRE_SHA"));
        /// <summary>Runs capture with scoped callbacks for replay setup and failed-setup cleanup.</summary>
        public static void CaptureWithReplayHooks(string tracePath, Action<string, Scene> afterSetup,
            Action<Func<int>> afterDetach) =>
            CaptureTo(tracePath, Environment.GetEnvironmentVariable("SANDSPIRE_SHA"),
                new ReplayCapture(afterSetup, afterDetach));
        private static void CaptureTo(string tracePath, string testedCommit, ReplayCapture capture = null)
        {
            string root = Path.GetDirectoryName(Application.dataPath);
            string destination = ValidatePath(root, tracePath);
            if (testedCommit == null || testedCommit.Length != 40 || !testedCommit.All(Uri.IsHexDigit))
                throw new ArgumentException("Supply the tested 40-character hexadecimal SHA in -traceCommit " +
                    "or SANDSPIRE_SHA.");
            string staging = Path.Combine(Path.GetDirectoryName(destination), Path.GetRandomFileName());
            using var stream = new FileStream(staging, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            try
            {
                using (var writer = new StreamWriter(stream))
                    WriteTrace(writer, testedCommit, capture ?? new ReplayCapture());
                if (ValidatePath(root, tracePath) != destination)
                    throw new IOException("Trace output directory changed during capture.");
                File.Move(staging, destination);
            }
            catch
            {
                stream.Dispose();
                File.Delete(staging);
                throw;
            }
        }
        private static string ValidatePath(string root, string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                throw new ArgumentException("A trace output file is required.", nameof(path));
            string full = Path.GetFullPath(path);
            if (Path.DirectorySeparatorChar == '\\' && (full.StartsWith(@"\\", StringComparison.Ordinal) ||
                full.IndexOf(':', 2) >= 0))
                throw new ArgumentException("Use a local path without device or stream syntax.", nameof(path));
            string parent = Path.GetDirectoryName(full);
            if (!Directory.Exists(parent))
                throw new IOException("Trace output directory must exist.");
            EnsureOutside(root, full);
            parent = Resolve(parent);
            RejectUnresolvedLinks(parent);
            string resolved = Path.Combine(parent, Path.GetFileName(full));
            EnsureOutside(Resolve(root), resolved);
            if (File.Exists(resolved) || Directory.Exists(resolved))
                throw new IOException("Trace output must be a fresh file path.");
            return resolved;
        }
        private static string Resolve(string directory) =>
            Path.GetFullPath(Unsupported.ResolveSymlinks(directory));
        private static void RejectUnresolvedLinks(string directory)
        {
            for (var parent = new DirectoryInfo(directory); parent != null; parent = parent.Parent)
                if ((parent.Attributes & FileAttributes.ReparsePoint) != 0)
                    throw new IOException("Could not resolve a link in the trace output directory.");
        }
        private static void EnsureOutside(string root, string path)
        {
            string prefix = root.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            if (path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) ||
                path.Equals(root, StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("Trace output must be outside the checkout.", nameof(path));
        }
        private static void WriteTrace(TextWriter writer, string testedCommit, ReplayCapture capture)
        {
            BuiltInTraceScenario.Preflight();
            string recipeText = File.ReadAllText(Path.Combine(Application.dataPath,
                "Tests/EditMode/BuiltInTraceInputs.json")).Replace("\r\n", "\n");
            var recipe = JsonUtility.FromJson<CaptureRecipe>(recipeText);
            capture.Replay(recipe);
            writer.Write("{\"schemaVersion\":1,\"environment\":");
            writer.Write(JsonUtility.ToJson(new CaptureEnvironment(testedCommit, recipe.provenance)));
            // Keep the ordered inputs verbatim, excluding the historical controller's host evidence.
            int inputs = recipeText.IndexOf("  \"units\":", StringComparison.Ordinal);
            writer.Write(",\"recipe\":{\n" + recipeText.Substring(inputs).TrimEnd());
            writer.Write(",\"cases\":[");
            writer.Write(string.Join(",", capture.Cases.Select(item => JsonUtility.ToJson(item))));
            writer.Write("]}\n");
        }
        [Serializable]
        private sealed class CaptureRecipe
        {
            public Commits provenance = new();
            public Identity[] cases = Array.Empty<Identity>(), targets = Array.Empty<Identity>();

            [Serializable]
            public sealed class Identity
            {
                public string id = "";
            }

            [Serializable]
            public sealed class Commits
            {
                public string sourceCommit = "", observedTestedCommit = "";
            }
        }
        [Serializable]
        private sealed class CaptureEnvironment
        {
            public string sourceCommit, observedTestedCommit, testedCommit, unityVersion, unityRevision;
            public string editorPlatform, architecture, scriptingBackend, graphicsApi, pipeline;
            public bool batchMode, headless;

            internal CaptureEnvironment(string commit, CaptureRecipe.Commits provenance)
            {
                sourceCommit = provenance.sourceCommit;
                observedTestedCommit = provenance.observedTestedCommit;
                testedCommit = commit;
                unityVersion = Application.unityVersion;
                unityRevision = InternalEditorUtility.GetFullUnityVersion();
                editorPlatform = Application.platform.ToString();
                architecture = RuntimeInformation.ProcessArchitecture.ToString();
                scriptingBackend = Type.GetType("Mono.Runtime") != null ? "Mono" : "Unknown";
                graphicsApi = SystemInfo.graphicsDeviceType.ToString();
                pipeline = "Built-in";
                batchMode = Application.isBatchMode;
                headless = SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null;
            }
        }
        [Serializable]
        private sealed class ReplayCase
        {
            public string id;
            public List<FrameTrace> frames = new();
        }

        // The observer's target optionally implements these replay lifecycle callbacks.
        internal interface IReplayHooks
        {
            void Setup(BuiltInHeroOracle hero, string id, Action replayDetached);
            void FrameExited(int index, float admissionScale);
            void Detached();
        }

        private sealed class ReplayCapture : IReplayHooks
        {
            private readonly Action<string, Scene> _afterSetup;
            private readonly Action<Func<int>> _afterDetach;
            private BuiltInHeroOracle _hero;
            private FrameTrace _frame;
            private string[] _targetIds;
            private Action _replayDetached;
            private Exception _setupFailure;
            internal List<ReplayCase> Cases { get; } = new();

            internal ReplayCapture(Action<string, Scene> afterSetup = null, Action<Func<int>> afterDetach = null) =>
                (_afterSetup, _afterDetach) = (afterSetup, afterDetach);

            internal void Replay(CaptureRecipe recipe)
            {
                _targetIds = recipe.targets.Select(target => target.id).ToArray();
                foreach (var item in recipe.cases)
                    BuiltInTraceScenario.Replay(item.id, Observe);
            }

            public void Setup(BuiltInHeroOracle hero, string id, Action replayDetached)
            {
                _hero = hero;
                _frame = new FrameTrace { entryScale = hero.HitStop.TimeScale };
                Cases.Add(new ReplayCase { id = id });
                try
                {
                    _afterSetup?.Invoke(id, hero.ReplayScene);
                }
                catch (Exception failure)
                {
                    _replayDetached = replayDetached;
                    _setupFailure = failure;
                    throw;
                }
            }

            private void Observe(BuiltInTraceScenario.Observation observation)
            {
                if (observation.Contact is { } hit)
                {
                    _frame.AddContact(hit, observation.ColliderId, _hero);
                    return;
                }

                var sample = Snapshot(observation.Step.HasValue ? "Step" : observation.Event.Value.ToString(), _hero);
                if (observation.Step is { } step)
                    (sample.step, sample.point) = (step.Order, step.PreviousPosition);
                else
                {
                    sample.identity = observation.TargetId;
                    sample.vector = observation.Direction;
                    int targetIndex = Array.IndexOf(_targetIds, observation.TargetId);
                    sample.targetAlive = targetIndex >= 0 && _hero.TargetAlive(targetIndex);
                }
                _frame.observations.Add(sample);
            }

            public void Detached()
            {
                if (_replayDetached == null) return;
                try
                {
                    _afterDetach?.Invoke(() =>
                    {
                        _replayDetached();
                        return _frame.observations.Count;
                    });
                }
                catch (Exception cleanupFailure)
                {
                    _setupFailure.Data["ReplayCleanupFailure"] = cleanupFailure;
                }
                finally
                {
                    _replayDetached = null;
                    _setupFailure = null;
                }
            }

            public void FrameExited(int index, float admissionScale)
            {
                _frame.index = index;
                _frame.admissionScale = admissionScale;
                _frame.Complete(_hero, _targetIds.Length);
                Cases[Cases.Count - 1].frames.Add(_frame);
                _frame = new FrameTrace { entryScale = _frame.exitScale };
            }
        }
        [Serializable]
        private sealed class FrameTrace
        {
            public int index;
            public float entryScale, admissionScale, exitScale;
            public List<SampleDto> observations = new();
            public bool[] targetsAlive;
            public SampleDto exit;

            internal void AddContact(BuiltInOracleObservations.ContactResponse hit, string id, BuiltInHeroOracle hero)
            {
                var contact = Snapshot("Contact", hero);
                (contact.identity, contact.step, contact.segment) = (id, hit.Order.Step, hit.Order.Sequence);
                (contact.point, contact.normal) = (hit.HitPoint, hit.RawNormal);
                observations.Add(contact);
                var response = Snapshot("Response", hero);
                (response.identity, response.step, response.segment) = (id, hit.Order.Step, hit.Order.Sequence);
                (response.landed, response.vector, response.point) = (hit.Landed, hit.Velocity, hit.Remainder);
                observations.Add(response);
            }

            internal void Complete(BuiltInHeroOracle hero, int targetCount)
            {
                targetsAlive = Enumerable.Range(0, targetCount).Select(hero.TargetAlive).ToArray();
                exitScale = hero.HitStop.TimeScale;
                exit = Snapshot("FrameExit", hero);
            }
        }
        [Serializable]
        private sealed class SampleDto
        {
            public string kind, identity, state;
            public int step, segment, charges, maxCharges, dashCount;
            public Vector3 position, point, normal;
            public Vector2 velocity, vector;
            public float scale, dashTimeLeft, slashTimeLeft;
            public bool landed, targetAlive;
        }
        private static SampleDto Snapshot(string kind, BuiltInHeroOracle hero)
        {
            var model = hero.Model;
            return new SampleDto
            {
                kind = kind, position = hero.Position, velocity = model.Velocity, state = model.State.ToString(),
                charges = model.Charges, maxCharges = model.T.maxCharges, dashCount = model.DashCount,
                scale = hero.HitStop.TimeScale, dashTimeLeft = model.DashTimeLeft, slashTimeLeft = model.SlashTimeLeft
            };
        }
    }
}
