// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

namespace NCode.Randomness.Drand.Tests;

public class DrandBeaconOptionsValidatorTests
{
    #region Validate Tests

    [Fact]
    public void Validate_WithDefaults_Succeeds()
    {
        var options = new DrandBeaconOptions();

        var result = new DrandBeaconOptionsValidator().Validate(null, options);

        Assert.True(result.Succeeded);
    }

    [Fact]
    public void Validate_WithSmallestResponseLimit_Succeeds()
    {
        var options = new DrandBeaconOptions { MaxResponseBytes = 1024 };

        var result = new DrandBeaconOptionsValidator().Validate(null, options);

        Assert.True(result.Succeeded);
    }

    [Theory]
    [InlineData("http://api.drand.sh/")]
    [InlineData("https://api.drand.sh/v2")]
    [InlineData("https://api.drand.sh/?x=1")]
    [InlineData("https://api.drand.sh/#x")]
    [InlineData("https://user:secret@api.drand.sh/")]
    public void Validate_WithUnsafeBaseAddress_Fails(string address)
    {
        var options = new DrandBeaconOptions { BaseAddress = new Uri(address) };

        var result = new DrandBeaconOptionsValidator().Validate(null, options);

        Assert.Contains(
            "RandomnessBeacons:Drand:BaseAddress",
            result.FailureMessage,
            StringComparison.Ordinal
        );
    }

    [Fact]
    public void Validate_WithRelativeBaseAddress_Fails()
    {
        var options = new DrandBeaconOptions { BaseAddress = new Uri("beacon/", UriKind.Relative) };

        var result = new DrandBeaconOptionsValidator().Validate(null, options);

        Assert.Contains(
            "RandomnessBeacons:Drand:BaseAddress",
            result.FailureMessage,
            StringComparison.Ordinal
        );
    }

    [Fact]
    public void Validate_WithSafeMirrors_Succeeds()
    {
        var options = new DrandBeaconOptions
        {
            Mirrors = [new Uri("https://relay.example/drand/"), new Uri("https://api2.drand.sh/")],
        };

        var result = new DrandBeaconOptionsValidator().Validate(null, options);

        Assert.True(result.Succeeded);
    }

    [Fact]
    public void Validate_WithNoMirrors_Succeeds()
    {
        var options = new DrandBeaconOptions { Mirrors = [] };

        var result = new DrandBeaconOptionsValidator().Validate(null, options);

        Assert.True(result.Succeeded);
    }

    [Theory]
    [InlineData("http://api2.drand.sh/")]
    [InlineData("https://api2.drand.sh/v2")]
    [InlineData("https://api2.drand.sh/?x=1")]
    [InlineData("https://api2.drand.sh/#x")]
    [InlineData("https://user:secret@api2.drand.sh/")]
    public void Validate_WithUnsafeMirror_FailsNamingItsIndex(string address)
    {
        var options = new DrandBeaconOptions
        {
            Mirrors = [new Uri("https://api3.drand.sh/"), new Uri(address)],
        };

        var result = new DrandBeaconOptionsValidator().Validate(null, options);

        var failure = Assert.Single(result.Failures ?? []);

        Assert.Equal(
            "RandomnessBeacons:Drand:Mirrors:1 must be an absolute https URL ending in '/', with no user info, query or fragment.",
            failure
        );
    }

    [Fact]
    public void Validate_WithRelativeMirror_FailsNamingItsIndex()
    {
        var options = new DrandBeaconOptions { Mirrors = [new Uri("beacon/", UriKind.Relative)] };

        var result = new DrandBeaconOptionsValidator().Validate(null, options);

        Assert.Contains(
            "RandomnessBeacons:Drand:Mirrors:0",
            result.FailureMessage,
            StringComparison.Ordinal
        );
    }

    [Fact]
    public void Validate_WithNullMirror_FailsNamingItsIndex()
    {
        var options = new DrandBeaconOptions { Mirrors = [null!] };

        var result = new DrandBeaconOptionsValidator().Validate(null, options);

        Assert.Contains(
            "RandomnessBeacons:Drand:Mirrors:0",
            result.FailureMessage,
            StringComparison.Ordinal
        );
    }

    [Fact]
    public void Validate_WithTinyResponseLimit_Fails()
    {
        var options = new DrandBeaconOptions { MaxResponseBytes = 1023 };

        var result = new DrandBeaconOptionsValidator().Validate(null, options);

        Assert.Contains(
            "RandomnessBeacons:Drand:MaxResponseBytes must be at least 1024.",
            result.FailureMessage,
            StringComparison.Ordinal
        );
    }

    [Fact]
    public void Validate_WithSeveralProblems_ReportsAllOfThem()
    {
        var options = new DrandBeaconOptions
        {
            BaseAddress = new Uri("http://api.drand.sh/"),
            MaxResponseBytes = 1,
        };

        var result = new DrandBeaconOptionsValidator().Validate(null, options);

        var failureCount = result.Failures?.Count();

        Assert.Equal(2, failureCount);
    }

    #endregion
}
