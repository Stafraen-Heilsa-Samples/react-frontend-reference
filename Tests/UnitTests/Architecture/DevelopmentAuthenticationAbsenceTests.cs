using FluentAssertions;
using Xunit;

namespace Directorate.Health.TemplateUI.Tests.UnitTests.Architecture;

/// <summary>
/// Guards the compile-time gate of the development-only authentication handler: the handler, and the literals
/// naming its scheme and its opt-in, must be absent from a Release-built client assembly, so no runtime
/// configuration can reach them in a deployed image.
/// </summary>
/// <remarks>
/// <para>
/// The assertions are made against a Release compile that <see cref="BuiltClientAssembly"/> performs itself:
/// the test project's own reference to the client is a Debug build and proves nothing about Release.
/// </para>
/// <para>
/// <b>Structural, not nominal.</b> No type in the Release assembly may have an authentication primitive in its
/// ancestry (anything in <c>Microsoft.AspNetCore.Authentication*</c>, any base type named
/// <c>*AuthenticationHandler</c>, or <c>IAuthenticationHandler</c>), and the user string heap may contain
/// neither the scheme name nor the <c>DevAuthentication:</c> key prefix. Renaming, moving or nesting the
/// handler does not evade that. Every real authentication handler comes from an SH library package, never from
/// the host project.
/// </para>
/// <para>
/// <b>Never passing vacuously.</b> Positive controls must be found; the Debug companion test must find the
/// handler with the same detectors; and the detectors are proved against probe types in this assembly.
/// </para>
/// <para>
/// What it does not prove: a scheme registered without a handler class of its own (an inline delegate, a policy
/// scheme with a forward selector) defines no such type and would pass. It guards the specific regression of the
/// <c>#if DEBUG</c> around the handler being removed or sidestepped.
/// </para>
/// </remarks>
public class DevelopmentAuthenticationAbsenceTests
{
    private const string DevelopmentSchemeName = "DevelopmentBypass";

    private const string DevelopmentConfigurationKeyPrefix = "DevAuthentication:";

    private const string PositiveControlTypeName = "Directorate.Health.TemplateUI.Clients.TemplateWebClient.Program";

    private const string HandlerSimpleTypeName = "DevelopmentAuthenticationHandler";

    private const string ExtensionsSimpleTypeName = "DevelopmentAuthenticationExtensions";

    private const string UserStringDetectorProbe = "user-string-detector-probe/DevelopmentAuthenticationAbsenceTests";

    private const string AuthenticationNamespace = "Microsoft.AspNetCore.Authentication";

    private const string AuthenticationHandlerSuffix = "AuthenticationHandler";

    private const string AuthenticationHandlerInterface = "IAuthenticationHandler";

    [Fact]
    public void DevelopmentAuthenticationHandler_MustNotExist_InTheReleaseAssembly()
    {
        AssertBothDetectorsWork();

        var release = BuiltClientAssembly.In("Release");

        release.Types.Select(type => type.Name).Should().Contain(PositiveControlTypeName, "the positive control must be found, otherwise the Release assembly's types were not read");
        release.UserStrings.Should().NotBeEmpty("the Release assembly's user string heap must have been read");

        release.TypesWithAnyAncestorMatching(IsAuthenticationPrimitive)
               .Should()
               .BeEmpty($"no type in the host project may be an authentication handler in a Release build. Every real handler comes from an SH library package; a type in '{release.AssemblyFilePath}' with an authentication primitive in its ancestry is the development bypass, or something that belongs in a library and needs review");

        release.UserStringsContaining(DevelopmentSchemeName)
               .Should()
               .BeEmpty($"the '{DevelopmentSchemeName}' scheme must be compiled out of Release builds; its name among the literals means the '#if DEBUG' guard is missing or broken");

        release.UserStringsContaining(DevelopmentConfigurationKeyPrefix)
               .Should()
               .BeEmpty($"nothing in a Release build may read the '{DevelopmentConfigurationKeyPrefix}' configuration section");

        var simpleTypeNames = release.Types.Select(type => type.SimpleName).ToList();
        simpleTypeNames.Should().NotContain(HandlerSimpleTypeName);
        simpleTypeNames.Should().NotContain(ExtensionsSimpleTypeName);
    }

    [Fact]
    public void DevelopmentAuthenticationHandler_MustExist_InTheDebugAssembly()
    {
        // The same detectors, pointed at a build where the handler is present, must find it. Otherwise the
        // Release test above passes because it cannot see a handler at all.
        var debug = BuiltClientAssembly.In("Debug");

        debug.Types.Select(type => type.Name).Should().Contain(PositiveControlTypeName);
        debug.TypesWithAnyAncestorMatching(IsAuthenticationPrimitive).Should().NotBeEmpty("the Debug build contains the development authentication handler");
        debug.UserStringsContaining(DevelopmentSchemeName).Should().NotBeEmpty($"the Debug build names the '{DevelopmentSchemeName}' scheme");
        debug.Types.Select(type => type.SimpleName).Should().Contain(HandlerSimpleTypeName, "rename it here too if the handler is renamed");
    }

    [Fact]
    public void TheDetectors_MustSee_TypesThatAreRenamedNestedOrDerivedThroughAGenericInstantiation()
        => AssertBothDetectorsWork();

    private static bool IsAuthenticationPrimitive(string ancestorTypeName)
    {
        var simpleName = ancestorTypeName.Split('.', '+')[^1].Split('`')[0];

        return ancestorTypeName.StartsWith($"{AuthenticationNamespace}.", StringComparison.Ordinal) ||
               simpleName.EndsWith(AuthenticationHandlerSuffix, StringComparison.Ordinal) ||
               simpleName.Equals(AuthenticationHandlerInterface, StringComparison.Ordinal);
    }

    /// <summary>
    /// Proves, against this test assembly, that both detectors work for a generic base type, a nested and
    /// renamed type with an intermediate base class, and a type reached through an intermediate interface.
    /// </summary>
    private static void AssertBothDetectorsWork()
    {
        var thisAssembly = AssemblyMetadataFacts.ReadFrom(typeof(DevelopmentAuthenticationAbsenceTests).Assembly.Location);

        var found = thisAssembly.TypesInheritingAnyOf(["System.Progress"]);
        found.Should().Contain(candidate => candidate.Contains(nameof(GenericallyDerivedProbe), StringComparison.Ordinal));
        found.Should().Contain(candidate => candidate.Contains($"{nameof(ProbeHost)}+{nameof(ProbeHost.NestedProbe)}", StringComparison.Ordinal));

        thisAssembly.TypesInheritingAnyOf(["System.IProgress"])
                    .Should()
                    .Contain(candidate => candidate.Contains(nameof(ProbeHost.IIndirectlyDerivedProbe), StringComparison.Ordinal));

        thisAssembly.UserStringsContaining(UserStringDetectorProbe).Should().NotBeEmpty();
    }

    private class GenericallyDerivedProbe : Progress<int>
    {
    }

    private static class ProbeHost
    {
        internal interface IIntermediateProbe : IProgress<int>
        {
        }

        internal interface IIndirectlyDerivedProbe : IIntermediateProbe
        {
        }

        internal sealed class NestedProbe : GenericallyDerivedProbe
        {
        }
    }
}
