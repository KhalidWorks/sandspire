using NUnit.Framework;
using Sandspire.Contracts;
using Sandspire.Foundation;
using Sandspire.Movement.Core;

namespace Sandspire.Tests.Core
{
    public sealed class AimSlowdownPolicyTests
    {
        private static DashModel Dash() => new DashModel(
            new DashConfig(26, (1.5, 6.5), (0.04, 0.35), ((2, 2), (1.2, 1))),
            new EntityId(new RoomAttemptId(new RoomInstanceId(new RunId("run"), 1), "a"), 0),
            new TypedEventBus());
        private static AimSlowdownPolicy Policy(DashModel dash) => new AimSlowdownPolicy(dash, 0.5, 2, (1, 3));
        private static void Aim(DashModel dash) => dash.ApplyAimCommand(SimCommand.AimStart(400, 0));
        private static void Check(double actual, double expected) =>
            Assert.That(actual, Is.EqualTo(expected).Within(1e-12));

        [Test]
        public void FrameConversion_UsesAppliedAimScale()
        {
            var dash = Dash();
            var policy = Policy(dash);
            Aim(dash);
            Check(policy.ConvertAdmittedSeconds(0.05), 0.025);
            policy.ApplyAimTimeScale(0.35);
            Check(policy.ConvertAdmittedSeconds(0.05), 0.0175);
            policy.ApplyAimTimeScale(0.6);
            for (int i = 0; i < 38; i++) Check(policy.ConvertAdmittedSeconds(0.05), 0.03);
            Check(policy.ConvertAdmittedSeconds(0.05), 0.05);
        }

        [Test]
        public void AimBudget_SplitsAtExhaustionAndRefillsOutsideAim()
        {
            var dash = Dash();
            var policy = Policy(dash);
            Aim(dash);
            for (int i = 0; i < 39; i++) Check(policy.ConvertAdmittedSeconds(0.05), 0.025);
            Check(policy.ConvertAdmittedSeconds(0.03), 0.015);
            Check(policy.ConvertAdmittedSeconds(0.05), 0.04);
            Check(policy.ConvertAdmittedSeconds(0.05), 0.05);
            dash.ApplyAimCommand(SimCommand.AimCancel());
            for (int i = 0; i < 6; i++) Check(policy.ConvertAdmittedSeconds(0.05), 0.05);
            Aim(dash);
            for (int i = 0; i < 2; i++) Check(policy.ConvertAdmittedSeconds(0.05), 0.025);
            Check(policy.ConvertAdmittedSeconds(0.05), 0.05);
            dash.ApplyAimCommand(SimCommand.AimCancel());
            for (int i = 0; i < 140; i++) policy.ConvertAdmittedSeconds(0.05);
            Aim(dash);
            for (int i = 0; i < 40; i++) Check(policy.ConvertAdmittedSeconds(0.05), 0.025);
            Check(policy.ConvertAdmittedSeconds(0.05), 0.05);
        }

        [Test]
        public void WalkToAim_UsesOnlyAvailableBudget()
        {
            var dash = Dash();
            var policy = Policy(dash);
            dash.ApplyAimCommand(SimCommand.SetWalk(WalkIntent.Right));
            Check(policy.ConvertAdmittedSeconds(0.05), 0.05);
            dash.ApplyAimCommand(SimCommand.SetWalk(WalkIntent.Neutral));
            Aim(dash);
            for (int i = 0; i < 40; i++) Check(policy.ConvertAdmittedSeconds(0.05), 0.025);
            dash.ApplyAimCommand(SimCommand.AimCancel());
            dash.ApplyAimCommand(SimCommand.SetWalk(WalkIntent.Right));
            dash.ApplyAimCommand(SimCommand.SetWalk(WalkIntent.Neutral));
            Aim(dash);
            Check(policy.ConvertAdmittedSeconds(0.05), 0.05);
        }
    }
}
