# 1023. The four packages are trim and native AOT compatible, and a published smoke application proves it

- **Status:** Accepted
- **Date:** 2026-12-13
- **Deciders:** NCode Group maintainers

## Context

An application that publishes with trimming or native AOT gets a warning for each assembly it references that the
compiler cannot prove safe, and an assembly that sets neither `IsTrimmable` nor `IsAotCompatible` promises nothing.
`IsAotCompatible` turns on the trim, single-file and AOT analyzers for a package's own code, and warnings are errors
([project-template ADR-0100](project-template/0100-warnings-are-errors-in-every-project.md)).

Setting both properties on the four packages reports two findings and no other: the rest of the code uses no
reflection, dynamic code or runtime generic instantiation.

- `AddRandomness`, `AddCurbyBeacon`, `AddCurbyQuantumBeacon`, `AddNistBeacon` and `AddDrandBeacon` take an
  `IConfiguration` and bind it with `OptionsBuilder<T>.Bind(configuration, binder => ...)`, which carries
  `RequiresUnreferencedCode` and `RequiresDynamicCode` (IL2026, IL3050). The call binds strictly, so an unknown key
  fails the host ([ADR-1006](1006-options-classes-have-setters-for-the-options-pattern.md)).
- `AddBeacon<TBeacon>` registers `ServiceDescriptor.Singleton<IRandomnessBeacon, TBeacon>()`, whose implementation type
  must keep its public constructors (IL2091).

The configuration binding source generator, enabled with `EnableConfigurationBindingGenerator`, replaces a `Bind` call
in the project that compiles it with generated code that honors `ErrorOnUnknownConfiguration`, and the tests that bind
a section and refuse a misspelled key pass with it on. A smoke application published with `PublishAot` runs every
package with no ILC warning. A claim that nothing checks drifts the first time a change adds a `Type.GetType` or an
`Activator.CreateInstance`.

## Decision

All four packages set `IsTrimmable` and `IsAotCompatible`, bind configuration with the generator, and a smoke
application published with `PublishAot` proves them, which CI runs.

- **The properties.** Each package sets `IsTrimmable` and `IsAotCompatible`. A finding is fixed in the code, never
  suppressed; one that cannot be fixed is annotated with `RequiresUnreferencedCode` or `RequiresDynamicCode` and its
  reason, which changes the API and is recorded in a decision record.
- **Configuration.** Each package sets `EnableConfigurationBindingGenerator`, so its registrations that take an
  `IConfiguration` bind at compile time. Signatures, strict binding and the options classes stay as they are. An
  application binds its own sections by setting the property in its own project.
- **`AddBeacon<TBeacon>`.** `TBeacon` is declared with `DynamicallyAccessedMembers(PublicConstructors)`, which the
  container needs. The `PublicAPI.Shipped.txt` files do not record it, a caller that passes a concrete beacon type
  needs no change, and a generic caller whose type argument has no annotation gets IL2091.
- **The smoke application.** `tests/NCode.Randomness.AotSmoke` is a console application, not a package and not a test
  project. It binds a section for each package, makes secrets, verifies a recorded pulse of each beacon, makes a
  reproducible draw and fetches a drand round through the named client with a stubbed primary handler, and exits 1
  when a result is wrong. It sets `PublishAot`, so every ILC warning is an error.
- **The script.** `build/Test-Aot.ps1` publishes the application into `artifacts/aot` and runs the executable. CI's
  `aot` job runs it on `ubuntu-latest`, whose clang and zlib1g-dev link the native executable. `build/Test-TestAot.ps1`
  proves the script with a fake `dotnet` and needs no native toolchain, so `build/gate.ps1` runs it.
- **The metadata.** Each package's test project asserts that the package's assembly metadata declares `IsTrimmable` and
  `IsAotCompatible`.

## Options considered

- Set only `IsTrimmable`. Rejected: it leaves the AOT analyzer off.
- Suppress the binder's two warnings, or mark the registrations that take an `IConfiguration` with
  `RequiresUnreferencedCode`. Rejected: the binder would still read the options classes by reflection, or the five
  members that every host uses would warn for a finding the generator removes.
- Bind each option by hand. Rejected: it copies the binder and loses its strict handling of unknown keys and its
  conversions of `TimeSpan`, `Uri`, lists and dictionaries.
- Claim compatibility without a published application. Rejected: the analyzers see only a package's own code, and
  only a run shows a failure under AOT.
- Run the publish in `./build/gate.ps1`. Rejected: it would make the native toolchain a requirement of every
  contributor; CI has it.
- Properties, the generator, a smoke application and a CI script (chosen).

## Consequences

- A change that adds reflection or dynamic code to a package fails its build with `IL2026`, `IL3050` or a neighbour,
  and a change that breaks the application under AOT fails CI's `aot` job.
- Every new public method, constructor, operator, and property or indexer with a body of its own gets a line in the
  smoke application that runs it and checks its result, pure arithmetic included, since the analyzers cannot see a
  path the application never takes, and which bodies have a path of their own is a judgment each change would make
  again. A member that only holds a value gets none: a constant, which the compiler copies into its caller, an enum
  member, a field, an auto-property, and the members a record's positional parameters declare.
- Running `./build/Test-Aot.ps1` locally needs the C++ build tools on Windows, or clang and zlib1g-dev on Linux.
- A release of a dependency that starts to warn fails the application's publish.
- The generator emits code only for the calls in the package that sets the property, so an application that binds its
  own sections sets `EnableConfigurationBindingGenerator` in its own project.
- A beacon adapter of another vendor follows [docs/beacon-adapters.md](../beacon-adapters.md), which asks it to set both
  properties.
- Adding trim and AOT compatibility is a minor release, since no member's behavior or signature changes.

## References

- `src/NCode.Randomness*/NCode.Randomness*.csproj`, `tests/NCode.Randomness.AotSmoke/`, `build/Test-Aot.ps1`,
  `build/Test-TestAot.ps1`, `build/gate.ps1`, `.github/workflows/ci.yml`
- [Prepare .NET libraries for trimming](https://learn.microsoft.com/dotnet/core/deploying/trimming/prepare-libraries-for-trimming)
- [Native AOT deployment](https://learn.microsoft.com/dotnet/core/deploying/native-aot/)
- [Compile-time configuration source generation](https://learn.microsoft.com/dotnet/core/extensions/configuration-generator)
