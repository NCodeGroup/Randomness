// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

namespace NCode.Randomness.Drand.Tests.Fixtures;

/// <summary>
/// The saved drand documents described in Fixtures/README.md.
/// </summary>
internal static class DrandFixtures
{
    public const long LatestRound = 34271222;
    public const string LatestRandomness =
        "a971695a0eb21ba2e817d541aea68d469757f63ecc8aaf72be1c1a972f84db53";
    public const string FirstRandomness =
        "fe290beca10872ef2fb164d2aa4442de4566183ec51c56ff3cd603d930e54fdd";

    public static DateTimeOffset LatestTimestamp { get; } =
        new(2026, 11, 25, 14, 30, 30, TimeSpan.Zero);

    public const long DefaultLatestRound = 6726183;
    public const string DefaultLatestRandomness =
        "b3452d05f5e18c706aab9e46a21c39bc48978f28ca8979a593573bf28c4d9866";
    public const string DefaultFirstRandomness =
        "101297f1ca7dc44ef6088d94ad5fb7ba03455dc33d53ddb412bbc4564ed986ec";

    public static DateTimeOffset DefaultLatestTimestamp { get; } =
        new(2026, 12, 14, 2, 48, 30, TimeSpan.Zero);

    public static string DefaultInfo
    {
        get
        {
            var path = Path("default-info.json");
            return File.ReadAllText(path);
        }
    }

    public static string DefaultRound(long round)
    {
        var path = Path($"default-public-{round}.json");
        return File.ReadAllText(path);
    }

    public static string Info
    {
        get
        {
            var path = Path("info.json");
            return File.ReadAllText(path);
        }
    }

    public static string Round(long round)
    {
        var path = Path($"public-{round}.json");
        return File.ReadAllText(path);
    }

    private static string Path(string name) =>
        System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", name);
}
