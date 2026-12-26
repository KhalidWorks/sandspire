using System;
using System.Reflection;
using System.Runtime.ExceptionServices;
using NUnit.Framework;

namespace Sandspire.Tests.EditMode
{
    public sealed class FoundationGateTests
    {
        [Test]
        public void FoundationChecks_RunPasses()
        {
            Type type = Type.GetType("Sandspire.Tests.Editor.FoundationChecks, Sandspire.Tests.Editor", true);
            MethodInfo run = type.GetMethod(
                "Run", BindingFlags.Public | BindingFlags.Static, null, Type.EmptyTypes, null);
            Assert.That(run, Is.Not.Null, "FoundationChecks.Run() is missing.");
            Assert.That(run.ReturnType, Is.EqualTo(typeof(void)), "FoundationChecks.Run() must return void.");
            try
            {
                run.Invoke(null, null);
            }
            catch (TargetInvocationException error) when (error.InnerException != null)
            {
                ExceptionDispatchInfo.Capture(error.InnerException).Throw();
                throw;
            }
        }
    }
}
