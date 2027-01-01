using System.Reflection;
using NUnit.Framework;

namespace Sandspire.Tests.Editor
{
    internal sealed class LocalizationCompileProbeTests
    {
        [Test]
        public void LocalizationProbeReturnTypesUsePackageAssemblies()
        {
            foreach (var assembly in new[] { "Sandspire.UI", "Sandspire.Editor" })
            {
                var probe = Assembly.Load(assembly).GetType(assembly + ".LocalizationCompileProbe", true);
                var method = probe.GetMethod("Read", BindingFlags.NonPublic | BindingFlags.Static);
                Assert.That(method, Is.Not.Null);
                var parameter = method.GetParameters()[0].ParameterType;
                Assert.That(parameter.FullName, Is.EqualTo("UnityEngine.Localization.LocalizedString"));
                Assert.That(parameter.Assembly.GetName().Name, Is.EqualTo("Unity.Localization"));
                var handle = method.ReturnType;
                Assert.That(handle.IsGenericType, Is.True);
                Assert.That(handle.GetGenericTypeDefinition().FullName,
                    Is.EqualTo("UnityEngine.ResourceManagement.AsyncOperations.AsyncOperationHandle`1"));
                Assert.That(handle.Assembly.GetName().Name, Is.EqualTo("Unity.ResourceManager"));
                Assert.That(handle.GetGenericArguments(), Is.EqualTo(new[] { typeof(string) }));
            }
        }
    }
}
