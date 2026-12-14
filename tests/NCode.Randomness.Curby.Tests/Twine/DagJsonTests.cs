// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using System.Text.Json;
using NCode.Randomness.Curby.Tests.Fixtures;
using NCode.Randomness.Curby.Twine;

namespace NCode.Randomness.Curby.Tests.Twine;

public class DagJsonTests
{
    #region Read Tests

    [Fact]
    public void Read_WithLink_ReadsTheCid()
    {
        var node = Read($$"""{"/":"{{CurbyFixtures.ChainId}}"}""");

        var link = Assert.IsType<IpldLink>(node);
        var cidText = link.Cid.ToString();
        Assert.Equal(CurbyFixtures.ChainId, cidText);
    }

    [Fact]
    public void Read_WithBytes_DecodesUnpaddedBase64()
    {
        var node = Read("""{"/":{"bytes":"AQID"}}""");

        var bytes = Assert.IsType<IpldBytes>(node);
        var value = bytes.Value.ToArray();
        Assert.Equal([1, 2, 3], value);
    }

    [Theory]
    [InlineData("""{"/":{"bytes":"AQ=="}}""")]
    [InlineData("""{"/":{"bytes":"AQ I"}}""")]
    [InlineData("""{"/":{"bytes":"AR"}}""")]
    [InlineData("""{"/":{"bytes":"!!"}}""")]
    public void Read_WithNonCanonicalBytes_Throws(string json)
    {
        Assert.Throws<TwineFormatException>(() => Read(json));
    }

    [Theory]
    [InlineData("""{"/":1}""")]
    [InlineData("""{"/":"x","a":1}""")]
    [InlineData("""{"/":{"bytes":"AQ","x":1}}""")]
    [InlineData("""{"/":{"bytes":1}}""")]
    public void Read_WithOtherUseOfTheReservedKey_Throws(string json)
    {
        Assert.Throws<TwineFormatException>(() => Read(json));
    }

    [Fact]
    public void Read_WithDuplicateKey_Throws()
    {
        var exception = Assert.Throws<TwineFormatException>(() => Read("""{"a":1,"a":2}"""));

        Assert.Contains("'a'", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Read_WithIntegerBeyondInt64_Throws()
    {
        Assert.Throws<TwineFormatException>(() => Read("18446744073709551615"));
    }

    [Theory]
    [InlineData("1.5")]
    [InlineData("1e3")]
    [InlineData("1.0")]
    [InlineData("-0.0")]
    [InlineData("1.0842021724855042e-20")]
    public void Read_WithFractionOrExponent_ReadsAFloat(string json)
    {
        var read = Read(json);
        var node = Assert.IsType<IpldFloat>(read);
        var expected = double.Parse(json, NumberStyles.Float, CultureInfo.InvariantCulture);
        var expectedBits = BitConverter.DoubleToInt64Bits(expected);
        var actualBits = BitConverter.DoubleToInt64Bits(node.Value);

        Assert.Equal(expectedBits, actualBits);
    }

    [Fact]
    public void Read_WithFloatBeyondDouble_Throws()
    {
        var exception = Assert.Throws<TwineFormatException>(() => Read("1e400"));

        Assert.Contains("not a finite", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Read_WithScalars_ReadsEachKind()
    {
        var read = Read("""["a",-5,true,false,null,{"k":[]}]""");
        var node = Assert.IsType<IpldList>(read);

        var text = Assert.IsType<IpldString>(node.Items[0]).Value;
        Assert.Equal("a", text);
        var number = Assert.IsType<IpldInteger>(node.Items[1]).Value;
        Assert.Equal(-5, number);
        var trueValue = Assert.IsType<IpldBoolean>(node.Items[2]).Value;
        Assert.True(trueValue);
        var falseValue = Assert.IsType<IpldBoolean>(node.Items[3]).Value;
        Assert.False(falseValue);
        Assert.IsType<IpldNull>(node.Items[4]);
        var mapItems = Assert.IsType<IpldMap>(node.Items[5]).Get<IpldList>("k").Items;
        Assert.Empty(mapItems);
    }

    [Fact]
    public void Get_WithMissingOrMistypedField_Throws()
    {
        var read = Read("""{"a":1}""");
        var map = Assert.IsType<IpldMap>(read);

        var missingMessage = Assert
            .Throws<TwineFormatException>(() => map.Get<IpldInteger>("b"))
            .Message;
        Assert.Contains("missing", missingMessage, StringComparison.Ordinal);
        var wrongTypeMessage = Assert
            .Throws<TwineFormatException>(() => map.Get<IpldString>("a"))
            .Message;
        Assert.Contains("wrong type", wrongTypeMessage, StringComparison.Ordinal);
    }

    #endregion

    private static IpldNode Read(string json)
    {
        var element = JsonElement.Parse(json);
        return DagJson.Read(element);
    }
}
