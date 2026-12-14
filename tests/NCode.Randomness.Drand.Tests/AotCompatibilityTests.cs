// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Reflection;

namespace NCode.Randomness.Drand.Tests;

public class AotCompatibilityTests
{
    #region GetCustomAttributes Tests

    [Fact]
    public void GetCustomAttributes_WhenThePackageIsTrimAndAotCompatible_DeclaresBothInItsAssemblyMetadata()
    {
        var metadata = typeof(DrandBeaconOptions)
            .Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .Select(attribute => (attribute.Key, attribute.Value))
            .ToList();

        Assert.Contains(("IsTrimmable", "True"), metadata);
        Assert.Contains(("IsAotCompatible", "True"), metadata);
    }

    #endregion
}
