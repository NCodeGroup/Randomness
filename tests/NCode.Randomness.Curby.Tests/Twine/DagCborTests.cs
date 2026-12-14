// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using NCode.Randomness.Curby.Tests.Fixtures;
using NCode.Randomness.Curby.Tests.TestTwine;
using NCode.Randomness.Curby.Twine;

namespace NCode.Randomness.Curby.Tests.Twine;

public class DagCborTests
{
    #region Encode Tests

    // Expected bytes follow RFC 8949's examples in Appendix A.
    [Theory]
    [InlineData(0L, "00")]
    [InlineData(23L, "17")]
    [InlineData(24L, "1818")]
    [InlineData(1000L, "1903e8")]
    [InlineData(1000000L, "1a000f4240")]
    [InlineData(1000000000000L, "1b000000e8d4a51000")]
    [InlineData(-1L, "20")]
    [InlineData(-1000L, "3903e7")]
    [InlineData(long.MinValue, "3b7fffffffffffffff")]
    public void Encode_WithInteger_UsesTheShortestHead(long value, string expected)
    {
        var node = Ipld.Integer(value);
        var encoded = DagCbor.Encode(node);
        var hex = Convert.ToHexStringLower(encoded);
        Assert.Equal(expected, hex);
    }

    [Theory]
    [InlineData(1.5, "fb3ff8000000000000")]
    [InlineData(31.6, "fb403f99999999999a")]
    [InlineData(-0.0, "fb8000000000000000")]
    public void Encode_WithFloat_UsesEightBytes(double value, string expected)
    {
        var node = new IpldFloat(value);
        var encoded = DagCbor.Encode(node);
        var hex = Convert.ToHexStringLower(encoded);

        Assert.Equal(expected, hex);
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void Encode_WithNonFiniteFloat_Throws(double value)
    {
        var node = new IpldFloat(value);

        var exception = Assert.Throws<TwineFormatException>(() => DagCbor.Encode(node));

        Assert.Contains("has no encoding", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Encode_WithMap_SortsKeysByLengthThenBytes()
    {
        var one = Ipld.Integer(1);
        var two = Ipld.Integer(2);
        var three = Ipld.Integer(3);
        var map = Ipld.Map(("bb", one), ("a", two), ("ab", three));

        var bytes = DagCbor.Encode(map);

        // {"a": 2, "ab": 3, "bb": 1}
        var hex = Convert.ToHexStringLower(bytes);
        Assert.Equal("a3616102626162036262620" + "1", hex);
    }

    [Fact]
    public void Encode_WithScalars_UsesTheirSimpleValues()
    {
        var textNode = Ipld.Text("é");
        var bytesNode = Ipld.Bytes([1]);
        var trueNode = new IpldBoolean(true);
        var falseNode = new IpldBoolean(false);
        var list = Ipld.List(textNode, bytesNode, trueNode, falseNode, IpldNull.Instance);

        var encoded = DagCbor.Encode(list);

        var hex = Convert.ToHexStringLower(encoded);
        Assert.Equal("8562c3a94101f5f4f6", hex);
    }

    [Fact]
    public void Encode_WithLink_WritesTagFortyTwoOverTheCidWithAZeroPrefix()
    {
        var cid = Cid.Parse(CurbyFixtures.ChainId);
        var link = Ipld.Link(cid);

        var bytes = DagCbor.Encode(link);

        var head = Convert.ToHexStringLower(bytes[..7]);
        var cidBytes = cid.Bytes.ToArray();
        Assert.Equal("d82a5845000171", head);
        Assert.Equal(cidBytes, bytes[5..]);
    }

    [Fact]
    public void Encode_WithLongText_UsesALongerHead()
    {
        var longText = new string('a', 300);
        var node = Ipld.Text(longText);

        var bytes = DagCbor.Encode(node);

        var head = Convert.ToHexStringLower(bytes[..3]);
        Assert.Equal("79012c", head);
    }

    #endregion
}
