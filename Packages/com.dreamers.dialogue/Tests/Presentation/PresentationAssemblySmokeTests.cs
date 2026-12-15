using System;
using NUnit.Framework;

namespace Dreamers.Dialogue.Presentation.Tests
{
    public sealed class PresentationAssemblySmokeTests
    {
        [Test]
        public void PresentationAssemblyCanBeLoaded()
        {
            var marker = Type.GetType(
                "Dreamers.Dialogue.Presentation.UIToolkit.Internal.PresentationAssemblyMarker, Dreamers.Dialogue.Presentation.UIToolkit",
                throwOnError: true);

            Assert.That(marker, Is.Not.Null);
        }
    }
}