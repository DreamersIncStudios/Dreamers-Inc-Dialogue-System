using System;
using NUnit.Framework;

namespace Dreamers.Dialogue.Tests
{
    public sealed class RuntimeAssemblySmokeTests
    {
        [Test]
        public void RuntimeAssemblyCanBeLoaded()
        {
            var marker = Type.GetType(
                "Dreamers.Dialogue.Internal.RuntimeAssemblyMarker, Dreamers.Dialogue.Runtime",
                throwOnError: true);

            Assert.That(marker, Is.Not.Null);
        }
    }
}