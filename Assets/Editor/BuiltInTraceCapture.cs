using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine.SceneManagement;
using UnityEngine;
namespace Sandspire.Editor
{
    public static class BuiltInTraceCapture
    {
        private const string RecipePath = "Assets/Tests/EditMode/BuiltInTraceInputs.json";
        private const BindingFlags PrivateStatic = BindingFlags.NonPublic | BindingFlags.Static;
        public static void Capture()
        {
            try
            {
                var args = Environment.GetCommandLineArgs();
                int index = Array.IndexOf(args, "-tracePath");
                if (index < 0 || index + 1 == args.Length || args[index + 1].StartsWith("-", StringComparison.Ordinal))
                    throw new ArgumentException("Supply -tracePath with an output file outside the checkout.");
                Capture(args[index + 1]);
            }
            catch (Exception failure)
            {
                UnityEngine.Debug.LogError(failure.ToString());
                EditorApplication.Exit(1);
            }
        }

        public static void Capture(string tracePath) => CaptureTo(tracePath, null);

        internal static void CaptureTo(string tracePath, Action<object> afterReplaySetup)
        {
            string root = Path.GetDirectoryName(Application.dataPath);
            string destination = ValidatePath(root, tracePath);
            BuiltInTraceScenario.Preflight();
            string staging = Path.Combine(Path.GetDirectoryName(destination), Path.GetRandomFileName());
            using (var stream = new FileStream(staging, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                try
                {
                    using (var writer = new StreamWriter(stream, new UTF8Encoding(false)))
                        WriteTrace(writer, root, afterReplaySetup);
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

        private static void WriteTrace(TextWriter writer, string root, Action<object> setup)
        {
            var scenario = typeof(BuiltInTraceScenario);
            // The scenario exposes only in-frame observations publicly. Reuse its pinned driver
            // directly to sample the oracle on both sides of each frame.
            var drive = scenario.GetMethod("DriveFrame", PrivateStatic);
            var map = scenario.GetMethod("MapColliders", PrivateStatic);
            string hash = (string)scenario.GetField("RecipeHash", PrivateStatic).GetRawConstantValue();
            string recipeText = (string)scenario.GetMethod("ReadPinned", PrivateStatic)
                .Invoke(null, new object[] { root, RecipePath, hash, true });
            var recipe = JsonUtility.FromJson(recipeText, scenario.GetNestedType("Recipe", BindingFlags.NonPublic));
            var provenance = JsonUtility.FromJson<RecipeProvenance>(recipeText).provenance;
            writer.Write("{\"schemaVersion\":1,\"environment\":");
            writer.Write(JsonUtility.ToJson(new CaptureEnvironment(root, provenance)));
            // Keep the ordered inputs verbatim, excluding the historical controller's host evidence.
            writer.Write(",\"recipe\":{\n");
            writer.Write(recipeText.Substring(recipeText.IndexOf("  \"units\":", StringComparison.Ordinal)).TrimEnd());
            writer.Write(",\"cases\":[");
            var cases = (Array)Read(recipe, "cases");
            for (int index = 0; index < cases.Length; index++)
            {
                if (index != 0) writer.Write(',');
                var replay = new ReplayCase(recipe, cases.GetValue(index));
                Replay(replay, recipe, (drive, map), setup);
                writer.Write(JsonUtility.ToJson(replay));
            }
            writer.Write("]}\n");
        }

        private static void Replay(ReplayCase replay, object recipe, (MethodInfo Drive, MethodInfo Map) driver,
            Action<object> setup)
        {
            var active = SceneManager.GetActiveScene();
            try
            {
                BuiltInHeroOracle.RunAscent(false, hero =>
                {
                    var ids = (EntityId[])driver.Map.Invoke(null, new[] { (object)hero.ReplayScene, recipe });
                    replay.Run(hero, ids, driver.Drive, setup);
                });
            }
            finally
            {
                if (SceneManager.GetActiveScene() != active && !SceneManager.SetActiveScene(active))
                    throw new InvalidOperationException("Could not restore the active scene after replay.");
            }
        }

        private static object Read(object value, string field) => value.GetType().GetField(field).GetValue(value);
        private static string TestedCommit(string root)
        {
            string metadata = Path.Combine(root, ".git");
            if (!File.Exists(metadata) && !Directory.Exists(metadata))
            {
                string supplied = Environment.GetEnvironmentVariable("SANDSPIRE_SHA");
                if (Core.BuildSha.IsValid(supplied)) return supplied;
                throw new IOException("A Git-free project requires SANDSPIRE_SHA from the verified checkout.");
            }
            using var git = Process.Start(new ProcessStartInfo("git", "rev-parse --verify HEAD")
            {
                WorkingDirectory = root, UseShellExecute = false, RedirectStandardOutput = true, CreateNoWindow = true
            });
            if (!git.WaitForExit(10000))
            {
                git.Kill();
                throw new IOException("Timed out resolving the tested Git commit.");
            }
            string sha = git.StandardOutput.ReadToEnd().Trim();
            if (git.ExitCode != 0 || !Core.BuildSha.IsValid(sha))
                throw new IOException("Could not resolve the tested Git commit.");
            return sha;
        }

        [Serializable]
        private sealed class RecipeProvenance
        {
            public Commits provenance = new();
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

            internal CaptureEnvironment(string root, RecipeProvenance.Commits provenance)
            {
                sourceCommit = provenance.sourceCommit;
                observedTestedCommit = provenance.observedTestedCommit;
                testedCommit = TestedCommit(root);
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
            public FrameTrace[] frames;
            private readonly Array _inputs;
            private readonly string[] _targets, _boxes;
            private readonly Vector2Int _screen;
            private readonly float _initialScale;

            internal ReplayCase(object recipe, object scenario)
            {
                id = (string)Read(scenario, "id");
                _inputs = (Array)Read(scenario, "frames");
                frames = new FrameTrace[_inputs.Length];
                _targets = Ids(recipe, "targets");
                _boxes = Ids(recipe, "boxes");
                var screen = Read(recipe, "screen");
                _screen = new Vector2Int((int)Read(screen, "x"), (int)Read(screen, "y"));
                _initialScale = (float)Read(Read(recipe, "initial"), "scale");
            }

            private static string[] Ids(object recipe, string field) =>
                ((Array)Read(recipe, field)).Cast<object>().Select(item => (string)Read(item, "id")).ToArray();

            internal void Run(BuiltInHeroOracle hero, EntityId[] ids, MethodInfo drive, Action<object> setup)
            {
                FrameTrace frame = null;
                hero.HitStop.TimeScale = _initialScale;
                void Event(BuiltInHeroOracle.Event kind, int target, Vector2 direction)
                {
                    var sample = Snapshot(kind.ToString(), hero);
                    sample.identity = target < 0 ? null : _targets[target];
                    sample.vector = direction;
                    sample.targetAlive = target >= 0 && hero.TargetAlive(target);
                    frame.observations.Add(sample);
                }
                void Step(BuiltInOracleObservations.Step step)
                {
                    var sample = Snapshot("Step", hero);
                    (sample.step, sample.point) = (step.Order, step.PreviousPosition);
                    frame.observations.Add(sample);
                }
                void Contact(BuiltInOracleObservations.ContactResponse contact) =>
                    frame.AddContact(contact, _boxes[Array.IndexOf(ids, contact.ColliderId)], hero);
                hero.Observed += Event;
                hero.StepCompleted += Step;
                hero.ContactResolved += Contact;
                try
                {
                    setup?.Invoke(hero);
                    for (int i = 0; i < frames.Length; i++)
                    {
                        var input = _inputs.GetValue(i);
                        frame = frames[i] = new FrameTrace(i, input, hero);
                        drive.Invoke(null, new[] { hero, input, _screen, $"{id}/frames/{i}" });
                        frame.Complete(hero, _targets.Length);
                    }
                }
                finally
                {
                    hero.ContactResolved -= Contact;
                    hero.StepCompleted -= Step;
                    hero.Observed -= Event;
                }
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

            internal FrameTrace(int index, object input, BuiltInHeroOracle hero)
            {
                this.index = index;
                entryScale = hero.HitStop.TimeScale;
                admissionScale = (float)Read(input, "admissionScale");
            }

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
