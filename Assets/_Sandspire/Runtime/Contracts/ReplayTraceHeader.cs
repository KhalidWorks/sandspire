using Sandspire.Foundation;
namespace Sandspire.Contracts
{
    public readonly struct ReplayTraceHeader
    {
        // Incompatible payload or ordering changes require a new format version.
        public const int CurrentFormatVersion = 1;
        public const int CurrentRngAlgorithmVersion = DeterministicRng.AlgorithmVersion;
        public readonly (int Format, int RngAlgorithm) Versions;
        // Versions map to the five content-manifest.json fields. The fingerprint identifies its source inputs.
        public readonly (int Schema, int Content, int Balance, int Generator, int SaveSchema,
            string SourceFingerprint) Manifest;
        // Identity covers pinned Unity and packages, OS, architecture, scripting backend and build configuration.
        public readonly string ReferenceEnvironment;
        public readonly (RunStartRequest Run, ReplayEntryState Entry) Start;

        public ReplayTraceHeader((int Format, int RngAlgorithm) versions,
            (int Schema, int Content, int Balance, int Generator, int SaveSchema, string SourceFingerprint) manifest,
            string referenceEnvironment, (RunStartRequest Run, ReplayEntryState Entry) start)
            => (Versions, Manifest, ReferenceEnvironment, Start) = (versions, manifest, referenceEnvironment, start);
    }
}
