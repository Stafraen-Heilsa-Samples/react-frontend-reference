using System.Collections.Concurrent;
using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using FluentAssertions;

namespace Directorate.Health.TemplateUI.Tests.UnitTests.Architecture;

/// <summary>
/// Compiles the web client in a given configuration and returns the metadata of the assembly that came out.
/// Used by <see cref="DevelopmentAuthenticationAbsenceTests"/>, which must assert something about the
/// <em>Release</em> output while <c>dotnet test</c> builds Debug.
/// </summary>
/// <remarks>
/// <para>
/// <b>Why it builds rather than looks for an existing build.</b> CI builds Debug before running tests and
/// <c>bin/</c> is git-ignored, so a fresh checkout has no <c>bin/Release</c> to inspect.
/// </para>
/// <para>
/// <b>Why it is safe.</b> The compile goes into a private artifacts folder under the temp directory
/// (<c>UseArtifactsOutput</c>/<c>ArtifactsPath</c>), so it writes nothing into the repository's <c>bin</c> or
/// <c>obj</c>. MSBuild environment variables inherited from the test host are removed and node reuse is off.
/// <c>SkipFrontendBuild=true</c> keeps npm out of it: this guard inspects a compiled assembly and has no
/// interest in the front end.
/// </para>
/// <para>
/// Stop a running <c>dotnet run</c> of the client before <c>dotnet test</c>: the ordinary build cannot
/// overwrite an executable another process holds open (MSB3027/MSB3021).
/// </para>
/// </remarks>
internal static class BuiltClientAssembly
{
    /// <summary>
    /// File name of the assembly produced by the web client project.
    /// </summary>
    public const string AssemblyFileName = "Directorate.Health.TemplateUI.Clients.TemplateWebClient.dll";

    private static readonly TimeSpan BuildTimeout = TimeSpan.FromMinutes(10);

    private static readonly Lock BuildLock = new();

    private static readonly ConcurrentDictionary<string, Lazy<AssemblyMetadataFacts>> BuiltAssemblies = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Builds the client in the given configuration (once per test run) and reads the resulting assembly.
    /// </summary>
    /// <param name="configuration"><c>Debug</c> or <c>Release</c>.</param>
    /// <returns>The metadata facts of the freshly built assembly.</returns>
    public static AssemblyMetadataFacts In(string configuration)
        => BuiltAssemblies.GetOrAdd(configuration, key => new Lazy<AssemblyMetadataFacts>(() => BuildAndRead(key), LazyThreadSafetyMode.ExecutionAndPublication)).Value;

    private static AssemblyMetadataFacts BuildAndRead(string configuration)
    {
        var root = RepositoryPaths.Root;
        var projectFile = new FileInfo(Path.Combine(root.FullName, "Clients", "TemplateWebClient", "TemplateWebClient.csproj"));
        projectFile.Exists.Should().BeTrue($"the client project is expected at '{projectFile.FullName}'. If it moved, update this test: it keeps the development authentication handler out of Release builds");

        var fingerprint = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(root.FullName)))[..12];
        var artifactsDirectory = new DirectoryInfo(Path.Combine(Path.GetTempPath(), "template-ui-web-guard", fingerprint));
        artifactsDirectory.Create();
        var outputDirectory = new DirectoryInfo(Path.Combine(artifactsDirectory.FullName, "bin"));

        lock (BuildLock)
        {
            // Only the output is cleared, so what is inspected can only be the product of this compile.
            if (outputDirectory.Exists)
            {
                outputDirectory.Delete(recursive: true);
            }

            var result = RunBuild(projectFile, root, configuration, artifactsDirectory, restore: false);
            if (!result.Succeeded)
            {
                result = RunBuild(projectFile, root, configuration, artifactsDirectory, restore: true);
            }

            result.Succeeded.Should().BeTrue($"the {configuration} output of the client must be produced before it can be inspected. The compile said:{Environment.NewLine}{result.Output}");

            outputDirectory.Refresh();
            var produced = outputDirectory.Exists ? outputDirectory.GetFiles(AssemblyFileName, SearchOption.AllDirectories) : [];
            produced.Should().ContainSingle($"exactly one '{AssemblyFileName}' is expected under '{outputDirectory.FullName}'. The compile said:{Environment.NewLine}{result.Output}");

            return AssemblyMetadataFacts.ReadFrom(produced[0].FullName);
        }
    }

    private static (bool Succeeded, string Output) RunBuild(FileInfo projectFile, DirectoryInfo root, string configuration, DirectoryInfo artifactsDirectory, bool restore)
    {
        var hostPath = Environment.GetEnvironmentVariable("DOTNET_HOST_PATH");
        var startInfo = new ProcessStartInfo(!string.IsNullOrEmpty(hostPath) && File.Exists(hostPath) ? hostPath : "dotnet")
        {
            WorkingDirectory = root.FullName,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };

        startInfo.ArgumentList.Add("build");
        startInfo.ArgumentList.Add(projectFile.FullName);
        startInfo.ArgumentList.Add("--configuration");
        startInfo.ArgumentList.Add(configuration);
        if (!restore)
        {
            startInfo.ArgumentList.Add("--no-restore");
        }

        startInfo.ArgumentList.Add("--verbosity");
        startInfo.ArgumentList.Add("minimal");
        startInfo.ArgumentList.Add("-nodeReuse:false");
        startInfo.ArgumentList.Add("-p:UseArtifactsOutput=true");
        startInfo.ArgumentList.Add($"-p:ArtifactsPath={artifactsDirectory.FullName}");

        // This is a security guard; it should fail for security reasons only. Warnings are the solution build's business.
        startInfo.ArgumentList.Add("-p:TreatWarningsAsErrors=false");
        startInfo.ArgumentList.Add("-p:SkipFrontendBuild=true");

        foreach (var variable in startInfo.Environment.Keys.Where(key => key.StartsWith("MSBUILD", StringComparison.OrdinalIgnoreCase)).ToList())
        {
            startInfo.Environment.Remove(variable);
        }

        startInfo.Environment["MSBUILDDISABLENODEREUSE"] = "1";

        var output = new StringBuilder();
        using var process = new Process { StartInfo = startInfo };
        process.OutputDataReceived += (_, e) => Append(output, e.Data);
        process.ErrorDataReceived += (_, e) => Append(output, e.Data);
        process.Start();
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();

        if (!process.WaitForExit((int)BuildTimeout.TotalMilliseconds))
        {
            process.Kill(entireProcessTree: true);
            return (false, $"timed out after {BuildTimeout.TotalMinutes.ToString(CultureInfo.InvariantCulture)} minutes{Environment.NewLine}{Tail(output)}");
        }

        process.WaitForExit();
        return (process.ExitCode == 0, $"exit code {process.ExitCode.ToString(CultureInfo.InvariantCulture)}{Environment.NewLine}{Tail(output)}");
    }

    private static void Append(StringBuilder output, string? line)
    {
        if (line is null)
        {
            return;
        }

        lock (output)
        {
            output.AppendLine(line);
        }
    }

    private static string Tail(StringBuilder output)
    {
        string text;
        lock (output)
        {
            text = output.ToString();
        }

        return string.Join(Environment.NewLine, text.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries).TakeLast(40));
    }
}
