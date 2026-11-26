using Arkivverket.Arkade.Core.Base;
using AwesomeAssertions;
using Xunit;

namespace Arkivverket.Arkade.Core.Tests.Base
{
    public class EncodingsTest
    {
        [Fact]
        public void ShouldGetEncodings()
        {
            Encodings.UTF8.Should().NotBeNull();
            Encodings.ISO_8859_1.Should().NotBeNull();
        }
    }
}