using System.Collections.Generic;

namespace Sandspire.Editor
{
    public static class ReleaseReportTestStatusAudit
    {
        public enum ReportStatus { Pass, Blocked, Incomplete }
        public enum Suite { EditMode, PlayMode }
        public enum Result { Pass, NotRun, Fail }
        public enum Reason { Missing, NotRun, Failed }

        public readonly struct Finding
        {
            public Finding(Suite suite, Reason reason)
            {
                Suite = suite;
                Reason = reason;
            }

            public Suite Suite { get; }
            public Reason Reason { get; }
        }

        public static IReadOnlyList<Finding> Audit(ReportStatus status, Result? editMode, Result? playMode)
        {
            var findings = new List<Finding>();
            if (status == ReportStatus.Pass)
            {
                AddFinding(findings, Suite.EditMode, editMode);
                AddFinding(findings, Suite.PlayMode, playMode);
            }
            return findings;
        }

        private static void AddFinding(List<Finding> findings, Suite suite, Result? result)
        {
            if (!result.HasValue)
                findings.Add(new Finding(suite, Reason.Missing));
            else if (result == Result.NotRun)
                findings.Add(new Finding(suite, Reason.NotRun));
            else if (result == Result.Fail)
                findings.Add(new Finding(suite, Reason.Failed));
        }
    }
}
