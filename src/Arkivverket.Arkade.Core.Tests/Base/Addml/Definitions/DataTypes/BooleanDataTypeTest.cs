using System;
using System.Collections.Generic;
using Arkivverket.Arkade.Core.Base.Addml.Definitions.DataTypes;
using AwesomeAssertions;
using Xunit;

namespace Arkivverket.Arkade.Core.Tests.Base.Addml.Definitions.DataTypes
{
    public class BooleanDataTypeTest
    {
        [Fact]
        public void ShouldAcceptFieldFormatJN()
        {
            BooleanDataType dataType = new BooleanDataType("J/N");
            dataType.GetTrue().Should().Be("J");
            dataType.GetFalse().Should().Be("N");
        }

        [Fact]
        public void ShouldAcceptFieldFormatYN()
        {
            BooleanDataType dataType = new BooleanDataType("Y/N");
            dataType.GetTrue().Should().Be("Y");
            dataType.GetFalse().Should().Be("N");
        }

        [Fact]
        public void ShouldAcceptFieldFormatTF()
        {
            BooleanDataType dataType = new BooleanDataType("T/F");
            dataType.GetTrue().Should().Be("T");
            dataType.GetFalse().Should().Be("F");
        }

        [Fact]
        public void ShouldAcceptFieldFormatHeppHopp()
        {
            BooleanDataType dataType = new BooleanDataType("hepp/hopp");
            dataType.GetTrue().Should().Be("hepp");
            dataType.GetFalse().Should().Be("hopp");
        }

        [Fact]
        public void ShouldThrowExceptionIfFieldFormatDoesNotContainExactlyOneSlash()
        {
            Assert.Throws<ArgumentException>(() => new BooleanDataType(""));
            Assert.Throws<ArgumentException>(() => new BooleanDataType(" "));
            Assert.Throws<ArgumentException>(() => new BooleanDataType("YN"));
            Assert.Throws<ArgumentException>(() => new BooleanDataType("A/B/C"));
            Assert.Throws<ArgumentException>(() => new BooleanDataType("//"));
            Assert.Throws<ArgumentException>(() => new BooleanDataType("///////"));
            Assert.Throws<ArgumentException>(() => new BooleanDataType("ABC/ABC/ABC"));
        }

        [Fact]
        public void ShouldThrowExceptionIfTrueOrFalseOrBothAreEmpty()
        {
            Assert.Throws<ArgumentException>(() => new BooleanDataType("J/"));
            Assert.Throws<ArgumentException>(() => new BooleanDataType("/N"));
            Assert.Throws<ArgumentException>(() => new BooleanDataType("/"));
        }

        [Fact]
        public void ShouldThrowExceptionIfTrueOrFalseOrBothAreOnlyWhitespace()
        {
            Assert.Throws<ArgumentException>(() => new BooleanDataType(" /"));
            Assert.Throws<ArgumentException>(() => new BooleanDataType("/ "));
            Assert.Throws<ArgumentException>(() => new BooleanDataType(" / "));
            Assert.Throws<ArgumentException>(() => new BooleanDataType("   /     "));
        }

        [Fact]
        public void ShouldThrowExceptionIfTrueAndFalseAreEqual()
        {
            Assert.Throws<ArgumentException>(() => new BooleanDataType("T/T"));
            Assert.Throws<ArgumentException>(() => new BooleanDataType("hepp/hepp"));
        }

        [Fact]
        public void IsNullShouldReturnTrueIfStringIsEqualToNullValue()
        {
            BooleanDataType type = new BooleanDataType("T/F", new List<string> {"null", ""});
            type.IsValidNullValue("null").Should().BeTrue();
            type.IsValidNullValue("").Should().BeTrue();
        }

        [Fact]
        public void IsNullShouldReturnFalseIfStringIsNotEqualToNullValue()
        {
            BooleanDataType type = new BooleanDataType("T/F", new List<string> { "null", "" });
            type.IsValidNullValue("T").Should().BeFalse();
            type.IsValidNullValue("F").Should().BeFalse();
            type.IsValidNullValue("other").Should().BeFalse();
        }

        [Fact]
        public void IsNullShouldReturnFalseIfNullValueIsNotSet()
        {
            BooleanDataType type = new BooleanDataType("T/F", null);
            type.IsValidNullValue("null").Should().BeFalse();
            type.IsValidNullValue("").Should().BeFalse();
            type.IsValidNullValue("T").Should().BeFalse();
            type.IsValidNullValue("F").Should().BeFalse();
            type.IsValidNullValue("other").Should().BeFalse();
        }

    }
}
